using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AppWeb.Validations;

namespace AppWeb.Models
{
    public class Pago
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int idPago { get; set; }

        [Required]
        public DateTime fechaPago { get; set; }

        [CampoObligatorio, StringLength(50)]
        public string metodoPago { get; set; } = string.Empty;

        [Required, Column(TypeName = "decimal(18, 2)")]
        [NumeroPositivo(ErrorMessage = "El monto recibido debe ser mayor a 0")]
        public decimal montoRecibido { get; set; }

        [CampoObligatorio, StringLength(30)]
        public string estado { get; set; } = string.Empty;

        //Relacion de M : 1 con Venta
        public int idVenta { get; set; }
        public Venta? venta { get; set; }

        //Relacion de M : 1 con Usuario
        public int idUsuario { get; set; }
        public Usuario? usuario { get; set; }

        //Relaciones 1 : M con Comprobante
        public ICollection<Comprobante> Comprobantes { get; set; } = new List<Comprobante>();
    }
}
