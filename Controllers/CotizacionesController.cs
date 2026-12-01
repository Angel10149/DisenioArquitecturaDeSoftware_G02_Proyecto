using AppWeb.Models;
using AppWeb.Services;
using AppWeb.Validations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AppWeb.Controllers
{
    [Authorize(Roles = "Administrador,Vendedor")]
    public class CotizacionesController : Controller
    {
        private readonly IVentaService _ventaService;

        public CotizacionesController(IVentaService ventaService)
        {
            _ventaService = ventaService;
        }

        private async Task CargarDatosCrearAsync()
        {
            ViewBag.Clientes = await _ventaService.ListarClientesActivosAsync();
            ViewBag.Productos = await _ventaService.ListarProductosActivosAsync();
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? buscar, string? estado)
        {
            ViewBag.Buscar = buscar;
            ViewBag.Estado = estado;

            var cotizaciones = await _ventaService.ListarCotizacionesAsync(buscar, estado);
            return View(cotizaciones);
        }

        [HttpGet]
        public async Task<IActionResult> Crear()
        {
            await CargarDatosCrearAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear(
            int idCliente,
            string? observaciones,
            List<int> idProductos,
            List<int> cantidades,
            List<decimal> preciosUnitarios,
            List<decimal> descuentos)
        {
            try
            {
                await CargarDatosCrearAsync();

                var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!int.TryParse(userIdClaim, out int idUsuario))
                {
                    return RedirectToAction("Login", "Usuario");
                }

                if (idCliente <= 0)
                {
                    ViewData["Error"] = "Debe seleccionar un cliente válido.";
                    return View();
                }

                var obs = observaciones?.Trim() ?? string.Empty;
                if (obs.Length > 255)
                {
                    ViewData["Error"] = "Las observaciones no pueden exceder los 255 caracteres.";
                    return View();
                }

                // Si las listas no tienen el mismo tamaño, alguna fila llegó incompleta: antes se descartaba sin avisar
                if (!ValidationHelper.ListasAlineadas(idProductos, cantidades, preciosUnitarios)
                    || (descuentos != null && descuentos.Count > 0 && !ValidationHelper.ListasAlineadas(idProductos, descuentos)))
                {
                    ViewData["Error"] = "Los datos del detalle llegaron incompletos: cada fila debe tener producto, cantidad y precio. Vuelva a cargar el formulario.";
                    return View();
                }

                var detalles = new List<DetalleCotizacion>();
                if (idProductos != null && cantidades != null && preciosUnitarios != null)
                {
                    int count = Math.Min(idProductos.Count, Math.Min(cantidades.Count, preciosUnitarios.Count));
                    for (int i = 0; i < count; i++)
                    {
                        int idProd = idProductos[i];
                        int cant = cantidades[i];
                        decimal precio = preciosUnitarios[i];
                        decimal desc = (descuentos != null && i < descuentos.Count) ? descuentos[i] : 0m;
                        if (idProd <= 0)
                        {
                            if (cant > 0 || precio > 0)
                            {
                                ViewData["Error"] = $"Debe seleccionar un producto válido en la fila #{i + 1}.";
                                return View();
                            }
                            continue;
                        }

                        if (cant <= 0)
                        {
                            ViewData["Error"] = "La cantidad de cada producto debe ser mayor a 0.";
                            return View();
                        }
                        if (cant > LimitesNegocio.CantidadMaximaPorLinea)
                        {
                            ViewData["Error"] = $"La cantidad de cada producto no puede superar las {LimitesNegocio.CantidadMaximaPorLinea:N0} unidades.";
                            return View();
                        }
                        if (precio <= 0 || desc < 0)
                        {
                            ViewData["Error"] = "El precio unitario debe ser mayor a 0 y el descuento no puede ser negativo.";
                            return View();
                        }
                        if (!ValidationHelper.TieneMaximoDecimales(precio) || !ValidationHelper.TieneMaximoDecimales(desc))
                        {
                            ViewData["Error"] = "El precio unitario y el descuento admiten como máximo 2 decimales.";
                            return View();
                        }

                        decimal bruto = cant * precio;

                        if (desc > bruto)
                        {
                            ViewData["Error"] = "El descuento no puede ser mayor al subtotal del producto.";
                            return View();
                        }

                        detalles.Add(new DetalleCotizacion
                        {
                            idProducto = idProd,
                            cantidad = cant,
                            precioUnitario = precio,
                            descuento = desc,
                            subtotal = bruto - desc
                        });
                    }
                }

                if (!detalles.Any())
                {
                    ViewData["Error"] = "Debe agregar al menos un producto con cantidad mayor a 0.";
                    return View();
                }

                var cotizacion = new Cotizacion
                {
                    fechaEmision = ValidationHelper.AhoraPeru(),
                    estado = "Pendiente",
                    observaciones = obs,
                    total = detalles.Sum(d => d.subtotal),
                    idCliente = idCliente,
                    idUsuario = idUsuario,
                    DetalleCotizacions = detalles
                };

                var resultado = await _ventaService.CrearCotizacionAsync(cotizacion);
                if (!resultado.Ok)
                {
                    ViewData["Error"] = resultado.Error;
                    return View();
                }

                TempData["Mensaje"] = $"Cotización #{resultado.IdVenta} registrada correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ViewData["Error"] = DbExceptionHelper.Traducir(ex);
                return View();
            }
        }

        [HttpGet]
        public async Task<IActionResult> Detalle(int id)
        {
            var cotizacion = await _ventaService.ObtenerCotizacionDetalleAsync(id);
            if (cotizacion == null)
            {
                TempData["Error"] = "Cotización no encontrada.";
                return RedirectToAction(nameof(Index));
            }

            return View(cotizacion);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(int id, string nuevoEstado)
        {
            try
            {
                var resultado = await _ventaService.CambiarEstadoCotizacionAsync(id, nuevoEstado);
                if (!resultado.Ok)
                {
                    TempData["Error"] = resultado.Error;
                }
                else
                {
                    TempData["Mensaje"] = $"Cotización #{resultado.IdVenta} actualizada a '{nuevoEstado}'.";
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = DbExceptionHelper.Traducir(ex);
                return RedirectToAction(nameof(Index));
            }
        }
    }
}
