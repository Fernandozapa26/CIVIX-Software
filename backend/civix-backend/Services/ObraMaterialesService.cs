using System.Data;
using System.Globalization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using civix_backend.Data;
using civix_backend.DTOs.ObraMateriales;
using civix_backend.Models;

namespace civix_backend.Services
{
    /// <summary>
    /// Materiales por obra (RF-006, RF-007), estados y retiros de bodega.
    /// Reglas:
    /// - Solo se ven y modifican obras a las que el usuario tiene acceso (AccesoObrasService).
    /// - Al registrar o editar, el estado puede ser "Pedido" o "En bodega".
    /// - Solo se retira material "En bodega" y nunca más de lo disponible.
    /// - Cuando lo disponible llega a cero, el estado pasa solo a "Retirado".
    /// - Cada registro guarda su precio unitario (por defecto el del catálogo); su costo
    ///   (Cantidad x PrecioUnitario) se resta del presupuesto de la obra desde que se pide.
    ///   Si se supera el presupuesto, el registro se guarda y se devuelve una advertencia.
    /// </summary>
    public class ObraMaterialesService
    {
        private readonly CivixDbContext _context;
        private readonly AccesoObrasService _accesoObras;

        public ObraMaterialesService(CivixDbContext context, AccesoObrasService accesoObras)
        {
            _context = context;
            _accesoObras = accesoObras;
        }

        // ---------- Catálogos para los selectores ----------

        public async Task<List<ObraOpcionDto>> ObtenerObrasAsync(ClaimsPrincipal usuario)
        {
            var permitidas = await _accesoObras.ObtenerObrasPermitidasAsync(usuario);

            // Los selectores solo ofrecen obras activas.
            var consulta = _context.Obras.AsNoTracking().Where(o => !o.Archivada);

            if (permitidas is not null)
            {
                consulta = consulta.Where(o => permitidas.Contains(o.Id));
            }

            return await consulta
                .OrderBy(o => o.Nombre)
                .Select(o => new ObraOpcionDto
                {
                    Id = o.Id,
                    Nombre = o.Nombre,
                    Estado = o.Estado,
                    Ubicacion = o.Ubicacion
                })
                .ToListAsync();
        }

        public async Task<List<CotizacionOpcionDto>> ObtenerCotizacionesAsync()
        {
            return await _context.Cotizaciones
                .AsNoTracking()
                .Where(c => c.Activo)
                .OrderByDescending(c => c.Fecha)
                .ThenByDescending(c => c.Id)
                .Select(c => new CotizacionOpcionDto
                {
                    Id = c.Id,
                    Numero = c.Numero,
                    Fecha = c.Fecha,
                    Total = c.Total,
                    Estado = c.Estado
                })
                .ToListAsync();
        }

        // ---------- Materiales de una obra ----------

        public async Task<ResultadoOperacion<List<ObraMaterialDto>>> ListarPorObraAsync(
            ClaimsPrincipal usuario, int obraId)
        {
            var error = await ValidarObraAsync<List<ObraMaterialDto>>(usuario, obraId);
            if (error is not null) return error;

            var lista = await ProyectarMateriales(_context.ObraMateriales.Where(om => om.ObraId == obraId))
                .OrderByDescending(om => om.FechaRegistro)
                .ToListAsync();

            return ResultadoOperacion<List<ObraMaterialDto>>.Ok(lista);
        }

        public async Task<ResultadoOperacion<ObraMaterialDto>> RegistrarAsync(
            ClaimsPrincipal usuario, int obraId, RegistrarObraMaterialDto dto)
        {
            var error = await ValidarObraAsync<ObraMaterialDto>(usuario, obraId, paraModificar: true);
            if (error is not null) return error;

            var usuarioId = AccesoObrasService.ObtenerUsuarioId(usuario);
            if (usuarioId is null)
                return ResultadoOperacion<ObraMaterialDto>.Prohibido("No se pudo identificar al usuario.");

            if (!EstadosMaterial.Seleccionables.Contains(dto.Estado))
                return ResultadoOperacion<ObraMaterialDto>.Invalido("El estado debe ser \"Pedido\" o \"En bodega\".");

            var material = await _context.Materiales
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == dto.MaterialId && m.Activo);
            if (material is null)
                return ResultadoOperacion<ObraMaterialDto>.Invalido("El material no existe o está desactivado.");

            if (dto.CotizacionId is not null &&
                !await _context.Cotizaciones.AnyAsync(c => c.Id == dto.CotizacionId))
                return ResultadoOperacion<ObraMaterialDto>.Invalido("La cotización seleccionada no existe.");

            var registro = new ObraMaterial
            {
                ObraId = obraId,
                MaterialId = dto.MaterialId,
                CotizacionId = dto.CotizacionId,
                Cantidad = dto.Cantidad,
                PrecioUnitario = dto.PrecioUnitario ?? material.PrecioUnitario,
                Estado = dto.Estado,
                FechaRegistro = DateTime.Now,
                RegistradoPorUsuarioId = usuarioId.Value
            };

            _context.ObraMateriales.Add(registro);
            await _context.SaveChangesAsync();

            return ResultadoOperacion<ObraMaterialDto>.Ok(await ObtenerDtoConAdvertenciaAsync(registro.Id, obraId));
        }

        public async Task<ResultadoOperacion<ObraMaterialDto>> ActualizarAsync(
            ClaimsPrincipal usuario, int obraId, int id, ActualizarObraMaterialDto dto)
        {
            var error = await ValidarObraAsync<ObraMaterialDto>(usuario, obraId, paraModificar: true);
            if (error is not null) return error;

            var registro = await _context.ObraMateriales
                .FirstOrDefaultAsync(om => om.Id == id && om.ObraId == obraId);

            if (registro is null)
                return ResultadoOperacion<ObraMaterialDto>.NoEncontrado("El material no está registrado en esta obra.");

            if (!EstadosMaterial.Seleccionables.Contains(dto.Estado))
                return ResultadoOperacion<ObraMaterialDto>.Invalido("El estado debe ser \"Pedido\" o \"En bodega\".");

            if (dto.CotizacionId is not null &&
                !await _context.Cotizaciones.AnyAsync(c => c.Id == dto.CotizacionId))
                return ResultadoOperacion<ObraMaterialDto>.Invalido("La cotización seleccionada no existe.");

            var retirado = await _context.RetirosMaterial
                .Where(r => r.ObraMaterialId == id)
                .SumAsync(r => (decimal?)r.Cantidad) ?? 0m;

            if (retirado > 0 && dto.Estado == EstadosMaterial.Pedido)
                return ResultadoOperacion<ObraMaterialDto>.Invalido(
                    "Este material ya tiene retiros: no puede volver a estado \"Pedido\".");

            if (dto.Cantidad < retirado)
                return ResultadoOperacion<ObraMaterialDto>.Invalido(
                    $"La cantidad no puede ser menor que lo ya retirado ({retirado:0.###}).");

            registro.Cantidad = dto.Cantidad;
            registro.CotizacionId = dto.CotizacionId;

            if (dto.PrecioUnitario is not null)
            {
                registro.PrecioUnitario = dto.PrecioUnitario.Value;
            }

            registro.Estado = retirado > 0 && dto.Cantidad == retirado
                ? EstadosMaterial.Retirado
                : dto.Estado;

            await _context.SaveChangesAsync();

            return ResultadoOperacion<ObraMaterialDto>.Ok(await ObtenerDtoConAdvertenciaAsync(registro.Id, obraId));
        }

        public async Task<ResultadoOperacion<bool>> EliminarAsync(ClaimsPrincipal usuario, int obraId, int id)
        {
            var error = await ValidarObraAsync<bool>(usuario, obraId, paraModificar: true);
            if (error is not null) return error;

            var registro = await _context.ObraMateriales
                .FirstOrDefaultAsync(om => om.Id == id && om.ObraId == obraId);

            if (registro is null)
                return ResultadoOperacion<bool>.NoEncontrado("El material no está registrado en esta obra.");

            if (await _context.RetirosMaterial.AnyAsync(r => r.ObraMaterialId == id))
                return ResultadoOperacion<bool>.Invalido(
                    "No se puede eliminar: el material ya tiene retiros registrados.");

            _context.ObraMateriales.Remove(registro);
            await _context.SaveChangesAsync();

            return ResultadoOperacion<bool>.Ok(true);
        }

        // ---------- Control financiero ----------

        /// <summary>
        /// Presupuesto, ejecutado y saldo de la obra. El presupuesto es el de la obra, que al aprobar
        /// la cotización toma su total; no se modifica: el saldo se calcula cada vez.
        /// </summary>
        public async Task<ResultadoOperacion<ResumenFinancieroObraDto>> ObtenerResumenFinancieroAsync(
            ClaimsPrincipal usuario, int obraId)
        {
            var error = await ValidarObraAsync<ResumenFinancieroObraDto>(usuario, obraId);
            if (error is not null) return error;

            return ResultadoOperacion<ResumenFinancieroObraDto>.Ok(await CalcularResumenFinancieroAsync(obraId));
        }

        private async Task<ResumenFinancieroObraDto> CalcularResumenFinancieroAsync(int obraId)
        {
            var presupuesto = await _context.Obras
                .Where(o => o.Id == obraId)
                .Select(o => o.Presupuesto)
                .FirstAsync();

            var cotizacion = await _context.Cotizaciones
                .AsNoTracking()
                .Where(c => c.ObraId == obraId && c.Activo && c.Estado == EstadosCotizacion.Aprobada)
                .OrderByDescending(c => c.FechaDecision)
                .Select(c => new { c.Id, c.Numero })
                .FirstOrDefaultAsync();

            // Los costos se suman en memoria: así el cálculo es idéntico en SQL Server y en las pruebas.
            var registros = await _context.ObraMateriales
                .AsNoTracking()
                .Where(om => om.ObraId == obraId)
                .Select(om => new { om.Cantidad, om.PrecioUnitario })
                .ToListAsync();

            var ejecutado = registros.Sum(r => Math.Round(r.Cantidad * r.PrecioUnitario, 2));

            // Los demás gastos de la obra (mano de obra, equipos, transporte...) también consumen el
            // presupuesto: el saldo es el mismo que muestra el módulo de Finanzas.
            var otrosGastos = (await _context.GastosObra
                .AsNoTracking()
                .Where(g => g.ObraId == obraId)
                .Select(g => g.ValorTotal)
                .ToListAsync()).Sum();

            var ejecutadoTotal = ejecutado + otrosGastos;
            var saldo = presupuesto - ejecutadoTotal;

            return new ResumenFinancieroObraDto
            {
                ObraId = obraId,
                Presupuesto = presupuesto,
                CotizacionId = cotizacion?.Id,
                CotizacionNumero = cotizacion?.Numero,
                Ejecutado = ejecutado,
                OtrosGastos = otrosGastos,
                EjecutadoTotal = ejecutadoTotal,
                Saldo = saldo,
                PorcentajeEjecutado = presupuesto > 0 ? Math.Round(ejecutadoTotal / presupuesto * 100, 1) : 0m,
                Excedido = saldo < 0,
                MaterialesSinPrecio = registros.Count(r => r.PrecioUnitario == 0)
            };
        }

        /// <summary>Formato de pesos colombianos sin depender de la configuración regional: $ 1.234.567.</summary>
        public static string FormatearPesos(decimal valor)
        {
            var texto = Math.Abs(Math.Round(valor, 0))
                .ToString("#,##0", CultureInfo.InvariantCulture)
                .Replace(',', '.');

            return (valor < 0 ? "-$ " : "$ ") + texto;
        }

        // ---------- Retiros ----------

        /// <summary>Retiros en los que la obra participa como origen o como destino.</summary>
        public async Task<ResultadoOperacion<List<RetiroMaterialDto>>> ListarRetirosAsync(
            ClaimsPrincipal usuario, int obraId)
        {
            var error = await ValidarObraAsync<List<RetiroMaterialDto>>(usuario, obraId);
            if (error is not null) return error;

            var lista = await _context.RetirosMaterial
                .AsNoTracking()
                .Where(r => r.ObraMaterial.ObraId == obraId || r.ObraDestinoId == obraId)
                .OrderByDescending(r => r.FechaRetiro)
                .Select(r => new RetiroMaterialDto
                {
                    Id = r.Id,
                    ObraMaterialId = r.ObraMaterialId,
                    MaterialNombre = r.ObraMaterial.Material.Nombre,
                    UnidadMedida = r.ObraMaterial.Material.UnidadMedida,
                    ObraOrigenId = r.ObraMaterial.ObraId,
                    ObraOrigenNombre = r.ObraMaterial.Obra.Nombre,
                    ObraDestinoId = r.ObraDestinoId,
                    ObraDestinoNombre = r.ObraDestino.Nombre,
                    Cantidad = r.Cantidad,
                    RetiradoPor = r.RetiradoPor,
                    RegistradoPor = r.RegistradoPor.Nombre,
                    FechaRetiro = r.FechaRetiro,
                    Observacion = r.Observacion
                })
                .ToListAsync();

            return ResultadoOperacion<List<RetiroMaterialDto>>.Ok(lista);
        }

        public async Task<ResultadoOperacion<ObraMaterialDto>> RegistrarRetiroAsync(
            ClaimsPrincipal usuario, RegistrarRetiroDto dto)
        {
            var usuarioId = AccesoObrasService.ObtenerUsuarioId(usuario);
            if (usuarioId is null)
                return ResultadoOperacion<ObraMaterialDto>.Prohibido("No se pudo identificar al usuario.");

            // Serializable: dos retiros simultáneos no pueden sacar más de lo disponible.
            await using var transaccion = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var registro = await _context.ObraMateriales.FirstOrDefaultAsync(om => om.Id == dto.ObraMaterialId);

            if (registro is null)
                return ResultadoOperacion<ObraMaterialDto>.NoEncontrado("El material a retirar no existe.");

            var errorOrigen = await ValidarObraAsync<ObraMaterialDto>(usuario, registro.ObraId, paraModificar: true);
            if (errorOrigen is not null) return errorOrigen;

            var errorDestino = await ValidarObraAsync<ObraMaterialDto>(usuario, dto.ObraDestinoId, paraModificar: true);
            if (errorDestino is not null) return errorDestino;

            if (registro.Estado != EstadosMaterial.EnBodega)
                return ResultadoOperacion<ObraMaterialDto>.Invalido(
                    "Solo se puede retirar material que esté \"En bodega\".");

            var retirado = await _context.RetirosMaterial
                .Where(r => r.ObraMaterialId == registro.Id)
                .SumAsync(r => (decimal?)r.Cantidad) ?? 0m;

            var disponible = registro.Cantidad - retirado;

            if (dto.Cantidad > disponible)
                return ResultadoOperacion<ObraMaterialDto>.Invalido(
                    $"Solo hay {disponible:0.###} disponibles en bodega.");

            _context.RetirosMaterial.Add(new RetiroMaterial
            {
                ObraMaterialId = registro.Id,
                Cantidad = dto.Cantidad,
                RetiradoPor = dto.RetiradoPor.Trim(),
                ObraDestinoId = dto.ObraDestinoId,
                RegistradoPorUsuarioId = usuarioId.Value,
                FechaRetiro = DateTime.Now,
                Observacion = string.IsNullOrWhiteSpace(dto.Observacion) ? null : dto.Observacion.Trim()
            });

            if (dto.Cantidad == disponible)
            {
                registro.Estado = EstadosMaterial.Retirado;
            }

            await _context.SaveChangesAsync();
            await transaccion.CommitAsync();

            return ResultadoOperacion<ObraMaterialDto>.Ok(await ObtenerDtoAsync(registro.Id));
        }

        // ---------- Auxiliares ----------

        private async Task<ResultadoOperacion<T>?> ValidarObraAsync<T>(
            ClaimsPrincipal usuario, int obraId, bool paraModificar = false)
        {
            var obra = await _context.Obras
                .AsNoTracking()
                .Where(o => o.Id == obraId)
                .Select(o => new { o.Archivada })
                .FirstOrDefaultAsync();
            if (obra is null)
                return ResultadoOperacion<T>.NoEncontrado("La obra no existe.");

            // Una obra archivada se puede consultar, pero no recibe cambios hasta que se restaure.
            if (paraModificar && obra.Archivada)
                return ResultadoOperacion<T>.Conflicto("La obra está archivada. Restáurala para registrar cambios.");

            if (!await _accesoObras.PuedeAccederAObraAsync(usuario, obraId))
                return ResultadoOperacion<T>.Prohibido("No tienes acceso a esta obra.");

            return null;
        }

        private async Task<ObraMaterialDto> ObtenerDtoAsync(int id)
        {
            return await ProyectarMateriales(_context.ObraMateriales.Where(om => om.Id == id)).FirstAsync();
        }

        /// <summary>El registro guardado y, si con él se supera el presupuesto, la advertencia.</summary>
        private async Task<ObraMaterialDto> ObtenerDtoConAdvertenciaAsync(int id, int obraId)
        {
            var dto = await ObtenerDtoAsync(id);
            var resumen = await CalcularResumenFinancieroAsync(obraId);

            if (resumen.Excedido && dto.CostoTotal > 0)
            {
                dto.AdvertenciaPresupuesto =
                    $"Atención: con este material, los costos de la obra superan su presupuesto en {FormatearPesos(-resumen.Saldo)}.";
            }

            return dto;
        }

        private static IQueryable<ObraMaterialDto> ProyectarMateriales(IQueryable<ObraMaterial> consulta)
        {
            return consulta
                .AsNoTracking()
                .Select(om => new ObraMaterialDto
                {
                    Id = om.Id,
                    ObraId = om.ObraId,
                    ObraNombre = om.Obra.Nombre,
                    MaterialId = om.MaterialId,
                    MaterialNombre = om.Material.Nombre,
                    UnidadMedida = om.Material.UnidadMedida,
                    CotizacionId = om.CotizacionId,
                    CotizacionNumero = om.Cotizacion != null ? om.Cotizacion.Numero : null,
                    Cantidad = om.Cantidad,
                    PrecioUnitario = om.PrecioUnitario,
                    CantidadRetirada = om.Retiros.Sum(r => (decimal?)r.Cantidad) ?? 0m,
                    CantidadDisponible = om.Cantidad - (om.Retiros.Sum(r => (decimal?)r.Cantidad) ?? 0m),
                    Estado = om.Estado,
                    FechaRegistro = om.FechaRegistro,
                    RegistradoPor = om.RegistradoPor.Nombre,
                    TotalRetiros = om.Retiros.Count()
                });
        }
    }
}
