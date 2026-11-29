using System.Text;
using AppWeb.Data;
using AppWeb.Models;
using AppWeb.Repositories;
using AppWeb.Services;
using AppWeb.Validations;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AppWeb.Tests
{
    public class ComprobantesTests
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

            context.Usuarios.Add(new Usuario
            {
                id = 1,
                nombreUsuario = "cajero_test",
                correo = "cajero@test.local",
                telefono = "987654321",
                password = "hash",
                estado = true,
                IDROL = 4
            });
            context.ConfiguracionesEmpresa.Add(new ConfiguracionEmpresa
            {
                idConfiguracion = 1,
                razonSocial = "MKG IMPORTACIONES S.A.C.",
                ruc = "20100047218",
                direccion = "Av. Principal 123, Cajamarca",
                telefono = "987654321",
                moneda = "PEN",
                igv = 18m,
                serieBoleta = "B001",
                serieFactura = "F001",
                mensajePie = "Gracias por su compra"
            });
            context.Categorias.Add(new Categoria { idCategoria = 1, nombre = "Repuestos", descripcion = "Repuestos automotrices", estado = true });
            context.UnidadesMedida.Add(new UnidadMedida { idUnidadMedida = 1, nombre = "Unidad", abreviatura = "UNI", estado = true });
            context.Productos.Add(new Producto
            {
                idProducto = 1,
                codigoBarras = "SKU-001",
                nombre = "Filtro de Aceite",
                descripcion = "Filtro estándar",
                stockActual = 50,
                stockMinimo = 5,
                precioCosto = 20m,
                precioVenta = 100m,
                estado = true,
                idCategoria = 1,
                idUnidadMedida = 1
            });
            context.SaveChanges();
            return (context, connection);
        }

        private static CajaService CrearCajaService(AppDbContext context) => new(
            new Repository<Pago>(context),
            new Repository<Venta>(context),
            new Repository<Comprobante>(context),
            new Repository<ConfiguracionEmpresa>(context),
            context);

        [Theory]
        [InlineData(0, "PEN", "SON: CERO CON 00/100 SOLES")]
        [InlineData(118.50, "PEN", "SON: CIENTO DIECIOCHO CON 50/100 SOLES")]
        [InlineData(1000, "USD", "SON: MIL CON 00/100 DÓLARES AMERICANOS")]
        [InlineData(2540.75, "PEN", "SON: DOS MIL QUINIENTOS CUARENTA CON 75/100 SOLES")]
        public void MontoEnLetras_FormateaCorrectamenteSolesYDolares(decimal monto, string moneda, string esperado)
        {
            Assert.Equal(esperado, ValidationHelper.MontoEnLetras(monto, moneda));
        }

        [Fact]
        public async Task Factura_RechazaClienteSinRucOConRucInvalido_YAceptaRucSunatValido()
        {
            var (context, conn) = CrearBaseEnMemoria();
            using (conn)
            using (context)
            {
                var cliDni = new Cliente
                {
                    idCliente = 1, tipoDocumento = "DNI", numeroDocumento = "72345678",
                    nombres = "Juan Pérez", razonSocial = "Juan Pérez",
                    telefono = "987654321", direccion = "Av. Lima 100", email = "juan@test.pe", estado = true
                };
                var cliRucInvalido = new Cliente
                {
                    idCliente = 2, tipoDocumento = "RUC", numeroDocumento = "10123456789",
                    nombres = "Empresa X", razonSocial = "Empresa X S.A.C.",
                    telefono = "987654321", direccion = "Av. Lima 200", email = "x@test.pe", estado = true
                };
                var cliRucValido = new Cliente
                {
                    idCliente = 3, tipoDocumento = "RUC", numeroDocumento = "20100047218",
                    nombres = "Empresa Real", razonSocial = "Distribuidora Real S.A.C.",
                    telefono = "987654321", direccion = "Av. Lima 300", email = "real@test.pe", estado = true
                };
                context.Clientes.AddRange(cliDni, cliRucInvalido, cliRucValido);

                context.Ventas.AddRange(
                    new Venta { idVenta = 1, idCliente = 1, idUsuario = 1, fechaVenta = DateTime.Now, total = 118m, estado = "Pendiente" },
                    new Venta { idVenta = 2, idCliente = 2, idUsuario = 1, fechaVenta = DateTime.Now, total = 118m, estado = "Pendiente" },
                    new Venta { idVenta = 3, idCliente = 3, idUsuario = 1, fechaVenta = DateTime.Now, total = 118m, estado = "Pendiente" }
                );
                await context.SaveChangesAsync();

                var caja = CrearCajaService(context);

                var resDni = await caja.RegistrarCobroAsync(1, 1, "Efectivo", 118m, "Factura");
                Assert.False(resDni.Ok);
                Assert.Contains("RUC", resDni.Error, StringComparison.OrdinalIgnoreCase);

                var resRucInvalido = await caja.RegistrarCobroAsync(2, 1, "Efectivo", 118m, "Factura");
                Assert.False(resRucInvalido.Ok);
                Assert.Contains("RUC", resRucInvalido.Error, StringComparison.OrdinalIgnoreCase);

                var resRucValido = await caja.RegistrarCobroAsync(3, 1, "Transferencia", 118m, "Factura");
                Assert.True(resRucValido.Ok);
                Assert.Equal("F001-00000001", resRucValido.SerieNumero);

                // Reenvío duplicado de la misma venta debe ser rechazado
                var resDuplicado = await caja.RegistrarCobroAsync(3, 1, "Transferencia", 118m, "Factura");
                Assert.False(resDuplicado.Ok);
            }
        }

        [Fact]
        public async Task Boleta_PermiteMenorA700_ExigeIdentificacionMayorA700_YNumeracionIndependiente()
        {
            var (context, conn) = CrearBaseEnMemoria();
            using (conn)
            using (context)
            {
                var cliSinDoc = new Cliente
                {
                    idCliente = 10, tipoDocumento = "DNI", numeroDocumento = "",
                    nombres = "Consumidor Final", razonSocial = "Consumidor Final",
                    telefono = "987654321", direccion = "Cajamarca", email = "cf@test.pe", estado = true
                };
                var cliIdentificado = new Cliente
                {
                    idCliente = 11, tipoDocumento = "DNI", numeroDocumento = "72345678",
                    nombres = "María López", razonSocial = "María López",
                    telefono = "987654321", direccion = "Av. Perú 150", email = "maria@test.pe", estado = true
                };
                context.Clientes.AddRange(cliSinDoc, cliIdentificado);

                context.Ventas.AddRange(
                    new Venta { idVenta = 10, idCliente = 10, idUsuario = 1, fechaVenta = DateTime.Now, total = 150m, estado = "Pendiente" },
                    new Venta { idVenta = 11, idCliente = 10, idUsuario = 1, fechaVenta = DateTime.Now, total = 850m, estado = "Pendiente" },
                    new Venta { idVenta = 12, idCliente = 11, idUsuario = 1, fechaVenta = DateTime.Now, total = 850m, estado = "Pendiente" }
                );
                await context.SaveChangesAsync();

                var caja = CrearCajaService(context);

                var b1 = await caja.RegistrarCobroAsync(10, 1, "Efectivo", 200m, "Boleta");
                Assert.True(b1.Ok);
                Assert.Equal("B001-00000001", b1.SerieNumero);

                var bSinIdMayor700 = await caja.RegistrarCobroAsync(11, 1, "Efectivo", 900m, "Boleta");
                Assert.False(bSinIdMayor700.Ok);
                Assert.Contains("700", bSinIdMayor700.Error);

                var b2 = await caja.RegistrarCobroAsync(12, 1, "Yape / Plin", 850m, "Boleta");
                Assert.True(b2.Ok);
                Assert.Equal("B001-00000002", b2.SerieNumero);
            }
        }

        [Fact]
        public void ComprobantePdfGenerator_GeneraPdfValidoDiferenciadoParaBoletaYFactura()
        {
            var cfg = new ConfiguracionEmpresa
            {
                razonSocial = "MKG IMPORTACIONES S.A.C.",
                ruc = "20100047218",
                direccion = "Av. Principal 123",
                moneda = "PEN",
                igv = 18m,
                mensajePie = "Gracias por su compra"
            };
            var prod = new Producto { codigoBarras = "SKU-001", nombre = "Filtro de Aceite", unidadMedida = new UnidadMedida { abreviatura = "UNI" } };
            var pagoFactura = new Pago
            {
                idPago = 99,
                idVenta = 50,
                fechaPago = new DateTime(2026, 11, 29, 10, 30, 0),
                metodoPago = "Transferencia",
                montoRecibido = 118m,
                venta = new Venta
                {
                    idVenta = 50,
                    total = 118m,
                    cliente = new Cliente { tipoDocumento = "RUC", numeroDocumento = "20100047218", razonSocial = "Distribuidora Real S.A.C.", direccion = "Av. Lima 300" },
                    DetalleVentas = [new DetalleVenta { cantidad = 1, precioUnitario = 100m, descuento = 0m, subtotal = 100m, producto = prod }]
                },
                Comprobantes = [new Comprobante { tipoComprobante = "Factura", serie = "F001", numero = "00000001" }]
            };

            var bytes = ComprobantePdfGenerator.GenerarPdf(pagoFactura, cfg);
            var textoPdf = Encoding.ASCII.GetString(bytes);

            Assert.StartsWith("%PDF-1.4", textoPdf);
            Assert.Contains("FACTURA", textoPdf);
            Assert.Contains("F001-00000001", textoPdf);
            Assert.Contains("V.UNIT", textoPdf);
            Assert.Contains("P.UNIT", textoPdf);
            Assert.Contains("SON: CIENTO DIECIOCHO CON 00/100 SOLES", textoPdf);
            Assert.Contains("Representacion impresa interna", textoPdf);
            Assert.DoesNotContain("Aceptado por SUNAT", textoPdf);
        }
    }
}
