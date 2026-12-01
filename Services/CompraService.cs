using AppWeb.Data;
using AppWeb.Models;
using AppWeb.Repositories;
using AppWeb.Validations;
using Microsoft.EntityFrameworkCore;

namespace AppWeb.Services
{
    public class CompraService : ICompraService
    {
        private readonly IRepository<Proveedor> _proveedorRepo;
        private readonly IRepository<RequerimientoCompra> _requerimientoRepo;
        private readonly IRepository<OrdenCompra> _ordenRepo;
        private readonly IRepository<IngresoMercaderia> _ingresoRepo;
        private readonly IRepository<Producto> _productoRepo;
        private readonly IRepository<Stock> _stockRepo;
        private readonly AppDbContext _context;

        public CompraService(
            IRepository<Proveedor> proveedorRepo,
            IRepository<RequerimientoCompra> requerimientoRepo,
            IRepository<OrdenCompra> ordenRepo,
            IRepository<IngresoMercaderia> ingresoRepo,
            IRepository<Producto> productoRepo,
            IRepository<Stock> stockRepo,
            AppDbContext context)
        {
            _proveedorRepo = proveedorRepo;
            _requerimientoRepo = requerimientoRepo;
            _ordenRepo = ordenRepo;
            _ingresoRepo = ingresoRepo;
            _productoRepo = productoRepo;
            _stockRepo = stockRepo;
            _context = context;
        }

        public async Task<IEnumerable<Proveedor>> ListarProveedoresActivosAsync()
        {
            return await _proveedorRepo.Query()
                .Where(p => p.estado)
                .OrderBy(p => p.razonSocial)
                .ToListAsync();
        }

        public async Task<IEnumerable<RequerimientoCompra>> ListarRequerimientosAsync()
        {
            return await _requerimientoRepo.Query()
                .Include(r => r.producto)
                .Include(r => r.usuario)
                .OrderByDescending(r => r.idRequerimiento)
                .ToListAsync();
        }

        public async Task<IEnumerable<OrdenCompra>> ListarOrdenesCompraAsync()
        {
            return await _ordenRepo.Query()
                .Include(o => o.proveedor)
                .Include(o => o.usuario)
                .OrderByDescending(o => o.idOrdenCompra)
                .ToListAsync();
        }

        public async Task<IEnumerable<IngresoMercaderia>> ListarIngresosAsync()
        {
            return await _ingresoRepo.Query()
                .Include(i => i.ordenCompra)
                    .ThenInclude(o => o!.proveedor)
                .OrderByDescending(i => i.idIngresoMercaderia)
                .ToListAsync();
        }

        public async Task<IEnumerable<Proveedor>> ListarProveedoresAsync(string? buscar)
        {
            var query = _proveedorRepo.Query().AsNoTracking().Include(p => p.OrdenesCompra).AsQueryable();
            if (!string.IsNullOrWhiteSpace(buscar))
            {
                string filtro = ValidationHelper.NormalizarBusqueda(buscar);
                query = query.Where(p =>
                    p.ruc.Contains(filtro) ||
                    p.razonSocial.Contains(filtro) ||
                    p.contacto.Contains(filtro) ||
                    p.email.Contains(filtro));
            }
            return await query.OrderByDescending(p => p.idProveedor).ToListAsync();
        }

        public async Task<Proveedor?> ObtenerProveedorPorIdAsync(int id) => await _proveedorRepo.GetByIdAsync(id);

        public async Task<bool> ExisteRucProveedorAsync(string ruc, int? excluirId = null)
        {
            string norm = ruc.Trim();
            return await _proveedorRepo.Query()
                .AnyAsync(p => p.ruc == norm && (!excluirId.HasValue || p.idProveedor != excluirId.Value));
        }

        public async Task CrearProveedorAsync(Proveedor proveedor)
        {
            proveedor.ruc = proveedor.ruc.Trim();
            proveedor.razonSocial = proveedor.razonSocial.Trim();
            proveedor.contacto = proveedor.contacto.Trim();
            proveedor.telefono = proveedor.telefono.Trim();
            proveedor.direccion = proveedor.direccion.Trim();
            proveedor.email = proveedor.email.Trim();
            proveedor.estado = true;
            await _proveedorRepo.AddAsync(proveedor);
            await _proveedorRepo.SaveChangesAsync();
        }

        public async Task<bool> ActualizarProveedorAsync(int id, Proveedor proveedor)
        {
            var proveedorDb = await _proveedorRepo.GetByIdAsync(id);
            if (proveedorDb == null) return false;

            proveedorDb.ruc = proveedor.ruc.Trim();
            proveedorDb.razonSocial = proveedor.razonSocial.Trim();
            proveedorDb.contacto = proveedor.contacto.Trim();
            proveedorDb.telefono = proveedor.telefono.Trim();
            proveedorDb.direccion = proveedor.direccion.Trim();
            proveedorDb.email = proveedor.email.Trim();
            _proveedorRepo.Update(proveedorDb);
            await _proveedorRepo.SaveChangesAsync();
            return true;
        }

        public async Task<Proveedor?> CambiarEstadoProveedorAsync(int id)
        {
            var proveedor = await _proveedorRepo.GetByIdAsync(id);
            if (proveedor == null) return null;

            proveedor.estado = !proveedor.estado;
            _proveedorRepo.Update(proveedor);
            await _proveedorRepo.SaveChangesAsync();
            return proveedor;
        }

        public async Task<IEnumerable<Producto>> ListarProductosActivosAsync()
        {
            return await _productoRepo.Query()
                .Where(p => p.estado)
                .OrderBy(p => p.nombre)
                .ToListAsync();
        }

        public async Task<Producto?> ObtenerProductoPorIdAsync(int id) => await _productoRepo.GetByIdAsync(id);

        public async Task<IEnumerable<RequerimientoCompra>> ListarRequerimientosFiltradosAsync(string? buscar, string? estado)
        {
            var query = _requerimientoRepo.Query()
                .Include(r => r.producto)
                .Include(r => r.usuario)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(estado))
            {
                query = query.Where(r => r.estado == estado);
            }

            if (!string.IsNullOrWhiteSpace(buscar))
            {
                string filtro = ValidationHelper.NormalizarBusqueda(buscar);
                query = query.Where(r =>
                    r.producto!.nombre.Contains(filtro) ||
                    (r.motivo != null && r.motivo.Contains(filtro)) ||
                    r.usuario!.nombreUsuario.Contains(filtro));
            }

            return await query.OrderByDescending(r => r.idRequerimiento).ToListAsync();
        }

        public async Task<RequerimientoCompra?> ObtenerRequerimientoPorIdAsync(int id) =>
            await _requerimientoRepo.GetByIdAsync(id);

        /// <summary>
        /// Cantidad sugerida para reponer un producto: el doble del stock mínimo menos lo que hay, como mínimo 1.
        /// Es la misma fórmula que muestra el formulario al crear el requerimiento.
        /// </summary>
        public int CalcularCantidadSugerida(Producto producto) =>
            Math.Max(1, (producto.stockMinimo * 2) - producto.stockActual);

        /// <summary>
        /// Indica si el producto ya tiene un requerimiento "Pendiente" o "Aprobado" (sin atender),
        /// para no generar pedidos duplicados del mismo producto.
        /// </summary>
        public async Task<bool> ExisteRequerimientoAbiertoAsync(int idProducto, int? excluirId = null)
        {
            return await _requerimientoRepo.Query().AnyAsync(r =>
                r.idProducto == idProducto
                && (r.estado == "Pendiente" || r.estado == "Aprobado")
                && (!excluirId.HasValue || r.idRequerimiento != excluirId.Value));
        }

        public async Task CrearRequerimientoAsync(RequerimientoCompra requerimiento)
        {
            await _requerimientoRepo.AddAsync(requerimiento);
            await _requerimientoRepo.SaveChangesAsync();
        }

        public async Task<(bool Ok, string? Error)> ActualizarRequerimientoAsync(int id, RequerimientoCompra requerimiento)
        {
            var reqDb = await _requerimientoRepo.GetByIdAsync(id);
            if (reqDb == null) return (false, "Requerimiento no encontrado.");
            if (reqDb.estado != "Pendiente") return (false, "Solo se pueden editar requerimientos en estado Pendiente.");

            var producto = await _productoRepo.GetByIdAsync(requerimiento.idProducto);
            if (producto == null || !producto.estado)
                return (false, "El producto seleccionado no existe o está inactivo.");

            if (requerimiento.cantidadRequerida <= 0)
                return (false, "La cantidad requerida debe ser mayor a 0.");

            if (requerimiento.fechaRequerida != reqDb.fechaRequerida && requerimiento.fechaRequerida < ValidationHelper.HoyPeru())
                return (false, "La fecha requerida no puede ser anterior a la fecha actual.");

            if (requerimiento.cantidadRequerida > LimitesNegocio.CantidadMaximaPorLinea)
                return (false, $"La cantidad requerida no puede superar las {LimitesNegocio.CantidadMaximaPorLinea} unidades.");

            if (await ExisteRequerimientoAbiertoAsync(requerimiento.idProducto, id))
                return (false, "Ya existe otro requerimiento pendiente o aprobado para este producto.");

            // La cantidad sugerida se recalcula con el stock actual; no se acepta la que envía el formulario
            int sugerida = CalcularCantidadSugerida(producto);
            if (requerimiento.cantidadRequerida > sugerida * 5
                && !(!string.IsNullOrWhiteSpace(requerimiento.motivo)
                     && ValidationHelper.EsTextoSignificativo(requerimiento.motivo, minLongitud: 10, minLetras: 6)))
                return (false, $"La cantidad requerida ({requerimiento.cantidadRequerida}) supera ampliamente la sugerida ({sugerida}). Ingrese un motivo justificativo válido (mínimo 10 caracteres).");

            reqDb.idProducto = requerimiento.idProducto;
            reqDb.cantidadSugerida = sugerida;
            reqDb.cantidadRequerida = requerimiento.cantidadRequerida;
            reqDb.fechaRequerida = requerimiento.fechaRequerida;
            reqDb.prioridad = requerimiento.prioridad;
            reqDb.motivo = requerimiento.motivo?.Trim() ?? string.Empty;

            _requerimientoRepo.Update(reqDb);
            await _requerimientoRepo.SaveChangesAsync();
            return (true, null);
        }

        public async Task<(bool Ok, string? Error)> CambiarEstadoRequerimientoAsync(int id, string nuevoEstado)
        {
            if (nuevoEstado != "Aprobado" && nuevoEstado != "Rechazado")
                return (false, "Transición no permitida. Solo se puede aprobar o rechazar manualmente un requerimiento pendiente.");

            var reqDb = await _requerimientoRepo.GetByIdAsync(id);
            if (reqDb == null) return (false, "Requerimiento no encontrado.");

            if (reqDb.estado != "Pendiente")
                return (false, $"No se puede cambiar el estado del requerimiento #{reqDb.idRequerimiento} porque ya se encuentra en estado '{reqDb.estado}'.");

            reqDb.estado = nuevoEstado;
            _requerimientoRepo.Update(reqDb);
            await _requerimientoRepo.SaveChangesAsync();
            return (true, null);
        }

        public async Task<IEnumerable<RequerimientoCompra>> ListarRequerimientosAprobadosAsync()
        {
            return await _requerimientoRepo.Query()
                .Include(r => r.producto)
                .Where(r => r.estado == "Aprobado")
                .OrderByDescending(r => r.idRequerimiento)
                .ToListAsync();
        }

        public async Task<RequerimientoCompra?> ObtenerRequerimientoConProductoAsync(int idRequerimiento)
        {
            return await _requerimientoRepo.Query()
                .Include(r => r.producto)
                .FirstOrDefaultAsync(r => r.idRequerimiento == idRequerimiento);
        }

        public async Task<IEnumerable<OrdenCompra>> ListarOrdenesCompraFiltradasAsync(string? buscar, string? estado)
        {
            var query = _ordenRepo.Query()
                .Include(o => o.proveedor)
                .Include(o => o.usuario)
                .Include(o => o.requerimiento)
                    .ThenInclude(r => r!.producto)
                .Include(o => o.DetalleOrdenCompras)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(estado))
            {
                query = query.Where(o => o.estado == estado);
            }

            if (!string.IsNullOrWhiteSpace(buscar))
            {
                string filtro = ValidationHelper.NormalizarBusqueda(buscar);
                query = query.Where(o =>
                    o.proveedor!.razonSocial.Contains(filtro) ||
                    o.usuario!.nombreUsuario.Contains(filtro) ||
                    o.idOrdenCompra.ToString() == filtro);
            }

            return await query.OrderByDescending(o => o.idOrdenCompra).ToListAsync();
        }

        public async Task<OrdenCompra?> ObtenerOrdenCompraDetalleAsync(int id)
        {
            return await _ordenRepo.Query()
                .Include(o => o.proveedor)
                .Include(o => o.usuario)
                .Include(o => o.requerimiento)
                    .ThenInclude(r => r!.producto)
                .Include(o => o.DetalleOrdenCompras)
                    .ThenInclude(d => d.producto)
                .Include(o => o.IngresosMercaderia)
                .FirstOrDefaultAsync(o => o.idOrdenCompra == id);
        }

        public async Task<(bool Ok, string? Error, OrdenCompra? Orden)> CrearOrdenCompraAsync(int idProveedor, int idRequerimiento, int idUsuario, List<DetalleOrdenCompra> detalles)
        {
            if (detalles == null || detalles.Count == 0)
                return (false, "Debe agregar al menos un producto a la orden de compra.", null);

            if (detalles.Any(d => d.idProducto <= 0))
                return (false, "Todos los ítems deben tener un producto válido seleccionado.", null);

            if (detalles.GroupBy(d => d.idProducto).Any(g => g.Count() > 1))
                return (false, "No se permiten productos duplicados en la misma orden de compra.", null);

            var proveedor = await _proveedorRepo.GetByIdAsync(idProveedor);
            if (proveedor == null || !proveedor.estado)
                return (false, "El proveedor seleccionado no existe o está inactivo.", null);

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var req = await _requerimientoRepo.GetByIdAsync(idRequerimiento);
                if (req == null)
                {
                    await transaction.RollbackAsync();
                    return (false, "El requerimiento de compra seleccionado no existe.", null);
                }
                if (req.estado != "Aprobado")
                {
                    await transaction.RollbackAsync();
                    return (false, $"El requerimiento #{req.idRequerimiento} debe estar en estado 'Aprobado' (estado actual: '{req.estado}').", null);
                }

                int cantidadMaxima = Math.Min(req.cantidadRequerida, LimitesNegocio.CantidadMaximaPorLinea);
                int cantidadAcumulada = 0;

                foreach (var det in detalles)
                {
                    if (det.cantidad <= 0)
                    {
                        await transaction.RollbackAsync();
                        return (false, "La cantidad de cada producto debe ser mayor a 0.", null);
                    }

                    // La orden atiende un requerimiento concreto: solo puede llevar su producto
                    if (det.idProducto != req.idProducto)
                    {
                        await transaction.RollbackAsync();
                        return (false, $"La orden de compra solo puede incluir el producto del requerimiento #{req.idRequerimiento}.", null);
                    }

                    // No se compra más de lo que se pidió en el requerimiento (acumulando filas repetidas del mismo producto)
                    cantidadAcumulada += det.cantidad;
                    if (cantidadAcumulada > cantidadMaxima)
                    {
                        await transaction.RollbackAsync();
                        return (false, $"La cantidad total ({cantidadAcumulada}) no puede superar la cantidad requerida en el requerimiento #{req.idRequerimiento} ({req.cantidadRequerida}).", null);
                    }
                    if (det.precioUnitario < 0)
                    {
                        await transaction.RollbackAsync();
                        return (false, "El precio unitario no puede ser negativo.", null);
                    }

                    var producto = await _productoRepo.GetByIdAsync(det.idProducto);
                    if (producto == null || !producto.estado)
                    {
                        await transaction.RollbackAsync();
                        return (false, "Uno de los productos seleccionados no existe o está inactivo.", null);
                    }

                    // Regla 5.5: El precio unitario en la orden de compra no puede modificarse manualmente; se toma del costo del producto en BD
                    det.precioUnitario = producto.precioCosto;
                    det.subtotal = Math.Round(det.cantidad * det.precioUnitario, 2);
                }

                var orden = new OrdenCompra
                {
                    fechaCompra = ValidationHelper.AhoraPeru(),
                    estado = "Pendiente",
                    idProveedor = idProveedor,
                    idRequerimiento = idRequerimiento,
                    idUsuario = idUsuario,
                    total = Math.Round(detalles.Sum(d => d.subtotal), 2),
                    DetalleOrdenCompras = detalles
                };

                await _ordenRepo.AddAsync(orden);

                req.estado = "Atendido";
                _requerimientoRepo.Update(req);

                await _ordenRepo.SaveChangesAsync();
                await transaction.CommitAsync();
                return (true, null, orden);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return (false, DbExceptionHelper.Traducir(ex), null);
            }
        }

        public async Task<(bool Ok, string? Error)> CambiarEstadoOrdenCompraAsync(int id, string nuevoEstado)
        {
            if (nuevoEstado == "Recibida")
                return (false, "El estado 'Recibida' solo puede asignarse automáticamente al registrar un ingreso de mercadería.");

            if (nuevoEstado != "Emitida" && nuevoEstado != "Anulada")
                return (false, "Estado no válido. Solo se puede emitir o anular una orden de compra.");

            var orden = await _ordenRepo.GetByIdAsync(id);
            if (orden == null) return (false, "Orden de compra no encontrada.");

            if (orden.estado == "Recibida" || orden.estado == "Anulada")
                return (false, $"La orden de compra #{orden.idOrdenCompra} se encuentra en estado '{orden.estado}' y no puede modificarse.");

            if (orden.estado == "Emitida" && nuevoEstado == "Emitida")
                return (false, $"La orden de compra #{orden.idOrdenCompra} ya se encuentra emitida.");

            // Con una entrega parcial ya registrada, anular dejaría stock ingresado sin orden válida
            if (nuevoEstado == "Anulada" && await _ingresoRepo.Query().AnyAsync(i => i.idOrdenCompra == orden.idOrdenCompra))
                return (false, $"La orden de compra #{orden.idOrdenCompra} ya tiene mercadería ingresada y no puede anularse.");

            orden.estado = nuevoEstado;
            _ordenRepo.Update(orden);
            await _ordenRepo.SaveChangesAsync();
            return (true, null);
        }

        public async Task<IEnumerable<OrdenCompra>> ListarOrdenesPendientesOEmailAsync()
        {
            return await _ordenRepo.Query()
                .Include(o => o.proveedor)
                .Where(o => o.estado == "Pendiente" || o.estado == "Emitida")
                .OrderByDescending(o => o.idOrdenCompra)
                .ToListAsync();
        }

        public async Task<OrdenCompra?> ObtenerOrdenParaIngresoAsync(int idOrdenCompra)
        {
            return await _ordenRepo.Query()
                .Include(o => o.proveedor)
                .Include(o => o.DetalleOrdenCompras)
                    .ThenInclude(d => d.producto)
                .FirstOrDefaultAsync(o => o.idOrdenCompra == idOrdenCompra);
        }

        public async Task<IEnumerable<IngresoMercaderia>> ListarIngresosFiltradosAsync(string? buscar, string? estado)
        {
            var query = _ingresoRepo.Query()
                .Include(i => i.ordenCompra)
                .Include(i => i.proveedor)
                .Include(i => i.DetalleIngresos)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(estado))
            {
                query = query.Where(i => i.estado == estado);
            }

            if (!string.IsNullOrWhiteSpace(buscar))
            {
                string filtro = ValidationHelper.NormalizarBusqueda(buscar);
                query = query.Where(i =>
                    i.proveedor!.razonSocial.Contains(filtro) ||
                    i.observaciones.Contains(filtro) ||
                    i.idOrdenCompra.ToString() == filtro ||
                    i.idIngresoMercaderia.ToString() == filtro);
            }

            return await query.OrderByDescending(i => i.idIngresoMercaderia).ToListAsync();
        }

        public async Task<IngresoMercaderia?> ObtenerIngresoDetalleAsync(int id)
        {
            return await _ingresoRepo.Query()
                .Include(i => i.ordenCompra)
                .Include(i => i.proveedor)
                .Include(i => i.DetalleIngresos)
                    .ThenInclude(d => d.producto)
                .FirstOrDefaultAsync(i => i.idIngresoMercaderia == id);
        }

        public async Task<(bool Ok, string? Error, int? IdIngreso)> RegistrarIngresoAsync(OrdenCompra orden, string? observaciones, List<DetalleIngreso> detalles)
        {
            if (orden == null)
                return (false, "La orden de compra es obligatoria.", null);

            var obs = observaciones?.Trim() ?? string.Empty;
            if (obs.Length > 255)
                return (false, "Las observaciones no pueden exceder los 255 caracteres.", null);

            if (detalles == null || detalles.Count == 0)
                return (false, "Debe ingresar al menos un detalle de mercadería.", null);

            if (detalles.Any(d => d.idProducto <= 0))
                return (false, "Todos los ítems deben corresponder a un producto válido.", null);

            if (detalles.GroupBy(d => d.idProducto).Any(g => g.Count() > 1))
                return (false, "No se permiten productos duplicados en el mismo ingreso de mercadería.", null);

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var ordenDb = await _ordenRepo.Query()
                    .Include(o => o.DetalleOrdenCompras)
                    .FirstOrDefaultAsync(o => o.idOrdenCompra == orden.idOrdenCompra);

                if (ordenDb == null)
                {
                    await transaction.RollbackAsync();
                    return (false, "La orden de compra seleccionada no existe.", null);
                }

                if (ordenDb.estado != "Pendiente" && ordenDb.estado != "Emitida")
                {
                    await transaction.RollbackAsync();
                    return (false, $"La orden #{ordenDb.idOrdenCompra} no puede recibir mercadería en estado '{ordenDb.estado}'.", null);
                }

                var ordenadosPorProducto = ordenDb.DetalleOrdenCompras
                    .GroupBy(d => d.idProducto)
                    .ToDictionary(g => g.Key, g => g.Sum(x => x.cantidad));

                // Lo que ya se recibió o rechazó en ingresos anteriores de esta misma orden (entregas parciales)
                var yaIngresadoPorProducto = await _ingresoRepo.Query()
                    .Where(i => i.idOrdenCompra == ordenDb.idOrdenCompra)
                    .SelectMany(i => i.DetalleIngresos)
                    .GroupBy(d => d.idProducto)
                    .Select(g => new { idProducto = g.Key, total = g.Sum(x => x.cantidadRecibida + x.cantidadRechazada) })
                    .ToDictionaryAsync(x => x.idProducto, x => x.total);

                var ahora = ValidationHelper.AhoraPeru();
                var acumuladoEnEsteIngreso = new Dictionary<int, int>();
                foreach (var det in detalles)
                {
                    if (!ordenadosPorProducto.TryGetValue(det.idProducto, out int cantidadOrdenada))
                    {
                        await transaction.RollbackAsync();
                        return (false, $"El producto #{det.idProducto} no pertenece a la orden de compra #{ordenDb.idOrdenCompra}.", null);
                    }

                    if (det.cantidadRecibida < 0 || det.cantidadRechazada < 0 || det.costoUnitario < 0)
                    {
                        await transaction.RollbackAsync();
                        return (false, "Las cantidades recibidas, rechazadas y el costo unitario no pueden ser negativos.", null);
                    }

                    // El costo se copia al producto (precioCosto), así que no puede ser 0 ni absurdo
                    if (det.costoUnitario < (decimal)LimitesNegocio.PrecioMinimo || det.costoUnitario > (decimal)LimitesNegocio.PrecioMaximo)
                    {
                        await transaction.RollbackAsync();
                        return (false, $"El costo unitario debe estar entre S/ {LimitesNegocio.PrecioMinimo:N2} y S/ {LimitesNegocio.PrecioMaximo:N2}.", null);
                    }

                    if (!ValidationHelper.TieneMaximoDecimales(det.costoUnitario))
                    {
                        await transaction.RollbackAsync();
                        return (false, "El costo unitario admite como máximo 2 decimales.", null);
                    }

                    int totalLinea = det.cantidadRecibida + det.cantidadRechazada;
                    if (totalLinea <= 0)
                    {
                        await transaction.RollbackAsync();
                        return (false, "Cada detalle debe registrar al menos una cantidad recibida o rechazada mayor a 0.", null);
                    }

                    int yaIngresado = yaIngresadoPorProducto.GetValueOrDefault(det.idProducto)
                        + acumuladoEnEsteIngreso.GetValueOrDefault(det.idProducto);
                    int pendiente = cantidadOrdenada - yaIngresado;
                    if (totalLinea > pendiente)
                    {
                        await transaction.RollbackAsync();
                        return (false, $"La suma de cantidad recibida y rechazada ({totalLinea}) supera lo pendiente por recibir ({pendiente} de {cantidadOrdenada}) para el producto #{det.idProducto}.", null);
                    }

                    acumuladoEnEsteIngreso[det.idProducto] = acumuladoEnEsteIngreso.GetValueOrDefault(det.idProducto) + totalLinea;

                    var producto = await _productoRepo.GetByIdAsync(det.idProducto);
                    if (producto == null)
                    {
                        await transaction.RollbackAsync();
                        return (false, $"El producto #{det.idProducto} no existe en el catálogo.", null);
                    }

                    det.subtotal = Math.Round(det.cantidadRecibida * det.costoUnitario, 2);

                    if (det.cantidadRecibida > 0)
                    {
                        producto.stockActual += det.cantidadRecibida;
                        if (det.costoUnitario > 0)
                        {
                            producto.precioCosto = det.costoUnitario;
                        }
                        _productoRepo.Update(producto);

                        await _stockRepo.AddAsync(new Stock
                        {
                            idProducto = producto.idProducto,
                            cantidad = producto.stockActual,
                            fecha_actualizacion = ahora
                        });
                    }
                }

                var ingreso = new IngresoMercaderia
                {
                    fechaIngreso = ahora,
                    estado = "Registrado",
                    observaciones = obs,
                    idOrdenCompra = ordenDb.idOrdenCompra,
                    idProveedor = ordenDb.idProveedor,
                    DetalleIngresos = detalles
                };

                await _ingresoRepo.AddAsync(ingreso);

                // Una entrega parcial deja la orden abierta para el siguiente ingreso;
                // solo pasa a "Recibida" cuando se completó todo lo ordenado de cada producto.
                bool ordenCompleta = ordenadosPorProducto.All(kvp =>
                    yaIngresadoPorProducto.GetValueOrDefault(kvp.Key)
                    + detalles.Where(d => d.idProducto == kvp.Key).Sum(d => d.cantidadRecibida + d.cantidadRechazada)
                    >= kvp.Value);
                if (ordenCompleta)
                {
                    ordenDb.estado = "Recibida";
                    _ordenRepo.Update(ordenDb);
                }

                await _ingresoRepo.SaveChangesAsync();
                await transaction.CommitAsync();

                return (true, null, ingreso.idIngresoMercaderia);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return (false, DbExceptionHelper.Traducir(ex), null);
            }
        }
    }
}
