using System.Text.RegularExpressions;

namespace civix_backend.Services
{
    /// <summary>
    /// Guarda y entrega los archivos de soporte de los gastos (factura, cuenta de cobro o recibo).
    /// Igual que las fotos de los avances, se guardan fuera de wwwroot (Almacenamiento/soportes) y solo
    /// se entregan por la API, con token y acceso a la obra. Se aceptan PDF, JPG y PNG de hasta 5 MB y
    /// se revisa el contenido real del archivo, no solo su extensión.
    /// </summary>
    public partial class SoportesGastoService
    {
        public const long TamanoMaximoBytes = 5 * 1024 * 1024;

        private static readonly Dictionary<string, string> TiposPorExtension = new(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = "application/pdf",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".png"] = "image/png"
        };

        [GeneratedRegex(@"^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\.(pdf|jpg|jpeg|png)$", RegexOptions.IgnoreCase)]
        private static partial Regex NombreValidoRegex();

        private readonly string _carpeta;

        public SoportesGastoService(IWebHostEnvironment env)
        {
            _carpeta = Path.Combine(env.ContentRootPath, "Almacenamiento", "soportes");
        }

        public static bool EsNombreValido(string? nombre) =>
            !string.IsNullOrEmpty(nombre) && NombreValidoRegex().IsMatch(nombre);

        public static string TipoContenido(string nombre) =>
            TiposPorExtension.GetValueOrDefault(Path.GetExtension(nombre), "application/octet-stream");

        /// <summary>Ruta física del soporte, o null si no existe.</summary>
        public string? BuscarArchivo(string? nombre)
        {
            if (!EsNombreValido(nombre))
                return null;

            var ruta = Path.Combine(_carpeta, nombre!);
            return File.Exists(ruta) ? ruta : null;
        }

        /// <summary>Valida el archivo y lo guarda con un nombre generado. Devuelve el nombre o un error.</summary>
        public async Task<(string? Nombre, string? Error)> GuardarAsync(IFormFile? archivo)
        {
            if (archivo is null || archivo.Length == 0)
                return (null, "Selecciona el archivo del soporte.");

            if (archivo.Length > TamanoMaximoBytes)
                return (null, "El soporte supera el tamaño máximo de 5 MB.");

            var ext = Path.GetExtension(archivo.FileName).ToLowerInvariant();
            if (!TiposPorExtension.ContainsKey(ext))
                return (null, "Formato no permitido. Adjunta la factura en PDF, JPG o PNG.");

            var cabecera = new byte[8];
            await using (var lectura = archivo.OpenReadStream())
            {
                var leidos = await lectura.ReadAtLeastAsync(cabecera, cabecera.Length, throwOnEndOfStream: false);
                if (!CoincideFirma(ext, cabecera.AsSpan(0, leidos)))
                    return (null, "El archivo no es un PDF o una imagen válida.");
            }

            Directory.CreateDirectory(_carpeta);

            var nombre = $"{Guid.NewGuid()}{ext}";
            await using (var destino = File.Create(Path.Combine(_carpeta, nombre)))
            {
                await archivo.CopyToAsync(destino);
            }

            return (nombre, null);
        }

        /// <summary>Borra el soporte si existe. No lanza excepción si falla.</summary>
        public void Eliminar(string? nombre)
        {
            var ruta = BuscarArchivo(nombre);
            if (ruta is null)
                return;

            try
            {
                File.Delete(ruta);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        private static ReadOnlySpan<byte> FirmaPng => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

        private static bool CoincideFirma(string ext, ReadOnlySpan<byte> b)
        {
            return ext switch
            {
                ".pdf" => b.Length >= 5 && b[..5].SequenceEqual("%PDF-"u8),
                ".jpg" or ".jpeg" => b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF,
                ".png" => b.Length >= 8 && b[..8].SequenceEqual(FirmaPng),
                _ => false
            };
        }
    }
}
