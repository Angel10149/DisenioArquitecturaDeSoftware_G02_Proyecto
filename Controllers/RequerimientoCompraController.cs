using AppWeb.Models;
using AppWeb.Services;
using AppWeb.Validations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AppWeb.Controllers
{
    [Authorize(Roles = "Administrador,Encargado de Inventario,Encargado de Compras,Socio")]
    public class RequerimientoCompraController : Controller
    {
        private readonly ICompraService _compraService;

        public RequerimientoCompraController(ICompraService compraService)
        {
            _compraService = compraService;
        }

        private async Task CargarProductosAsync()
        {
            ViewBag.Productos = await _compraService.ListarProductosActivosAsync();
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? buscar, string? estado)
        {
            ViewBag.Buscar = buscar;
            ViewBag.Estado = estado;

            var requerimientos = await _compraService.ListarRequerimientosFiltradosAsync(buscar, estado);
            return View(requerimientos);
        }

        [HttpGet]
        [Authorize(Roles = "Administrador,Encargado de Inventario,Encargado de Compras")]
        public async Task<IActionResult> Crear(int? idProducto)
        {
            await CargarProductosAsync();

            var modelo = new RequerimientoCompra
            {
                idProducto = idProducto ?? 0,
                fechaRequerida = ValidationHelper.HoyPeru().AddDays(3),
                prioridad = "Media",
                estado = "Pendiente",
                cantidadRequerida = 1
            };

            if (idProducto.HasValue && idProducto.Value > 0)
            {
                var prod = await _compraService.ObtenerProductoPorIdAsync(idProducto.Value);
                if (prod != null)
                {
                    int sugerida = Math.Max(1, (prod.stockMinimo * 2) - prod.stockActual);
                    modelo.cantidadSugerida = sugerida;
                    modelo.cantidadRequerida = sugerida;
                }
            }

            return View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,Encargado de Inventario,Encargado de Compras")]
        public async Task<IActionResult> Crear(RequerimientoCompra requerimiento)
        {
            try
            {
                await CargarProductosAsync();

                var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!int.TryParse(userIdStr, out int idUsuario))
                {
                    return RedirectToAction("Login", "Usuario");
                }

                if (!ModelState.IsValid)
                {
                    return View(requerimiento);
                }

                var producto = await _compraService.ObtenerProductoPorIdAsync(requerimiento.idProducto);
                if (producto == null || !producto.estado)
                {
                    ModelState.AddModelError(nameof(requerimiento.idProducto), "El producto seleccionado no existe o está inactivo.");
                    return View(requerimiento);
                }

                if (requerimiento.fechaRequerida < ValidationHelper.HoyPeru())
                {
                    ModelState.AddModelError(nameof(requerimiento.fechaRequerida), "La fecha requerida no puede ser anterior a la fecha actual.");
                    return View(requerimiento);
                }

                // No se confía en la cantidad sugerida del formulario: se recalcula con el stock actual.
                // Si se aceptara la del cliente, bastaría enviar 99 999 para saltarse la regla de "x5 exige motivo".
                requerimiento.cantidadSugerida = _compraService.CalcularCantidadSugerida(producto);

                if (await _compraService.ExisteRequerimientoAbiertoAsync(producto.idProducto))
                {
                    ModelState.AddModelError(nameof(requerimiento.idProducto), $"Ya existe un requerimiento pendiente o aprobado para '{producto.nombre}'. Atiéndalo o recházelo antes de crear otro.");
                    return View(requerimiento);
                }

                if (requerimiento.cantidadRequerida > requerimiento.cantidadSugerida * 5)
                {
                    bool motivoValido = !string.IsNullOrWhiteSpace(requerimiento.motivo)
                        && ValidationHelper.EsTextoSignificativo(requerimiento.motivo, minLongitud: 10, minLetras: 6);
                    if (!motivoValido)
                    {
                        ModelState.AddModelError(nameof(requerimiento.cantidadRequerida),
                            $"La cantidad requerida ({requerimiento.cantidadRequerida}) supera ampliamente la sugerida ({requerimiento.cantidadSugerida}). Ingrese un motivo justificativo válido (mínimo 10 caracteres).");
                        return View(requerimiento);
                    }
                }

                requerimiento.idUsuario = idUsuario;
                requerimiento.estado = "Pendiente";
                requerimiento.fechaCreacion = ValidationHelper.AhoraPeru();
                requerimiento.motivo = requerimiento.motivo?.Trim() ?? string.Empty;

                await _compraService.CrearRequerimientoAsync(requerimiento);

                TempData["Mensaje"] = $"Requerimiento #{requerimiento.idRequerimiento} para '{producto.nombre}' registrado correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, DbExceptionHelper.Traducir(ex));
                return View(requerimiento);
            }
        }

        [HttpGet]
        [Authorize(Roles = "Administrador,Encargado de Inventario,Encargado de Compras")]
        public async Task<IActionResult> Editar(int id)
        {
            var requerimiento = await _compraService.ObtenerRequerimientoPorIdAsync(id);
            if (requerimiento == null)
            {
                TempData["Error"] = "Requerimiento no encontrado.";
                return RedirectToAction(nameof(Index));
            }

            if (requerimiento.estado != "Pendiente")
            {
                TempData["Error"] = "Solo se pueden editar requerimientos en estado Pendiente.";
                return RedirectToAction(nameof(Index));
            }

            await CargarProductosAsync();
            return View(requerimiento);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,Encargado de Inventario,Encargado de Compras")]
        public async Task<IActionResult> Editar(int id, RequerimientoCompra requerimiento)
        {
            try
            {
                if (id != requerimiento.idRequerimiento)
                {
                    return BadRequest();
                }

                await CargarProductosAsync();

                if (!ModelState.IsValid)
                {
                    return View(requerimiento);
                }

                var resultado = await _compraService.ActualizarRequerimientoAsync(id, requerimiento);
                if (!resultado.Ok)
                {
                    TempData["Error"] = resultado.Error;
                    return RedirectToAction(nameof(Index));
                }

                TempData["Mensaje"] = $"Requerimiento #{id} actualizado correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, DbExceptionHelper.Traducir(ex));
                return View(requerimiento);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,Encargado de Inventario,Encargado de Compras")]
        public async Task<IActionResult> CambiarEstado(int id, string nuevoEstado)
        {
            try
            {
                var resultado = await _compraService.CambiarEstadoRequerimientoAsync(id, nuevoEstado);
                if (!resultado.Ok)
                {
                    TempData["Error"] = resultado.Error;
                }
                else
                {
                    TempData["Mensaje"] = $"Requerimiento #{id} actualizado a estado '{nuevoEstado}'.";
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
