using System.ComponentModel.DataAnnotations;
namespace Abstracciones.Modelos;
public sealed class ResponsableVentaItem
{
 public int IdUsuario {get;set;}
 public string Nombre {get;set;}="";
 public bool Activo {get;set;}
}
public sealed class VentasVendedorFiltro:IValidatableObject
{
 public DateTime Desde {get;set;}=new(DateTime.Today.Year,DateTime.Today.Month,1);
 public DateTime Hasta {get;set;}=DateTime.Today;
 [Range(1,int.MaxValue)] public int? IdVendedor {get;set;}
 public bool SinVendedor {get;set;}
 public bool IncluirInactivos {get;set;}
 [StringLength(150)] public string? Busqueda {get;set;}
 public string Orden {get;set;}="monto";
 public bool Descendente {get;set;}=true;
 [Range(1,int.MaxValue)] public int Pagina {get;set;}=1;
 [Range(1,100)] public int TamanoPagina {get;set;}=20;
 public IEnumerable<ValidationResult> Validate(ValidationContext contexto)
 {
  if(Desde==default||Hasta==default||Desde.Date>Hasta.Date||Hasta.Date>=DateTime.MaxValue.Date)
   yield return new("Indique un rango de fechas válido; la fecha inicial no puede superar la final.");
  if(!new[]{"monto","operaciones","nombre"}.Contains(Orden))yield return new("Seleccione un ordenamiento válido.");
  if(SinVendedor&&IdVendedor.HasValue)yield return new("Seleccione un vendedor o la opción sin vendedor, no ambos.");
 }
}
public sealed class GrupoVentasVendedor
{
 public int? IdVendedor {get;set;}
 public string Vendedor {get;set;}="";
 public bool Activo {get;set;}
 public string Moneda {get;set;}="";
 public int Operaciones {get;set;}
 public decimal? Subtotal {get;set;}
 public decimal? Descuento {get;set;}
 public decimal? Impuesto {get;set;}
 public decimal? TotalVendido {get;set;}
 public string Estado=>!IdVendedor.HasValue?"Sin atribución":Activo?"Activo":"Inactivo o sin rol vigente";
}
public sealed class ResumenVentasVendedor
{
 public string Moneda {get;set;}="";
 public int Operaciones {get;set;}
 public int Vendedores {get;set;}
 public decimal? TotalVendido {get;set;}
 public decimal? Impuesto {get;set;}
}
public sealed class VentasVendedorResponse
{
 public string Empresa {get;set;}="";
 public List<ResponsableVentaItem> Vendedores {get;set;}=[];
 public List<GrupoVentasVendedor> Grupos {get;set;}=[];
 public List<ResumenVentasVendedor> Resumen {get;set;}=[];
 public int TotalGrupos {get;set;}
 public int TotalVendedores {get;set;}
 public int TotalOperaciones {get;set;}
 public int SinVendedor {get;set;}
}
