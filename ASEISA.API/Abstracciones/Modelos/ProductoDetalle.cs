using System.Collections.Generic;

namespace Abstracciones.Modelos
{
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
}
