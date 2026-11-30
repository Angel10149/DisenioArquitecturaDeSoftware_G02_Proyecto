using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AppWeb.Validations;

namespace AppWeb.Models
{
    public class Producto
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int idProducto { get; set; }

        [CampoObligatorio(ErrorMessage = "El código del producto es obligatorio"), StringLength(20, MinimumLength = 3, ErrorMessage = "El código debe tener entre 3 y 20 caracteres")]
        [CodigoProducto]
        public string codigoBarras { get; set; } = string.Empty;

        [CampoObligatorio(ErrorMessage = "El nombre del producto es obligatorio"), StringLength(100, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 100 caracteres")]
        [RegularExpression(ValidationPatterns.NombreProducto, ErrorMessage = "El nombre del producto debe incluir letras")]
        [TextoSignificativo(MinLongitud = 2, MinLetras = 2, ErrorMessage = "Ingrese un nombre de producto descriptivo válido, sin secuencias repetitivas ni aleatorias")]
        public string nombre { get; set; } = string.Empty;

        [StringLength(255, ErrorMessage = "La descripción no puede exceder los {1} caracteres")]
        [TextoSignificativo(MinLongitud = 5, MinLetras = 4, PermitirVacio = true, ErrorMessage = "Si ingresa una descripción, debe contener al menos 5 caracteres con texto legible")]
        public string? descripcion { get; set; }

        [Required]
        [NumeroNoNegativo(ErrorMessage = "El stock actual no puede ser negativo")]
        [Range(0, LimitesNegocio.StockMaximo, ErrorMessage = "El stock actual debe estar entre {1} y {2} unidades")]
        public int stockActual { get; set; }

        [Required]
        [NumeroNoNegativo(ErrorMessage = "El stock mínimo no puede ser negativo")]
        [Range(0, LimitesNegocio.StockMaximo, ErrorMessage = "El stock mínimo debe estar entre {1} y {2} unidades")]
        public int stockMinimo { get; set; }

        [Required, Column(TypeName = "decimal(18, 2)")]
        [NumeroNoNegativo(ErrorMessage = "El precio de costo no puede ser negativo")]
        [Range(LimitesNegocio.PrecioMinimo, LimitesNegocio.PrecioMaximo, ErrorMessage = "El precio de costo debe estar entre S/ {1} y S/ {2}")]
        [DecimalesMaximos(ErrorMessage = "El precio de costo admite como máximo {1} decimales")]
        public decimal precioCosto { get; set; }

        [Required, Column(TypeName = "decimal(18, 2)")]
        [NumeroNoNegativo(ErrorMessage = "El precio de venta no puede ser negativo")]
        [Range(LimitesNegocio.PrecioMinimo, LimitesNegocio.PrecioMaximo, ErrorMessage = "El precio de venta debe estar entre S/ {1} y S/ {2}")]
        [DecimalesMaximos(ErrorMessage = "El precio de venta admite como máximo {1} decimales")]
        public decimal precioVenta { get; set; }

        [Required]
        public bool estado { get; set; } = true;

        //Relacion de M : 1 con Categoria
        [NumeroPositivo(ErrorMessage = "Debe seleccionar una categoría válida")]
        public int idCategoria { get; set; }
        public Categoria? categoria { get; set; }

        //Relacion de M : 1 con UnidadMedida
        [NumeroPositivo(ErrorMessage = "Debe seleccionar una unidad de medida válida")]
        public int idUnidadMedida { get; set; }
        public UnidadMedida? unidadMedida { get; set; }

        //Relaciones 1 : M con DetalleCotizacion
        public ICollection<DetalleCotizacion> DetalleCotizacions { get; set; } = new List<DetalleCotizacion>();

        //Relaciones 1 : M con DetalleIngreso
        public ICollection<DetalleIngreso> DetalleIngresos { get; set; } = new List<DetalleIngreso>();

        //Relaciones 1 : M con DetalleOrdenCompra
        public ICollection<DetalleOrdenCompra> DetalleOrdenCompras { get; set; } = new List<DetalleOrdenCompra>();

        //Relaciones 1 : M con DetalleVenta
        public ICollection<DetalleVenta> DetalleVentas { get; set; } = new List<DetalleVenta>();

        //Relaciones 1 : M con RequerimientoCompra
        public ICollection<RequerimientoCompra> RequerimientoCompras { get; set; } = new List<RequerimientoCompra>();

        //Relaciones 1 : M con Stock
        public ICollection<Stock> Stocks { get; set; } = new List<Stock>();
    }
}
