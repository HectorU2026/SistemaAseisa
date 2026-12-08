using Abstracciones.Modelos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using Web.Servicios;
namespace Web.Pages.Reportes;
[Authorize(Roles="Administrador,Contador,Auxiliar")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class ExistenciasModel(ReportesApiService api):PageModel
{
 // Sin prefijo para conservar URLs legibles y los mismos filtros en consulta y exportaciones.
 [BindProperty(SupportsGet=true,Name="")] public ExistenciasFiltro Filtro {get;set;}=new();
 public ExistenciasResponse Datos {get;set;}=new();
 public CatalogosExistencias Catalogos {get;set;}=new();
 public int Paginas=>(int)Math.Ceiling(Datos.Resumen.TotalFilas/(double)Math.Max(1,Filtro.TamanoPagina));
 private string Token=>User.FindFirst("Token")?.Value??"";
 public string UrlExportar(string formato)=>UrlPagina(Filtro.Pagina)+"&handler=Exportar&formato="+Uri.EscapeDataString(formato);
 public string UrlPagina(int pagina)=>"/Reportes/Existencias?"+ReportesApiService.QueryExistencias(Filtro,pagina);
 public async Task<IActionResult> OnGetAsync()
 {
  if(string.IsNullOrEmpty(Token))return Challenge();
  Catalogos=await api.CatalogosExistencias(Token,HttpContext.RequestAborted);
  if(!ModelState.IsValid)return Page();
  try{Datos=await api.Existencias(Filtro,Token,HttpContext.RequestAborted);}
  catch(ValidationException e){ModelState.AddModelError("",e.Message);}
  return Page();
 }
 public async Task<IActionResult> OnGetExportarAsync(string formato)
 {
  if(!ASEISA.Autorizacion.PermisosSistema.Tiene(User,"reportes.exportar"))return Forbid();
  if(string.IsNullOrEmpty(Token))return Challenge();
  if(ModelState.IsValid){
   try{var archivo=await api.ExportarExistencias(Filtro,formato,Token,HttpContext.RequestAborted);
    return File(archivo.Contenido,formato=="Pdf"?"application/pdf":"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",archivo.NombreArchivo);
   }catch(ValidationException e){ModelState.AddModelError("",e.Message);}
  }
  Catalogos=await api.CatalogosExistencias(Token,HttpContext.RequestAborted);
  // Conservar filtros y volver a cargar el informe cuando el único fallo fue la exportación sin datos.
  if(Validator.TryValidateObject(Filtro,new ValidationContext(Filtro),new List<ValidationResult>(),true)){
   try{Datos=await api.Existencias(Filtro,Token,HttpContext.RequestAborted);}catch(ValidationException){}
  }
  return Page();
 }
}
