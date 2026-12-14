using System;
using System.Collections.Generic;

namespace Abstracciones.Modelos
{
    public class ReporteCuentaPorCobrarRequest
    {
        public int? IdCliente { get; set; }
        public bool SoloVencidas { get; set; } = false;
        public DateTime? FechaCorte { get; set; }
    }

    public class ReporteCuentaPorCobrarResponse
    {
        public ReporteCuentaPorCobrarResumen Resumen { get; set; } = new();
        public List<ReporteCuentaPorCobrarCliente> Clientes { get; set; } = new();
    }

    public class ReporteCuentaPorCobrarResumen
    {
        // Referencia empresarial para reportes vacíos; no sustituye monedas documentadas.
        public string? MonedaBase { get; set; }
        public DateTime FechaCorte { get; set; }
        public decimal? TotalPorCobrar { get; set; }
        public decimal? TotalVencido { get; set; }
        public decimal? TotalVigente { get; set; }
        public List<ReporteCuentaPorCobrarTotalMoneda> TotalesPorMoneda {get;set;} = new();
        public int CantidadFacturas { get; set; }
        public string? Mensaje { get; set; }
    }

    public class ReporteCuentaPorCobrarCliente
    {
        public int IdCliente { get; set; }
        public string NombreCliente { get; set; } = string.Empty;
        public string Moneda {get;set;}="SIN DOCUMENTAR";
        public decimal TotalAdeudado { get; set; }
        public decimal TotalVencido { get; set; }
        public decimal TotalVigente { get; set; }
        public List<ReporteCuentaPorCobrarDetalle> Facturas { get; set; } = new();
    }

    public class ReporteCuentaPorCobrarDetalle
    {
        public int IdCliente { get; set; }
        public string Cliente { get; set; } = string.Empty;
        public int IdCuentaCobrar { get; set; }
        public int IdFactura { get; set; }
        public string Moneda {get;set;}="SIN DOCUMENTAR";
        public string NumeroFactura { get; set; } = string.Empty;
        public DateTime FechaEmision { get; set; }
        public DateTime FechaVencimiento { get; set; }
        public decimal MontoOriginal { get; set; }
        public decimal MontoPagado { get; set; }
        public decimal SaldoPendiente { get; set; }
        public string EstadoVencimiento { get; set; } = string.Empty; // Vencida | Vigente
        public int DiasAtraso { get; set; }

        public decimal PorcentajePagado => MontoOriginal > 0
            ? Math.Round((MontoPagado / MontoOriginal) * 100, 2)
            : 0;
    }
}