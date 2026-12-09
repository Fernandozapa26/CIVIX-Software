using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using civix_backend.DTOs.Obras;
using civix_backend.Models;
using civix_backend.Services;
using civix_backend.Tests.Infraestructura;
using static civix_backend.Tests.Infraestructura.BaseDatosPrueba;

namespace civix_backend.Tests
{
    /// <summary>RF-004, RF-005 y acceso por obra (CP-009 a CP-011); regla RN-008.</summary>
    public class ObrasServiceTests : IDisposable
    {
        private readonly BaseDatosPrueba _bd = new();

        public void Dispose() => _bd.Dispose();

        private ObrasService Servicio()
        {
            var ctx = _bd.NuevoContexto();
            return new ObrasService(ctx, new AccesoObrasService(ctx));
        }

        private static GuardarObraDto NuevaObra(DateTime? inicio = null, DateTime? fin = null) => new()
        {
            Nombre = "Edificio Prueba",
            Ubicacion = "Medellín",
            FechaInicio = inicio ?? new DateTime(2026, 12, 1),
            FechaFinEstimada = fin ?? new DateTime(2027, 3, 1),
            Estado = "En planeación",
            Presupuesto = 1000m,
            ClienteId = ClienteId,
            ResponsableId = IngenieroId
        };

        [Fact]
        public async Task Crear_ConFechaDeFinAnteriorALaDeInicio_EsInvalidoYNoGuardaNada()
        {
            var resultado = await Servicio().CrearAsync(Admin,
                NuevaObra(inicio: new DateTime(2026, 12, 10), fin: new DateTime(2026, 12, 1)));

            Assert.Equal(StatusCodes.Status400BadRequest, resultado.CodigoError);
            Assert.Equal("La fecha de fin estimada no puede ser anterior a la fecha de inicio.", resultado.Mensaje);

            using var verificacion = _bd.NuevoContexto();
            Assert.False(await verificacion.Obras.AnyAsync());
        }

        [Fact]
        public async Task Crear_AsignaClienteYResponsable()
        {
            var resultado = await Servicio().CrearAsync(Admin, NuevaObra());

            Assert.True(resultado.Exito, resultado.Mensaje);
            Assert.Equal(ClienteId, resultado.Dato!.ClienteId);
            Assert.Equal(IngenieroId, resultado.Dato.ResponsableId);
        }

        [Fact]
        public async Task Crear_ConResponsableQueNoEsIngeniero_EsInvalido()
        {
            var dto = NuevaObra();
            dto.ResponsableId = ClienteId;

            var resultado = await Servicio().CrearAsync(Admin, dto);

            Assert.Equal(StatusCodes.Status400BadRequest, resultado.CodigoError);
        }

        [Fact]
        public async Task SoloLosUsuariosAsignadosPuedenConsultarLaObra()
        {
            var obra = (await Servicio().CrearAsync(Admin, NuevaObra())).Dato!;

            Assert.True((await Servicio().ObtenerAsync(Ingeniero, obra.Id)).Exito);
            Assert.True((await Servicio().ObtenerAsync(Cliente, obra.Id)).Exito);
            Assert.Equal(StatusCodes.Status403Forbidden,
                (await Servicio().ObtenerAsync(OtroIngeniero, obra.Id)).CodigoError);
        }

        [Fact]
        public async Task Listar_DevuelveSoloLasObrasAsignadasAlIngeniero()
        {
            await Servicio().CrearAsync(Admin, NuevaObra());
            var otra = NuevaObra();
            otra.Nombre = "Obra de otro ingeniero";
            otra.ResponsableId = OtroIngenieroId;
            await Servicio().CrearAsync(Admin, otra);

            var delIngeniero = await Servicio().ListarAsync(Ingeniero);
            var delAdmin = await Servicio().ListarAsync(Admin);

            Assert.Equal("Edificio Prueba", Assert.Single(delIngeniero).Nombre);
            Assert.Equal(2, delAdmin.Count);
        }

        [Fact]
        public async Task Actualizar_UnaObraNoAsignada_EsProhibido()
        {
            var obra = (await Servicio().CrearAsync(Admin, NuevaObra())).Dato!;

            var resultado = await Servicio().ActualizarAsync(OtroIngeniero, obra.Id, NuevaObra());

            Assert.Equal(StatusCodes.Status403Forbidden, resultado.CodigoError);
        }

        // ---- Eliminación: el mensaje dice exactamente qué impide borrar la obra ----

        // La eliminación definitiva solo aplica a obras archivadas; por eso se crean archivadas por defecto.
        private int ObraGuardada(string nombre = "Obra para eliminar", bool archivada = true)
        {
            using var ctx = _bd.NuevoContexto();
            var obra = new Obra { Nombre = nombre, Estado = "En planeación", FechaCreacion = DateTime.Now, Archivada = archivada };
            ctx.Obras.Add(obra);
            ctx.SaveChanges();
            return obra.Id;
        }

        private int MaterialEnObra(int obraId)
        {
            using var ctx = _bd.NuevoContexto();
            var material = new Material { Nombre = "Arena", UnidadMedida = "m3", Activo = true };
            ctx.Materiales.Add(material);
            ctx.SaveChanges();
            var registro = new ObraMaterial
            {
                ObraId = obraId, MaterialId = material.Id, Cantidad = 10, Estado = "Pedido",
                FechaRegistro = DateTime.Now, RegistradoPorUsuarioId = AdminId
            };
            ctx.ObraMateriales.Add(registro);
            ctx.SaveChanges();
            return registro.Id;
        }

        [Fact]
        public async Task Eliminar_ObraSinRegistros_LaElimina()
        {
            var id = ObraGuardada();

            var resultado = await Servicio().EliminarAsync(Admin, id);

            Assert.True(resultado.Exito, resultado.Mensaje);
            using var verificacion = _bd.NuevoContexto();
            Assert.False(await verificacion.Obras.AnyAsync(o => o.Id == id));
        }

        [Fact]
        public async Task Eliminar_ObraConAvancesYMateriales_DiceQueLaBloquea()
        {
            var id = ObraGuardada();
            using (var ctx = _bd.NuevoContexto())
            {
                ctx.Avances.AddRange(
                    new Avance { ObraId = id, RegistradoPorUsuarioId = AdminId, Descripcion = "Excavación" },
                    new Avance { ObraId = id, RegistradoPorUsuarioId = AdminId, Descripcion = "Cimentación" });
                ctx.SaveChanges();
            }
            MaterialEnObra(id);

            var resultado = await Servicio().EliminarAsync(Admin, id);

            Assert.Equal(StatusCodes.Status409Conflict, resultado.CodigoError);
            Assert.Equal(
                "No se puede eliminar la obra porque tiene 2 avances registrados y 1 material registrado. " +
                "Estos registros forman parte del historial de la obra.",
                resultado.Mensaje);
        }

        [Fact]
        public async Task Eliminar_ObraDestinoDeUnRetiro_DiceQueLaBloqueaEnLugarDeFallar()
        {
            // La obra no tiene materiales propios, pero recibió material retirado de otra obra.
            var origen = ObraGuardada("Obra con bodega");
            var registro = MaterialEnObra(origen);
            var destino = ObraGuardada("Obra que recibe");
            using (var ctx = _bd.NuevoContexto())
            {
                ctx.RetirosMaterial.Add(new RetiroMaterial
                {
                    ObraMaterialId = registro, Cantidad = 2, RetiradoPor = "Maestro de obra",
                    ObraDestinoId = destino, RegistradoPorUsuarioId = AdminId, FechaRetiro = DateTime.Now
                });
                ctx.SaveChanges();
            }

            var resultado = await Servicio().EliminarAsync(Admin, destino);

            Assert.Equal(StatusCodes.Status409Conflict, resultado.CodigoError);
            Assert.Contains("1 retiro de material de otra obra con destino a esta", resultado.Mensaje);
        }

        // ---- Obras archivadas ----

        [Fact]
        public async Task Archivar_SacaLaObraDeLaListaYLaPasaAArchivadas_YRestaurarLaDevuelve()
        {
            var id = ObraGuardada("Obra a archivar", archivada: false);

            var archivada = await Servicio().ArchivarAsync(Admin, id);

            Assert.True(archivada.Exito, archivada.Mensaje);
            Assert.True(archivada.Dato!.Archivada);
            Assert.Equal("Admin Prueba", archivada.Dato.ArchivadaPorNombre);
            Assert.DoesNotContain(await Servicio().ListarAsync(Admin), o => o.Id == id);
            Assert.Contains(await Servicio().ListarAsync(Admin, archivadas: true), o => o.Id == id);

            var restaurada = await Servicio().RestaurarAsync(Admin, id);

            Assert.True(restaurada.Exito, restaurada.Mensaje);
            Assert.False(restaurada.Dato!.Archivada);
            Assert.Null(restaurada.Dato.FechaArchivado);
            Assert.Contains(await Servicio().ListarAsync(Admin), o => o.Id == id);
            Assert.DoesNotContain(await Servicio().ListarAsync(Admin, archivadas: true), o => o.Id == id);
        }

        [Fact]
        public async Task Archivar_ConservaElHistorialDeLaObra()
        {
            var id = ObraGuardada("Obra con historial", archivada: false);
            using (var ctx = _bd.NuevoContexto())
            {
                ctx.Avances.Add(new Avance { ObraId = id, RegistradoPorUsuarioId = AdminId, Descripcion = "Excavación" });
                ctx.SaveChanges();
            }
            MaterialEnObra(id);

            var resultado = await Servicio().ArchivarAsync(Admin, id);

            Assert.True(resultado.Exito, resultado.Mensaje);
            using var verificacion = _bd.NuevoContexto();
            Assert.True(await verificacion.Obras.AnyAsync(o => o.Id == id && o.Archivada));
            Assert.Equal(1, await verificacion.Avances.CountAsync(a => a.ObraId == id));
            Assert.Equal(1, await verificacion.ObraMateriales.CountAsync(m => m.ObraId == id));
        }

        [Fact]
        public async Task EliminarUnaObraActiva_PideArchivarlaPrimero()
        {
            var id = ObraGuardada("Obra activa", archivada: false);

            var resultado = await Servicio().EliminarAsync(Admin, id);

            Assert.Equal(StatusCodes.Status409Conflict, resultado.CodigoError);
            Assert.Contains("Archiva la obra primero", resultado.Mensaje);
            using var verificacion = _bd.NuevoContexto();
            Assert.True(await verificacion.Obras.AnyAsync(o => o.Id == id));
        }

        [Fact]
        public async Task EditarUnaObraArchivada_PideRestaurarla()
        {
            var creada = await Servicio().CrearAsync(Admin, NuevaObra());
            await Servicio().ArchivarAsync(Admin, creada.Dato!.Id);

            var resultado = await Servicio().ActualizarAsync(Admin, creada.Dato.Id, NuevaObra());

            Assert.Equal(StatusCodes.Status409Conflict, resultado.CodigoError);
            Assert.Contains("Restáurala", resultado.Mensaje);
        }

        [Fact]
        public async Task ElIngenieroNoPuedeArchivarUnaObraQueNoTieneAsignada()
        {
            var id = ObraGuardada("Obra ajena", archivada: false);

            var resultado = await Servicio().ArchivarAsync(Ingeniero, id);

            Assert.Equal(StatusCodes.Status403Forbidden, resultado.CodigoError);
        }
    }
}
