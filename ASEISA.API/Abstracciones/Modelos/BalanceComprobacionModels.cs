using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Abstracciones.Modelos
{
    public class BalanceComprobacionFiltro
    {
        [Required(ErrorMessage = "La fecha de inicio es obligatoria.")]
        public DateTime FechaInicio { get; set; }

        [Required(ErrorMessage = "La fecha de fin es obligatoria.")]
        public DateTime FechaFin { get; set; }

        [StringLength(50)]
        public string? CodigoCuentaInicio { get; set; }

        [StringLength(50)]
        public string? CodigoCuentaFin { get; set; }

        public bool IncluirSinMovimiento { get; set; } = false;
    }

    public class BalanceComprobacionDetalle
    {
        public string CodigoCuenta { get; set; } = string.Empty;
        public string NombreCuenta { get; set; } = string.Empty;
        public string TipoCuenta { get; set; } = string.Empty;
        public string Naturaleza { get; set; } = string.Empty;
        public int Nivel { get; set; }
        public decimal SaldoInicial { get; set; }
        public decimal Debitos { get; set; }
        public decimal Creditos { get; set; }
        public decimal SaldoFinal { get; set; }
    }

    public class BalanceComprobacionResumen
    {
        public decimal TotalSaldoInicial { get; set; }
        public decimal TotalDebitos { get; set; }
        public decimal TotalCreditos { get; set; }
        public decimal TotalSaldoFinal { get; set; }
        public decimal Diferencia { get; set; }
        public bool EstaCuadrado { get; set; } = true;
        public bool TieneMovimientos { get; set; }
        public string? Mensaje { get; set; }
    }

    public class BalanceComprobacionResponse
    {
 public string Moneda {get;set;}=string.Empty;
        public List<BalanceComprobacionDetalle> Detalle { get; set; } = new();
        public BalanceComprobacionResumen Resumen { get; set; } = new();
    }
}
