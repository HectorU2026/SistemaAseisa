using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace Abstracciones.Modelos
{


    public class DepreciacionHistorialResponse
    {
        [JsonPropertyName("id_depreciacion")]
        public int IdDepreciacion { get; set; }

        [JsonPropertyName("id_activo_fijo")]
        public int IdActivoFijo { get; set; }

        [JsonPropertyName("nombre_activo")]
        public string? NombreActivo { get; set; }

        [JsonPropertyName("costo_adquisicion")]
        public decimal CostoAdquisicion { get; set; }

        [JsonPropertyName("periodo")]
        public string Periodo { get; set; } = string.Empty;

        [JsonPropertyName("monto_despreciacion")]
        public decimal MontoDespreciacion { get; set; }

        [JsonPropertyName("depreciacion_acumulada")]
        public decimal DepreciacionAcumulada { get; set; }

        [JsonPropertyName("valor_en_libros")]
        public decimal ValorEnLibros { get; set; }

        [JsonPropertyName("fecha_calculo")]
        public DateTime FechaCalculo { get; set; }

        [JsonPropertyName("estado")]
        public string? Estado { get; set; }
    }
}