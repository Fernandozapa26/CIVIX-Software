using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using civix_backend.Data;
using civix_backend.DTOs.Finanzas;
using civix_backend.Models;

namespace civix_backend.Services
{
    /// <summary>
    /// Control financiero de la obra: gastos distintos de los materiales (mano de obra, equipos,
    /// transporte, subcontratos y otros) con su soporte, pagos del cliente y el resumen que compara
    /// presupuesto, ejecutado, avance físico y cartera.
    /// Reglas:
    /// - Solo Administrador e Ingeniero, y solo en obras a las que tienen acceso (AccesoObrasService).
    /// - Una obra archivada se consulta pero no recibe gastos ni pagos.
    /// - Todo gasto necesita número de soporte (factura, cuenta de cobro o recibo) y no puede repetirse
    ///   el mismo soporte del mismo proveedor en la obra.
    /// - Si el proveedor no entregó factura, CIVIX genera un documento soporte con consecutivo anual
    ///   (DS-AAAA-NNNN) que no se repite, no se reutiliza y no se puede editar.
    /// - Un gasto que supera el presupuesto se guarda, pero se advierte (igual que los materiales).
    /// - Los pagos del cliente no pueden superar el valor del contrato.
    /// - Un gasto o pago solo lo edita o elimina quien lo registró o un Administrador.
    /// </summary>
    public class FinanzasService
    {
        /// <summary>Puntos de diferencia entre gasto y avance físico a partir de los cuales la obra está "En riesgo".</summary>
        public const decimal UmbralRiesgo = 10m;

        /// <summary>Intentos para reservar un consecutivo cuando dos personas registran a la vez.</summary>
        private const int IntentosConsecutivo = 3;

        /// <summary>Formato reservado para los documentos soporte que genera CIVIX.</summary>
        private static readonly Regex FormatoDocumentoSoporte =
            new(@"^DS-\d{4}-\d+$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private readonly CivixDbContext _context;
        private readonly AccesoObrasService _accesoObras;

        public FinanzasService(CivixDbContext context, AccesoObrasService accesoObras)
        {
            _context = context;
            _accesoObras = accesoObras;
        }

        // ---------- Consulta ----------

        public async Task<ResultadoOperacion<FinanzasObraDto>> ObtenerAsync(ClaimsPrincipal usuario, int obraId)
        {
            var error = await ValidarObraAsync<FinanzasObraDto>(usuario, obraId);
            if (error is not null) return error;

            var gastos = await ProyectarGastos(_context.GastosObra.Where(g => g.ObraId == obraId))
                .OrderByDescending(g => g.FechaGasto)
                .ThenByDescending(g => g.Id)
                .ToListAsync();

            var pagos = await ProyectarPagos(_context.PagosObra.Where(p => p.ObraId == obraId))
                .OrderByDescending(p => p.FechaPago)
                .ThenByDescending(p => p.Id)
                .ToListAsync();

            return ResultadoOperacion<FinanzasObraDto>.Ok(new FinanzasObraDto
            {
                Resumen = await CalcularResumenAsync(obraId),
                Gastos = gastos,
                Pagos = pagos
            });
        }

        /// <summary>
        /// Resumen financiero de la obra. Las sumas se hacen en memoria para que el resultado sea
        /// idéntico en SQL Server y en las pruebas con SQLite.
        /// </summary>
        public async Task<ResumenFinanzasObraDto> CalcularResumenAsync(int obraId)
        {
            var obra = await _context.Obras
                .AsNoTracking()
                .Where(o => o.Id == obraId)
                .Select(o => new { o.Id, o.Nombre, o.Estado, o.Presupuesto, o.Avance })
                .FirstAsync();

            var cotizacion = await _context.Cotizaciones
                .AsNoTracking()
                .Where(c => c.ObraId == obraId && c.Activo && c.Estado == EstadosCotizacion.Aprobada)
                .OrderByDescending(c => c.FechaDecision)
                .Select(c => new { c.Numero, c.Total })
                .FirstOrDefaultAsync();

            var materiales = await _context.ObraMateriales
                .AsNoTracking()
                .Where(om => om.ObraId == obraId)
                .Select(om => new { om.Cantidad, om.PrecioUnitario })
                .ToListAsync();

            var gastos = await _context.GastosObra
                .AsNoTracking()
                .Where(g => g.ObraId == obraId)
                .Select(g => new { g.Categoria, g.ValorIva, g.ValorTotal })
                .ToListAsync();

            var pagos = await _context.PagosObra
                .AsNoTracking()
                .Where(p => p.ObraId == obraId)
                .Select(p => p.Valor)
                .ToListAsync();

            var ejecutadoMateriales = materiales.Sum(m => Math.Round(m.Cantidad * m.PrecioUnitario, 2));
            var ejecutadoGastos = gastos.Sum(g => g.ValorTotal);
            var totalEjecutado = ejecutadoMateriales + ejecutadoGastos;
            var presupuesto = obra.Presupuesto;
            var saldo = presupuesto - totalEjecutado;
            var porcentajeEjecutado = presupuesto > 0 ? Math.Round(totalEjecutado / presupuesto * 100, 1) : 0m;
            var desviacion = presupuesto > 0 ? Math.Round(porcentajeEjecutado - obra.Avance, 1) : 0m;

            // Valor del contrato: lo que el cliente paga. Si la obra no salió de una cotización, su presupuesto.
            var valorContrato = cotizacion?.Total ?? presupuesto;
            var cobrado = pagos.Sum();

            var porCategoria = new List<TotalCategoriaDto>
            {
                new() { Categoria = "Materiales", Valor = ejecutadoMateriales }
            };
            porCategoria.AddRange(CategoriasGasto.Todas.Select(categoria => new TotalCategoriaDto
            {
                Categoria = categoria,
                Valor = gastos.Where(g => g.Categoria == categoria).Sum(g => g.ValorTotal)
            }));
            foreach (var item in porCategoria)
            {
                item.Porcentaje = totalEjecutado > 0 ? Math.Round(item.Valor / totalEjecutado * 100, 1) : 0m;
            }

            var (semaforo, mensaje) = CalcularSemaforo(presupuesto, saldo, desviacion);

            return new ResumenFinanzasObraDto
            {
                ObraId = obra.Id,
                ObraNombre = obra.Nombre,
                ObraEstado = obra.Estado,
                CotizacionNumero = cotizacion?.Numero,
                Presupuesto = presupuesto,
                ValorContrato = valorContrato,
                EjecutadoMateriales = ejecutadoMateriales,
                EjecutadoGastos = ejecutadoGastos,
                TotalEjecutado = totalEjecutado,
                Saldo = saldo,
                PorcentajeEjecutado = porcentajeEjecutado,
                IvaPagado = gastos.Sum(g => g.ValorIva),
                AvanceFisico = obra.Avance,
                Desviacion = desviacion,
                Semaforo = semaforo,
                MensajeSemaforo = mensaje,
                TotalCobrado = cobrado,
                PorCobrar = valorContrato - cobrado,
                PorcentajeCobrado = valorContrato > 0 ? Math.Round(cobrado / valorContrato * 100, 1) : 0m,
                FlujoCaja = cobrado - totalEjecutado,
                PorCategoria = porCategoria,
                MaterialesSinPrecio = materiales.Count(m => m.PrecioUnitario == 0)
            };
        }

        /// <summary>Semáforo financiero: sobrecosto, riesgo (gasto adelantado al avance) o dentro del presupuesto.</summary>
        public static (string Semaforo, string Mensaje) CalcularSemaforo(decimal presupuesto, decimal saldo, decimal desviacion)
        {
            if (presupuesto <= 0)
                return ("Sin presupuesto", "La obra no tiene presupuesto: se asigna al aprobar su cotización o desde Obras.");

            if (saldo < 0)
                return ("Sobrecosto", $"Los costos superan el presupuesto en {ObraMaterialesService.FormatearPesos(-saldo)}.");

            if (desviacion > UmbralRiesgo)
                return ("En riesgo",
                    $"Se ha gastado {desviacion:0.#} puntos más de lo que la obra ha avanzado: si sigue así, terminará con sobrecosto.");

            return ("Dentro del presupuesto", "El gasto va de acuerdo con el avance físico de la obra.");
        }

        // ---------- Gastos ----------

        public async Task<ResultadoOperacion<GastoObraDto>> RegistrarGastoAsync(
            ClaimsPrincipal usuario, int obraId, GuardarGastoDto dto)
        {
            var error = await ValidarObraAsync<GastoObraDto>(usuario, obraId, paraModificar: true);
            if (error is not null) return error;

            var usuarioId = AccesoObrasService.ObtenerUsuarioId(usuario);
            if (usuarioId is null)
                return ResultadoOperacion<GastoObraDto>.Prohibido("No se pudo identificar al usuario.");

            var (documento, errorDatos) = ValidarGasto(dto, dto.SoporteInterno);
            if (errorDatos is not null) return ResultadoOperacion<GastoObraDto>.Invalido(errorDatos);

            if (!dto.SoporteInterno &&
                await ExisteSoporteAsync(obraId, null, dto.NumeroSoporte, documento, dto.ProveedorNombre))
                return ResultadoOperacion<GastoObraDto>.Conflicto(
                    $"El soporte {dto.NumeroSoporte.Trim()} de este proveedor ya está registrado en la obra.");

            var gasto = new GastoObra
            {
                ObraId = obraId,
                FechaRegistro = DateTime.Now,
                RegistradoPorUsuarioId = usuarioId.Value,
                SoporteInterno = dto.SoporteInterno
            };
            CopiarGasto(dto, documento, gasto);

            _context.GastosObra.Add(gasto);

            if (gasto.SoporteInterno)
                await GuardarConDocumentoSoporteAsync(gasto);
            else
                await _context.SaveChangesAsync();

            return ResultadoOperacion<GastoObraDto>.Ok(await ObtenerGastoConAdvertenciaAsync(gasto.Id, obraId));
        }

        public async Task<ResultadoOperacion<GastoObraDto>> ActualizarGastoAsync(
            ClaimsPrincipal usuario, int obraId, int id, GuardarGastoDto dto)
        {
            var error = await ValidarObraAsync<GastoObraDto>(usuario, obraId, paraModificar: true);
            if (error is not null) return error;

            var gasto = await _context.GastosObra.FirstOrDefaultAsync(g => g.Id == id && g.ObraId == obraId);
            if (gasto is null)
                return ResultadoOperacion<GastoObraDto>.NoEncontrado("El gasto no existe en esta obra.");

            if (!PuedeModificar(usuario, gasto.RegistradoPorUsuarioId))
                return ResultadoOperacion<GastoObraDto>.Prohibido("Solo quien registró el gasto o un administrador puede modificarlo.");

            // El documento soporte se decide al registrar el gasto: después no se genera ni se quita,
            // para que los consecutivos no se reutilicen ni queden sin explicación.
            if (!gasto.SoporteInterno && dto.SoporteInterno)
                return ResultadoOperacion<GastoObraDto>.Invalido(
                    "El documento soporte solo se genera al registrar el gasto. Si el proveedor no entregó factura, " +
                    "elimina este gasto y regístralo de nuevo marcando \"El proveedor no entregó factura\".");

            var (documento, errorDatos) = ValidarGasto(dto, gasto.SoporteInterno);
            if (errorDatos is not null) return ResultadoOperacion<GastoObraDto>.Invalido(errorDatos);

            if (!gasto.SoporteInterno &&
                await ExisteSoporteAsync(obraId, id, dto.NumeroSoporte, documento, dto.ProveedorNombre))
                return ResultadoOperacion<GastoObraDto>.Conflicto(
                    $"El soporte {dto.NumeroSoporte.Trim()} de este proveedor ya está registrado en la obra.");

            CopiarGasto(dto, documento, gasto);
            await _context.SaveChangesAsync();

            return ResultadoOperacion<GastoObraDto>.Ok(await ObtenerGastoConAdvertenciaAsync(gasto.Id, obraId));
        }

        /// <summary>Elimina el gasto. Devuelve el nombre del archivo de soporte para que el controlador lo borre.</summary>
        public async Task<ResultadoOperacion<string?>> EliminarGastoAsync(ClaimsPrincipal usuario, int obraId, int id)
        {
            var error = await ValidarObraAsync<string?>(usuario, obraId, paraModificar: true);
            if (error is not null) return error;

            var gasto = await _context.GastosObra.FirstOrDefaultAsync(g => g.Id == id && g.ObraId == obraId);
            if (gasto is null)
                return ResultadoOperacion<string?>.NoEncontrado("El gasto no existe en esta obra.");

            if (!PuedeModificar(usuario, gasto.RegistradoPorUsuarioId))
                return ResultadoOperacion<string?>.Prohibido("Solo quien registró el gasto o un administrador puede eliminarlo.");

            var archivo = gasto.ArchivoSoporte;
            _context.GastosObra.Remove(gasto);
            await _context.SaveChangesAsync();

            return ResultadoOperacion<string?>.Ok(archivo);
        }

        /// <summary>
        /// Asocia el archivo de soporte ya guardado al gasto. Devuelve el nombre del archivo anterior
        /// (para borrarlo) o null.
        /// </summary>
        public async Task<ResultadoOperacion<string?>> AsignarArchivoSoporteAsync(
            ClaimsPrincipal usuario, int obraId, int id, string nombreArchivo)
        {
            var error = await ValidarObraAsync<string?>(usuario, obraId, paraModificar: true);
            if (error is not null) return error;

            var gasto = await _context.GastosObra.FirstOrDefaultAsync(g => g.Id == id && g.ObraId == obraId);
            if (gasto is null)
                return ResultadoOperacion<string?>.NoEncontrado("El gasto no existe en esta obra.");

            if (!PuedeModificar(usuario, gasto.RegistradoPorUsuarioId))
                return ResultadoOperacion<string?>.Prohibido("Solo quien registró el gasto o un administrador puede cambiar su soporte.");

            var anterior = gasto.ArchivoSoporte;
            gasto.ArchivoSoporte = nombreArchivo;
            await _context.SaveChangesAsync();

            return ResultadoOperacion<string?>.Ok(anterior);
        }

        /// <summary>Nombre del archivo de soporte de un gasto, si el usuario puede ver la obra.</summary>
        public async Task<ResultadoOperacion<string>> ObtenerArchivoSoporteAsync(ClaimsPrincipal usuario, int obraId, int id)
        {
            var error = await ValidarObraAsync<string>(usuario, obraId);
            if (error is not null) return error;

            var archivo = await _context.GastosObra
                .Where(g => g.Id == id && g.ObraId == obraId)
                .Select(g => g.ArchivoSoporte)
                .FirstOrDefaultAsync();

            return string.IsNullOrEmpty(archivo)
                ? ResultadoOperacion<string>.NoEncontrado("El gasto no tiene archivo de soporte.")
                : ResultadoOperacion<string>.Ok(archivo);
        }

        // ---------- Pagos del cliente ----------

        public async Task<ResultadoOperacion<PagoObraDto>> RegistrarPagoAsync(
            ClaimsPrincipal usuario, int obraId, GuardarPagoDto dto)
        {
            var error = await ValidarObraAsync<PagoObraDto>(usuario, obraId, paraModificar: true);
            if (error is not null) return error;

            var usuarioId = AccesoObrasService.ObtenerUsuarioId(usuario);
            if (usuarioId is null)
                return ResultadoOperacion<PagoObraDto>.Prohibido("No se pudo identificar al usuario.");

            var errorDatos = await ValidarPagoAsync(obraId, null, dto);
            if (errorDatos is not null) return ResultadoOperacion<PagoObraDto>.Invalido(errorDatos);

            var pago = new PagoObra
            {
                ObraId = obraId,
                FechaRegistro = DateTime.Now,
                RegistradoPorUsuarioId = usuarioId.Value
            };
            CopiarPago(dto, pago);

            _context.PagosObra.Add(pago);
            await _context.SaveChangesAsync();

            return ResultadoOperacion<PagoObraDto>.Ok(
                await ProyectarPagos(_context.PagosObra.Where(p => p.Id == pago.Id)).FirstAsync());
        }

        public async Task<ResultadoOperacion<PagoObraDto>> ActualizarPagoAsync(
            ClaimsPrincipal usuario, int obraId, int id, GuardarPagoDto dto)
        {
            var error = await ValidarObraAsync<PagoObraDto>(usuario, obraId, paraModificar: true);
            if (error is not null) return error;

            var pago = await _context.PagosObra.FirstOrDefaultAsync(p => p.Id == id && p.ObraId == obraId);
            if (pago is null)
                return ResultadoOperacion<PagoObraDto>.NoEncontrado("El pago no existe en esta obra.");

            if (!PuedeModificar(usuario, pago.RegistradoPorUsuarioId))
                return ResultadoOperacion<PagoObraDto>.Prohibido("Solo quien registró el pago o un administrador puede modificarlo.");

            var errorDatos = await ValidarPagoAsync(obraId, id, dto);
            if (errorDatos is not null) return ResultadoOperacion<PagoObraDto>.Invalido(errorDatos);

            CopiarPago(dto, pago);
            await _context.SaveChangesAsync();

            return ResultadoOperacion<PagoObraDto>.Ok(
                await ProyectarPagos(_context.PagosObra.Where(p => p.Id == pago.Id)).FirstAsync());
        }

        public async Task<ResultadoOperacion<bool>> EliminarPagoAsync(ClaimsPrincipal usuario, int obraId, int id)
        {
            var error = await ValidarObraAsync<bool>(usuario, obraId, paraModificar: true);
            if (error is not null) return error;

            var pago = await _context.PagosObra.FirstOrDefaultAsync(p => p.Id == id && p.ObraId == obraId);
            if (pago is null)
                return ResultadoOperacion<bool>.NoEncontrado("El pago no existe en esta obra.");

            if (!PuedeModificar(usuario, pago.RegistradoPorUsuarioId))
                return ResultadoOperacion<bool>.Prohibido("Solo quien registró el pago o un administrador puede eliminarlo.");

            _context.PagosObra.Remove(pago);
            await _context.SaveChangesAsync();

            return ResultadoOperacion<bool>.Ok(true);
        }

        // ---------- Validaciones ----------

        private static (string? Documento, string? Error) ValidarGasto(GuardarGastoDto dto, bool soporteInterno)
        {
            if (!CategoriasGasto.Todas.Contains(dto.Categoria))
                return (null, $"La categoría debe ser una de: {string.Join(", ", CategoriasGasto.Todas)}.");

            if (dto.FechaGasto is null)
                return (null, "Indica la fecha del gasto.");

            if (dto.FechaGasto.Value.Date > DateTime.Today)
                return (null, "La fecha del gasto no puede ser futura.");

            if (dto.ValorBase <= 0)
                return (null, "El valor antes de IVA debe ser mayor que cero.");

            if (dto.ValorIva < 0)
                return (null, "El IVA no puede ser negativo.");

            if (dto.ValorIva > dto.ValorBase)
                return (null, "El IVA no puede ser mayor que el valor antes de IVA. Revisa la factura.");

            if (!soporteInterno)
            {
                if (string.IsNullOrWhiteSpace(dto.NumeroSoporte))
                    return (null, "Escribe el número de la factura, cuenta de cobro o recibo, " +
                                  "o marca que el proveedor no entregó factura.");

                if (FormatoDocumentoSoporte.IsMatch(dto.NumeroSoporte.Trim()))
                    return (null, "El formato DS-AAAA-NNNN está reservado para los documentos soporte que genera CIVIX. " +
                                  "Marca que el proveedor no entregó factura.");
            }

            var (documento, errorDocumento) = DocumentoIdentidad.ValidarProveedor(dto.ProveedorDocumento);
            if (errorDocumento is not null)
                return (null, $"Documento del proveedor: {errorDocumento}");

            return (documento, null);
        }

        private async Task<string?> ValidarPagoAsync(int obraId, int? idExcluido, GuardarPagoDto dto)
        {
            if (!TiposPago.Todos.Contains(dto.Tipo))
                return $"El tipo de pago debe ser uno de: {string.Join(", ", TiposPago.Todos)}.";

            if (!MediosPago.Todos.Contains(dto.MedioPago))
                return $"El medio de pago debe ser uno de: {string.Join(", ", MediosPago.Todos)}.";

            if (dto.FechaPago is null)
                return "Indica la fecha del pago.";

            if (dto.FechaPago.Value.Date > DateTime.Today)
                return "La fecha del pago no puede ser futura.";

            if (dto.Valor <= 0)
                return "El valor del pago debe ser mayor que cero.";

            var resumen = await CalcularResumenAsync(obraId);
            if (resumen.ValorContrato <= 0)
                return "La obra no tiene valor de contrato: apruébale una cotización o asígnale un presupuesto.";

            var otrosPagos = await _context.PagosObra
                .Where(p => p.ObraId == obraId && (idExcluido == null || p.Id != idExcluido))
                .Select(p => p.Valor)
                .ToListAsync();

            var pendiente = resumen.ValorContrato - otrosPagos.Sum();
            if (dto.Valor > pendiente)
                return $"El pago supera lo que falta por cobrar ({ObraMaterialesService.FormatearPesos(pendiente)}).";

            return null;
        }

        private async Task<bool> ExisteSoporteAsync(
            int obraId, int? idExcluido, string numeroSoporte, string? documento, string proveedorNombre)
        {
            var numero = numeroSoporte.Trim();
            var nombre = proveedorNombre.Trim();

            return await _context.GastosObra.AnyAsync(g =>
                g.ObraId == obraId &&
                (idExcluido == null || g.Id != idExcluido) &&
                g.NumeroSoporte == numero &&
                (documento != null ? g.ProveedorDocumento == documento : g.ProveedorNombre == nombre));
        }

        private static bool PuedeModificar(ClaimsPrincipal usuario, int registradoPorUsuarioId) =>
            AccesoObrasService.EsAdministrador(usuario) ||
            AccesoObrasService.ObtenerUsuarioId(usuario) == registradoPorUsuarioId;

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

            if (paraModificar && obra.Archivada)
                return ResultadoOperacion<T>.Conflicto("La obra está archivada. Restáurala para registrar cambios.");

            if (!await _accesoObras.PuedeAccederAObraAsync(usuario, obraId))
                return ResultadoOperacion<T>.Prohibido("No tienes acceso a esta obra.");

            return null;
        }

        // ---------- Auxiliares ----------

        private static void CopiarGasto(GuardarGastoDto dto, string? documento, GastoObra gasto)
        {
            gasto.Categoria = dto.Categoria;
            gasto.Concepto = dto.Concepto.Trim();
            gasto.ProveedorNombre = dto.ProveedorNombre.Trim();
            gasto.ProveedorDocumento = documento;
            if (!gasto.SoporteInterno)
                gasto.NumeroSoporte = dto.NumeroSoporte.Trim();
            gasto.FechaGasto = dto.FechaGasto!.Value.Date;
            gasto.ValorBase = Math.Round(dto.ValorBase, 2, MidpointRounding.AwayFromZero);
            gasto.ValorIva = Math.Round(dto.ValorIva, 2, MidpointRounding.AwayFromZero);
            gasto.ValorTotal = gasto.ValorBase + gasto.ValorIva;
            gasto.Observacion = string.IsNullOrWhiteSpace(dto.Observacion) ? null : dto.Observacion.Trim();
        }

        /// <summary>
        /// Asigna al gasto el siguiente documento soporte del año (DS-AAAA-NNNN) y lo guarda junto con el
        /// consecutivo, en una sola transacción: si el gasto no se guarda, el número no se consume.
        /// Si otra persona tomó el mismo número al mismo tiempo, se reintenta con el siguiente.
        /// </summary>
        private async Task GuardarConDocumentoSoporteAsync(GastoObra gasto)
        {
            var anio = DateTime.Now.Year;

            for (var intento = 1; ; intento++)
            {
                var consecutivo = await _context.ConsecutivosDocumentoSoporte
                    .FirstOrDefaultAsync(c => c.Anio == anio);

                if (consecutivo is null)
                {
                    consecutivo = new ConsecutivoDocumentoSoporte { Anio = anio, Ultimo = 1 };
                    _context.ConsecutivosDocumentoSoporte.Add(consecutivo);
                }
                else
                {
                    consecutivo.Ultimo++;
                }

                gasto.NumeroSoporte = ConsecutivoDocumentoSoporte.Formatear(anio, consecutivo.Ultimo);

                try
                {
                    await _context.SaveChangesAsync();
                    return;
                }
                catch (DbUpdateException) when (intento < IntentosConsecutivo)
                {
                    // Otro registro ganó el número: se descarta la copia local del consecutivo y se lee de nuevo.
                    _context.Entry(consecutivo).State = EntityState.Detached;
                }
            }
        }

        private static void CopiarPago(GuardarPagoDto dto, PagoObra pago)
        {
            pago.Tipo = dto.Tipo;
            pago.Valor = Math.Round(dto.Valor, 2, MidpointRounding.AwayFromZero);
            pago.FechaPago = dto.FechaPago!.Value.Date;
            pago.MedioPago = dto.MedioPago;
            pago.Referencia = string.IsNullOrWhiteSpace(dto.Referencia) ? null : dto.Referencia.Trim();
            pago.Observacion = string.IsNullOrWhiteSpace(dto.Observacion) ? null : dto.Observacion.Trim();
        }

        private async Task<GastoObraDto> ObtenerGastoConAdvertenciaAsync(int id, int obraId)
        {
            var dto = await ProyectarGastos(_context.GastosObra.Where(g => g.Id == id)).FirstAsync();
            var resumen = await CalcularResumenAsync(obraId);

            if (resumen.Presupuesto > 0 && resumen.Saldo < 0)
            {
                dto.AdvertenciaPresupuesto =
                    $"Atención: con este gasto, los costos de la obra superan su presupuesto en {ObraMaterialesService.FormatearPesos(-resumen.Saldo)}.";
            }

            return dto;
        }

        private static IQueryable<GastoObraDto> ProyectarGastos(IQueryable<GastoObra> consulta)
        {
            return consulta
                .AsNoTracking()
                .Select(g => new GastoObraDto
                {
                    Id = g.Id,
                    ObraId = g.ObraId,
                    Categoria = g.Categoria,
                    Concepto = g.Concepto,
                    ProveedorNombre = g.ProveedorNombre,
                    ProveedorDocumento = g.ProveedorDocumento,
                    NumeroSoporte = g.NumeroSoporte,
                    SoporteInterno = g.SoporteInterno,
                    FechaGasto = g.FechaGasto,
                    ValorBase = g.ValorBase,
                    ValorIva = g.ValorIva,
                    ValorTotal = g.ValorTotal,
                    Observacion = g.Observacion,
                    TieneArchivoSoporte = g.ArchivoSoporte != null,
                    FechaRegistro = g.FechaRegistro,
                    RegistradoPorUsuarioId = g.RegistradoPorUsuarioId,
                    RegistradoPor = g.RegistradoPor.Nombre
                });
        }

        private static IQueryable<PagoObraDto> ProyectarPagos(IQueryable<PagoObra> consulta)
        {
            return consulta
                .AsNoTracking()
                .Select(p => new PagoObraDto
                {
                    Id = p.Id,
                    ObraId = p.ObraId,
                    Tipo = p.Tipo,
                    Valor = p.Valor,
                    FechaPago = p.FechaPago,
                    MedioPago = p.MedioPago,
                    Referencia = p.Referencia,
                    Observacion = p.Observacion,
                    FechaRegistro = p.FechaRegistro,
                    RegistradoPorUsuarioId = p.RegistradoPorUsuarioId,
                    RegistradoPor = p.RegistradoPor.Nombre
                });
        }
    }
}
