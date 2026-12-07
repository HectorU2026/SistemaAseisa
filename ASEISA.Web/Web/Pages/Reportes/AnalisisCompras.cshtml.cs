using Abstracciones.Modelos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using Web.Servicios;
namespace Web.Pages.Reportes;
[Authorize(Roles="Administrador,Contador")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class AnalisisComprasModel(ReportesApiService api):PageModel
{
 // Sin prefijo para conservar URLs legibles y los mismos filtros en consulta y exportaciones.
 [BindProperty(SupportsGet=true,Name="")] public AnalisisComprasFiltro Filtro {get;set;}=new();
 public AnalisisComprasResponse Datos {get;set;}=new();
 public CatalogosComprasReporte Catalogos {get;set;}=new();
 public int Paginas=>(int)Math.Ceiling(Datos.TotalRegistros/(double)Math.Max(1,Filtro.TamanoPagina));
 private string Token=>User.FindFirst("Token")?.Value??"";
 public string UrlExportar(string formato)=>UrlPagina(Filtro.Pagina)+"&handler=Exportar&formato="+Uri.EscapeDataString(formato);
 public string UrlPagina(int pagina)=>"/Reportes/AnalisisCompras?"+ReportesApiService.QueryAnalisisCompras(Filtro,pagina);
 public async Task<IActionResult> OnGetAsync()
 {
  if(string.IsNullOrEmpty(Token))return Challenge();
  Catalogos=await api.CatalogosAnalisisCompras(Token,HttpContext.RequestAborted);
  if(!ModelState.IsValid)return Page();
  try{Datos=await api.AnalisisCompras(Filtro,Token,HttpContext.RequestAborted);}
  catch(ValidationException e){ModelState.AddModelError("",e.Message);}
  return Page();
 }
 public async Task<IActionResult> OnGetExportarAsync(string formato)
 {
  if(string.IsNullOrEmpty(Token))return Challenge();
  if(ModelState.IsValid){
   try{var archivo=await api.ExportarAnalisisCompras(Filtro,formato,Token,HttpContext.RequestAborted);
    return File(archivo.Contenido,formato=="Pdf"?"application/pdf":"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",archivo.NombreArchivo);
   }catch(ValidationException e){ModelState.AddModelError("",e.Message);}
  }
  Catalogos=await api.CatalogosAnalisisCompras(Token,HttpContext.RequestAborted);
  // Conservar filtros y volver a cargar el informe cuando el único fallo fue la exportación sin datos.
  if(Validator.TryValidateObject(Filtro,new ValidationContext(Filtro),new List<ValidationResult>(),true)){
   try{Datos=await api.AnalisisCompras(Filtro,Token,HttpContext.RequestAborted);}catch(ValidationException){}
  }
  return Page();
 }
}
