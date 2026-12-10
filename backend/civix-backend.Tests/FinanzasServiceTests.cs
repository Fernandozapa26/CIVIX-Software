using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using civix_backend.DTOs.Finanzas;
using civix_backend.Models;
using civix_backend.Services;
using civix_backend.Tests.Infraestructura;
using static civix_backend.Tests.Infraestructura.BaseDatosPrueba;

namespace civix_backend.Tests
{
    /// <summary>
    /// Control financiero de la obra: gastos con soporte (mano de obra, equipos, transporte,
    /// subcontratos, otros), pagos del cliente, saldo, cartera y semáforo frente al avance físico.
    /// </summary>
    public class FinanzasServiceTests : IDisposable
    {
        private readonly BaseDatosPrueba _bd = new();
        private readonly int _obraId;
        private readonly int _materialId;

        public FinanzasServiceTests()
        {
            using var ctx = _bd.NuevoContexto();
            var obra = new Obra
            {
                Nombre = "Casa campestre",
                Estado = "En ejecución",
                Presupuesto = 1_000_000m,
                Avance = 20,
                FechaCreacion = DateTime.Now
            };
            var material = new Material { Nombre = "Cemento gris", UnidadMedida = "bulto", Activo = true };
            ctx.Obras.Add(obra);
            ctx.Materiales.Add(material);
            ctx.SaveChanges();

            ctx.ObraUsuarios.Add(new ObraUsuario
            {
                ObraId = obra.Id, UsuarioId = IngenieroId, FechaAsignacion = DateTime.Now, Activo = true
            });
            ctx.SaveChanges();

            _obraId = obra.Id;
            _materialId = material.Id;
        }

        public void Dispose() => _bd.Dispose();

        private FinanzasService Servicio()
        {
            var ctx = _bd.NuevoContexto();
            return new FinanzasService(ctx, new AccesoObrasService(ctx));
        }

        private static GuardarGastoDto Gasto(
            decimal valorBase, decimal iva = 0m, string soporte = "FE-100",
            string categoria = CategoriasGasto.ManoDeObra, string? documento = null) => new()
        {
            Categoria = categoria,
            Concepto = "Cuadrilla de mampostería, semana 1",
            ProveedorNombre = "Construcciones Pérez",
            ProveedorDocumento = documento,
            NumeroSoporte = soporte,
            FechaGasto = DateTime.Today,
            ValorBase = valorBase,
            ValorIva = iva
        };

        private static GuardarPagoDto Pago(decimal valor, string tipo = TiposPago.Anticipo) => new()
        {
            Tipo = tipo,
            Valor = valor,
            FechaPago = DateTime.Today,
            MedioPago = MediosPago.Transferencia,
            Referencia = "TRX-001"
        };

        [Fact]
        public async Task RegistrarGasto_CalculaElTotalConIvaYLoSumaAlEjecutado()
        {
            var resultado = await Servicio().RegistrarGastoAsync(Ingeniero, _obraId, Gasto(100_000m, 19_000m));

            Assert.True(resultado.Exito, resultado.Mensaje);
            Assert.Equal(119_000m, resultado.Dato!.ValorTotal);

            var resumen = await Servicio().CalcularResumenAsync(_obraId);
            Assert.Equal(119_000m, resumen.EjecutadoGastos);
            Assert.Equal(119_000m, resumen.TotalEjecutado);
            Assert.Equal(881_000m, resumen.Saldo);
            Assert.Equal(19_000m, resumen.IvaPagado);
        }

        [Fact]
        public async Task Resumen_SumaMaterialesYGastosEnElEjecutado()
        {
            using (var ctx = _bd.NuevoContexto())
            {
                ctx.ObraMateriales.Add(new ObraMaterial
                {
                    ObraId = _obraId, MaterialId = _materialId, Cantidad = 10, PrecioUnitario = 30_000m,
                    Estado = EstadosMaterial.Pedido, FechaRegistro = DateTime.Now, RegistradoPorUsuarioId = IngenieroId
                });
                await ctx.SaveChangesAsync();
            }

            await Servicio().RegistrarGastoAsync(Ingeniero, _obraId, Gasto(100_000m, categoria: CategoriasGasto.Equipos));

            var resumen = await Servicio().CalcularResumenAsync(_obraId);

            Assert.Equal(300_000m, resumen.EjecutadoMateriales);
            Assert.Equal(100_000m, resumen.EjecutadoGastos);
            Assert.Equal(400_000m, resumen.TotalEjecutado);
            Assert.Equal(40m, resumen.PorcentajeEjecutado);
            Assert.Equal(300_000m, resumen.PorCategoria.Single(c => c.Categoria == "Materiales").Valor);
            Assert.Equal(100_000m, resumen.PorCategoria.Single(c => c.Categoria == CategoriasGasto.Equipos).Valor);
        }

        [Fact]
        public async Task ElSaldoDeMaterialesTambienDescuentaLosGastos()
        {
            await Servicio().RegistrarGastoAsync(Ingeniero, _obraId, Gasto(200_000m));

            var ctx = _bd.NuevoContexto();
            var resumen = await new ObraMaterialesService(ctx, new AccesoObrasService(ctx))
                .ObtenerResumenFinancieroAsync(Ingeniero, _obraId);

            Assert.Equal(200_000m, resumen.Dato!.OtrosGastos);
            Assert.Equal(800_000m, resumen.Dato.Saldo);
        }

        [Fact]
        public async Task Semaforo_EnRiesgoCuandoElGastoVaMasDeDiezPuntosPorDelanteDelAvance()
        {
            // Avance físico 20 %; se gasta el 35 % del presupuesto.
            await Servicio().RegistrarGastoAsync(Ingeniero, _obraId, Gasto(350_000m));

            var resumen = await Servicio().CalcularResumenAsync(_obraId);

            Assert.Equal(15m, resumen.Desviacion);
            Assert.Equal("En riesgo", resumen.Semaforo);
        }

        [Fact]
        public async Task Semaforo_SobrecostoYAdvertenciaCuandoSeSuperaElPresupuesto()
        {
            var resultado = await Servicio().RegistrarGastoAsync(Ingeniero, _obraId, Gasto(1_100_000m));

            Assert.True(resultado.Exito);
            Assert.NotNull(resultado.Dato!.AdvertenciaPresupuesto);
            Assert.Equal("Sobrecosto", (await Servicio().CalcularResumenAsync(_obraId)).Semaforo);
        }

        [Fact]
        public async Task RegistrarGasto_ConElMismoSoporteDelMismoProveedor_EsConflicto()
        {
            await Servicio().RegistrarGastoAsync(Ingeniero, _obraId, Gasto(50_000m, soporte: "FE-7", documento: "900123456-8"));

            var repetido = await Servicio().RegistrarGastoAsync(Ingeniero, _obraId, Gasto(80_000m, soporte: "FE-7", documento: "900.123.456-8"));

            Assert.Equal(StatusCodes.Status409Conflict, repetido.CodigoError);
        }

        [Fact]
        public async Task RegistrarGasto_ConNitDeDigitoDeVerificacionIncorrecto_EsInvalido()
        {
            var resultado = await Servicio().RegistrarGastoAsync(Ingeniero, _obraId, Gasto(50_000m, documento: "900123456-1"));

            Assert.Equal(StatusCodes.Status400BadRequest, resultado.CodigoError);
        }

        [Fact]
        public async Task RegistrarGasto_ConFechaFutura_EsInvalido()
        {
            var dto = Gasto(50_000m);
            dto.FechaGasto = DateTime.Today.AddDays(2);

            var resultado = await Servicio().RegistrarGastoAsync(Ingeniero, _obraId, dto);

            Assert.Equal(StatusCodes.Status400BadRequest, resultado.CodigoError);
        }

        [Fact]
        public async Task RegistrarGasto_EnUnaObraSinAcceso_EsProhibido()
        {
            var resultado = await Servicio().RegistrarGastoAsync(OtroIngeniero, _obraId, Gasto(50_000m));

            Assert.Equal(StatusCodes.Status403Forbidden, resultado.CodigoError);
        }

        [Fact]
        public async Task EliminarGasto_DeOtroUsuario_SoloLoPuedeHacerElAdministrador()
        {
            var gasto = (await Servicio().RegistrarGastoAsync(Admin, _obraId, Gasto(50_000m))).Dato!;

            var delIngeniero = await Servicio().EliminarGastoAsync(Ingeniero, _obraId, gasto.Id);
            var delAdmin = await Servicio().EliminarGastoAsync(Admin, _obraId, gasto.Id);

            Assert.Equal(StatusCodes.Status403Forbidden, delIngeniero.CodigoError);
            Assert.True(delAdmin.Exito);
        }

        [Fact]
        public async Task Pagos_CalculanLaCarteraYNoPuedenSuperarElValorDelContrato()
        {
            var anticipo = await Servicio().RegistrarPagoAsync(Ingeniero, _obraId, Pago(300_000m));
            Assert.True(anticipo.Exito, anticipo.Mensaje);

            var resumen = await Servicio().CalcularResumenAsync(_obraId);
            Assert.Equal(300_000m, resumen.TotalCobrado);
            Assert.Equal(700_000m, resumen.PorCobrar);
            Assert.Equal(30m, resumen.PorcentajeCobrado);

            var excedido = await Servicio().RegistrarPagoAsync(Ingeniero, _obraId, Pago(800_000m, TiposPago.Abono));
            Assert.Equal(StatusCodes.Status400BadRequest, excedido.CodigoError);
        }

        [Fact]
        public async Task ObraArchivada_NoRecibeGastos()
        {
            using (var ctx = _bd.NuevoContexto())
            {
                var obra = await ctx.Obras.SingleAsync(o => o.Id == _obraId);
                obra.Archivada = true;
                await ctx.SaveChangesAsync();
            }

            var resultado = await Servicio().RegistrarGastoAsync(Admin, _obraId, Gasto(50_000m));

            Assert.Equal(StatusCodes.Status409Conflict, resultado.CodigoError);
        }

        [Theory]
        [InlineData("800197268", 4)]   // DIAN
        [InlineData("890903938", 8)]   // Bancolombia
        [InlineData("860034313", 7)]   // Davivienda
        public void DigitoDeVerificacionDelNit_CoincideConElDeLaDian(string nit, int dv)
        {
            Assert.Equal(dv, DocumentoIdentidad.CalcularDigitoVerificacion(nit));
        }

        [Fact]
        public void Nit_SinDigitoDeVerificacion_SeNormalizaConElDvCalculado()
        {
            var (normalizado, error) = DocumentoIdentidad.Validar(DocumentoIdentidad.Nit, "800.197.268");

            Assert.Null(error);
            Assert.Equal("800197268-4", normalizado);
        }

        // ---------- Documento soporte con consecutivo (T-03) ----------

        private static GuardarGastoDto GastoSinFactura(decimal valorBase, string soporte = "")
        {
            var dto = Gasto(valorBase, soporte: soporte);
            dto.SoporteInterno = true;
            return dto;
        }

        private static string Ds(int consecutivo) => $"DS-{DateTime.Now.Year}-{consecutivo:D4}";

        [Fact]
        public async Task SinFactura_GeneraDocumentosSoporteConsecutivos()
        {
            var primero = await Servicio().RegistrarGastoAsync(Ingeniero, _obraId, GastoSinFactura(50_000m));
            var segundo = await Servicio().RegistrarGastoAsync(Ingeniero, _obraId, GastoSinFactura(80_000m));

            Assert.True(primero.Exito, primero.Mensaje);
            Assert.True(segundo.Exito, segundo.Mensaje);
            Assert.Equal(Ds(1), primero.Dato!.NumeroSoporte);
            Assert.Equal(Ds(2), segundo.Dato!.NumeroSoporte);
            Assert.True(primero.Dato.SoporteInterno);
        }

        [Fact]
        public async Task SinFactura_IgnoraElNumeroQueEscribaElUsuario()
        {
            var resultado = await Servicio().RegistrarGastoAsync(Ingeniero, _obraId, GastoSinFactura(50_000m, "123"));

            Assert.True(resultado.Exito, resultado.Mensaje);
            Assert.Equal(Ds(1), resultado.Dato!.NumeroSoporte);
        }

        [Fact]
        public async Task SinFactura_ElConsecutivoNoSeReutilizaAlEliminarUnGasto()
        {
            var primero = await Servicio().RegistrarGastoAsync(Ingeniero, _obraId, GastoSinFactura(50_000m));
            var eliminado = await Servicio().EliminarGastoAsync(Ingeniero, _obraId, primero.Dato!.Id);
            Assert.True(eliminado.Exito, eliminado.Mensaje);

            var siguiente = await Servicio().RegistrarGastoAsync(Ingeniero, _obraId, GastoSinFactura(60_000m));

            Assert.Equal(Ds(2), siguiente.Dato!.NumeroSoporte);
        }

        [Fact]
        public async Task ConFactura_ElFormatoDelDocumentoSoporteEstaReservado()
        {
            var resultado = await Servicio().RegistrarGastoAsync(Ingeniero, _obraId, Gasto(50_000m, soporte: Ds(7)));

            Assert.Equal(StatusCodes.Status400BadRequest, resultado.CodigoError);
        }

        [Fact]
        public async Task ConFactura_ElNumeroDelSoporteSigueSiendoObligatorio()
        {
            var resultado = await Servicio().RegistrarGastoAsync(Ingeniero, _obraId, Gasto(50_000m, soporte: "  "));

            Assert.Equal(StatusCodes.Status400BadRequest, resultado.CodigoError);
        }

        [Fact]
        public async Task AlEditar_ElDocumentoSoporteNoCambia()
        {
            var creado = await Servicio().RegistrarGastoAsync(Ingeniero, _obraId, GastoSinFactura(50_000m));

            var cambios = Gasto(70_000m, soporte: "FE-999");
            var editado = await Servicio().ActualizarGastoAsync(Ingeniero, _obraId, creado.Dato!.Id, cambios);

            Assert.True(editado.Exito, editado.Mensaje);
            Assert.Equal(Ds(1), editado.Dato!.NumeroSoporte);
            Assert.True(editado.Dato.SoporteInterno);
            Assert.Equal(70_000m, editado.Dato.ValorTotal);
        }

        [Fact]
        public async Task AlEditar_NoSePuedeConvertirUnaFacturaEnDocumentoSoporte()
        {
            var creado = await Servicio().RegistrarGastoAsync(Ingeniero, _obraId, Gasto(50_000m, soporte: "FE-200"));

            var editado = await Servicio().ActualizarGastoAsync(Ingeniero, _obraId, creado.Dato!.Id, GastoSinFactura(50_000m));

            Assert.Equal(StatusCodes.Status400BadRequest, editado.CodigoError);
        }
    }
}
