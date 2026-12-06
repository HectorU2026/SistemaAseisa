using System;
using System.Collections.Generic;
using System.Text;

namespace Abstracciones.Modelos
{
    public class IngresoProducto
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
        public int? IdCotizacion { get; set; }
        public int? IdDistribucionAnalitica { get; set; }
        public string Estado { get; set; } = string.Empty;
    }

    public class IngresoProductoFiltro
    {
        public string? Busqueda { get; set; }
        public int? IdBodega { get; set; }
        public string? TipoOperacion { get; set; }
        public string? Estado { get; set; }
        public DateTime? FechaEntregaDesde { get; set; }
        public DateTime? FechaEntregaHasta { get; set; }
        public int? Pagina { get; set; }
        public int? TamanoPagina { get; set; }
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

    public class IngresoProductoListadoRespuesta
    {
        public int Pagina { get; set; }
        public int TamanoPagina { get; set; }
        public int Total { get; set; }
        public IEnumerable<IngresoProductoListadoItem> Items { get; set; } = [];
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
}
