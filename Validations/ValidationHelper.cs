using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace AppWeb.Validations
{
    /// <summary>
    /// Resultado inmutable de una validación centralizada
    /// </summary>
    public sealed record ValidationOutcome(bool EsValido, IReadOnlyList<string> Errores)
    {
        public string PrimerError => Errores.Count > 0 ? Errores[0] : string.Empty;
    }

    /// <summary>
    /// Utilidad estática centralizada para validaciones de negocio, formato, calidad de datos y zona horaria Perú
    /// </summary>
    public static class ValidationHelper
    {
        private static readonly int[] PesosRucSunat = [5, 4, 3, 2, 7, 6, 5, 4, 3, 2];
        private static readonly string[] PrefijosRucValidos = ["10", "15", "16", "17", "20"];
        private static readonly Regex RegexRepeticion4 = new(@"(.)\1{3,}", RegexOptions.Compiled);
        private static readonly Regex RegexRepeticion5 = new(@"(.)\1{4,}", RegexOptions.Compiled);
        private static readonly Regex RegexPalabrasAlfa = new(@"[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ]+", RegexOptions.Compiled);
        private static readonly Regex RegexConsonantes5 = new(@"[^aeiouáéíóúüAEIOUÁÉÍÓÚÜ]{5,}", RegexOptions.Compiled);
        private static readonly Regex RegexVocal = new(@"[aeiouáéíóúüAEIOUÁÉÍÓÚÜ]", RegexOptions.Compiled);
        private static readonly Regex RegexCorreoEstricto = new(@"^[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,10}$", RegexOptions.Compiled);

        /// <summary>
        /// Valida todas las propiedades y reglas IValidatableObject de la instancia indicada
        /// </summary>
        public static ValidationOutcome Validar(object instancia)
        {
            ArgumentNullException.ThrowIfNull(instancia);

            var resultados = new List<ValidationResult>();
            var contexto = new ValidationContext(instancia);
            bool esValido = Validator.TryValidateObject(instancia, contexto, resultados, validateAllProperties: true);

            var errores = resultados
                .Select(r => r.ErrorMessage)
                .Where(m => !string.IsNullOrWhiteSpace(m))
                .Cast<string>()
                .Distinct()
                .ToList();

            return new ValidationOutcome(esValido, errores);
        }

        /// <summary>
        /// Zona horaria oficial de Perú (UTC-5) compatible con Windows y Linux.
        /// </summary>
        private static readonly TimeZoneInfo ZonaHorariaPeru = ResolverZonaHorariaPeru();

        private static TimeZoneInfo ResolverZonaHorariaPeru()
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time"); }
            catch (TimeZoneNotFoundException)
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById("America/Lima"); }
                catch (TimeZoneNotFoundException)
                {
                    return TimeZoneInfo.CreateCustomTimeZone("Peru", TimeSpan.FromHours(-5), "Peru Standard Time", "Peru Standard Time");
                }
            }
        }

        public static DateTime AhoraPeru() => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, ZonaHorariaPeru);

        public static DateOnly HoyPeru() => DateOnly.FromDateTime(AhoraPeru());

        /// <summary>
        /// Indica si una cadena comienza con uno o más espacios en blanco (no permitido antes de dígitos o texto).
        /// </summary>
        public static bool TieneEspacioInicial(string? texto) =>
            !string.IsNullOrEmpty(texto) && char.IsWhiteSpace(texto[0]);

        /// <summary>
        /// Valida un RUC peruano conforme a las reglas oficiales de SUNAT (11 dígitos, prefijo válido y dígito verificador módulo 11).
        /// </summary>
        public static bool EsRucPeruanoValido(string? ruc)
        {
            if (string.IsNullOrWhiteSpace(ruc) || TieneEspacioInicial(ruc)) return false;
            var valor = ruc.Trim();
            if (!Regex.IsMatch(valor, ValidationPatterns.Ruc)) return false;

            var prefijo = valor[..2];
            if (!PrefijosRucValidos.Contains(prefijo)) return false;

            // Rechaza secuencias de un solo dígito repetido (ej. 00000000000)
            if (valor.Distinct().Count() <= 1) return false;

            int suma = 0;
            for (int i = 0; i < 10; i++)
            {
                suma += (valor[i] - '0') * PesosRucSunat[i];
            }

            int resto = suma % 11;
            int complemento = 11 - resto;
            int digitoEsperado = complemento switch
            {
                10 => 0,
                11 => 1,
                _ => complemento
            };

            return (valor[10] - '0') == digitoEsperado;
        }

        /// <summary>
        /// Valida un teléfono peruano/internacional (7 a 15 dígitos) rechazando secuencias de dígitos repetidos (ej. 000000000).
        /// </summary>
        public static bool EsTelefonoValido(string? telefono)
        {
            if (string.IsNullOrWhiteSpace(telefono) || TieneEspacioInicial(telefono)) return false;
            var valor = telefono.Trim();
            if (!Regex.IsMatch(valor, ValidationPatterns.Telefono)) return false;

            var digitos = new string(valor.Where(char.IsDigit).ToArray());
            if (digitos.Length < 7 || digitos.Length > 15) return false;
            if (digitos.Distinct().Count() <= 1) return false;

            var local = digitos.StartsWith("51") && digitos.Length >= 9 ? digitos[2..] : digitos;
            if (local.Length >= 7 && local.Distinct().Count() <= 1) return false;

            return true;
        }

        /// <summary>
        /// Valida formato de correo electrónico y rechaza direcciones/dominios claramente ficticios (ej. 00000@00000.00000)
        /// sin bloquear dominios legítimos como gmail.com, outlook.com, empresas locales, etc.
        /// </summary>
        public static bool EsCorreoValido(string? correo)
        {
            if (string.IsNullOrWhiteSpace(correo) || TieneEspacioInicial(correo)) return false;
            var valor = correo.Trim();
            if (!RegexCorreoEstricto.IsMatch(valor)) return false;

            var partes = valor.Split('@');
            if (partes.Length != 2) return false;

            var local = partes[0];
            var dominio = partes[1];

            if (local.Length < 2 || local.StartsWith('.') || local.EndsWith('.') || local.Contains(".."))
                return false;

            // Rechaza parte local compuesta solo por el mismo carácter repetido 4+ veces (ej. 00000@...)
            var localAlnum = new string(local.Where(char.IsLetterOrDigit).ToArray());
            if (localAlnum.Length == 0 || (localAlnum.Length >= 4 && localAlnum.Distinct().Count() <= 1))
                return false;

            if (dominio.StartsWith('.') || dominio.EndsWith('.') || dominio.Contains(".."))
                return false;

            var etiquetas = dominio.Split('.');
            if (etiquetas.Length < 2) return false;

            var dominioPrincipal = etiquetas[0];
            // El dominio principal debe incluir al menos una letra (rechaza 00000.com o 00000.00000)
            if (string.IsNullOrWhiteSpace(dominioPrincipal) || !dominioPrincipal.Any(char.IsLetter))
                return false;

            if (dominioPrincipal.Length >= 4 && dominioPrincipal.Distinct().Count() <= 1)
                return false;

            return true;
        }

        /// <summary>
        /// Valida que un texto tenga contenido real y descriptivo: rechaza cadenas repetitivas (AAAA...),
        /// secuencias de solo signos (.-.-.-) y tecleos aleatorios sin vocales (FGHTFGHFT..., wrgyy),
        /// preservando siglas comerciales legítimas de 2 a 4 letras (USB, LED, S.A.C., MKG, PVC, etc.).
        /// </summary>
        public static bool EsTextoSignificativo(string? texto, int minLongitud = 2, int minLetras = 2)
        {
            if (string.IsNullOrWhiteSpace(texto) || TieneEspacioInicial(texto)) return false;
            var valor = texto.Trim();
            if (valor.Length < minLongitud) return false;

            var soloLetras = new string(valor.Where(char.IsLetter).ToArray());
            if (soloLetras.Length < minLetras) return false;

            // Rechaza cualquier carácter repetido 4 o más veces seguidas (ej. AAAA, GGGG, ----)
            if (RegexRepeticion4.IsMatch(valor)) return false;

            // Rechaza textos con 4+ letras formados por una única letra (ej. "GGGG GGGGG GGGGG")
            if (soloLetras.Length >= 4 && soloLetras.ToLowerInvariant().Distinct().Count() < 2)
                return false;

            // Evalúa cada palabra alfabética de 5 o más letras para detectar cadenas aleatorias evidentes
            foreach (Match m in RegexPalabrasAlfa.Matches(valor))
            {
                var palabra = m.Value;
                if (palabra.Length >= 5)
                {
                    if (!RegexVocal.IsMatch(palabra)) return false;
                    if (RegexConsonantes5.IsMatch(palabra)) return false;
                }

                if (palabra.Length >= 8 && palabra.ToLowerInvariant().Distinct().Count() <= 3)
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Valida un código / SKU de producto (3 a 20 caracteres alfanuméricos, guiones o guion bajo),
        /// evitando secuencias excesivas o artificiales sin sentido (ej. 645654645645645645656546).
        /// </summary>
        public static bool EsCodigoProductoValido(string? codigo)
        {
            if (string.IsNullOrWhiteSpace(codigo) || TieneEspacioInicial(codigo)) return false;
            var valor = codigo.Trim();
            if (valor.Length < 3 || valor.Length > 20) return false;
            if (!Regex.IsMatch(valor, ValidationPatterns.CodigoBarras)) return false;
            if (RegexRepeticion5.IsMatch(valor)) return false;

            var alnum = new string(valor.Where(char.IsLetterOrDigit).ToArray());
            if (alnum.Length < 2) return false;
            if (alnum.Length >= 8 && alnum.ToUpperInvariant().Distinct().Count() <= 3)
                return false;

            return true;
        }

        /// <summary>
        /// Convierte un monto monetario a su representación oficial en letras (formato peruano: SON: ... CON XX/100 SOLES).
        /// </summary>
        public static string MontoEnLetras(decimal monto, string? moneda = "PEN")
        {
            if (monto < 0m) monto = Math.Abs(monto);
            var redondeado = Math.Round(monto, 2, MidpointRounding.AwayFromZero);
            long parteEntera = (long)Math.Floor(redondeado);
            int centimos = (int)Math.Round((redondeado - parteEntera) * 100m, MidpointRounding.AwayFromZero);

            string nombreMoneda = string.Equals(moneda?.Trim(), "USD", StringComparison.OrdinalIgnoreCase)
                ? "DÓLARES AMERICANOS"
                : "SOLES";

            string textoEntero = NumeroALetras(parteEntera);
            return $"SON: {textoEntero} CON {centimos:00}/100 {nombreMoneda}";
        }

        private static string NumeroALetras(long numero)
        {
            if (numero == 0) return "CERO";
            if (numero < 0) return "MENOS " + NumeroALetras(Math.Abs(numero));

            string[] unidades = ["", "UN", "DOS", "TRES", "CUATRO", "CINCO", "SEIS", "SIETE", "OCHO", "NUEVE",
                "DIEZ", "ONCE", "DOCE", "TRECE", "CATORCE", "QUINCE", "DIECISÉIS", "DIECISIETE", "DIECIOCHO", "DIECINUEVE", "VEINTE",
                "VEINTIÚN", "VEINTIDÓS", "VEINTITRÉS", "VEINTICUATRO", "VEINTICINCO", "VEINTISÉIS", "VEINTISIETE", "VEINTIOCHO", "VEINTINUEVE"];
            string[] decenas = ["", "", "", "TREINTA", "CUARENTA", "CINCUENTA", "SESENTA", "SETENTA", "OCHENTA", "NOVENTA"];
            string[] centenas = ["", "CIENTO", "DOSCIENTOS", "TRESCIENTOS", "CUATROCIENTOS", "QUINIENTOS", "SEISCIENTOS", "SETECIENTOS", "OCHOCIENTOS", "NOVECIENTOS"];

            if (numero == 100) return "CIEN";
            if (numero < 30) return unidades[numero];
            if (numero < 100)
            {
                long d = numero / 10;
                long u = numero % 10;
                return u == 0 ? decenas[d] : $"{decenas[d]} Y {unidades[u]}";
            }
            if (numero < 1000)
            {
                long c = numero / 100;
                long resto = numero % 100;
                return resto == 0 ? (c == 1 ? "CIEN" : centenas[c]) : $"{centenas[c]} {NumeroALetras(resto)}";
            }
            if (numero < 1_000_000)
            {
                long miles = numero / 1000;
                long resto = numero % 1000;
                string prefijo = miles == 1 ? "MIL" : $"{NumeroALetras(miles)} MIL";
                return resto == 0 ? prefijo : $"{prefijo} {NumeroALetras(resto)}";
            }
            long millones = numero / 1_000_000;
            long restoMillones = numero % 1_000_000;
            string prefijoMillones = millones == 1 ? "UN MILLÓN" : $"{NumeroALetras(millones)} MILLONES";
            return restoMillones == 0 ? prefijoMillones : $"{prefijoMillones} {NumeroALetras(restoMillones)}";
        }

        /// <summary>
        /// Limpia el texto de un buscador: quita espacios y lo recorta al largo máximo permitido.
        /// Sin el recorte, un texto más largo que la columna provoca una SqlException en la consulta LIKE.
        /// </summary>
        public static string NormalizarBusqueda(string? texto)
        {
            var limpio = texto?.Trim() ?? string.Empty;
            return limpio.Length > LimitesNegocio.LongitudMaximaBusqueda
                ? limpio[..LimitesNegocio.LongitudMaximaBusqueda]
                : limpio;
        }

        /// <summary>
        /// Indica si las listas paralelas obligatorias de un detalle (productos, cantidades, precios...) tienen
        /// exactamente el mismo tamaño. Una lista nula cuenta como tamaño 0, por lo que si otra lista sí trae
        /// elementos se detecta el desalineamiento y no se descarta en silencio.
        /// </summary>
        public static bool ListasAlineadas(params System.Collections.ICollection?[] listas)
        {
            if (listas == null || listas.Length <= 1) return true;
            int esperado = listas[0]?.Count ?? 0;
            return listas.All(l => (l?.Count ?? 0) == esperado);
        }

        /// <summary>
        /// Indica si un monto tiene como máximo la cantidad de decimales indicada (por defecto 2, como la moneda).
        /// </summary>
        public static bool TieneMaximoDecimales(decimal valor, int decimales = LimitesNegocio.DecimalesMonetarios)
        {
            return decimal.Round(valor, decimales) == valor;
        }

        /// <summary>
        /// Valida un documento de identidad peruano según su tipo (DNI, RUC, CE, Pasaporte)
        /// </summary>
        public static bool EsDocumentoValido(string? tipoDocumento, string? numeroDocumento)
        {
            if (string.IsNullOrWhiteSpace(tipoDocumento) || string.IsNullOrWhiteSpace(numeroDocumento))
                return false;
            if (TieneEspacioInicial(numeroDocumento))
                return false;

            var doc = numeroDocumento.Trim();
            return tipoDocumento.Trim() switch
            {
                "DNI" => Regex.IsMatch(doc, ValidationPatterns.Dni) && doc.Distinct().Count() > 1,
                "RUC" => EsRucPeruanoValido(doc),
                "CE" or "Pasaporte" => Regex.IsMatch(doc, ValidationPatterns.CeOPasaporte),
                _ => false
            };
        }
    }
}
