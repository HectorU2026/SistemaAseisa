namespace Abstracciones.Modelos;

public class TablaDinamicaRequest
{
    public string Vista { get; set; } = string.Empty;
    public List<string> Filas { get; set; } = new();
    public List<string> Columnas { get; set; } = new();
    public string CampoValor { get; set; } = string.Empty;
    public string FuncionResumen { get; set; } = "Suma"; // Suma, Conteo, Promedio, Minimo, Maximo
    public List<TablaDinamicaFiltro> Filtros { get; set; } = new();
    public int Limite { get; set; } = 5000;
}

public class TablaDinamicaFiltro
{
    public string Columna { get; set; } = string.Empty;
    public string Operador { get; set; } = "="; // =, !=, contiene, >, <, >=, <=
    public string Valor { get; set; } = string.Empty;
}

public class TablaDinamicaResponse
{
    public string Vista { get; set; } = string.Empty;
    public string Modulo { get; set; } = string.Empty;
    public string CampoValor { get; set; } = string.Empty;
    public string EtiquetaValor { get; set; } = string.Empty;
    public string FuncionResumen { get; set; } = string.Empty;
    public List<string> EncabezadosFilas { get; set; } = new();
    public List<string> EncabezadosColumnas { get; set; } = new();
    public List<TablaDinamicaFila> Filas { get; set; } = new();
    public Dictionary<string, decimal> TotalesPorColumna { get; set; } = new();
    public decimal TotalGeneral { get; set; }
    public int RegistrosProcesados { get; set; }
    public DateTime FechaGeneracion { get; set; } = DateTime.Now;
}

public class TablaDinamicaFila
{
    public List<string> EtiquetasFila { get; set; } = new();
    public Dictionary<string, decimal?> Celdas { get; set; } = new();
    public decimal TotalFila { get; set; }
}