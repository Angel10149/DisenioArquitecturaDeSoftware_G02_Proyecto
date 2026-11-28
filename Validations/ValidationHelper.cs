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
    /// Utilidad estática para ejecutar validaciones de DataAnnotations y IValidatableObject
    /// desde la capa de servicios o desde pruebas automatizadas
    /// </summary>
    public static class ValidationHelper
    {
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

        /// <summary>
        /// Retorna la fecha y hora actual del servidor en zona horaria de Perú (UTC-5).
        /// </summary>
        public static DateTime AhoraPeru() => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, ZonaHorariaPeru);

        /// <summary>
        /// Retorna la fecha actual del servidor en zona horaria de Perú (UTC-5).
        /// </summary>
        public static DateOnly HoyPeru() => DateOnly.FromDateTime(AhoraPeru());

        /// <summary>
        /// Valida un documento de identidad peruano según su tipo (DNI, RUC, CE, Pasaporte)
        /// </summary>
        public static bool EsDocumentoValido(string? tipoDocumento, string? numeroDocumento)
        {
            if (string.IsNullOrWhiteSpace(tipoDocumento) || string.IsNullOrWhiteSpace(numeroDocumento))
                return false;

            var doc = numeroDocumento.Trim();
            return tipoDocumento.Trim() switch
            {
                "DNI" => Regex.IsMatch(doc, ValidationPatterns.Dni),
                "RUC" => Regex.IsMatch(doc, ValidationPatterns.Ruc),
                "CE" or "Pasaporte" => Regex.IsMatch(doc, ValidationPatterns.CeOPasaporte),
                _ => false
            };
        }
    }
}
