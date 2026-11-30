using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AppWeb.Validations;

namespace AppWeb.Models
{
    public class Cotizacion
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int idCotizacion { get; set; }

        [Required]
        public DateTime fechaEmision { get; set; }

        [CampoObligatorio, StringLength(30)]
        public string estado { get; set; } = "Pendiente";

        [StringLength(255, ErrorMessage = "Las observaciones no pueden exceder los {1} caracteres")]
        public string observaciones { get; set; } = "Sin observaciones";

        [Required, Column(TypeName = "decimal(18, 2)")]
        [NumeroNoNegativo(ErrorMessage = "El total no puede ser negativo")]
        public decimal total { get; set; }

        //Relacion de M : 1 con Cliente
        public int idCliente { get; set; }
        public Cliente? cliente { get; set; }

        //Relacion de M : 1 con Usuario
        public int idUsuario { get; set; }
        public Usuario? usuario { get; set; }

        //Relaciones 1 : M con DetalleCotizacion
        public ICollection<DetalleCotizacion> DetalleCotizacions { get; set; } = new List<DetalleCotizacion>();

        //Relaciones 1 : M con Venta
        public ICollection<Venta> Ventas { get; set; } = new List<Venta>();
    }
}
