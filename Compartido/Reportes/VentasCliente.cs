using System.ComponentModel.DataAnnotations;
namespace Abstracciones.Modelos;
public sealed class ClienteReporteItem
{
 public int IdCliente {get;set;}
 public string Nombre {get;set;}="";
 public bool Activo {get;set;}
}
public sealed class VentasClienteFiltro:IValidatableObject
{
 public DateTime Desde {get;set;}=new(DateTime.Today.Year,DateTime.Today.Month,1);
 public DateTime Hasta {get;set;}=DateTime.Today;
 [Range(1,int.MaxValue)] public int? IdCliente {get;set;}
 public bool IncluirInactivos {get;set;}=true;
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
 }
}
public sealed class GrupoVentasCliente
{
 public int IdCliente {get;set;}
 public string Cliente {get;set;}="";
 public bool Activo {get;set;}
 public string Moneda {get;set;}="";
 public int Operaciones {get;set;}
 public decimal? Subtotal {get;set;}
 public decimal? Descuento {get;set;}
 public decimal? Impuesto {get;set;}
 public decimal? TotalVendido {get;set;}
 public string Estado=>Activo?"Activo":"Inactivo";
}
public sealed class ResumenVentasCliente
{
 public string Moneda {get;set;}="";
 public int Operaciones {get;set;}
 public int Clientes {get;set;}
 public decimal? TotalVendido {get;set;}
 public decimal? Impuesto {get;set;}
}
public sealed class VentasClienteResponse
{
 public string Empresa {get;set;}="";
 public List<ClienteReporteItem> Clientes {get;set;}=[];
 public List<GrupoVentasCliente> Grupos {get;set;}=[];
 public List<ResumenVentasCliente> Resumen {get;set;}=[];
 public int TotalGrupos {get;set;}
 public int TotalClientes {get;set;}
 public int TotalOperaciones {get;set;}
}
