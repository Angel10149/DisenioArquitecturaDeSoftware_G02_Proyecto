using System.Reflection;
using System.Security.Claims;
using AppWeb.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Xunit;

namespace AppWeb.Tests
{
    public class AutorizacionRolesTests
    {
        private static readonly string[] TodosLosRoles =
        [
            "Administrador",
            "Socio",
            "Vendedor",
            "Cajero",
            "Encargado de Inventario",
            "Encargado de Compras"
        ];

        private static string[] ObtenerRolesAutorizadosEnControlador(Type controllerType)
        {
            var attrs = controllerType.GetCustomAttributes<AuthorizeAttribute>(inherit: true).ToList();
            Assert.NotEmpty(attrs);
            return attrs
                .Where(a => !string.IsNullOrWhiteSpace(a.Roles))
                .SelectMany(a => a.Roles!.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .Distinct(StringComparer.Ordinal)
                .ToArray();
        }

        [Theory]
        [InlineData(typeof(VentaController), new[] { "Administrador", "Vendedor", "Socio" })]
        [InlineData(typeof(CotizacionesController), new[] { "Administrador", "Vendedor" })]
        [InlineData(typeof(ClienteController), new[] { "Administrador", "Vendedor" })]
        [InlineData(typeof(CajaController), new[] { "Administrador", "Cajero" })]
        [InlineData(typeof(ProductoController), new[] { "Administrador", "Encargado de Inventario", "Socio" })]
        [InlineData(typeof(CategoriaController), new[] { "Administrador", "Encargado de Inventario", "Socio" })]
        [InlineData(typeof(UnidadMedidaController), new[] { "Administrador", "Encargado de Inventario", "Socio" })]
        [InlineData(typeof(ProveedorController), new[] { "Administrador", "Encargado de Compras", "Socio" })]
        [InlineData(typeof(RequerimientoCompraController), new[] { "Administrador", "Encargado de Inventario", "Encargado de Compras", "Socio" })]
        [InlineData(typeof(OrdenCompraController), new[] { "Administrador", "Encargado de Compras", "Socio" })]
        [InlineData(typeof(IngresoMercaderiaController), new[] { "Administrador", "Encargado de Compras", "Socio" })]
        [InlineData(typeof(ReporteController), new[] { "Administrador", "Socio" })]
        [InlineData(typeof(ConfiguracionController), new[] { "Administrador" })]
        public void Controladores_ExigenExactamenteLosRolesPermitidos(Type controllerType, string[] rolesEsperados)
        {
            var rolesReales = ObtenerRolesAutorizadosEnControlador(controllerType);

            Assert.Equal(rolesEsperados.OrderBy(r => r), rolesReales.OrderBy(r => r));

            foreach (var rolNoAutorizado in TodosLosRoles.Except(rolesEsperados))
            {
                Assert.DoesNotContain(rolNoAutorizado, rolesReales);
            }
        }

        [Theory]
        [InlineData(typeof(VentaController), nameof(VentaController.Crear), new[] { "Administrador", "Vendedor" })]
        [InlineData(typeof(VentaController), nameof(VentaController.Anular), new[] { "Administrador", "Vendedor" })]
        [InlineData(typeof(ProveedorController), nameof(ProveedorController.Crear), new[] { "Administrador", "Encargado de Compras" })]
        [InlineData(typeof(ProveedorController), nameof(ProveedorController.Editar), new[] { "Administrador", "Encargado de Compras" })]
        [InlineData(typeof(ProveedorController), nameof(ProveedorController.CambiarEstado), new[] { "Administrador", "Encargado de Compras" })]
        [InlineData(typeof(RequerimientoCompraController), nameof(RequerimientoCompraController.Crear), new[] { "Administrador", "Encargado de Inventario", "Encargado de Compras" })]
        [InlineData(typeof(RequerimientoCompraController), nameof(RequerimientoCompraController.Editar), new[] { "Administrador", "Encargado de Inventario", "Encargado de Compras" })]
        [InlineData(typeof(RequerimientoCompraController), nameof(RequerimientoCompraController.CambiarEstado), new[] { "Administrador", "Encargado de Inventario", "Encargado de Compras" })]
        [InlineData(typeof(OrdenCompraController), nameof(OrdenCompraController.Crear), new[] { "Administrador", "Encargado de Compras" })]
        [InlineData(typeof(OrdenCompraController), nameof(OrdenCompraController.CambiarEstado), new[] { "Administrador", "Encargado de Compras" })]
        [InlineData(typeof(IngresoMercaderiaController), nameof(IngresoMercaderiaController.Crear), new[] { "Administrador", "Encargado de Compras" })]
        [InlineData(typeof(ProductoController), nameof(ProductoController.Crear), new[] { "Administrador", "Encargado de Inventario" })]
        [InlineData(typeof(ProductoController), nameof(ProductoController.Editar), new[] { "Administrador", "Encargado de Inventario" })]
        [InlineData(typeof(ProductoController), nameof(ProductoController.CambiarEstado), new[] { "Administrador", "Encargado de Inventario" })]
        [InlineData(typeof(CategoriaController), nameof(CategoriaController.Crear), new[] { "Administrador", "Encargado de Inventario" })]
        [InlineData(typeof(CategoriaController), nameof(CategoriaController.Editar), new[] { "Administrador", "Encargado de Inventario" })]
        [InlineData(typeof(CategoriaController), nameof(CategoriaController.CambiarEstado), new[] { "Administrador", "Encargado de Inventario" })]
        [InlineData(typeof(UnidadMedidaController), nameof(UnidadMedidaController.Crear), new[] { "Administrador", "Encargado de Inventario" })]
        [InlineData(typeof(UnidadMedidaController), nameof(UnidadMedidaController.Editar), new[] { "Administrador", "Encargado de Inventario" })]
        [InlineData(typeof(UnidadMedidaController), nameof(UnidadMedidaController.CambiarEstado), new[] { "Administrador", "Encargado de Inventario" })]
        [InlineData(typeof(ReporteController), nameof(ReporteController.ExportarVentasCsv), new[] { "Administrador" })]
        [InlineData(typeof(ReporteController), nameof(ReporteController.ExportarComprasCsv), new[] { "Administrador" })]
        [InlineData(typeof(ReporteController), nameof(ReporteController.ExportarInventarioCsv), new[] { "Administrador" })]
        [InlineData(typeof(ReporteController), nameof(ReporteController.ExportarCajaCsv), new[] { "Administrador" })]
        [InlineData(typeof(ReporteController), nameof(ReporteController.ExportarProductosMovimientoCsv), new[] { "Administrador" })]
        [InlineData(typeof(ReporteController), nameof(ReporteController.ExportarCsv), new[] { "Administrador" })]
        public void AccionesDeEscrituraOEspeciales_ExcluyenAlRolSocioYConservanOtrosRoles(Type controllerType, string actionName, string[] rolesEsperados)
        {
            var methods = controllerType.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Where(m => m.Name == actionName)
                .ToList();

            Assert.NotEmpty(methods);
            foreach (var method in methods)
            {
                var attr = method.GetCustomAttribute<AuthorizeAttribute>();
                Assert.NotNull(attr);
                var rolesReales = attr!.Roles!
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .OrderBy(r => r)
                    .ToArray();

                Assert.Equal(rolesEsperados.OrderBy(r => r), rolesReales);
                Assert.DoesNotContain("Socio", rolesReales);
            }
        }

        [Theory]
        [InlineData(nameof(UsuarioController.Index))]
        [InlineData(nameof(UsuarioController.CambiarEstado))]
        [InlineData(nameof(UsuarioController.Editar))]
        public void UsuarioController_OperacionesAdministrativas_SoloAdministrador(string actionName)
        {
            var methods = typeof(UsuarioController).GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Where(m => m.Name == actionName)
                .ToList();

            Assert.NotEmpty(methods);
            foreach (var method in methods)
            {
                var attr = method.GetCustomAttribute<AuthorizeAttribute>();
                Assert.NotNull(attr);
                Assert.Equal("Administrador", attr!.Roles);
            }
        }

        [Theory]
        [InlineData("/Usuario/Index", "Usuarios")]
        [InlineData("/Configuracion/Index", "Configuración del sistema")]
        [InlineData("/Venta/Crear", "Ventas")]
        [InlineData("/Caja/Cobrar", "Caja")]
        [InlineData("/Producto/Index", "Productos / Inventario")]
        [InlineData("/Proveedor/Index", "Proveedores")]
        [InlineData("/Reporte/Index", "Reportes")]
        [InlineData("https://evil.example/phish", "Módulo restringido")]
        public void AccesoDenegado_RetornaHttp403YIdentificaModuloSeguro(string returnUrl, string moduloEsperado)
        {
            var controller = new UsuarioController(null!);
            var httpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.Name, "socio"),
                    new Claim(ClaimTypes.Role, "Socio")
                ], "TestAuth"))
            };
            controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
            controller.Url = new StubUrlHelper();

            var result = controller.AccesoDenegado(returnUrl);

            Assert.IsType<ViewResult>(result);
            Assert.Equal(StatusCodes.Status403Forbidden, controller.Response.StatusCode);
            Assert.Equal(moduloEsperado, controller.ViewBag.ModuloSolicitado);
            Assert.Equal("Socio", controller.ViewBag.RolActual);
        }

        private sealed class StubUrlHelper : IUrlHelper
        {
            public ActionContext ActionContext => new();
            public string? Action(UrlActionContext actionContext) => "/";
            public string? Content(string? contentPath) => contentPath;
            public bool IsLocalUrl(string? url) => !string.IsNullOrWhiteSpace(url) && url.StartsWith('/') && !url.StartsWith("//");
            public string? Link(string? routeName, object? values) => "/";
            public string? RouteUrl(UrlRouteContext routeContext) => "/";
        }
    }
}
