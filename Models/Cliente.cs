using AppWeb.Validations;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.RegularExpressions;

namespace AppWeb.Models
{
    public class Cliente : IValidatableObject
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int idCliente { get; set; }

        [Display(Name = "tipo de documento")]
        [CampoObligatorio, StringLength(20, ErrorMessage = "El {0} no puede exceder los {1} caracteres")]
        [RegularExpression(ValidationPatterns.TipoDocumentoCliente, ErrorMessage = "El tipo de documento debe ser DNI, RUC, CE o Pasaporte")]
        public String tipoDocumento { get; set; } = String.Empty;

        [Display(Name = "número de documento")]
        [CampoObligatorio, StringLength(20, ErrorMessage = "El {0} no puede exceder los {1} caracteres")]
        public String numeroDocumento { get; set; } = String.Empty;

        [Display(Name = "nombres")]
        [CampoObligatorio, StringLength(100, ErrorMessage = "Los {0} no pueden exceder los {1} caracteres"), SoloLetras(permitirPunto: true)]
        public String nombres { get; set; } = String.Empty;

        // La razón social solo es obligatoria para clientes con RUC (se valida en Validate).
        // Es anulable en C# para que el formulario acepte el campo vacío con DNI, CE o Pasaporte;
        // la columna sigue siendo NOT NULL (ver AppDbContext) y el controlador guarda "" en lugar de null.
        [Display(Name = "razón social")]
        [StringLength(150, ErrorMessage = "La {0} no puede exceder los {1} caracteres"), RazonSocial]
        public String? razonSocial { get; set; } = String.Empty;

        [Display(Name = "teléfono")]
        [CampoObligatorio, StringLength(20, ErrorMessage = "El {0} no puede exceder los {1} caracteres"), TelefonoPeruano]
        public string telefono { get; set; } = String.Empty;

        [Display(Name = "dirección")]
        [CampoObligatorio, StringLength(255, ErrorMessage = "La {0} no puede exceder los {1} caracteres"), DireccionValida]
        public String direccion { get; set; } = String.Empty;

        [Display(Name = "correo electrónico")]
        [CampoObligatorio, StringLength(100, ErrorMessage = "El {0} no puede exceder los {1} caracteres"), CorreoElectronico]
        public String email { get; set; } = String.Empty;

        [Required]
        public bool estado { get; set; } = true;


        //Relaciones 1 : M con Cotizacion
        public ICollection<Cotizacion> Cotizacions { get; set; } = new List<Cotizacion>();

        //Relaciones 1 : M con Venta
        public ICollection<Venta> Ventas { get; set; } = new List<Venta>();



        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (ValidationHelper.TieneEspacioInicial(numeroDocumento))
            {
                yield return new ValidationResult(
                    "El número de documento no puede iniciar con espacios en blanco",
                    new[] { nameof(numeroDocumento) });
            }

            var doc = numeroDocumento?.Trim() ?? string.Empty;
            // EsDocumentoValido además rechaza DNI con todos los dígitos iguales (00000000, 11111111...)
            if (tipoDocumento == "DNI" && !ValidationHelper.EsDocumentoValido("DNI", doc))
            {
                yield return new ValidationResult(
                    "El DNI debe contener exactamente 8 dígitos numéricos y no puede tener todos los dígitos iguales",
                    new[] { nameof(numeroDocumento) });
            }
            else if (tipoDocumento == "RUC" && !ValidationHelper.EsRucPeruanoValido(doc))
            {
                yield return new ValidationResult(
                    "Ingrese un RUC peruano válido de 11 dígitos (prefijo y dígito verificador SUNAT)",
                    new[] { nameof(numeroDocumento) });
            }
            else if ((tipoDocumento == "CE" || tipoDocumento == "Pasaporte") && !Regex.IsMatch(doc, ValidationPatterns.CeOPasaporte))
            {
                yield return new ValidationResult(
                    $"El {tipoDocumento} debe tener entre 6 y 20 caracteres alfanuméricos",
                    new[] { nameof(numeroDocumento) });
            }

            // Con RUC la razón social es obligatoria (se usa en la factura); con DNI, CE o Pasaporte es opcional
            if (tipoDocumento == "RUC" && string.IsNullOrWhiteSpace(razonSocial))
            {
                yield return new ValidationResult(
                    "La razón social es obligatoria para clientes con RUC",
                    new[] { nameof(razonSocial) });
            }
        }
    }
}
