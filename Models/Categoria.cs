using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AppWeb.Validations;

namespace AppWeb.Models
{
    public class Categoria
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int idCategoria { get; set; }

        [CampoObligatorio(ErrorMessage = "El nombre de la categoría es obligatorio"), StringLength(50, MinimumLength = 3, ErrorMessage = "El nombre debe tener entre 3 y 50 caracteres")]
        [RegularExpression(ValidationPatterns.NombreCategoria,
            ErrorMessage = "El nombre debe contener letras y no puede ser solo números o símbolos")]
        [TextoSignificativo(MinLongitud = 3, MinLetras = 3, ErrorMessage = "Ingrese un nombre de categoría válido, sin secuencias repetitivas ni aleatorias")]
        public string nombre { get; set; } = string.Empty;

        [CampoObligatorio(ErrorMessage = "La descripción de la categoría es obligatoria"), StringLength(255)]
        [TextoSignificativo(MinLongitud = 5, MinLetras = 4, PermitirVacio = false, ErrorMessage = "La descripción debe tener al menos 5 caracteres con texto legible")]
        public String descripcion { get; set; } = string.Empty;

        [Required]
        public bool estado { get; set; } = true;

        //Relaciones 1 : M con Producto
        public ICollection<Producto> Productos { get; set; } = new List<Producto>();
    }
}
