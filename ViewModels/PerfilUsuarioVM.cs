using System.ComponentModel.DataAnnotations;
using AppWeb.Validations;

namespace AppWeb.ViewModels
{
    public class PerfilUsuarioVM
    {
        [CampoObligatorio(ErrorMessage = "El nombre de usuario es obligatorio.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "El nombre de usuario debe tener entre 2 y 50 caracteres")]
        [SoloLetras(ErrorMessage = "El nombre solo puede contener letras y espacios")]
        public string nombreUsuario { get; set; } = string.Empty;

        [StringLength(100, ErrorMessage = "La contraseña actual no puede exceder los 100 caracteres")]
        public string? passwordActual { get; set; }

        [StringLength(100, MinimumLength = 6, ErrorMessage = "La nueva contraseña debe tener entre 6 y 100 caracteres")]
        public string? nuevaPassword { get; set; }

        [Compare("nuevaPassword", ErrorMessage = "La nueva contraseña y su confirmación no coinciden")]
        public string? confirmarPassword { get; set; }
    }
}
