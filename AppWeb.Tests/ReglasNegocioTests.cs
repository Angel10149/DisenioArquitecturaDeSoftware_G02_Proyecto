using AppWeb.Data;
using AppWeb.Models;
using AppWeb.Repositories;
using AppWeb.Services;
using AppWeb.Validations;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;

namespace AppWeb.Tests
{
    public class ReglasNegocioTests
    {
        private static (AppDbContext Context, SqliteConnection Connection) CrearBaseEnMemoria()
        {
            var connection = new SqliteConnection("DataSource=:memory:");
            connection.Open();

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connection)
                .Options;

            var context = new AppDbContext(options);
            context.Database.EnsureCreated();
            SembrarDatosBase(context);
            return (context, connection);
        }

        private static void SembrarDatosBase(AppDbContext context)
        {
            var rol = new Rol { nameRol = "Administrador", descripcion = "Admin", estado = true };
            context.Roles.Add(rol);
            context.SaveChanges();

            var usuario = new Usuario
            {
                nombreUsuario = "Luis Angel",
                password = "HashPassword123",
                correo = "admin@test.pe",
                telefono = "+51 956521578",
                estado = true,
                IDROL = rol.idRol
            };
            context.Usuarios.Add(usuario);

            var cliente = new Cliente
            {
                tipoDocumento = "DNI",
                numeroDocumento = "72345678",
                nombres = "Carlos Ruiz",
                razonSocial = "Constructora Ruiz S.A.C.",
                telefono = "+51 987654321",
                direccion = "Av. Principal 100",
                email = "carlos@ruiz.pe",
                estado = true
            };
            context.Clientes.Add(cliente);

            var categoria = new Categoria { nombre = "Ferretería", descripcion = "General", estado = true };
            var unidad = new UnidadMedida { nombre = "Unidad", abreviatura = "UNI", estado = true };
            context.Categorias.Add(categoria);
            context.UnidadesMedida.Add(unidad);
            context.SaveChanges();

            var producto = new Producto
            {
                codigoBarras = "PROD-001",
                nombre = "Martillo Acero",
                stockActual = 10,
                stockMinimo = 2,
                precioCosto = 20m,
                precioVenta = 50m,
                estado = true,
                idCategoria = categoria.idCategoria,
                idUnidadMedida = unidad.idUnidadMedida
            };
            context.Productos.Add(producto);

            context.ConfiguracionesEmpresa.Add(new ConfiguracionEmpresa
            {
                razonSocial = "Ferretería Demo S.A.C.",
                ruc = "20123456789",
                moneda = "PEN",
                igv = 18m,
                serieBoleta = "B001",
                serieFactura = "F001"
            });

            context.SaveChanges();
        }

        private static VentaService CrearVentaService(AppDbContext context) => new(
            new Repository<Venta>(context),
            new Repository<Cliente>(context),
            new Repository<Cotizacion>(context),
            new Repository<Producto>(context),
            new Repository<Stock>(context),
            new Repository<ConfiguracionEmpresa>(context),
            context);

        private static CajaService CrearCajaService(AppDbContext context) => new(
            new Repository<Pago>(context),
            new Repository<Venta>(context),
            new Repository<Comprobante>(context),
            new Repository<ConfiguracionEmpresa>(context),
            context);

        private static CompraService CrearCompraService(AppDbContext context) => new(
            new Repository<Proveedor>(context),
            new Repository<RequerimientoCompra>(context),
            new Repository<OrdenCompra>(context),
            new Repository<IngresoMercaderia>(context),
            new Repository<Producto>(context),
            new Repository<Stock>(context),
            context);

        private static ProductoService CrearProductoService(AppDbContext context) => new(
            new Repository<Producto>(context),
            new Repository<Categoria>(context),
            new Repository<UnidadMedida>(context),
            new Repository<Stock>(context));

        [Fact]
        public async Task CrearVenta_ConStockSuficiente_DescuentaStockYAplicaIgv()
        {
            var (context, connection) = CrearBaseEnMemoria();
            using (connection)
            using (context)
            {
                var service = CrearVentaService(context);
                var cliente = context.Clientes.First();
                var usuario = context.Usuarios.First();
                var producto = context.Productos.First();

                var detalles = new List<DetalleVenta>
                {
                    new() { idproducto = producto.idProducto, cantidad = 2, precioUnitario = 50m, descuento = 0m, subtotal = 100m }
                };

                var resultado = await service.CrearVentaAsync(cliente.idCliente, usuario.id, null, aplicarIgv: true, detalles);

                Assert.True(resultado.Ok);
                Assert.NotNull(resultado.IdVenta);

                var venta = await context.Ventas.FindAsync(resultado.IdVenta);
                Assert.NotNull(venta);
                Assert.Equal(118m, venta!.total);
                Assert.Equal("Pendiente", venta.estado);

                var productoActualizado = await context.Productos.FindAsync(producto.idProducto);
                Assert.Equal(8, productoActualizado!.stockActual);
            }
        }

        [Fact]
        public async Task CrearVenta_ConStockInsuficiente_FallaYNoDescuentaStock()
        {
            var (context, connection) = CrearBaseEnMemoria();
            using (connection)
            using (context)
            {
                var service = CrearVentaService(context);
                var cliente = context.Clientes.First();
                var usuario = context.Usuarios.First();
                var producto = context.Productos.First();

                var detalles = new List<DetalleVenta>
                {
                    new() { idproducto = producto.idProducto, cantidad = 50, precioUnitario = 50m, descuento = 0m, subtotal = 2500m }
                };

                var resultado = await service.CrearVentaAsync(cliente.idCliente, usuario.id, null, aplicarIgv: false, detalles);

                Assert.False(resultado.Ok);
                Assert.Equal(0, await context.Ventas.CountAsync());
                Assert.Equal(10, (await context.Productos.FindAsync(producto.idProducto))!.stockActual);
            }
        }

        [Fact]
        public async Task CrearVenta_ConCotizacionConvertida_EsRechazada()
        {
            var (context, connection) = CrearBaseEnMemoria();
            using (connection)
            using (context)
            {
                var service = CrearVentaService(context);
                var cliente = context.Clientes.First();
                var usuario = context.Usuarios.First();
                var producto = context.Productos.First();

                var cotizacion = new Cotizacion
                {
                    fechaEmision = DateTime.Now,
                    estado = "Convertida",
                    observaciones = "Ya usada",
                    total = 50m,
                    idCliente = cliente.idCliente,
                    idUsuario = usuario.id
                };
                context.Cotizaciones.Add(cotizacion);
                await context.SaveChangesAsync();

                var detalles = new List<DetalleVenta>
                {
                    new() { idproducto = producto.idProducto, cantidad = 1, precioUnitario = 50m, descuento = 0m, subtotal = 50m }
                };

                var resultado = await service.CrearVentaAsync(cliente.idCliente, usuario.id, cotizacion.idCotizacion, aplicarIgv: false, detalles);

                Assert.False(resultado.Ok);
                Assert.Contains("Convertida", resultado.Error);
                Assert.Equal(0, await context.Ventas.CountAsync());
            }
        }

        [Fact]
        public async Task RegistrarCobro_ValidaMetodoPagoYTipoComprobante_YGeneraCorrelativo()
        {
            var (context, connection) = CrearBaseEnMemoria();
            using (connection)
            using (context)
            {
                var ventaService = CrearVentaService(context);
                var cajaService = CrearCajaService(context);
                var cliente = context.Clientes.First();
                var usuario = context.Usuarios.First();
                var producto = context.Productos.First();

                var detalles = new List<DetalleVenta>
                {
                    new() { idproducto = producto.idProducto, cantidad = 1, precioUnitario = 50m, descuento = 0m, subtotal = 50m }
                };
                var ventaRes = await ventaService.CrearVentaAsync(cliente.idCliente, usuario.id, null, aplicarIgv: false, detalles);
                int idVenta = ventaRes.IdVenta!.Value;

                // Casos inválidos
                var metodoInvalido = await cajaService.RegistrarCobroAsync(idVenta, usuario.id, "Bitcoin", 50m, "Boleta");
                Assert.False(metodoInvalido.Ok);

                var compInvalido = await cajaService.RegistrarCobroAsync(idVenta, usuario.id, "Efectivo", 50m, "NotaCredito");
                Assert.False(compInvalido.Ok);

                var montoMenor = await cajaService.RegistrarCobroAsync(idVenta, usuario.id, "Efectivo", 10m, "Boleta");
                Assert.False(montoMenor.Ok);

                // Caso válido
                var cobroOk = await cajaService.RegistrarCobroAsync(idVenta, usuario.id, "Efectivo", 100m, "Boleta");
                Assert.True(cobroOk.Ok);
                Assert.Equal("B001-00000001", cobroOk.SerieNumero);

                // Re-cobrar venta ya pagada debe fallar
                var cobroDuplicado = await cajaService.RegistrarCobroAsync(idVenta, usuario.id, "Efectivo", 100m, "Boleta");
                Assert.False(cobroDuplicado.Ok);
            }
        }

        [Fact]
        public async Task ProductoService_CrearConStockInicial_GuardaProductoYStockEnUnaOperacion()
        {
            var (context, connection) = CrearBaseEnMemoria();
            using (connection)
            using (context)
            {
                var productoService = new ProductoService(
                    new Repository<Producto>(context),
                    new Repository<Categoria>(context),
                    new Repository<UnidadMedida>(context),
                    new Repository<Stock>(context));

                var cat = context.Categorias.First();
                var uni = context.UnidadesMedida.First();
                var nuevo = new Producto
                {
                    codigoBarras = "SKU-ATOMIC-01",
                    nombre = "Taladro Percutor",
                    stockActual = 15,
                    stockMinimo = 3,
                    precioCosto = 120m,
                    precioVenta = 180m,
                    idCategoria = cat.idCategoria,
                    idUnidadMedida = uni.idUnidadMedida
                };

                await productoService.CrearConStockInicialAsync(nuevo);

                var prodDb = await context.Productos.Include(p => p.Stocks)
                    .FirstOrDefaultAsync(p => p.codigoBarras == "SKU-ATOMIC-01");
                Assert.NotNull(prodDb);
                Assert.Single(prodDb!.Stocks);
                Assert.Equal(15, prodDb.Stocks.First().cantidad);
            }
        }

        [Fact]
        public async Task ConfiguracionService_CacheaYActualizaAlGuardar()
        {
            var (context, connection) = CrearBaseEnMemoria();
            using (connection)
            using (context)
            using (var cache = new MemoryCache(new MemoryCacheOptions()))
            {
                var service = new ConfiguracionService(
                    new Repository<ConfiguracionEmpresa>(context),
                    new Repository<Rol>(context),
                    new Repository<Usuario>(context),
                    new Repository<Producto>(context),
                    new Repository<Cliente>(context),
                    new Repository<Proveedor>(context),
                    cache);

                var primera = await service.ObtenerActualCacheadaAsync();
                Assert.NotNull(primera);
                Assert.Equal("Ferretería Demo S.A.C.", primera!.razonSocial);

                primera.razonSocial = "Ferretería Actualizada S.A.C.";
                await service.GuardarAsync(primera);

                var despuesDeGuardar = await service.ObtenerActualCacheadaAsync();
                Assert.NotNull(despuesDeGuardar);
                Assert.Equal("Ferretería Actualizada S.A.C.", despuesDeGuardar!.razonSocial);
            }
        }

        [Fact]
        public async Task CrearVenta_ConPrecioManipulado_UsaPrecioCatalogoYRecalculaTotal()
        {
            var (context, connection) = CrearBaseEnMemoria();
            using (connection)
            using (context)
            {
                var service = CrearVentaService(context);
                var cliente = context.Clientes.First();
                var usuario = context.Usuarios.First();
                var producto = context.Productos.First(); // precioVenta = 50

                var detalles = new List<DetalleVenta>
                {
                    // Intento de manipulación desde navegador: precio 0.01 y subtotal 0.02
                    new() { idproducto = producto.idProducto, cantidad = 2, precioUnitario = 0.01m, descuento = 0m, subtotal = 0.02m }
                };

                var resultado = await service.CrearVentaAsync(cliente.idCliente, usuario.id, null, aplicarIgv: false, detalles);

                Assert.True(resultado.Ok);
                var venta = await context.Ventas.Include(v => v.DetalleVentas).FirstAsync(v => v.idVenta == resultado.IdVenta);
                Assert.Equal(50m, venta.DetalleVentas.First().precioUnitario);
                Assert.Equal(100m, venta.DetalleVentas.First().subtotal);
                Assert.Equal(100m, venta.total);
            }
        }

        [Fact]
        public async Task CrearCotizacion_ValidaMargenMinimoSobreCosto_YPermiteNegociacionValida()
        {
            var (context, connection) = CrearBaseEnMemoria();
            using (connection)
            using (context)
            {
                var service = CrearVentaService(context);
                var cliente = context.Clientes.First();
                var usuario = context.Usuarios.First();
                var producto = context.Productos.First(); // precioCosto = 20, precioVenta = 50

                // Precio por debajo del costo -> rechazado
                var cotBajoCosto = new Cotizacion
                {
                    idCliente = cliente.idCliente,
                    idUsuario = usuario.id,
                    observaciones = "Intento bajo costo",
                    DetalleCotizacions = new List<DetalleCotizacion>
                    {
                        new() { idProducto = producto.idProducto, cantidad = 2, precioUnitario = 15m, descuento = 0m }
                    }
                };
                var resBajo = await service.CrearCotizacionAsync(cotBajoCosto);
                Assert.False(resBajo.Ok);
                Assert.Contains("costo", resBajo.Error!, StringComparison.OrdinalIgnoreCase);

                // Descuento que baja el neto por debajo del costo -> rechazado
                var cotDescExcesivo = new Cotizacion
                {
                    idCliente = cliente.idCliente,
                    idUsuario = usuario.id,
                    observaciones = "Descuento excesivo",
                    DetalleCotizacions = new List<DetalleCotizacion>
                    {
                        new() { idProducto = producto.idProducto, cantidad = 2, precioUnitario = 30m, descuento = 25m } // neto 35 < costo 40
                    }
                };
                var resDesc = await service.CrearCotizacionAsync(cotDescExcesivo);
                Assert.False(resDesc.Ok);

                // Precio negociado válido (>= costo 20, < venta 50) -> aprobado y respetado al convertir a venta
                var cotValida = new Cotizacion
                {
                    idCliente = cliente.idCliente,
                    idUsuario = usuario.id,
                    observaciones = "Precio negociado cliente VIP",
                    DetalleCotizacions = new List<DetalleCotizacion>
                    {
                        new() { idProducto = producto.idProducto, cantidad = 2, precioUnitario = 35m, descuento = 0m }
                    }
                };
                var resOk = await service.CrearCotizacionAsync(cotValida);
                Assert.True(resOk.Ok);
                Assert.Equal(70m, cotValida.total);

                await service.CambiarEstadoCotizacionAsync(cotValida.idCotizacion, "Aprobada");
                var ventaDesdeCot = await service.CrearVentaAsync(cliente.idCliente, usuario.id, cotValida.idCotizacion, false, new List<DetalleVenta>
                {
                    new() { idproducto = producto.idProducto, cantidad = 2, precioUnitario = 1m, descuento = 0m }
                });
                Assert.True(ventaDesdeCot.Ok);
                var ventaDb = await context.Ventas.Include(v => v.DetalleVentas).FirstAsync(v => v.idVenta == ventaDesdeCot.IdVenta);
                Assert.Equal(35m, ventaDb.DetalleVentas.First().precioUnitario);
                Assert.Equal(70m, ventaDb.total);
            }
        }

        [Fact]
        public async Task CrearVentaYCotizacion_ConClienteInactivoOProductosDuplicados_SonRechazadas()
        {
            var (context, connection) = CrearBaseEnMemoria();
            using (connection)
            using (context)
            {
                var service = CrearVentaService(context);
                var cliente = context.Clientes.First();
                var usuario = context.Usuarios.First();
                var producto = context.Productos.First();

                // Productos duplicados en la misma venta
                var resDup = await service.CrearVentaAsync(cliente.idCliente, usuario.id, null, false, new List<DetalleVenta>
                {
                    new() { idproducto = producto.idProducto, cantidad = 1, precioUnitario = 50m },
                    new() { idproducto = producto.idProducto, cantidad = 1, precioUnitario = 50m }
                });
                Assert.False(resDup.Ok);
                Assert.Contains("duplicados", resDup.Error!, StringComparison.OrdinalIgnoreCase);

                // Cliente inactivo
                cliente.estado = false;
                await context.SaveChangesAsync();

                var resClienteInactivo = await service.CrearVentaAsync(cliente.idCliente, usuario.id, null, false, new List<DetalleVenta>
                {
                    new() { idproducto = producto.idProducto, cantidad = 1, precioUnitario = 50m }
                });
                Assert.False(resClienteInactivo.Ok);
                Assert.Contains("inactivo", resClienteInactivo.Error!, StringComparison.OrdinalIgnoreCase);
            }
        }

        [Fact]
        public async Task CompraService_MaquinaEstados_BloqueaTransicionesInvalidas()
        {
            var (context, connection) = CrearBaseEnMemoria();
            using (connection)
            using (context)
            {
                var service = CrearCompraService(context);
                var usuario = context.Usuarios.First();
                var producto = context.Productos.First();

                var proveedor = new Proveedor
                {
                    ruc = "20999888777",
                    razonSocial = "Distribuidora Norte S.A.C.",
                    contacto = "Juan Perez",
                    telefono = "+51 999888777",
                    direccion = "Av. Industrial 500",
                    email = "ventas@norte.pe",
                    estado = true
                };
                context.Proveedores.Add(proveedor);

                var req = new RequerimientoCompra
                {
                    idProducto = producto.idProducto,
                    idUsuario = usuario.id,
                    cantidadSugerida = 5,
                    cantidadRequerida = 5,
                    fechaRequerida = ValidationHelper.HoyPeru().AddDays(2),
                    prioridad = "Alta",
                    estado = "Pendiente",
                    motivo = "Reposición",
                    fechaCreacion = ValidationHelper.AhoraPeru()
                };
                context.RequerimientosCompra.Add(req);
                await context.SaveChangesAsync();

                // No se puede pasar requerimiento manualmente a "Atendido"
                var reqAtendidoManual = await service.CambiarEstadoRequerimientoAsync(req.idRequerimiento, "Atendido");
                Assert.False(reqAtendidoManual.Ok);

                // Aprobar sí es válido
                var reqAprobar = await service.CambiarEstadoRequerimientoAsync(req.idRequerimiento, "Aprobado");
                Assert.True(reqAprobar.Ok);

                // Ya aprobado, no puede volver a rechazarse
                var reqRechazarDespues = await service.CambiarEstadoRequerimientoAsync(req.idRequerimiento, "Rechazado");
                Assert.False(reqRechazarDespues.Ok);

                // Crear orden de compra marca el requerimiento como "Atendido" y fija precioUnitario = producto.precioCosto (20m)
                var ocRes = await service.CrearOrdenCompraAsync(proveedor.idProveedor, req.idRequerimiento, usuario.id, new List<DetalleOrdenCompra>
                {
                    new() { idProducto = producto.idProducto, cantidad = 5, precioUnitario = 18m, subtotal = 0m } // precio 18m manipulado se ignora, aplica precioCosto=20m
                });
                Assert.True(ocRes.Ok);
                Assert.Equal(20m, ocRes.Orden!.DetalleOrdenCompras.First().precioUnitario);
                Assert.Equal(100m, ocRes.Orden.total);

                // No se puede marcar OC como "Recibida" manualmente
                var ocRecibidaManual = await service.CambiarEstadoOrdenCompraAsync(ocRes.Orden.idOrdenCompra, "Recibida");
                Assert.False(ocRecibidaManual.Ok);

                // Anular OC y luego intentar reabrirla a Emitida -> bloqueado
                var ocAnular = await service.CambiarEstadoOrdenCompraAsync(ocRes.Orden.idOrdenCompra, "Anulada");
                Assert.True(ocAnular.Ok);
                var ocReabrir = await service.CambiarEstadoOrdenCompraAsync(ocRes.Orden.idOrdenCompra, "Emitida");
                Assert.False(ocReabrir.Ok);
            }
        }

        [Fact]
        public async Task RegistrarIngreso_ValidaProductoDeOrdenYCantidadesOrdenadas()
        {
            var (context, connection) = CrearBaseEnMemoria();
            using (connection)
            using (context)
            {
                var service = CrearCompraService(context);
                var usuario = context.Usuarios.First();
                var producto = context.Productos.First();

                var proveedor = new Proveedor
                {
                    ruc = "20555444333",
                    razonSocial = "Ferretera Sur S.A.C.",
                    contacto = "Ana Lopez",
                    telefono = "+51 955444333",
                    direccion = "Av. Sur 200",
                    email = "contacto@sur.pe",
                    estado = true
                };
                context.Proveedores.Add(proveedor);

                var req = new RequerimientoCompra
                {
                    idProducto = producto.idProducto,
                    idUsuario = usuario.id,
                    cantidadSugerida = 5,
                    cantidadRequerida = 5,
                    fechaRequerida = ValidationHelper.HoyPeru().AddDays(2),
                    prioridad = "Media",
                    estado = "Aprobado",
                    motivo = "Reposición",
                    fechaCreacion = ValidationHelper.AhoraPeru()
                };
                context.RequerimientosCompra.Add(req);
                await context.SaveChangesAsync();

                var ocRes = await service.CrearOrdenCompraAsync(proveedor.idProveedor, req.idRequerimiento, usuario.id, new List<DetalleOrdenCompra>
                {
                    new() { idProducto = producto.idProducto, cantidad = 5, precioUnitario = 19m }
                });
                Assert.True(ocRes.Ok);
                var orden = ocRes.Orden!;

                // 1) Producto que no pertenece a la orden -> rechazado
                var resProdAjeno = await service.RegistrarIngresoAsync(orden, "Test", new List<DetalleIngreso>
                {
                    new() { idProducto = 9999, cantidadRecibida = 2, cantidadRechazada = 0, costoUnitario = 19m }
                });
                Assert.False(resProdAjeno.Ok);

                // 2) Recibida + rechazada > ordenada (4 + 2 = 6 > 5) -> rechazado
                var resExceso = await service.RegistrarIngresoAsync(orden, "Test", new List<DetalleIngreso>
                {
                    new() { idProducto = producto.idProducto, cantidadRecibida = 4, cantidadRechazada = 2, costoUnitario = 19m }
                });
                Assert.False(resExceso.Ok);

                // 3) Ingreso válido (4 recibidas + 1 rechazada = 5 <= 5) -> OK y actualiza stock
                var resOk = await service.RegistrarIngresoAsync(orden, "Entrega parcial con 1 dañado", new List<DetalleIngreso>
                {
                    new() { idProducto = producto.idProducto, cantidadRecibida = 4, cantidadRechazada = 1, costoUnitario = 19m }
                });
                Assert.True(resOk.Ok);
                Assert.Equal(14, (await context.Productos.FindAsync(producto.idProducto))!.stockActual);

                // 4) Segundo ingreso sobre la misma OC ya "Recibida" -> rechazado
                var resDuplicado = await service.RegistrarIngresoAsync(orden, "Intento duplicado", new List<DetalleIngreso>
                {
                    new() { idProducto = producto.idProducto, cantidadRecibida = 1, cantidadRechazada = 0, costoUnitario = 19m }
                });
                Assert.False(resDuplicado.Ok);
            }
        }

        [Fact]
        public async Task ProductoService_RechazaCategoriaInactiva_YDbContextRechazaCodigoBarrasDuplicado()
        {
            var (context, connection) = CrearBaseEnMemoria();
            using (connection)
            using (context)
            {
                var productoService = CrearProductoService(context);
                var catInactiva = new Categoria { nombre = "Descontinuados", descripcion = "Inactiva", estado = false };
                context.Categorias.Add(catInactiva);
                await context.SaveChangesAsync();

                var uni = context.UnidadesMedida.First();
                await Assert.ThrowsAsync<InvalidOperationException>(() => productoService.CrearConStockInicialAsync(new Producto
                {
                    codigoBarras = "SKU-INACT-01",
                    nombre = "Producto Invalido",
                    stockActual = 5,
                    stockMinimo = 1,
                    precioCosto = 10m,
                    precioVenta = 20m,
                    idCategoria = catInactiva.idCategoria,
                    idUnidadMedida = uni.idUnidadMedida
                }));

                // Índice UNIQUE en AppDbContext rechaza codigoBarras duplicado directamente en BD
                var catActiva = context.Categorias.First(c => c.estado);
                context.Productos.Add(new Producto
                {
                    codigoBarras = "PROD-001", // ya existe
                    nombre = "Duplicado",
                    stockActual = 1,
                    stockMinimo = 0,
                    precioCosto = 5m,
                    precioVenta = 10m,
                    idCategoria = catActiva.idCategoria,
                    idUnidadMedida = uni.idUnidadMedida
                });
                await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
            }
        }

        [Fact]
        public void ValidationHelper_AhoraPeru_CorrespondeAZonaHorariaUtcMenos5()
        {
            var ahoraPeru = ValidationHelper.AhoraPeru();
            var esperadoUtcMenos5 = DateTime.UtcNow.AddHours(-5);
            Assert.True(Math.Abs((esperadoUtcMenos5 - ahoraPeru).TotalMinutes) < 2);
        }

        private static (AppDbContext Context, SqliteConnection Connection) CrearBaseLimpiaSinUsuarios()
        {
            var connection = new SqliteConnection("DataSource=:memory:");
            connection.Open();
            var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
            var context = new AppDbContext(options);
            context.Database.EnsureCreated();
            return (context, connection);
        }

        private static IConfiguration CrearConfigSeed(string? email, string? password)
        {
            var dict = new Dictionary<string, string?>();
            if (email != null) dict["SeedAdmin:Email"] = email;
            if (password != null) dict["SeedAdmin:Password"] = password;
            return new ConfigurationBuilder().AddInMemoryCollection(dict).Build();
        }

        [Fact]
        public void InicializarDatosBase_HasDataMantieneSeisRoles_YSeedingSoloCreaAdministradorIdempotente()
        {
            var (context, connection) = CrearBaseLimpiaSinUsuarios();
            using (connection)
            using (context)
            {
                // HasData debe haber sembrado exactamente los 6 roles (incluyendo Socio con idRol = 2)
                var roles = context.Roles.OrderBy(r => r.idRol).ToList();
                Assert.Equal(6, roles.Count);
                Assert.Equal(new[] { "Administrador", "Socio", "Vendedor", "Cajero", "Encargado de Inventario", "Encargado de Compras" }, roles.Select(r => r.nameRol).ToArray());

                var config = CrearConfigSeed("admin.inicial@mkg.pe", "ClaveSegura123!");
                context.InicializarDatosBase(config);

                // Seeding NO inserta roles adicionales y crea 1 único administrador con idRol = 1
                Assert.Equal(6, context.Roles.Count());
                Assert.Single(context.Usuarios);

                var admin = context.Usuarios.Include(u => u.Rol).Single();
                Assert.Equal(1, admin.IDROL);
                Assert.Equal("admin.inicial@mkg.pe", admin.correo);
                Assert.Equal("Administrador", admin.Rol!.nameRol);
                Assert.NotEqual("ClaveSegura123!", admin.password);

                var hasher = new PasswordHasher<Usuario>();
                Assert.Equal(PasswordVerificationResult.Success, hasher.VerifyHashedPassword(admin, admin.password, "ClaveSegura123!"));

                // Re-ejecución idempotente
                string hashOriginal = admin.password;
                context.InicializarDatosBase(config);
                context.InicializarDatosBase(config);

                Assert.Equal(6, context.Roles.Count());
                Assert.Single(context.Usuarios);
                Assert.Equal(hashOriginal, context.Usuarios.Single().password);
            }
        }

        [Fact]
        public void InicializarDatosBase_SinRolAdministrador_NoInsertaRolesNiCreaUsuario()
        {
            var (context, connection) = CrearBaseLimpiaSinUsuarios();
            using (connection)
            using (context)
            {
                context.Roles.RemoveRange(context.Roles);
                context.SaveChanges();

                var config = CrearConfigSeed("admin.sinrol@mkg.pe", "ClaveSegura123!");
                context.InicializarDatosBase(config);

                // UseSeeding ya NO inserta roles (responsabilidad exclusiva de HasData) ni crea usuario sin rol Administrador
                Assert.Empty(context.Roles);
                Assert.Empty(context.Usuarios);
            }
        }

        [Fact]
        public void InicializarDatosBase_Escenario2Y3_ConservaRolesYNoDuplicaAdministrador()
        {
            var (context, connection) = CrearBaseLimpiaSinUsuarios();
            using (connection)
            using (context)
            {
                // Escenario 2: los roles de HasData ya existen con su descripción original
                var descOriginal = context.Roles.Single(r => r.nameRol == "Administrador").descripcion;
                int rolesIniciales = context.Roles.Count();

                // Crear un administrador previo con correo distinto
                var rolAdmin = context.Roles.Single(r => r.nameRol == "Administrador");
                context.Usuarios.Add(new Usuario
                {
                    nombreUsuario = "AdminExistente",
                    correo = "existente@mkg.pe",
                    password = "HashExistenteInmutable",
                    telefono = "987654321",
                    estado = true,
                    IDROL = rolAdmin.idRol
                });
                context.SaveChanges();

                // Escenario 3: SeedAdmin tiene otro correo -> NO debe crear un segundo admin ni alterar el existente
                var config = CrearConfigSeed("otro.admin@mkg.pe", "OtraClave123!");
                context.InicializarDatosBase(config);

                Assert.Equal(rolesIniciales, context.Roles.Count());
                Assert.Equal(descOriginal, context.Roles.Single(r => r.nameRol == "Administrador").descripcion);
                Assert.Single(context.Usuarios);
                Assert.Equal("existente@mkg.pe", context.Usuarios.Single().correo);
                Assert.Equal("HashExistenteInmutable", context.Usuarios.Single().password);
            }
        }

        [Fact]
        public void InicializarDatosBase_Escenario4Y5_BloqueaCorreoDuplicadoYOmiteSinCredenciales()
        {
            // Escenario 4: el correo configurado ya pertenece a un Vendedor
            var (ctx4, conn4) = CrearBaseLimpiaSinUsuarios();
            using (conn4)
            using (ctx4)
            {
                var rolVendedor = ctx4.Roles.Single(r => r.nameRol == "Vendedor");
                ctx4.Usuarios.Add(new Usuario
                {
                    nombreUsuario = "VendedorDemo",
                    correo = "usado@mkg.pe",
                    password = "HashVendedor",
                    telefono = "911222333",
                    estado = true,
                    IDROL = rolVendedor.idRol
                });
                ctx4.SaveChanges();

                ctx4.InicializarDatosBase(CrearConfigSeed("usado@mkg.pe", "Clave123!"));

                Assert.Single(ctx4.Usuarios);
                Assert.Equal(rolVendedor.idRol, ctx4.Usuarios.Single().IDROL);
            }

            // Escenario 5: si no se configuran credenciales en SeedAdmin -> usa administrador por defecto
            var (ctx5, conn5) = CrearBaseLimpiaSinUsuarios();
            using (conn5)
            using (ctx5)
            {
                ctx5.InicializarDatosBase(CrearConfigSeed(null, null));
                var adminDefault = ctx5.Usuarios.Include(u => u.Rol).Single();
                Assert.Equal("administrador@gmail.com", adminDefault.correo);
                Assert.Equal("Administrador", adminDefault.Rol!.nameRol);
                Assert.True(adminDefault.estado);
            }
        }

        [Fact]
        public async Task UseAsyncSeeding_EjecutaInicializacionAsincronaRealEIdempotente()
        {
            using var connection = new SqliteConnection("DataSource=:memory:");
            await connection.OpenAsync();

            var config = CrearConfigSeed("async.admin@mkg.pe", "AsyncClave123!");
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connection)
                .UseSeeding((ctx, _) => ((AppDbContext)ctx).InicializarDatosBase(config))
                .UseAsyncSeeding((ctx, _, ct) => ((AppDbContext)ctx).InicializarDatosBaseAsync(config, null, ct))
                .Options;

            await using var context = new AppDbContext(options);
            await context.Database.EnsureCreatedAsync();

            var admin = await context.Usuarios.Include(u => u.Rol).SingleAsync();
            Assert.Equal("async.admin@mkg.pe", admin.correo);
            Assert.Equal("Administrador", admin.Rol!.nameRol);
            var hasher = new PasswordHasher<Usuario>();
            Assert.Equal(PasswordVerificationResult.Success, hasher.VerifyHashedPassword(admin, admin.password, "AsyncClave123!"));

            // Re-ejecución asíncrona idempotente (sin duplicados ni cambio de hash)
            string hashOriginal = admin.password;
            await context.InicializarDatosBaseAsync(config);
            await context.InicializarDatosBaseAsync(CrearConfigSeed("otro.async@mkg.pe", "OtraClave!"));

            Assert.Single(await context.Usuarios.ToListAsync());
            Assert.Equal(hashOriginal, (await context.Usuarios.SingleAsync()).password);
        }

        [Fact]
        public async Task CompraService_EntregasParcialesYFilasDuplicadas_NoSuperanCantidadOrdenada()
        {
            var (context, connection) = CrearBaseEnMemoria();
            using (connection)
            using (context)
            {
                var service = CrearCompraService(context);
                var usuario = context.Usuarios.First();
                var producto = context.Productos.First();

                var proveedor = new Proveedor
                {
                    ruc = "20555666773",
                    razonSocial = "Proveedor Parcial S.A.C.",
                    contacto = "Ana Torres",
                    telefono = "+51 987654321",
                    direccion = "Av. Industrial 500",
                    email = "ventas@parcial.pe",
                    estado = true
                };
                context.Proveedores.Add(proveedor);

                var req = new RequerimientoCompra
                {
                    idProducto = producto.idProducto,
                    idUsuario = usuario.id,
                    cantidadSugerida = 10,
                    cantidadRequerida = 10,
                    fechaRequerida = ValidationHelper.HoyPeru().AddDays(3),
                    prioridad = "Media",
                    estado = "Aprobado",
                    motivo = "Reposición",
                    fechaCreacion = ValidationHelper.AhoraPeru()
                };
                context.RequerimientosCompra.Add(req);
                await context.SaveChangesAsync();

                // Filas duplicadas en OC cuya suma excede lo requerido (6 + 6 = 12 > 10) -> rechazado
                var ocExceso = await service.CrearOrdenCompraAsync(proveedor.idProveedor, req.idRequerimiento, usuario.id, new List<DetalleOrdenCompra>
                {
                    new() { idProducto = producto.idProducto, cantidad = 6, precioUnitario = 20m },
                    new() { idProducto = producto.idProducto, cantidad = 6, precioUnitario = 20m }
                });
                Assert.False(ocExceso.Ok);

                // OC válida por 10 unidades
                var ocOk = await service.CrearOrdenCompraAsync(proveedor.idProveedor, req.idRequerimiento, usuario.id, new List<DetalleOrdenCompra>
                {
                    new() { idProducto = producto.idProducto, cantidad = 10, precioUnitario = 20m }
                });
                Assert.True(ocOk.Ok);
                var orden = ocOk.Orden!;

                // Ingreso con dos filas repetidas del mismo producto que exceden 10 (6 + 6 = 12) -> rechazado
                var ingresoDuplicadoExceso = await service.RegistrarIngresoAsync(orden, "Duplicado", new List<DetalleIngreso>
                {
                    new() { idProducto = producto.idProducto, cantidadRecibida = 6, cantidadRechazada = 0, costoUnitario = 20m },
                    new() { idProducto = producto.idProducto, cantidadRecibida = 6, cantidadRechazada = 0, costoUnitario = 20m }
                });
                Assert.False(ingresoDuplicadoExceso.Ok);

                // Entrega parcial de 4 unidades -> OC sigue abierta (no Recibida) y no se puede anular
                var parcial1 = await service.RegistrarIngresoAsync(orden, "Primera entrega", new List<DetalleIngreso>
                {
                    new() { idProducto = producto.idProducto, cantidadRecibida = 4, cantidadRechazada = 0, costoUnitario = 20m }
                });
                Assert.True(parcial1.Ok);
                Assert.NotEqual("Recibida", (await context.OrdenesCompra.FindAsync(orden.idOrdenCompra))!.estado);

                var anularConIngreso = await service.CambiarEstadoOrdenCompraAsync(orden.idOrdenCompra, "Anulada");
                Assert.False(anularConIngreso.Ok);

                // Segunda entrega parcial que completa las 6 restantes -> OC pasa a Recibida
                var parcial2 = await service.RegistrarIngresoAsync(orden, "Segunda entrega", new List<DetalleIngreso>
                {
                    new() { idProducto = producto.idProducto, cantidadRecibida = 6, cantidadRechazada = 0, costoUnitario = 20m }
                });
                Assert.True(parcial2.Ok);
                Assert.Equal("Recibida", (await context.OrdenesCompra.FindAsync(orden.idOrdenCompra))!.estado);
            }
        }

        [Fact]
        public async Task RegistrarCobro_FueraDeEfectivo_ExigeMontoExacto()
        {
            var (context, connection) = CrearBaseEnMemoria();
            using (connection)
            using (context)
            {
                var ventaService = CrearVentaService(context);
                var cajaService = CrearCajaService(context);
                var cliente = context.Clientes.First();
                var usuario = context.Usuarios.First();
                var producto = context.Productos.First();

                var ventaRes = await ventaService.CrearVentaAsync(cliente.idCliente, usuario.id, null, aplicarIgv: false, new List<DetalleVenta>
                {
                    new() { idproducto = producto.idProducto, cantidad = 1, precioUnitario = 50m, descuento = 0m, subtotal = 50m }
                });
                int idVenta = ventaRes.IdVenta!.Value;

                var yapeConVuelto = await cajaService.RegistrarCobroAsync(idVenta, usuario.id, "Yape / Plin", 60m, "Boleta");
                Assert.False(yapeConVuelto.Ok);

                var yapeExacto = await cajaService.RegistrarCobroAsync(idVenta, usuario.id, "Yape / Plin", 50m, "Boleta");
                Assert.True(yapeExacto.Ok);
            }
        }
    }
}
