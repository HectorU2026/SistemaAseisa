using System.ComponentModel.DataAnnotations;
using System.Globalization;
namespace Abstracciones.Modelos;
public sealed class AnalisisVentasFiltro : IValidatableObject
{
 public DateTime Desde { get; set; } = new(DateTime.Today.Year, DateTime.Today.Month, 1);
 public DateTime Hasta { get; set; } = DateTime.Today;
 public string[] Estados { get; set; } = [];
 [StringLength(150, ErrorMessage="La búsqueda admite hasta 150 caracteres.")] public string? Busqueda { get; set; }
 public string Orden { get; set; } = "fecha";
 public bool Descendente { get; set; } = true;
 [Range(1,int.MaxValue)] public int Pagina { get; set; } = 1;
 [Range(1,100)] public int TamanoPagina { get; set; } = 20;
 public IEnumerable<ValidationResult> Validate(ValidationContext context)
 {
  if(Desde == default || Hasta == default || Desde.Date > Hasta.Date || Hasta.Date >= DateTime.MaxValue.Date)
   yield return new("Indique un rango de fechas válido; la fecha inicial no puede superar la final.");
  if(!new[]{"fecha","numero","cliente","etapa","estado","moneda","total"}.Contains(Orden))
   yield return new("Seleccione un ordenamiento válido.",[nameof(Orden)]);
  if(Estados == null || Estados.Length > 100 || Estados.Any(x=>string.IsNullOrWhiteSpace(x)||x.Length>30))
   yield return new("Seleccione estados válidos.",[nameof(Estados)]);
 }
}
public sealed class EstadoReporteVentas
{
 public string Clave {get;set;}="";
 public string Nombre {get;set;}="";
 public string Catalogo {get;set;}="";
 public string Grupo => Clave.StartsWith("F:",StringComparison.Ordinal) ? "Facturas" : "Cotizaciones y órdenes";
 public string Etiqueta => $"{Catalogo}: {Nombre}";
}
public sealed class OperacionReporteVentas
{
 public string Clave {get;set;}="";
 public string Operacion {get;set;}="";
 public string Numero {get;set;}="";
 public string? Referencia {get;set;}
 public string OrigenComercial => string.IsNullOrWhiteSpace(Referencia) ? "—" : Referencia;
 public int IdCliente {get;set;}
 public string Cliente {get;set;}="";
 public DateTime Fecha {get;set;}
 public string Etapa {get;set;}="";
 public string Estado {get;set;}="";
 public string Moneda {get;set;}="";
 public decimal? TipoCambio {get;set;}
 public decimal Subtotal {get;set;}
 public decimal Descuento {get;set;}
 public decimal Impuesto {get;set;}
 public decimal Total {get;set;}
 public bool EsOrden {get;set;}
 public bool EsFacturada {get;set;}
}
public sealed class ResumenVentasMoneda
{
 public string Moneda {get;set;}="";
 public int Ordenes {get;set;}
 public int Facturas {get;set;}
 public decimal? TotalVendido {get;set;}
 public decimal? ImpuestoVendido {get;set;}
}
public sealed class AnalisisVentasResponse
{
 public string Empresa {get;set;}="";
 public List<EstadoReporteVentas> Estados {get;set;}=[];
 public List<OperacionReporteVentas> Operaciones {get;set;}=[];
 public List<ResumenVentasMoneda> Resumen {get;set;}=[];
 public int TotalRegistros {get;set;}
 public int TotalOrdenes {get;set;}
}
public static class PresentacionReporteVentas
{
 public static string Importe(decimal? valor,string moneda)=>PresentacionReportes.Importe(valor,moneda);
 public static string NombreArchivo(string empresa,DateTime fecha,string extension)
 {
  var seguro=new string(empresa.Where(c=>char.IsLetterOrDigit(c)||c=='-').Take(65).ToArray());
  return $"AnalisisVentas_{(seguro.Length==0 ? "Empresa" : seguro)}_{fecha:yyyyMMdd_HHmmss}.{extension}";
 }
}

// Reglas de presentación compartidas; no realizan cálculos ni cambian los valores históricos.
public static class PresentacionReportes
{
 public const string ReglasVentas="El total vendido incluye únicamente facturas Emitidas o Pagadas, sin sumar nuevamente sus cotizaciones u órdenes. Los importes son brutos, incluyen impuestos y no descuentan notas de crédito. Las monedas se presentan por separado; no se consolidan importes cuya moneda no esté documentada.";
 public static string Simbolo(string moneda)=>moneda switch {"CRC"=>"₡","USD"=>"$",_=>""};
 public static string Importe(decimal? valor,string moneda)=>valor.HasValue ? $"{moneda} {Simbolo(moneda)}{valor.Value.ToString("N2",CultureInfo.GetCultureInfo("es-CR"))}" : "Sin moneda documentada";
 public static string FormatoExcel(string moneda)
 {
  var simbolo=Simbolo(moneda);
  return (simbolo.Length==0 ? "" : $"\"{simbolo}\" ")+"#,##0.00;[Red]"+(simbolo.Length==0 ? "" : $"\"{simbolo}\" ")+"-#,##0.00";
 }
 public static string ClaseEstado(string estado)=>estado.Trim().ToLowerInvariant() switch
 {
  "cancelada" or "cancelado" or "rechazada" or "inactiva"=>"rep-estado-peligro",
  "emitida" or "pagada" or "facturado"=>"rep-estado-exito",
  "orden de venta" or "cotización enviada"=>"rep-estado-info",
  _=>"rep-estado-neutro"
 };
}
