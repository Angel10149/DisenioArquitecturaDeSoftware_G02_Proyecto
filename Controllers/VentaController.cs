using AppWeb.Models;
using AppWeb.Services;
using AppWeb.Validations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AppWeb.Controllers
{
    [Authorize(Roles = "Administrador,Vendedor,Socio")]
    public class VentaController : Controller
    {
        private readonly IVentaService _ventaService;

        public VentaController(IVentaService ventaService)
        {
            _ventaService = ventaService;
        }

        private async Task CargarDatosCrearAsync(int? idCotizacion)
        {
            ViewBag.Clientes = await _ventaService.ListarClientesActivosAsync();
            ViewBag.Productos = await _ventaService.ListarProductosActivosAsync();
            ViewBag.CotizacionesAprobadas = await _ventaService.ListarCotizacionesAprobadasAsync();
            ViewBag.IdCotizacionSeleccionada = idCotizacion;

            if (idCotizacion.HasValue && idCotizacion.Value > 0)
            {
                ViewBag.CotizacionSeleccionada = await _ventaService.ObtenerCotizacionAprobadaConDetalleAsync(idCotizacion.Value);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? buscar, string? estado)
        {
            ViewBag.Buscar = buscar;
            ViewBag.Estado = estado;

            var ventas = await _ventaService.ListarAsync(buscar, estado);
            return View(ventas);
        }

        [HttpGet]
        [Authorize(Roles = "Administrador,Vendedor")]
        public async Task<IActionResult> Crear(int? idCotizacion)
        {
            await CargarDatosCrearAsync(idCotizacion);
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,Vendedor")]
        public async Task<IActionResult> Crear(
            int idCliente,
            int? idCotizacion,
            bool aplicarIgv,
            List<int> idProductos,
            List<int> cantidades,
            List<decimal> preciosUnitarios,
            List<decimal> descuentos)
        {
            try
            {
                await CargarDatosCrearAsync(idCotizacion);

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

                // Un valor que no es true/false en "Aplicar IGV" se trataba como false sin avisar
                if (ModelState.TryGetValue(nameof(aplicarIgv), out var estadoIgv) && estadoIgv.Errors.Count > 0)
                {
                    ViewData["Error"] = "El valor de 'Aplicar IGV' no es válido.";
                    return View();
                }

                // Si las listas no tienen el mismo tamaño, alguna fila llegó incompleta: antes se descartaba sin avisar
                if (!ValidationHelper.ListasAlineadas(idProductos, cantidades, preciosUnitarios, descuentos))
                {
                    ViewData["Error"] = "Los datos del detalle llegaron incompletos: cada fila debe tener producto, cantidad y precio. Vuelva a cargar el formulario.";
                    return View();
                }

                var detalles = new List<DetalleVenta>();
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
                            if (cant > 0)
                            {
                                ViewData["Error"] = $"Debe seleccionar un producto válido en la fila #{i + 1}.";
                                return View();
                            }
                            continue;
                        }

                        if (cant <= 0)
                        {
                            ViewData["Error"] = $"La cantidad para el producto seleccionado debe ser mayor a 0.";
                            return View();
                        }
                        if (cant > LimitesNegocio.CantidadMaximaPorLinea)
                        {
                            ViewData["Error"] = $"La cantidad de cada producto no puede superar las {LimitesNegocio.CantidadMaximaPorLinea:N0} unidades.";
                            return View();
                        }
                        if (precio < 0 || desc < 0)
                        {
                            ViewData["Error"] = $"El precio unitario y el descuento no pueden ser negativos.";
                            return View();
                        }
                        if (!ValidationHelper.TieneMaximoDecimales(desc))
                        {
                            ViewData["Error"] = "El descuento admite como máximo 2 decimales.";
                            return View();
                        }

                        decimal bruto = cant * precio;

                        if (desc > bruto)
                        {
                            ViewData["Error"] = $"El descuento no puede ser mayor al subtotal del producto ";
                            return View();
                        }
                        detalles.Add(new DetalleVenta
                        {
                            idproducto = idProd,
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

                var resultado = await _ventaService.CrearVentaAsync(idCliente, idUsuario, idCotizacion, aplicarIgv, detalles);
                if (!resultado.Ok)
                {
                    ViewData["Error"] = resultado.Error;
                    return View();
                }

                TempData["Mensaje"] = $"Venta #{resultado.IdVenta} registrada correctamente. Stock actualizado.";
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
            var venta = await _ventaService.ObtenerPorIdAsync(id);
            if (venta == null)
            {
                TempData["Error"] = "Venta no encontrada.";
                return RedirectToAction(nameof(Index));
            }

            return View(venta);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,Vendedor")]
        public async Task<IActionResult> Anular(int id)
        {
            try
            {
                var resultado = await _ventaService.AnularVentaAsync(id);
                if (!resultado.Ok)
                {
                    TempData["Error"] = resultado.Error;
                }
                else
                {
                    TempData["Mensaje"] = $"Venta #{resultado.IdVenta} anulada y stock restaurado.";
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
