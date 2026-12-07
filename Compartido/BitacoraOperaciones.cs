using System.ComponentModel.DataAnnotations;
namespace Abstracciones.Modelos;
public sealed class BitacoraFiltro:IValidatableObject{
 public DateTime Desde{get;set;}=new(DateTime.Today.Year,DateTime.Today.Month,1);
 public DateTime Hasta{get;set;}=DateTime.Today;
 [Range(1,int.MaxValue,ErrorMessage="Seleccione un valor válido.")]public int? IdUsuario{get;set;}
 [StringLength(60,ErrorMessage="Utilice como máximo 60 caracteres.")]public string? Modulo{get;set;}
 [StringLength(60)]public string? Operacion{get;set;}
 [StringLength(150,ErrorMessage="Utilice como máximo 150 caracteres.")]public string? Busqueda{get;set;}
 public string Orden{get;set;}="fecha";public bool Descendente{get;set;}=true;
 [Range(1,int.MaxValue)]public int Pagina{get;set;}=1;
 [Range(1,100,ErrorMessage="Seleccione entre 1 y 100 filas.")]public int TamanoPagina{get;set;}=20;
 public IEnumerable<ValidationResult> Validate(ValidationContext c){
  if(Desde>Hasta||Desde.Year<1900||Hasta>=new DateTime(9999,12,31))yield return new("Revise el período: la fecha inicial no puede superar la final y ambas deben ser válidas.",[nameof(Desde),nameof(Hasta)]);
  if(!new[]{"fecha","usuario","modulo","operacion","referencia"}.Contains(Orden))yield return new("Seleccione un orden válido.",[nameof(Orden)]);
 }
}
public sealed class UsuarioBitacora{public int IdUsuario{get;set;}public string Nombre{get;set;}="";}
public sealed class OperacionBitacora{
 public DateTime Fecha{get;set;}public string Usuario{get;set;}="";public string Modulo{get;set;}="";public string Operacion{get;set;}="";public string Descripcion{get;set;}="";public string? Referencia{get;set;}
}
public sealed class BitacoraResponse{
 public string Empresa{get;set;}="";public List<UsuarioBitacora> Usuarios{get;set;}=[];public List<string> Modulos{get;set;}=[];public List<string> Operaciones{get;set;}=[];public List<OperacionBitacora> Filas{get;set;}=[];public int TotalRegistros{get;set;}
}
