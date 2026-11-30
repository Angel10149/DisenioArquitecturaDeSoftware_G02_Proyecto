using AppWeb.Validations;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AppWeb.Models
{
    public class ConfiguracionEmpresa : IValidatableObject
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int idConfiguracion { get; set; }

        [CampoObligatorio(ErrorMessage = "La razón social es obligatoria"), StringLength(150, ErrorMessage = "La razón social no puede exceder los {1} caracteres"), RazonSocial]
        public string razonSocial { get; set; } = String.Empty;

        [CampoObligatorio(ErrorMessage = "El RUC es obligatorio"), StringLength(11, ErrorMessage = "El RUC no puede exceder los {1} caracteres"), RucPeruano]
        public string ruc { get; set; } = String.Empty;

        [StringLength(200, ErrorMessage = "La dirección no puede exceder los {1} caracteres"), DireccionValida]
        public string? direccion { get; set; }

        [StringLength(20, ErrorMessage = "El teléfono no puede exceder los {1} caracteres"), TelefonoPeruano]
        public string? telefono { get; set; }

        [StringLength(500, ErrorMessage = "La URL del logo no puede exceder los {1} caracteres"), LogoRutaOUrl]
        public string? logoUrl { get; set; }

        [CampoObligatorio(ErrorMessage = "La moneda es obligatoria"), StringLength(10, ErrorMessage = "La moneda no puede exceder los {1} caracteres")]
        [RegularExpression(ValidationPatterns.MonedaPermitida, ErrorMessage = "La moneda debe ser PEN o USD")]
        public string moneda { get; set; } = String.Empty;

        [Column(TypeName = "decimal(5,2)")]
        [Range(0, 30, ErrorMessage = "El IGV debe estar entre 0% y 30%")]
        public decimal igv { get; set; } = 18m;

        [CampoObligatorio(ErrorMessage = "La serie de boleta es obligatoria"), StringLength(10, ErrorMessage = "La serie de boleta no puede exceder los {1} caracteres")]
        [RegularExpression(ValidationPatterns.SerieBoleta, ErrorMessage = "La serie de boleta debe tener formato B001")]
        public string serieBoleta { get; set; } = string.Empty;

        [CampoObligatorio(ErrorMessage = "La serie de factura es obligatoria"), StringLength(10, ErrorMessage = "La serie de factura no puede exceder los {1} caracteres")]
        [RegularExpression(ValidationPatterns.SerieFactura, ErrorMessage = "La serie de factura debe tener formato F001")]
        public string serieFactura { get; set; } = string.Empty;

        [StringLength(120, ErrorMessage = "El correo no puede exceder los {1} caracteres"), CorreoElectronico]
        public string? correo { get; set; }

        [StringLength(250, ErrorMessage = "El pie de comprobante no puede exceder los {1} caracteres")]
        [TextoSignificativo(MinLongitud = 5, MinLetras = 4, PermitirVacio = true, ErrorMessage = "El pie de comprobante debe contener texto legible válido (mínimo 5 caracteres)")]
        public string? mensajePie { get; set; }

        public DateTime fechaActualizacion { get; set; } = ValidationHelper.AhoraPeru();

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (string.IsNullOrWhiteSpace(direccion))
            {
                yield return new ValidationResult("La dirección es obligatoria", new[] { nameof(direccion) });
            }

            if (string.IsNullOrWhiteSpace(telefono))
            {
                yield return new ValidationResult("El teléfono es obligatorio", new[] { nameof(telefono) });
            }
        }
    }
}
