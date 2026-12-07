using System.ComponentModel.DataAnnotations;
namespace Abstracciones.Modelos;
public sealed class AnalisisComprasFiltro:IValidatableObject
{
 public DateTime Desde{get;set;}=new(DateTime.Today.Year,DateTime.Today.Month,1);
 public DateTime Hasta{get;set;}=DateTime.Today;
 [Range(1,int.MaxValue)]public int? IdProveedor{get;set;}
 public int[] Estados{get;set;}=[];
 [StringLength(150)]public string? Busqueda{get;set;}
 public string Orden{get;set;}="fecha";
 public bool Descendente{get;set;}=true;
 [Range(1,int.MaxValue)]public int Pagina{get;set;}=1;
 [Range(1,100)]public int TamanoPagina{get;set;}=20;
 public IEnumerable<ValidationResult> Validate(ValidationContext contexto){
  if(Desde==default||Hasta==default||Desde.Date>Hasta.Date||Hasta.Date>=DateTime.MaxValue.Date)yield return new("Indique un rango de fechas válido; la fecha inicial no puede superar la final.");
  if(!new[]{"fecha","numero","proveedor","estado","moneda","total"}.Contains(Orden))yield return new("Seleccione un ordenamiento válido.");
  if(Estados==null||Estados.Length>100||Estados.Any(x=>x<=0))yield return new("Seleccione estados válidos.");
 }
}
public sealed class EstadoReporteCompras{public int IdEstado{get;set;}public string Nombre{get;set;}="";}
public sealed class ProveedorReporteItem{public int IdProveedor{get;set;}public string Nombre{get;set;}="";}
public class CatalogosComprasReporte{
 public List<EstadoReporteCompras> Estados{get;set;}=[];
 public List<ProveedorReporteItem> Proveedores{get;set;}=[];
}
public sealed class OperacionReporteCompras{
 public int IdOrden{get;set;}public string Numero{get;set;}="";public int IdProveedor{get;set;}public string Proveedor{get;set;}="";
 public DateTime Fecha{get;set;}public string Estado{get;set;}="";public int IdEstado{get;set;}public string Moneda{get;set;}="";
 public string? Factura{get;set;}public bool EsOrden{get;set;}public bool EsFacturada{get;set;}
 public decimal Subtotal{get;set;}public decimal Descuento{get;set;}public decimal Impuesto{get;set;}public decimal Total{get;set;}
}
public sealed class ResumenComprasMoneda{
 public string Moneda{get;set;}="";public int Ordenes{get;set;}public int Facturas{get;set;}public decimal? TotalComprado{get;set;}public decimal? ImpuestoComprado{get;set;}
}
public sealed class AnalisisComprasResponse:CatalogosComprasReporte{
 public string Empresa{get;set;}="";public List<OperacionReporteCompras> Operaciones{get;set;}=[];public List<ResumenComprasMoneda> Resumen{get;set;}=[];
 public int TotalRegistros{get;set;}public int TotalOrdenes{get;set;}public int SinMoneda{get;set;}
}
public static class PresentacionComprasReporte{
 public const string Reglas="El período corresponde a la fecha de emisión de la orden. Solicitudes y cancelaciones se muestran, pero no son compras facturadas. El monto total comprado incluye sólo facturas de proveedor vinculadas, una vez por orden, con impuestos y descuentos históricos. No se suman recepciones, pagos ni obligaciones. La moneda procede exclusivamente de la factura; no se utiliza la moneda actual de la empresa para atribuirla a documentos históricos. Los importes sin moneda documentada se muestran individualmente, pero no se consolidan. El nombre del proveedor es el actual del catálogo.";
 public static bool MostrarTarjeta(ResumenComprasMoneda resumen)=>resumen.Moneda!="SIN DOCUMENTAR"||resumen.Facturas>0;
 public static string Moneda(string moneda)=>moneda=="SIN DOCUMENTAR"?"Sin documentar":moneda;
 public static string ClaseEstado(string estado)=>estado.Trim().ToLowerInvariant().Replace('ó','o') switch{
  "facturada"=>"rep-estado-exito","cancelada"=>"rep-estado-peligro","orden de compra"=>"rep-estado-info","solicitud enviada"=>"rep-estado-advertencia",_=>"rep-estado-neutro"};
 public static string ColorEstado(string estado)=>ClaseEstado(estado) switch{
  "rep-estado-exito"=>"#14714A","rep-estado-peligro"=>"#AD3039","rep-estado-info"=>"#365D9B","rep-estado-advertencia"=>"#946200",_=>"#526278"};
 public static string Importe(decimal valor,string moneda)=>moneda=="SIN DOCUMENTAR"?valor.ToString("N2",System.Globalization.CultureInfo.GetCultureInfo("es-CR")):PresentacionReportes.Importe(valor,moneda);
}
