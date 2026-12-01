using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace AppWeb.Validations
{
    /// <summary>
    /// Atributo reutilizable para campos obligatorios con mensaje estándar en español
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public sealed class CampoObligatorioAttribute : RequiredAttribute
    {
        public CampoObligatorioAttribute()
        {
            ErrorMessage = "El campo {0} es obligatorio";
        }
    }

    /// <summary>
    /// Valida un DNI peruano de exactamente 8 dígitos numéricos (rechaza todos iguales como 00000000)
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public sealed class DniPeruanoAttribute : ValidationAttribute
    {
        public DniPeruanoAttribute()
        {
            ErrorMessage = "El DNI debe contener exactamente 8 dígitos numéricos válidos";
        }

        public override bool IsValid(object? value)
        {
            if (value == null) return true;
            if (value is not string texto || string.IsNullOrWhiteSpace(texto)) return true;
            if (ValidationHelper.TieneEspacioInicial(texto)) return false;
            var doc = texto.Trim();
            return Regex.IsMatch(doc, ValidationPatterns.Dni) && doc.Distinct().Count() > 1;
        }
    }

    /// <summary>
    /// Valida un RUC peruano conforme a SUNAT: 11 dígitos, prefijo válido (10, 15, 16, 17, 20) y dígito verificador módulo 11
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public sealed class RucPeruanoAttribute : ValidationAttribute
    {
        public RucPeruanoAttribute()
        {
            ErrorMessage = "Ingrese un RUC peruano válido de 11 dígitos (prefijo y dígito verificador SUNAT)";
        }

        public override bool IsValid(object? value)
        {
            if (value == null) return true;
            if (value is not string texto || string.IsNullOrWhiteSpace(texto)) return true;
            return ValidationHelper.EsRucPeruanoValido(texto);
        }
    }

    /// <summary>
    /// Valida un número de teléfono entre 7 y 15 dígitos (permite '+', espacios y guiones) y rechaza dígitos repetidos (ej. 000000000)
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public sealed class TelefonoPeruanoAttribute : ValidationAttribute
    {
        public TelefonoPeruanoAttribute()
        {
            ErrorMessage = "Ingrese un teléfono válido (7 a 15 dígitos reales, ej. +51 956521578)";
        }

        public override bool IsValid(object? value)
        {
            if (value == null) return true;
            if (value is not string texto || string.IsNullOrWhiteSpace(texto)) return true;
            return ValidationHelper.EsTelefonoValido(texto);
        }
    }

    /// <summary>
    /// Valida el formato de un correo electrónico y rechaza direcciones/dominios claramente ficticios
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public sealed class CorreoElectronicoAttribute : ValidationAttribute
    {
        public CorreoElectronicoAttribute()
        {
            ErrorMessage = "Ingrese un correo electrónico válido (ej. usuario@empresa.com)";
        }

        public override bool IsValid(object? value)
        {
            if (value == null) return true;
            if (value is string texto && string.IsNullOrWhiteSpace(texto)) return true;
            return value is string correo && ValidationHelper.EsCorreoValido(correo);
        }
    }

    /// <summary>
    /// Valida textos de solo letras y espacios (opcionalmente permite puntos) y rechaza cadenas repetitivas o sin sentido
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public sealed class SoloLetrasAttribute : ValidationAttribute
    {
        private readonly string _patron;

        public SoloLetrasAttribute(bool permitirPunto = false)
        {
            _patron = permitirPunto ? ValidationPatterns.SoloLetrasConPunto : ValidationPatterns.SoloLetras;
            ErrorMessage = "Ingrese un nombre válido (solo letras y espacios, sin repeticiones artificiales)";
        }

        public override bool IsValid(object? value)
        {
            if (value == null) return true;
            if (value is not string texto || string.IsNullOrWhiteSpace(texto)) return true;
            if (ValidationHelper.TieneEspacioInicial(texto)) return false;
            var valor = texto.Trim();
            return Regex.IsMatch(valor, _patron) && ValidationHelper.EsTextoSignificativo(valor, minLongitud: 3, minLetras: 3);
        }
    }

    /// <summary>
    /// Valida una razón social real (mínimo 4 caracteres, al menos 3 letras y sin cadenas aleatorias o repetitivas)
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public sealed class RazonSocialAttribute : ValidationAttribute
    {
        public RazonSocialAttribute()
        {
            ErrorMessage = "Ingrese una razón social válida (mínimo 4 caracteres, con letras reales y sin secuencias aleatorias)";
        }

        public override bool IsValid(object? value)
        {
            if (value == null) return true;
            if (value is not string texto || string.IsNullOrWhiteSpace(texto)) return true;
            if (ValidationHelper.TieneEspacioInicial(texto)) return false;
            var valor = texto.Trim();
            return Regex.IsMatch(valor, ValidationPatterns.RazonSocial)
                && ValidationHelper.EsTextoSignificativo(valor, minLongitud: 4, minLetras: 3);
        }
    }

    /// <summary>
    /// Valida que un texto descriptivo tenga sentido (sin caracteres repetidos ni tecleos aleatorios sin vocales)
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public sealed class TextoSignificativoAttribute : ValidationAttribute
    {
        public int MinLongitud { get; set; } = 2;
        public int MinLetras { get; set; } = 2;
        public bool PermitirVacio { get; set; } = true;

        public TextoSignificativoAttribute()
        {
            ErrorMessage = "El campo {0} debe contener texto descriptivo válido, sin secuencias repetitivas ni aleatorias";
        }

        public override bool IsValid(object? value)
        {
            if (value == null) return PermitirVacio;
            if (value is not string texto || string.IsNullOrWhiteSpace(texto)) return PermitirVacio;
            return ValidationHelper.EsTextoSignificativo(texto, MinLongitud, MinLetras);
        }
    }

    /// <summary>
    /// Valida una dirección real (mínimo 5 caracteres, al menos 3 letras, rechaza cadenas de solo signos como .-.-.-)
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public sealed class DireccionValidaAttribute : ValidationAttribute
    {
        public DireccionValidaAttribute()
        {
            ErrorMessage = "Ingrese una dirección válida (mínimo 5 caracteres y al menos 3 letras, ej. Av. Principal 123)";
        }

        public override bool IsValid(object? value)
        {
            if (value == null) return true;
            if (value is not string texto || string.IsNullOrWhiteSpace(texto)) return true;
            return ValidationHelper.EsTextoSignificativo(texto, minLongitud: 5, minLetras: 3);
        }
    }

    /// <summary>
    /// Valida un código / SKU de producto (3 a 20 caracteres alfanuméricos, guiones o guion bajo, sin secuencias artificiales)
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public sealed class CodigoProductoAttribute : ValidationAttribute
    {
        public CodigoProductoAttribute()
        {
            ErrorMessage = "Ingrese un código/SKU válido (3 a 20 caracteres alfanuméricos o guiones, sin secuencias repetitivas)";
        }

        public override bool IsValid(object? value)
        {
            if (value == null) return true;
            if (value is not string texto || string.IsNullOrWhiteSpace(texto)) return true;
            return ValidationHelper.EsCodigoProductoValido(texto);
        }
    }

    /// <summary>
    /// Valida que un monto decimal no tenga más decimales de los permitidos (por defecto 2, como la moneda).
    /// Evita precios como 10,555 que la base de datos redondearía sin avisar.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public sealed class DecimalesMaximosAttribute : ValidationAttribute
    {
        public int Decimales { get; }

        public DecimalesMaximosAttribute(int decimales = LimitesNegocio.DecimalesMonetarios)
        {
            Decimales = decimales;
            ErrorMessage = "El campo {0} admite como máximo {1} decimales";
        }

        public override string FormatErrorMessage(string name) =>
            string.Format(ErrorMessageString, name, Decimales);

        public override bool IsValid(object? value)
        {
            if (value == null) return true;
            return value is decimal d && ValidationHelper.TieneMaximoDecimales(d, Decimales);
        }
    }

    /// <summary>
    /// Valida una URL http(s)://... o una ruta local dentro de /pictures/...
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public sealed class LogoRutaOUrlAttribute : RegularExpressionAttribute
    {
        public LogoRutaOUrlAttribute() : base(ValidationPatterns.LogoRutaOUrl)
        {
            ErrorMessage = "Ingrese una URL válida (http/https) o una ruta local en /pictures/";
        }
    }

    /// <summary>
    /// Valida que un valor numérico (int, long, decimal, double) no sea negativo (&gt;= 0)
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public sealed class NumeroNoNegativoAttribute : ValidationAttribute
    {
        public NumeroNoNegativoAttribute()
        {
            ErrorMessage = "El campo {0} no puede ser negativo";
        }

        public override bool IsValid(object? value)
        {
            if (value == null) return true;

            return value switch
            {
                int i => i >= 0,
                long l => l >= 0,
                decimal d => d >= 0m,
                double db => !double.IsNaN(db) && !double.IsInfinity(db) && db >= 0d,
                float f => !float.IsNaN(f) && !float.IsInfinity(f) && f >= 0f,
                _ => false
            };
        }
    }

    /// <summary>
    /// Valida que un valor numérico sea estrictamente mayor a cero (&gt; 0)
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public sealed class NumeroPositivoAttribute : ValidationAttribute
    {
        public NumeroPositivoAttribute()
        {
            ErrorMessage = "El campo {0} debe ser mayor a 0";
        }

        public override bool IsValid(object? value)
        {
            if (value == null) return true;

            return value switch
            {
                int i => i > 0,
                long l => l > 0,
                decimal d => d > 0m,
                double db => !double.IsNaN(db) && !double.IsInfinity(db) && db > 0d,
                float f => !float.IsNaN(f) && !float.IsInfinity(f) && f > 0f,
                _ => false
            };
        }
    }

    /// <summary>
    /// Valida fechas (DateTime o DateOnly): impide fechas pasadas/futuras, fuera de años razonables o fuera del horizonte máximo permitido
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public sealed class FechaRangoAttribute : ValidationAttribute
    {
        public bool NoPasada { get; set; }
        public bool NoFutura { get; set; }
        public int AnioMinimo { get; set; } = 2000;
        public int AnioMaximo { get; set; } = 2100;
        public int DiasMaximosFuturo { get; set; } = 0;

        public FechaRangoAttribute()
        {
            ErrorMessage = "La fecha ingresada en {0} no está dentro del rango permitido";
        }

        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value == null) return ValidationResult.Success;

            DateOnly fecha;
            if (value is DateTime dt)
            {
                if (dt == default) return new ValidationResult(FormatErrorMessage(validationContext.DisplayName));
                fecha = DateOnly.FromDateTime(dt);
            }
            else if (value is DateOnly dOnly)
            {
                if (dOnly == default) return new ValidationResult(FormatErrorMessage(validationContext.DisplayName));
                fecha = dOnly;
            }
            else
            {
                return new ValidationResult(FormatErrorMessage(validationContext.DisplayName));
            }

            if (fecha.Year < AnioMinimo || fecha.Year > AnioMaximo)
            {
                return new ValidationResult(
                    ErrorMessage ?? $"La fecha debe estar entre los años {AnioMinimo} y {AnioMaximo}");
            }

            var hoy = ValidationHelper.HoyPeru();
            if (NoPasada && fecha < hoy)
            {
                return new ValidationResult(
                    ErrorMessage ?? "La fecha no puede ser anterior a hoy");
            }

            if (NoFutura && fecha > hoy)
            {
                return new ValidationResult(
                    ErrorMessage ?? "La fecha no puede ser posterior a hoy");
            }

            if (DiasMaximosFuturo > 0 && fecha > hoy.AddDays(DiasMaximosFuturo))
            {
                return new ValidationResult(
                    ErrorMessage ?? $"La fecha no puede exceder los próximos {DiasMaximosFuturo} días");
            }

            return ValidationResult.Success;
        }
    }
}
