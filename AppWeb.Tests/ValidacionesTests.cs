using AppWeb.Models;
using AppWeb.Validations;
using AppWeb.ViewModels;

namespace AppWeb.Tests
{
    public class ValidacionesTests
    {
        private sealed class ModeloPruebaFechasYDni
        {
            [CampoObligatorio]
            public string nombre { get; set; } = string.Empty;

            [DniPeruano]
            public string? dni { get; set; }

            [FechaRango(NoPasada = true)]
            public DateOnly? fechaEntrega { get; set; }

            [FechaRango(NoFutura = true, AnioMinimo = 2020, AnioMaximo = 2030)]
            public DateTime? fechaRegistro { get; set; }

            [NumeroPositivo]
            public decimal monto { get; set; } = 1m;
        }

        private static Cliente CrearClienteValido() => new()
        {
            tipoDocumento = "DNI",
            numeroDocumento = "72345678",
            nombres = "Juan Carlos Pérez",
            razonSocial = "Ferretería El Sol S.A.C.",
            telefono = "+51 956521578",
            direccion = "Av. Larco 123",
            email = "juan.perez@empresa.com"
        };

        private static Proveedor CrearProveedorValido() => new()
        {
            ruc = "20123456786",
            razonSocial = "Distribuidora Norte S.R.L.",
            contacto = "Ing. María López",
            telefono = "956-521-578",
            direccion = "Jr. Comercio 450",
            email = "ventas@norte.pe"
        };

        private static ConfiguracionEmpresa CrearConfiguracionValida() => new()
        {
            razonSocial = "Ferretería Central S.A.C.",
            ruc = "20555666773",
            direccion = "Av. España 300",
            telefono = "+51 987654321",
            logoUrl = "/pictures/logo-empresa.webp",
            moneda = "PEN",
            igv = 18m,
            serieBoleta = "B001",
            serieFactura = "F001",
            correo = "contacto@ferreteria.pe"
        };

        // 1. Campos obligatorios
        [Fact]
        public void CampoObligatorio_FallaCuandoEstaVacio_YPasaConTexto()
        {
            var invalido = new ModeloPruebaFechasYDni { nombre = "   ", monto = 10m };
            var resInvalido = ValidationHelper.Validar(invalido);
            Assert.False(resInvalido.EsValido);

            var valido = new ModeloPruebaFechasYDni { nombre = "Pedido 1", monto = 10m };
            var resValido = ValidationHelper.Validar(valido);
            Assert.True(resValido.EsValido);
        }

        // 2. DNI
        [Theory]
        [InlineData("72345678", true)]
        [InlineData("00112233", true)]
        [InlineData("1234567", false)]
        [InlineData("123456789", false)]
        [InlineData("7234567A", false)]
        public void DniPeruano_ValidaCasosValidosEInvalidos(string dni, bool esperado)
        {
            var modelo = new ModeloPruebaFechasYDni { nombre = "Test", dni = dni, monto = 5m };
            Assert.Equal(esperado, ValidationHelper.Validar(modelo).EsValido);

            var cliente = CrearClienteValido();
            cliente.tipoDocumento = "DNI";
            cliente.numeroDocumento = dni;
            Assert.Equal(esperado, ValidationHelper.Validar(cliente).EsValido);
            Assert.Equal(esperado, ValidationHelper.EsDocumentoValido("DNI", dni));
        }

        // 3. RUC (formato oficial SUNAT con dígito verificador módulo 11)
        [Theory]
        [InlineData("20100047218", true)]
        [InlineData("20123456786", true)]
        [InlineData("10456789019", true)]
        [InlineData("00000000000", false)]
        [InlineData("10123456789", false)]
        [InlineData("2012345678", false)]
        [InlineData("201234567890", false)]
        [InlineData("2012345678A", false)]
        public void RucPeruano_ValidaCasosValidosEInvalidos_YReutilizacionEnModelos(string ruc, bool esperado)
        {
            var proveedor = CrearProveedorValido();
            proveedor.ruc = ruc;
            Assert.Equal(esperado, ValidationHelper.Validar(proveedor).EsValido);

            var config = CrearConfiguracionValida();
            config.ruc = ruc;
            Assert.Equal(esperado, ValidationHelper.Validar(config).EsValido);

            var cliente = CrearClienteValido();
            cliente.tipoDocumento = "RUC";
            cliente.numeroDocumento = ruc;
            Assert.Equal(esperado, ValidationHelper.Validar(cliente).EsValido);
        }

        // 4. Correo electrónico
        [Theory]
        [InlineData("usuario@dominio.com", true)]
        [InlineData("ventas.peru@empresa.pe", true)]
        [InlineData("correo-sin-arroba", false)]
        [InlineData("usuario@", false)]
        public void CorreoElectronico_ValidaCasosValidosEInvalidos_EnMultiplesModelos(string correo, bool esperado)
        {
            var cliente = CrearClienteValido();
            cliente.email = correo;
            Assert.Equal(esperado, ValidationHelper.Validar(cliente).EsValido);

            var login = new LoginVM { correo = correo, password = "Password123" };
            Assert.Equal(esperado, ValidationHelper.Validar(login).EsValido);
        }

        // 5. Teléfonos
        [Theory]
        [InlineData("+51 956521578", true)]
        [InlineData("956-521-578", true)]
        [InlineData("044251234", true)]
        [InlineData("12345", false)]
        [InlineData("abc956521578", false)]
        [InlineData("1234567890123456", false)]
        public void TelefonoPeruano_ValidaCasosValidosEInvalidos_YReutilizacion(string telefono, bool esperado)
        {
            var cliente = CrearClienteValido();
            cliente.telefono = telefono;
            Assert.Equal(esperado, ValidationHelper.Validar(cliente).EsValido);

            var proveedor = CrearProveedorValido();
            proveedor.telefono = telefono;
            Assert.Equal(esperado, ValidationHelper.Validar(proveedor).EsValido);

            var editarUsuario = new EditarUsuarioVM
            {
                id = 1,
                nombreUsuario = "Luis Angel",
                correo = "luis@empresa.pe",
                telefono = telefono,
                IDROL = 1
            };
            Assert.Equal(esperado, ValidationHelper.Validar(editarUsuario).EsValido);
        }

        // 6. Números y rangos
        [Fact]
        public void NumerosYRangos_RechazanNegativosYCeroCuandoCorresponde()
        {
            var productoValido = new Producto
            {
                codigoBarras = "SKU-001",
                nombre = "Cemento Sol 42.5kg",
                stockActual = 10,
                stockMinimo = 5,
                precioCosto = 20m,
                precioVenta = 28m,
                idCategoria = 1,
                idUnidadMedida = 1
            };
            Assert.True(ValidationHelper.Validar(productoValido).EsValido);

            productoValido.precioVenta = -1m;
            Assert.False(ValidationHelper.Validar(productoValido).EsValido);

            var detalleCero = new DetalleVenta { cantidad = 0, precioUnitario = 10m, descuento = 0m, subtotal = 0m };
            Assert.False(ValidationHelper.Validar(detalleCero).EsValido);

            var detalleValido = new DetalleVenta { cantidad = 2, precioUnitario = 10m, descuento = 0m, subtotal = 20m };
            Assert.True(ValidationHelper.Validar(detalleValido).EsValido);

            var cfgIgvInvalido = CrearConfiguracionValida();
            cfgIgvInvalido.igv = 45m;
            Assert.False(ValidationHelper.Validar(cfgIgvInvalido).EsValido);

            var ordenNegativa = new OrdenCompra { fechaCompra = DateTime.Now, estado = "Pendiente", total = -5m };
            Assert.False(ValidationHelper.Validar(ordenNegativa).EsValido);

            var pagoCero = new Pago { fechaPago = DateTime.Now, metodoPago = "Efectivo", estado = "Registrado", montoRecibido = 0m };
            Assert.False(ValidationHelper.Validar(pagoCero).EsValido);

            var pagoPositivo = new Pago { fechaPago = DateTime.Now, metodoPago = "Efectivo", estado = "Registrado", montoRecibido = 10m };
            Assert.True(ValidationHelper.Validar(pagoPositivo).EsValido);
        }

        // 7. Fechas
        [Fact]
        public void FechaRango_ValidaNoPasada_NoFutura_YAniosPermitidos()
        {
            var hoy = DateOnly.FromDateTime(DateTime.Today);

            var valido = new ModeloPruebaFechasYDni
            {
                nombre = "Orden",
                fechaEntrega = hoy.AddDays(2),
                fechaRegistro = DateTime.Today,
                monto = 100m
            };
            Assert.True(ValidationHelper.Validar(valido).EsValido);

            var fechaPasada = new ModeloPruebaFechasYDni
            {
                nombre = "Orden",
                fechaEntrega = hoy.AddDays(-1),
                monto = 100m
            };
            Assert.False(ValidationHelper.Validar(fechaPasada).EsValido);

            var fechaFutura = new ModeloPruebaFechasYDni
            {
                nombre = "Orden",
                fechaRegistro = DateTime.Today.AddDays(5),
                monto = 100m
            };
            Assert.False(ValidationHelper.Validar(fechaFutura).EsValido);

            var anioFueraDeRango = new ModeloPruebaFechasYDni
            {
                nombre = "Orden",
                fechaRegistro = new DateTime(1995, 5, 1),
                monto = 100m
            };
            Assert.False(ValidationHelper.Validar(anioFueraDeRango).EsValido);
        }

        // 8. Logo (URL o ruta local /pictures/)
        [Theory]
        [InlineData("/pictures/logo-empresa.webp", true)]
        [InlineData("https://ejemplo.com/logo.png", true)]
        [InlineData("texto-cualquiera", false)]
        [InlineData("/otra-carpeta/logo.png", false)]
        public void LogoRutaOUrl_ValidaRutasLocalesYUrlsExternas(string logoUrl, bool esperado)
        {
            var cfg = CrearConfiguracionValida();
            cfg.logoUrl = logoUrl;
            Assert.Equal(esperado, ValidationHelper.Validar(cfg).EsValido);
        }

        // 9. Productos y Categorías — rechazo de datos ficticios y aceptación de siglas/códigos legítimos
        [Fact]
        public void Producto_RechazaEntradasFicticiasYAceptaDatosComercialesValidos()
        {
            var invalido = new Producto
            {
                codigoBarras = "645654645645645645656546",
                nombre = "FGHTFGHFTFGHTHTFHT",
                descripcion = "FGDFGDFG",
                idCategoria = 1,
                idUnidadMedida = 1,
                precioCosto = 10m,
                precioVenta = 15m
            };
            var resInvalido = ValidationHelper.Validar(invalido);
            Assert.False(resInvalido.EsValido);
            Assert.True(resInvalido.Errores.Count >= 3);

            var categoriaInvalida = new Categoria
            {
                nombre = "AAAAAAAAAAAAAAAAAAAAAAAAAAAA",
                descripcion = "FGDFGDFG"
            };
            Assert.False(ValidationHelper.Validar(categoriaInvalida).EsValido);

            var valido = new Producto
            {
                codigoBarras = "SKU-USB-001",
                nombre = "Cable USB LED 2m PVC",
                descripcion = "Cable reforzado para carga rápida",
                idCategoria = 1,
                idUnidadMedida = 1,
                precioCosto = 10m,
                precioVenta = 15m
            };
            Assert.True(ValidationHelper.Validar(valido).EsValido);
        }

        // 10. Proveedores — rechazo de los 6 casos inválidos de auditoría
        [Fact]
        public void Proveedor_RechazaTodosLosCasosInvalidosDeAuditoria()
        {
            var invalido = new Proveedor
            {
                ruc = "00000000000",
                razonSocial = "HGFGHGFHFGHFGHFGHGH",
                contacto = "GGGG GGGGG GGGGG",
                telefono = "000000000",
                email = "00000@00000.00000",
                direccion = ".-.-.-.-.-.-.-.-.-.-"
            };
            var res = ValidationHelper.Validar(invalido);
            Assert.False(res.EsValido);
            Assert.True(res.Errores.Count >= 6);
        }

        // 11. Requerimientos de compra — fechas extremas y relación cantidad sugerida vs requerida
        [Fact]
        public void RequerimientoCompra_RechazaFechasAntiguasYExcesosSinJustificacion()
        {
            var fechaAntigua1 = new RequerimientoCompra
            {
                idProducto = 1,
                cantidadSugerida = 9,
                cantidadRequerida = 9,
                fechaRequerida = new DateOnly(532, 11, 30),
                prioridad = "Media"
            };
            Assert.False(ValidationHelper.Validar(fechaAntigua1).EsValido);

            var fechaAntigua2 = new RequerimientoCompra
            {
                idProducto = 1,
                cantidadSugerida = 9,
                cantidadRequerida = 9,
                fechaRequerida = new DateOnly(1534, 11, 30),
                prioridad = "Media"
            };
            Assert.False(ValidationHelper.Validar(fechaAntigua2).EsValido);

            var excesoSinMotivo = new RequerimientoCompra
            {
                idProducto = 1,
                cantidadSugerida = 9,
                cantidadRequerida = 200,
                fechaRequerida = ValidationHelper.HoyPeru().AddDays(3),
                prioridad = "Alta",
                motivo = ""
            };
            Assert.False(ValidationHelper.Validar(excesoSinMotivo).EsValido);

            var excesoConMotivoValido = new RequerimientoCompra
            {
                idProducto = 1,
                cantidadSugerida = 9,
                cantidadRequerida = 200,
                fechaRequerida = ValidationHelper.HoyPeru().AddDays(3),
                prioridad = "Alta",
                motivo = "Reposición especial por campaña navideña de clientes mayoristas"
            };
            Assert.True(ValidationHelper.Validar(excesoConMotivoValido).EsValido);
        }

        // 12. Configuración del sistema — casos inválidos y aceptación de Gmail legítimo
        [Fact]
        public void ConfiguracionEmpresa_RechazaInvalidosYAceptaCorreoGmailLegitimo()
        {
            var invalida = new ConfiguracionEmpresa
            {
                razonSocial = "UY1",
                ruc = "10123456789",
                direccion = "",
                telefono = "",
                moneda = "PEN",
                igv = 18m,
                serieBoleta = "B001",
                serieFactura = "F001",
                correo = "administrador@gmail.com",
                mensajePie = "wrgyy"
            };
            var res = ValidationHelper.Validar(invalida);
            Assert.False(res.EsValido);
            Assert.True(res.Errores.Count >= 3);

            var sinDireccionNiTelefono = CrearConfiguracionValida();
            sinDireccionNiTelefono.direccion = "";
            sinDireccionNiTelefono.telefono = "";
            var resVacios = ValidationHelper.Validar(sinDireccionNiTelefono);
            Assert.False(resVacios.EsValido);
            Assert.Equal(2, resVacios.Errores.Count);

            var validaConGmail = CrearConfiguracionValida();
            validaConGmail.correo = "administrador@gmail.com";
            validaConGmail.mensajePie = "Gracias por su preferencia";
            Assert.True(ValidationHelper.Validar(validaConGmail).EsValido);
        }

        // 13. ListasAlineadas, DecimalesMaximos y razón social opcional para DNI
        [Fact]
        public void ListasAlineadas_DetectaListasNulasOConDistintoTamano()
        {
            Assert.True(ValidationHelper.ListasAlineadas(new[] { 1, 2 }, new[] { 10, 20 }, new[] { 5m, 6m }));
            Assert.True(ValidationHelper.ListasAlineadas((int[]?)null, (int[]?)null));
            Assert.False(ValidationHelper.ListasAlineadas(new[] { 1, 2 }, (int[]?)null));
            Assert.False(ValidationHelper.ListasAlineadas(new[] { 1, 2 }, new[] { 10 }));
        }

        [Fact]
        public void Cliente_RazonSocialOpcionalConDniYObligatoriaConRuc()
        {
            var conDniSinRazon = CrearClienteValido();
            conDniSinRazon.tipoDocumento = "DNI";
            conDniSinRazon.numeroDocumento = "72345678";
            conDniSinRazon.razonSocial = "";
            Assert.True(ValidationHelper.Validar(conDniSinRazon).EsValido);

            var conRucSinRazon = CrearClienteValido();
            conRucSinRazon.tipoDocumento = "RUC";
            conRucSinRazon.numeroDocumento = "20123456786";
            conRucSinRazon.razonSocial = "";
            Assert.False(ValidationHelper.Validar(conRucSinRazon).EsValido);
        }

        [Fact]
        public void DecimalesMaximos_RechazaMasDeDosDecimalesEnProducto()
        {
            Assert.True(ValidationHelper.TieneMaximoDecimales(10.25m));
            Assert.False(ValidationHelper.TieneMaximoDecimales(10.255m));

            var producto = new Producto
            {
                codigoBarras = "SKU-002",
                nombre = "Clavos Acero 2 pulgadas",
                stockActual = 10,
                stockMinimo = 2,
                precioCosto = 5.125m,
                precioVenta = 8.50m,
                idCategoria = 1,
                idUnidadMedida = 1
            };
            Assert.False(ValidationHelper.Validar(producto).EsValido);
        }

        [Fact]
        public void EspacioInicial_RechazaValoresConEspaciosAlInicio()
        {
            Assert.False(ValidationHelper.EsRucPeruanoValido(" 20100047218"));
            Assert.False(ValidationHelper.EsDocumentoValido("DNI", " 72345678"));
            Assert.False(ValidationHelper.EsTelefonoValido(" 956521578"));
            Assert.False(ValidationHelper.EsCorreoValido(" usuario@dominio.com"));
            Assert.False(ValidationHelper.EsCodigoProductoValido(" SKU-001"));
            Assert.False(ValidationHelper.EsTextoSignificativo(" Cemento Sol", 3, 3));

            var cliente = CrearClienteValido();
            cliente.numeroDocumento = " 72345678";
            Assert.False(ValidationHelper.Validar(cliente).EsValido);
        }
    }
}
