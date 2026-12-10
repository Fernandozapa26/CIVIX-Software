using System.Text.RegularExpressions;

namespace civix_backend.Services
{
    /// <summary>
    /// Validación de documentos de identidad colombianos (cédula y NIT).
    /// El NIT se valida con su dígito de verificación (DV), calculado con el método
    /// de módulo 11 que publica la DIAN (pesos 3, 7, 13, 17, 19, 23, 29, 37, 41, 43, 47, 53, 59, 67, 71).
    /// </summary>
    public static partial class DocumentoIdentidad
    {
        public const string Cedula = "CC";
        public const string Nit = "NIT";
        public const string CedulaExtranjeria = "CE";
        public const string Pasaporte = "PAS";

        public static readonly string[] Tipos = { Cedula, Nit, CedulaExtranjeria, Pasaporte };

        private static readonly int[] PesosDian = { 3, 7, 13, 17, 19, 23, 29, 37, 41, 43, 47, 53, 59, 67, 71 };

        [GeneratedRegex(@"^\d{5,15}$")]
        private static partial Regex SoloDigitosRegex();

        [GeneratedRegex(@"^[A-Za-z0-9]{4,20}$")]
        private static partial Regex AlfanumericoRegex();

        /// <summary>Dígito de verificación DIAN para un número de NIT (solo dígitos, sin DV).</summary>
        public static int CalcularDigitoVerificacion(string numero)
        {
            var suma = 0;
            for (var i = 0; i < numero.Length; i++)
            {
                // El primer peso se aplica al último dígito (de derecha a izquierda).
                var digito = numero[numero.Length - 1 - i] - '0';
                suma += digito * PesosDian[i];
            }

            var residuo = suma % 11;
            return residuo > 1 ? 11 - residuo : residuo;
        }

        /// <summary>
        /// Valida y normaliza un número de documento según su tipo.
        /// - CC: solo dígitos (5 a 15).
        /// - NIT: dígitos con o sin DV ("900123456-7" o "9001234567"); si trae DV se verifica,
        ///   si no lo trae se calcula. Se devuelve como "900123456-7".
        /// - CE y PAS: letras y números (4 a 20).
        /// Puntos, espacios y comas se ignoran.
        /// </summary>
        public static (string? Normalizado, string? Error) Validar(string tipo, string? numero)
        {
            if (string.IsNullOrWhiteSpace(numero))
                return (null, "Escribe el número de documento.");

            var limpio = numero.Replace(".", "").Replace(",", "").Replace(" ", "").Trim();

            switch (tipo)
            {
                case Cedula:
                    return SoloDigitosRegex().IsMatch(limpio)
                        ? (limpio, null)
                        : (null, "La cédula debe tener solo números (entre 5 y 15 dígitos).");

                case Nit:
                    return ValidarNit(limpio);

                case CedulaExtranjeria:
                case Pasaporte:
                    return AlfanumericoRegex().IsMatch(limpio)
                        ? (limpio.ToUpperInvariant(), null)
                        : (null, "El documento debe tener entre 4 y 20 letras o números.");

                default:
                    return (null, "El tipo de documento debe ser CC, NIT, CE o PAS.");
            }
        }

        /// <summary>
        /// Documento de un proveedor, cuyo tipo no se pide: si trae guion ("900123456-8") se valida
        /// como NIT con su dígito de verificación; si no, como cédula (solo números). Es opcional.
        /// </summary>
        public static (string? Normalizado, string? Error) ValidarProveedor(string? numero)
        {
            if (string.IsNullOrWhiteSpace(numero))
                return (null, null);

            var limpio = numero.Replace(".", "").Replace(",", "").Replace(" ", "").Trim();
            return limpio.Contains('-') ? ValidarNit(limpio) : Validar(Cedula, limpio);
        }

        private static (string? Normalizado, string? Error) ValidarNit(string limpio)
        {
            var partes = limpio.Split('-');
            if (partes.Length > 2)
                return (null, "El NIT no tiene un formato válido. Ejemplo: 900123456-8.");

            var numero = partes[0];
            if (!Regex.IsMatch(numero, @"^\d{6,15}$"))
                return (null, "El NIT debe tener entre 6 y 15 dígitos antes del dígito de verificación.");

            var dvCalculado = CalcularDigitoVerificacion(numero);

            if (partes.Length == 2)
            {
                if (!Regex.IsMatch(partes[1], @"^\d$"))
                    return (null, "El dígito de verificación del NIT debe ser un solo número.");

                if (partes[1][0] - '0' != dvCalculado)
                    return (null, $"El dígito de verificación no corresponde al NIT {numero} (debería ser {dvCalculado}).");
            }

            return ($"{numero}-{dvCalculado}", null);
        }
    }
}

namespace civix_backend.Services
{
    /// <summary>Validación de los datos tributarios opcionales de un usuario (tipo y número de documento).</summary>
    public static class DatosTributarios
    {
        /// <summary>
        /// Sin tipo ni número: válido (los datos son opcionales). Con tipo: el número es obligatorio y se valida.
        /// Devuelve el número normalizado o null si no se enviaron datos.
        /// </summary>
        public static (string? Numero, string? Error) Validar(string? tipo, string? numero)
        {
            var sinTipo = string.IsNullOrWhiteSpace(tipo);
            var sinNumero = string.IsNullOrWhiteSpace(numero);

            if (sinTipo && sinNumero)
                return (null, null);

            if (sinTipo)
                return (null, "Selecciona el tipo de documento (CC, NIT, CE o PAS).");

            return DocumentoIdentidad.Validar(tipo!, numero);
        }
    }
}
