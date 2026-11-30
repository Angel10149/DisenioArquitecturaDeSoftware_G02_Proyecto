using AppWeb.Validations;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AppWeb.Models
{
    public class Proveedor
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int idProveedor { get; set; }

        [Display(Name = "RUC")]
        [CampoObligatorio, StringLength(11, ErrorMessage = "El {0} no puede exceder los {1} caracteres"), RucPeruano]
        public string ruc { get; set; } = String.Empty;

        [Display(Name = "razón social")]
        [CampoObligatorio, StringLength(150, ErrorMessage = "La {0} no puede exceder los {1} caracteres"), RazonSocial]
        public string razonSocial { get; set; } = String.Empty;

        [Display(Name = "contacto")]
        [CampoObligatorio, StringLength(100, ErrorMessage = "El {0} no puede exceder los {1} caracteres")]
        [SoloLetras(permitirPunto: true, ErrorMessage = "El contacto solo puede contener letras y espacios")]
        public string contacto { get; set; } = String.Empty;

        [Display(Name = "teléfono")]
        [CampoObligatorio, StringLength(20, ErrorMessage = "El {0} no puede exceder los {1} caracteres"), TelefonoPeruano]
        public string telefono { get; set; } = String.Empty;

        [Display(Name = "dirección")]
        [CampoObligatorio(ErrorMessage = "La dirección es obligatoria"), StringLength(255, ErrorMessage = "La {0} no puede exceder los {1} caracteres"), DireccionValida]
        public string direccion { get; set; } = String.Empty;

        [Display(Name = "correo electrónico")]
        [CampoObligatorio, StringLength(100, ErrorMessage = "El {0} no puede exceder los {1} caracteres"), CorreoElectronico]
        public string email { get; set; } = String.Empty;

        [Required]
        public bool estado { get; set; } = true;

        //Relaciones 1 : M con IngresoMercaderia
        public ICollection<IngresoMercaderia> IngresosMercaderia { get; set; } = new List<IngresoMercaderia>();


        //Relaciones 1 : M con OrdenCompra
        public ICollection<OrdenCompra> OrdenesCompra { get; set; } = new List<OrdenCompra>();
    }
}
