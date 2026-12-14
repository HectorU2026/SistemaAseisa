using System;
using System.Collections.Generic;
using System.Text;

namespace Abstracciones.Modelos
{
    public class FlujoEfectivoRequest
    {
        public DateTime FechaInicio { get; set; }
        public DateTime FechaFin { get; set; }

        public bool IncluirPendientes { get; set; } = true;
    }

    public class FlujoEfectivoCategoria
    {
        public string Categoria { get; set; } = string.Empty;
        public decimal Entradas { get; set; }
        public decimal Salidas { get; set; }
        public decimal FlujoNeto { get; set; }
    }

    public class FlujoEfectivoResumen
    {
        public decimal SaldoInicial { get; set; }
        public decimal VariacionNeta { get; set; }
        public decimal SaldoFinal { get; set; }
        public string Moneda { get; set; } = string.Empty;
        public bool SinMovimientos { get; set; }
        public string? Mensaje { get; set; }
        public bool IncluyePendientes { get; set; }
    }

    public class FlujoEfectivoConciliacion
    {
        public string EstadoConciliacion { get; set; } = string.Empty;   
        public int Movimientos { get; set; }
        public decimal Neto { get; set; }
        public bool Incluido { get; set; }
    }

    public class FlujoEfectivoResponse
    {
 public string Moneda {get;set;}=string.Empty;
        public List<FlujoEfectivoCategoria> Categorias { get; set; } = new();
        public FlujoEfectivoResumen Resumen { get; set; } = new();
        public List<FlujoEfectivoConciliacion> Conciliacion { get; set; } = new();
    }
}
