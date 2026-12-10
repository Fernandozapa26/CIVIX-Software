using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using civix_backend.Models;
using civix_backend.Services;

namespace civix_backend.Data
{
    /// <summary>
    /// Auditoría automática: antes de cada guardado revisa qué registros se crean, modifican o eliminan
    /// y, después de guardar, escribe una fila en dbo.Auditoria por cada uno, con el usuario del token,
    /// la fecha, la IP y los valores (al modificar, "antes → después").
    /// Así ningún módulo tiene que acordarse de auditar: todo cambio que pase por EF Core queda registrado.
    /// Los datos sensibles (hash de la contraseña y del código de verificación) nunca se escriben.
    /// </summary>
    public class AuditoriaInterceptor : SaveChangesInterceptor
    {
        private const int LargoMaximoDetalle = 4000;

        /// <summary>Propiedades que no se escriben en la auditoría.</summary>
        private static readonly HashSet<string> PropiedadesOcultas = new(StringComparer.Ordinal)
        {
            nameof(Usuario.PasswordHash),
            nameof(Usuario.CodigoVerificacionHash),
            nameof(Usuario.CodigoVerificacionExpira),
            nameof(Usuario.IntentosVerificacion)
        };

        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly List<CambioPendiente> _pendientes = new();
        private bool _escribiendoAuditoria;

        public AuditoriaInterceptor(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
        {
            Registrar(eventData.Context);
            return base.SavingChanges(eventData, result);
        }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Registrar(eventData.Context);
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }

        public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
        {
            var contexto = eventData.Context;
            if (contexto is not null && AgregarRegistros(contexto))
            {
                Escribir(() => contexto.SaveChanges());
            }

            return base.SavedChanges(eventData, result);
        }

        public override async ValueTask<int> SavedChangesAsync(
            SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
        {
            var contexto = eventData.Context;
            if (contexto is not null && AgregarRegistros(contexto))
            {
                _escribiendoAuditoria = true;
                try
                {
                    await contexto.SaveChangesAsync(cancellationToken);
                }
                finally
                {
                    _escribiendoAuditoria = false;
                }
            }

            return await base.SavedChangesAsync(eventData, result, cancellationToken);
        }

        public override void SaveChangesFailed(DbContextErrorEventData eventData)
        {
            _pendientes.Clear();
            base.SaveChangesFailed(eventData);
        }

        public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
        {
            _pendientes.Clear();
            return base.SaveChangesFailedAsync(eventData, cancellationToken);
        }

        // ---------- Antes de guardar: qué cambió ----------

        private void Registrar(DbContext? contexto)
        {
            if (contexto is null || _escribiendoAuditoria)
                return;

            _pendientes.Clear();

            foreach (var entrada in contexto.ChangeTracker.Entries())
            {
                // El consecutivo del documento soporte no se audita: el gasto creado ya registra su número.
                if (entrada.Entity is RegistroAuditoria or ConsecutivoDocumentoSoporte)
                    continue;

                switch (entrada.State)
                {
                    case EntityState.Added:
                        // La llave todavía no existe: se lee después de guardar.
                        _pendientes.Add(new CambioPendiente(AccionesAuditoria.Crear, entrada, null, DescribirValores(entrada, actuales: true)));
                        break;

                    case EntityState.Modified:
                        var detalle = DescribirCambios(entrada);
                        if (detalle.Length > 0)
                            _pendientes.Add(new CambioPendiente(AccionesAuditoria.Modificar, entrada, Llave(entrada), detalle));
                        break;

                    case EntityState.Deleted:
                        _pendientes.Add(new CambioPendiente(AccionesAuditoria.Eliminar, entrada, Llave(entrada), DescribirValores(entrada, actuales: false)));
                        break;
                }
            }
        }

        // ---------- Después de guardar: escribir la auditoría ----------

        private bool AgregarRegistros(DbContext contexto)
        {
            if (_escribiendoAuditoria || _pendientes.Count == 0)
                return false;

            var http = _httpContextAccessor.HttpContext;
            var usuario = http?.User;
            var usuarioId = usuario is null ? null : AccesoObrasService.ObtenerUsuarioId(usuario);
            var usuarioNombre = usuario?.FindFirst(AuthService.ClaimNombre)?.Value;
            var ip = http?.Connection.RemoteIpAddress?.ToString();
            var ahora = DateTime.Now;

            foreach (var cambio in _pendientes)
            {
                contexto.Set<RegistroAuditoria>().Add(new RegistroAuditoria
                {
                    Fecha = ahora,
                    UsuarioId = usuarioId,
                    UsuarioNombre = Recortar(usuarioNombre, 150),
                    Accion = cambio.Accion,
                    Entidad = cambio.Entrada.Metadata.ClrType.Name,
                    EntidadId = Recortar(cambio.Llave ?? Llave(cambio.Entrada), 40),
                    Detalle = Recortar(cambio.Detalle, LargoMaximoDetalle),
                    DireccionIp = Recortar(ip, 45)
                });
            }

            _pendientes.Clear();
            return true;
        }

        private void Escribir(Action guardar)
        {
            _escribiendoAuditoria = true;
            try
            {
                guardar();
            }
            finally
            {
                _escribiendoAuditoria = false;
            }
        }

        // ---------- Descripción de los valores ----------

        private static string? Llave(EntityEntry entrada)
        {
            var llave = entrada.Metadata.FindPrimaryKey();
            if (llave is null)
                return null;

            return string.Join("-", llave.Properties.Select(p => Formatear(entrada.Property(p.Name).CurrentValue)));
        }

        private static string DescribirValores(EntityEntry entrada, bool actuales)
        {
            var texto = new StringBuilder();

            foreach (var propiedad in entrada.Properties)
            {
                var nombre = propiedad.Metadata.Name;
                if (PropiedadesOcultas.Contains(nombre) || propiedad.Metadata.IsPrimaryKey())
                    continue;

                var valor = actuales ? propiedad.CurrentValue : propiedad.OriginalValue;
                if (valor is null)
                    continue;

                if (texto.Length > 0) texto.Append("; ");
                texto.Append(nombre).Append(": ").Append(Formatear(valor));
            }

            return texto.ToString();
        }

        private static string DescribirCambios(EntityEntry entrada)
        {
            var texto = new StringBuilder();

            foreach (var propiedad in entrada.Properties)
            {
                if (!propiedad.IsModified)
                    continue;

                var nombre = propiedad.Metadata.Name;
                var antes = Formatear(propiedad.OriginalValue);
                var despues = Formatear(propiedad.CurrentValue);

                if (antes == despues)
                    continue;

                if (texto.Length > 0) texto.Append("; ");

                texto.Append(nombre).Append(": ");
                texto.Append(PropiedadesOcultas.Contains(nombre) ? "(cambió)" : $"{antes} → {despues}");
            }

            return texto.ToString();
        }

        private static string Formatear(object? valor) => valor switch
        {
            null => "∅",
            DateTime fecha => fecha.TimeOfDay == TimeSpan.Zero
                ? fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : fecha.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
            decimal numero => numero.ToString("0.##", CultureInfo.InvariantCulture),
            bool logico => logico ? "sí" : "no",
            IEnumerable<string> lista => string.Join(", ", lista),
            _ => Convert.ToString(valor, CultureInfo.InvariantCulture) ?? string.Empty
        };

        private static string? Recortar(string? texto, int largo) =>
            texto is null || texto.Length <= largo ? texto : texto[..(largo - 1)] + "…";

        private sealed record CambioPendiente(string Accion, EntityEntry Entrada, string? Llave, string Detalle);
    }
}
