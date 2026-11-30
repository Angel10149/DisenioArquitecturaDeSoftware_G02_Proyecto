using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AppWeb.Validations;

namespace AppWeb.Models
{
    public class RequerimientoCompra : IValidatableObject
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int idRequerimiento { get; set; }

        // El controlador recalcula este valor a partir del stock del producto; no se confía en el que envía el formulario
        [Display(Name = "cantidad sugerida")]
        [Required]
        [NumeroNoNegativo(ErrorMessage = "La cantidad sugerida no puede ser negativa")]
        public int cantidadSugerida { get; set; }

        [Display(Name = "cantidad requerida")]
        [Required]
        [NumeroPositivo(ErrorMessage = "La cantidad requerida debe ser mayor a 0")]
        [Range(1, LimitesNegocio.CantidadMaximaPorLinea, ErrorMessage = "La cantidad requerida debe estar entre {1} y {2} unidades")]
        public int cantidadRequerida { get; set; }

        [Required(ErrorMessage = "La fecha requerida es obligatoria")]
        [FechaRango(NoPasada = true, DiasMaximosFuturo = 365, AnioMinimo = 2024, ErrorMessage = "La fecha requerida debe estar entre hoy y los próximos 365 días")]
        public DateOnly fechaRequerida { get; set; }

        [Display(Name = "prioridad")]
        [CampoObligatorio, StringLength(20, ErrorMessage = "La {0} no puede exceder los {1} caracteres")]
        [RegularExpression(ValidationPatterns.PrioridadRequerimiento, ErrorMessage = "La prioridad debe ser Baja, Media o Alta")]
        public string prioridad { get; set; } = "Media";

        [CampoObligatorio, StringLength(30)]
        public string estado { get; set; } = "Pendiente";

        [Display(Name = "motivo")]
        [StringLength(255, ErrorMessage = "El {0} no puede exceder los {1} caracteres")]
        [TextoSignificativo(MinLongitud = 5, MinLetras = 4, PermitirVacio = true, ErrorMessage = "Si ingresa un motivo, debe ser texto descriptivo válido")]
        public string? motivo { get; set; }

        [Required]
        public DateTime fechaCreacion { get; set; }

        //Relacion de M : 1 con Producto
        [NumeroPositivo(ErrorMessage = "Debe seleccionar un producto válido")]
        public int idProducto { get; set; }
        public Producto? producto { get; set; }

        //Relacion de M : 1 con Usuario
        public int idUsuario { get; set; }
        public Usuario? usuario { get; set; }

        //Relaciones 1 : M con OrdenCompra
        public ICollection<OrdenCompra> OrdenesCompra { get; set; } = new List<OrdenCompra>();

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (cantidadSugerida > 0 && cantidadRequerida > cantidadSugerida * 5)
            {
                bool motivoValido = !string.IsNullOrWhiteSpace(motivo)
                    && ValidationHelper.EsTextoSignificativo(motivo, minLongitud: 10, minLetras: 6);
                if (!motivoValido)
                {
                    yield return new ValidationResult(
                        $"La cantidad requerida ({cantidadRequerida}) supera ampliamente la sugerida ({cantidadSugerida}). Ingrese un motivo justificativo válido (mínimo 10 caracteres).",
                        new[] { nameof(cantidadRequerida), nameof(motivo) });
                }
            }
        }
    }
}
