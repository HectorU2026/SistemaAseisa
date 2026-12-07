namespace Abstracciones.Modelos;

public class ProductoFiltro
{
    public int? IdEmpresa { get; set; }
    public string? Nombre { get; set; }
    public int? Pagina { get; set; }
    public int? TamanoPagina { get; set; }
}

public class ProductoCatalogoItem
{
    public int IdProducto { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string TipoProducto { get; set; } = string.Empty;
    public string PoliticaFacturacion { get; set; } = string.Empty;
    public decimal PrecioVenta { get; set; }
    public int? IdImpuestoVenta {get;set;}
        public int? IdImpuestoCompra {get;set;}
        public decimal PorcentajeImpuestoVenta { get; set; }
    public decimal? CostoPromedio { get; set; }
    public decimal PorcentajeImpuestoCompra { get; set; }
    public string? Descripcion { get; set; }
    public decimal? Peso { get; set; }
    public decimal? Volumen { get; set; }
    public int TiempoEntrega { get; set; }
    public int IdCuentaIngreso { get; set; }
    public string CuentaIngreso { get; set; } = string.Empty;
    public int IdCuentaGasto { get; set; }
    public string CuentaGasto { get; set; } = string.Empty;
    public int IdEstado { get; set; }
    public string Estado { get; set; } = string.Empty;
}

public class ProductoCatalogoRespuesta
{
    public int Pagina { get; set; }
    public int TamanoPagina { get; set; }
    public int Total { get; set; }
    public List<ProductoCatalogoItem> Items { get; set; } = new();
}

public class BodegaCatalogoItem
{
    public int IdBodega { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
}

public class EstadoProductoItem
{
    public int IdEstado { get; set; }
    public string NombreEstado { get; set; } = string.Empty;
}

public class CuentaProductoItem
{
    public int IdCuentaContable { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
}

public class ProductoExistenciaDetalle
{
    public int IdBodega { get; set; }
    public string Bodega { get; set; } = string.Empty;
    public decimal CantidadDisponible { get; set; }
}

public class ProductoDetalle
{
    public int IdProducto { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string TipoProducto { get; set; } = string.Empty;
    public string PoliticaFacturacion { get; set; } = string.Empty;
    public decimal PrecioVenta { get; set; }
    public int? IdImpuestoVenta {get;set;}
        public int? IdImpuestoCompra {get;set;}
        public decimal PorcentajeImpuestoVenta { get; set; }
    public decimal? CostoPromedio { get; set; }
    public decimal PorcentajeImpuestoCompra { get; set; }
    public string? Descripcion { get; set; }
    public decimal? Peso { get; set; }
    public decimal? Volumen { get; set; }
    public int TiempoEntrega { get; set; }
    public int IdCuentaIngreso { get; set; }
    public string CuentaIngreso { get; set; } = string.Empty;
    public int IdCuentaGasto { get; set; }
    public string CuentaGasto { get; set; } = string.Empty;
    public int IdEstado { get; set; }
    public string Estado { get; set; } = string.Empty;
    public List<ProductoExistenciaDetalle> Existencias { get; set; } = new();
}

public class ProductoEscritura
{
    public int IdEmpresa { get; set; }
    public int? IdProducto { get; set; }
    public string? Codigo { get; set; }
    public string? Nombre { get; set; }
    public string? Descripcion { get; set; }
    public string? TipoProducto { get; set; }
    public decimal? PrecioVenta { get; set; }
    public int? IdImpuestoVenta {get;set;}
        public int? IdImpuestoCompra {get;set;}
        public decimal? PorcentajeImpuestoVenta { get; set; }
    public decimal? CostoPromedio { get; set; }
    public decimal? PorcentajeImpuestoCompra { get; set; }
    public string? PoliticaFacturacion { get; set; }
    public decimal? Peso { get; set; }
    public decimal? Volumen { get; set; }
    public int? TiempoEntrega { get; set; }
    public int? IdCuentaIngreso { get; set; }
    public int? IdCuentaGasto { get; set; }
    public int? IdBodega { get; set; }
    public decimal? Cantidad { get; set; }
    public int? IdEstado { get; set; }
}

public class BodegaRegistro
{
    public string? Codigo { get; set; }
    public string? Nombre { get; set; }
    public string? Ubicacion { get; set; }
    public int IdEstado { get; set; }
}

public class ExistenciaConsulta
{
    public int IdProducto { get; set; }
    public int IdBodega { get; set; }
    public decimal CantidadDisponible { get; set; }
    public decimal CantidadReservada { get; set; }
}

public class ContactoIngresoItem
{
    public int IdContacto { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string RolContacto { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
}

public class InventarioFisicoRegistro
{
    public int? IdProducto { get; set; }
    public int? IdBodega { get; set; }
    public decimal? CantidadDelInventario { get; set; }
    public decimal? ContadoFisicamente { get; set; }
}

public class IngresoProductoListadoItem
{
    public int IdIngresoProducto { get; set; }
    public DateTime FechaEntrega { get; set; }
    public DateTime FechaCreacion { get; set; }
    public int IdProducto { get; set; }
    public string CodigoProducto { get; set; } = string.Empty;
    public string NombreProducto { get; set; } = string.Empty;
    public int IdBodega { get; set; }
    public string CodigoBodega { get; set; } = string.Empty;
    public string NombreBodega { get; set; } = string.Empty;
    public string TipoOperacion { get; set; } = string.Empty;
    public decimal Cantidad { get; set; }
    public int IdContacto { get; set; }
    public string NombreContacto { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
}

public class IngresoProductoDetalle
{
    public int IdIngresoProducto { get; set; }
    public int IdEmpresa { get; set; }
    public int IdProducto { get; set; }
    public string CodigoProducto { get; set; } = string.Empty;
    public string NombreProducto { get; set; } = string.Empty;
    public int IdBodega { get; set; }
    public string CodigoBodega { get; set; } = string.Empty;
    public string NombreBodega { get; set; } = string.Empty;
    public int IdUsuario { get; set; }
    public string NombreUsuario { get; set; } = string.Empty;
    public int IdContacto { get; set; }
    public string NombreContacto { get; set; } = string.Empty;
    public DateTime FechaEntrega { get; set; }
    public DateTime FechaCreacion { get; set; }
    public string TipoOperacion { get; set; } = string.Empty;
    public decimal Cantidad { get; set; }
    public string? CotizacionCompra { get; set; }
    public int? IdCotizacion { get; set; }
    public int? IdDistribucionAnalitica { get; set; }
    public string Estado { get; set; } = string.Empty;
    public decimal? CantidadDisponible { get; set; }
    public decimal? CantidadReservada { get; set; }
}

public class IngresoProductoListadoRespuesta
{
    public int Pagina { get; set; }
    public int TamanoPagina { get; set; }
    public int Total { get; set; }
    public IEnumerable<IngresoProductoListadoItem> Items { get; set; } = [];
}

public class IngresoProductoRegistro
{
    public int IdEmpresa { get; set; }
    public int IdProducto { get; set; }
    public int IdBodega { get; set; }
    public int IdUsuario { get; set; }
    public int IdContacto { get; set; }
    public DateTime FechaEntrega { get; set; }
    public string TipoOperacion { get; set; } = string.Empty;
    public decimal? Cantidad { get; set; }
    public string? CotizacionCompra { get; set; }
        public int? IdOrdenCompra {get;set;}
        public Guid? ClaveOperacion {get;set;}
    public string Estado { get; set; } = string.Empty;
}
