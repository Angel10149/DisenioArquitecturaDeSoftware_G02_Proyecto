namespace AppWeb.Validations
{
    /// <summary>
    /// Topes máximos del negocio, centralizados para que modelos, controladores y servicios
    /// usen los mismos valores. Evitan montos o cantidades absurdas (por ejemplo, 2 147 483 647 unidades)
    /// y desbordes en las columnas decimal(18,2) de la base de datos.
    /// </summary>
    public static class LimitesNegocio
    {
        /// <summary>Cantidad máxima de unidades por línea de venta, cotización, orden o requerimiento.</summary>
        public const int CantidadMaximaPorLinea = 99_999;

        /// <summary>Stock máximo (actual o mínimo) que puede registrarse para un producto.</summary>
        public const int StockMaximo = 999_999;

        /// <summary>Precio unitario máximo permitido (costo o venta).</summary>
        public const double PrecioMaximo = 999_999.99;

        /// <summary>Precio unitario mínimo permitido: un producto no puede costar ni venderse a S/ 0.</summary>
        public const double PrecioMinimo = 0.01;

        /// <summary>Monto máximo que se puede recibir en caja por un cobro.</summary>
        public const decimal MontoRecibidoMaximo = 9_999_999.99m;

        /// <summary>Cantidad máxima de decimales en precios, costos, descuentos y montos.</summary>
        public const int DecimalesMonetarios = 2;

        /// <summary>
        /// Largo máximo del texto de búsqueda. Un texto más largo no puede coincidir con ninguna columna
        /// buscada y, sin este tope, SQL Server lanza "Los datos de cadena o binarios se truncarían".
        /// </summary>
        public const int LongitudMaximaBusqueda = 100;
    }
}
