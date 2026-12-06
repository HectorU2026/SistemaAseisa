using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Abstracciones.Modelos
{
    public class FacturaFiltro
    {
        [Range(1, int.MaxValue)]
        public int? IdEstadoFactura { get; set; }

        [StringLength(200)]
        public string? NombreCliente { get; set; }

        [StringLength(50, ErrorMessage = "El número de factura no puede superar 50 caracteres.")]
        public string? NumeroFactura { get; set; }

        public DateTime? FechaEmisionDesde { get; set; }

        public DateTime? FechaEmisionHasta { get; set; }
    }

    public class FacturaListado
    {
        public int IdFactura { get; set; }
        public string NumeroFactura { get; set; }
        public string NombreCliente { get; set; }
        public string? CondicionVenta { get; set; }
        public int IdEstadoFactura { get; set; }
        public string Estado { get; set; }
        public DateTime FechaEmision { get; set; }
        public DateTime? FechaVencimiento { get; set; }
        public int? IdTerminoPago { get; set; }
        public string? TerminoPagoNombre { get; set; }
        public decimal Total { get; set; }
    }

    public class EstadoFactura
    {
        public int IdEstadoFactura { get; set; }
        public string NombreEstado { get; set; } = string.Empty;
    }

    public class FacturaProducto
    {
        public int IdProducto { get; set; }
        public string Codigo { get; set; }
        public string Nombre { get; set; }
        public decimal Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal? PorcentajeDescuento { get; set; }
        public decimal? PorcentajeImpuesto { get; set; }
        public decimal Subtotal { get; set; }
    }

    public class FacturaMovimientoContable
    {
        public int IdAsiento { get; set; }
        public int IdCuentaContable { get; set; }
        public string Codigo { get; set; }
        public string Nombre { get; set; }
        public string? Descripcion { get; set; }
        public decimal Debe { get; set; }
        public decimal Haber { get; set; }
    }

    public class FacturaAsiento
    {
        public int IdAsiento { get; set; }
        public string NumeroAsiento { get; set; }
        public DateTime FechaAsiento { get; set; }
        public string? Descripcion { get; set; }
        public string? TipoOrigen { get; set; }
        public decimal TotalDebe { get; set; }
        public decimal TotalHaber { get; set; }
        public int IdEstado { get; set; }
        public string Estado { get; set; }
        public List<FacturaMovimientoContable> Movimientos { get; set; } = new();
    }

    public class FacturaDetalle
    {
        public int IdFactura { get; set; }
        public int IdEmpresa { get; set; }
        public int IdVenta { get; set; }
        public int IdUsuario { get; set; }
        public int IdCliente { get; set; }
        public int? IdCotizacion { get; set; }
        public string NombreCliente { get; set; }
        public string Identificacion { get; set; }
        public string? CorreoCliente { get; set; }
        public string NumeroFactura { get; set; }
        public string? NumeroComprobante { get; set; }
        public string? CondicionVenta { get; set; }
        public string? TipoFactura { get; set; }
        public DateTime FechaEmision { get; set; }
        public DateTime? FechaVencimiento { get; set; }
        public int? IdTerminoPago { get; set; }
        public string? TerminoPagoNombre { get; set; }
        public string? Moneda { get; set; }
        public decimal? TipoCambio { get; set; }
        public decimal Subtotal { get; set; }
        public decimal Impuesto { get; set; }
        public decimal Descuento { get; set; }
        public decimal Total { get; set; }
        public decimal SaldoPendiente { get; set; }
        public string? MotivoAnulacion { get; set; }
        public int IdEstadoFactura { get; set; }
        public string Estado { get; set; }
        public byte[] VersionFila { get; set; }
        public List<FacturaProducto> Productos { get; set; } = new();
        public FacturaAsiento? Asiento { get; set; }
    }

    public class FacturaCambioEstadoRequest
    {
        [Required]
        public byte[] VersionFila { get; set; }
    }

    public class FacturaInactivarRequest
    {
        [Required]
        public byte[] VersionFila { get; set; }

        [Required(ErrorMessage = "El motivo de anulación es obligatorio")]
        [MinLength(1, ErrorMessage = "El motivo de anulación es obligatorio")]
        [StringLength(500, ErrorMessage = "El motivo de anulación no puede superar 500 caracteres")]
        public string MotivoAnulacion { get; set; }
    }

    public class FacturaCambioEstadoResultado
    {
        public int Codigo { get; set; }
        public string Mensaje { get; set; }
        public int? IdFactura { get; set; }
        public string? NumeroFactura { get; set; }
        public string? Estado { get; set; }
        public byte[]? VersionFila { get; set; }
    }

    public class FacturaPagoRequest
    {
        public Guid? ClaveOperacion {get;set;}

        [Required(ErrorMessage = "Por favor, rellene los campos obligatorios")]
        [Range(typeof(decimal), "0.01", "79228162514264337593543950335", ParseLimitsInInvariantCulture = true, ErrorMessage = "Por favor, rellene los campos obligatorios")]
        public decimal? Monto { get; set; }

        [Required(ErrorMessage = "Por favor, rellene los campos obligatorios")]
        [StringLength(50, ErrorMessage = "Por favor, rellene los campos obligatorios")]
        public string MetodoPago { get; set; }
    }

    public class FacturaPagoResultado
    {
        public int Codigo { get; set; }
        public string Mensaje { get; set; }
        public int? IdFactura { get; set; }
        public string? NumeroFactura { get; set; }
        public string? Estado { get; set; }
        public decimal? SaldoPendiente { get; set; }
        public int? IdPagoCliente { get; set; }
        public byte[]? VersionFila { get; set; }
    }

    public class FacturaNotaCreditoRequest
    {
        [Required(ErrorMessage = "Por favor, rellene los campos obligatorios")]
        [StringLength(500, ErrorMessage = "Por favor, rellene los campos obligatorios")]
        public string Motivo { get; set; }

        [Required(ErrorMessage = "Por favor, rellene los campos obligatorios")]
        [Range(typeof(decimal), "0.01", "79228162514264337593543950335", ParseLimitsInInvariantCulture = true, ErrorMessage = "Por favor, rellene los campos obligatorios")]
        public decimal? Monto { get; set; }

        [StringLength(500)]
        public string? DescripcionAdicional { get; set; }
    }

    public class FacturaNotaCreditoResultado
    {
        public int Codigo { get; set; }
        public string Mensaje { get; set; }
        public int? IdNotaCredito { get; set; }
        public string? NumeroNotaCredito { get; set; }
        public int? IdFactura { get; set; }
        public string? NumeroFactura { get; set; }
        public decimal? Monto { get; set; }
    }
}
