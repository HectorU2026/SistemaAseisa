using System;
using System.Collections.Generic;
using System.Text;

namespace Abstracciones.Modelos
{
    public class AdHocRequest
    {
        public List<AdHocColumnaRequest> Columnas { get; set; } = new();
        public int Limite { get; set; } = 1000;
        public string? ConsultaId { get; set; }
        [System.Text.Json.Serialization.JsonIgnore] public bool Truncado { get; set; }
    }

    public class AdHocColumnaRequest
    {
        public string Vista { get; set; } = string.Empty;
        public string Columna { get; set; } = string.Empty;
    }

    public class AdHocFiltro
    {
        public int Id { get; set; }
        public string Columna { get; set; } = string.Empty;
        public string Operador { get; set; } = "="; 
        public string Valor { get; set; } = string.Empty;
    }

    public class DiccionarioColumna
    {
        public string Columna { get; set; } = string.Empty;
        public string NombreAmigable { get; set; } = string.Empty;
        public string TipoDato { get; set; } = string.Empty;
        public bool EsMedida { get; set; }
    }

    public class DiccionarioVista
    {
        public string Modulo { get; set; } = string.Empty;
        public string Vista { get; set; } = string.Empty;
        public List<DiccionarioColumna> Columnas { get; set; } = new();
    }
}
