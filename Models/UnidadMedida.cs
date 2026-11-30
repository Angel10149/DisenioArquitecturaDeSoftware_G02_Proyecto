using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AppWeb.Validations;

namespace AppWeb.Models
{
    public class UnidadMedida
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int idUnidadMedida { get; set; }

        [Display(Name = "nombre")]
        [CampoObligatorio, StringLength(50, MinimumLength = 2, ErrorMessage = "El {0} debe tener entre {2} y {1} caracteres")]
        [SoloLetras(ErrorMessage = "El nombre solo puede contener letras y espacios")]
        public string nombre { get; set; } = string.Empty;

        [Display(Name = "abreviatura")]
        [CampoObligatorio, StringLength(10, ErrorMessage = "La {0} no puede exceder los {1} caracteres")]
        [RegularExpression(ValidationPatterns.AbreviaturaUnidad,
            ErrorMessage = "La abreviatura debe incluir letras y solo puede contener letras o números (ej. UNI, KG, M2)")]
        public string abreviatura { get; set; } = string.Empty;

        [Required]
        public bool estado { get; set; } = true;

        //Relaciones 1 : M con Producto
        public ICollection<Producto> Productos { get; set; } = new List<Producto>();
    }
}
