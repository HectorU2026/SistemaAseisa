using System.ComponentModel.DataAnnotations;
using System.Globalization;
namespace Abstracciones.Modelos;
public sealed class ExistenciasFiltro:IValidatableObject{
 [Range(1,int.MaxValue)]public int? IdProducto{get;set;}
 [Range(1,int.MaxValue)]public int? IdBodega{get;set;}
 public string? Tipo{get;set;}
 public bool SinExistencias{get;set;}
 [StringLength(150)]public string? Busqueda{get;set;}
 public string Orden{get;set;}="codigo";public bool Descendente{get;set;}
 [Range(1,int.MaxValue)]public int Pagina{get;set;}=1;
 [Range(1,100)]public int TamanoPagina{get;set;}=20;
 public IEnumerable<ValidationResult> Validate(ValidationContext contexto){
  if(!string.IsNullOrEmpty(Tipo)&&!new[]{"bienes","servicios","combo"}.Contains(Tipo))yield return new("Seleccione un tipo de producto válido.");
  if(!new[]{"codigo","nombre","tipo","bodega","disponible"}.Contains(Orden))yield return new("Seleccione un ordenamiento válido.");
 }
}
public sealed class ProductoExistenciasItem{public int IdProducto{get;set;}public string Codigo{get;set;}="";public string Nombre{get;set;}="";}
public sealed class BodegaExistenciasItem{public int IdBodega{get;set;}public string Nombre{get;set;}="";}
public sealed class CatalogosExistencias{
 public List<ProductoExistenciasItem> Productos{get;set;}=[];public List<BodegaExistenciasItem> Bodegas{get;set;}=[];public List<string> Tipos{get;set;}=[];
}
public sealed class FilaExistencias{
 public int IdProducto{get;set;}public string Codigo{get;set;}="";public string Nombre{get;set;}="";public string Tipo{get;set;}="";public string? UnidadMedida{get;set;}
 public bool Inventariable{get;set;}public int? IdBodega{get;set;}public string Bodega{get;set;}="";public bool TieneRegistro{get;set;}
 public decimal? Disponible{get;set;}public decimal? Reservada{get;set;}public decimal? Costo{get;set;}public string OrigenCosto{get;set;}="";public DateTime? Actualizacion{get;set;}
 public string Estado=>!Inventariable?"No aplica":Disponible>0?"Con existencias":"Sin existencias";
}
public sealed class ResumenExistencias{
 public int TotalProductos{get;set;}public int ConExistencias{get;set;}public int SinExistencias{get;set;}public int NoAplica{get;set;}public int TotalFilas{get;set;}
}
public sealed class ExistenciasResponse{
 public string Empresa{get;set;}="";public CatalogosExistencias Catalogos{get;set;}=new();public List<FilaExistencias> Filas{get;set;}=[];public ResumenExistencias Resumen{get;set;}=new();
}
public static class PresentacionExistencias{
 public const string Reglas="Disponibilidad actual registrada en EXISTENCIA; no se descuentan de nuevo reservas ni entregas. Una fila por producto y bodega registrada. Los inventariables sin registro se incluyen con disponibilidad cero. Los no inventariables muestran No aplica y no se asignan a bodegas. El costo procede de la existencia por bodega; sin registro se identifica separadamente el costo de catálogo, cuando existe. No se sustituyen costos por precios de venta, no se promedian bodegas ni se valorizan inventarios: la moneda del costo no está documentada. No se deduce disponibilidad de combos a partir de componentes. Sin existencias significa sin disponibilidad positiva en las bodegas del alcance consultado; los saldos negativos se conservan. Los indicadores cuentan productos distintos, nunca suman cantidades de unidades incompatibles. No se reconstruye stock físico ni histórico.";
 public static string Numero(decimal? n)=>n?.ToString("0.####",CultureInfo.GetCultureInfo("es-CR"))??"No aplica";
 public static string Costo(decimal? n)=>n?.ToString("N4",CultureInfo.GetCultureInfo("es-CR"))??"Sin costo registrado";
 public static string Tipo(string tipo)=>tipo switch{"bienes"=>"Bienes","servicios"=>"Servicios","combo"=>"Combos",_=>tipo};
 public static string Clase(string estado)=>estado switch{"Con existencias"=>"rep-estado-exito","Sin existencias"=>"rep-estado-peligro",_=>"rep-estado-neutro"};
 public static string Color(string estado)=>estado switch{"Con existencias"=>"#14714A","Sin existencias"=>"#AD3039",_=>"#526278"};
}
