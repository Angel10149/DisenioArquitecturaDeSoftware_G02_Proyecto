using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AppWeb.Validations;

namespace AppWeb.Models
{
    public class OrdenCompra
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int idOrdenCompra { get; set; }
        [Required]
        public DateTime fechaCompra { get; set; }
        [Required]
        [StringLength(30, ErrorMessage = "El estado de la orden no puede exceder los 30 caracteres")]
        public String estado { get; set; } = "Pendiente";
        [Required, Column(TypeName = "decimal(18, 2)")]
        [NumeroNoNegativo(ErrorMessage = "El total de la orden de compra no puede ser negativo")]
        public decimal total { get; set; }

        //relacion de m : 1 con OrdenCompra
        public int idProveedor { get; set; }
        public Proveedor? proveedor { get; set; }

        //relacion de m : 1 con OrdenCompra
        public int idUsuario { get; set; }
        public Usuario? usuario { get; set; }

        //relacion de m : 1 con OrdenCompra
        public int idRequerimiento { get; set; }
        public RequerimientoCompra? requerimiento { get; set; }

        //Relaciones 1 : M con DetalleOrdenCompra
        public ICollection<DetalleOrdenCompra> DetalleOrdenCompras { get; set; } = new List<DetalleOrdenCompra>();

        //Relaciones 1 : M con IngresoMercaderia
        public ICollection<IngresoMercaderia> IngresosMercaderia { get; set; } = new List<IngresoMercaderia>();
    }
}
