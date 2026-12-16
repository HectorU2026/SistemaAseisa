using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Abstracciones.Modelos
{
    public class EstadoResultadosFiltro
    {
        [Required(ErrorMessage = "La fecha de inicio del período es obligatoria.")]
        public DateTime FechaInicio1 { get; set; }

        [Required(ErrorMessage = "La fecha de fin del período es obligatoria.")]
        public DateTime FechaFin1 { get; set; }

        public DateTime? FechaInicio2 { get; set; }
        public DateTime? FechaFin2 { get; set; }

        public bool IncluirSinMovimiento { get; set; } = false;
    }

    public class EstadoResultadosDetalle
    {
        public string CodigoCuenta { get; set; } = string.Empty;
        public string NombreCuenta { get; set; } = string.Empty;
        public string Clasificacion { get; set; } = string.Empty; // Ingresos, Costos, Gastos
        public int Nivel { get; set; }
        public decimal MontoActual { get; set; }
        public decimal MontoAnterior { get; set; }
        public decimal Variacion { get; set; }
        public decimal PorcentajeVariacion { get; set; }
    }

    public class EstadoResultadosResumen
    {
        public decimal TotalIngresosActual { get; set; }
        public decimal TotalCostosActual { get; set; }
        public decimal TotalGastosActual { get; set; }
        public decimal ResultadoNetoActual { get; set; }
        public string TipoResultadoActual { get; set; } = "Equilibrado"; // Utilidad | Pérdida | Equilibrado

        public decimal TotalIngresosAnterior { get; set; }
        public decimal TotalCostosAnterior { get; set; }
        public decimal TotalGastosAnterior { get; set; }
        public decimal ResultadoNetoAnterior { get; set; }
        public string TipoResultadoAnterior { get; set; } = "Equilibrado";

        public decimal VariacionNeta { get; set; }
        public decimal PorcentajeVariacionNeta { get; set; }
        public bool EsComparativo { get; set; }
        public bool TieneMovimientos { get; set; }
        public string? Mensaje { get; set; }
    }

    public class EstadoResultadosResponse
    {
 public string Moneda {get;set;}=string.Empty;
        public List<EstadoResultadosDetalle> Detalle { get; set; } = new();
        public EstadoResultadosResumen Resumen { get; set; } = new();
    }
}
