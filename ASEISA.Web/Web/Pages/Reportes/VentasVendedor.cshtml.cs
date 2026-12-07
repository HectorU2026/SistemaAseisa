using Abstracciones.Modelos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using Web.Servicios;
namespace Web.Pages.Reportes;
[Authorize(Roles="Administrador,Contador")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class VentasVendedorModel(ReportesApiService api):PageModel
{
 [BindProperty(SupportsGet=true,Name="")]public VentasVendedorFiltro Filtro{get;set;}=new();
 public VentasVendedorResponse Datos{get;set;}=new();
 public List<ResponsableVentaItem> Vendedores{get;set;}=[];
 public int Paginas=>(int)Math.Ceiling(Datos.TotalGrupos/(double)Math.Max(1,Filtro.TamanoPagina));
 private string Token=>User.FindFirst("Token")?.Value??"";
 public string UrlPagina(int pagina)=>"/Reportes/VentasVendedor?"+ReportesApiService.QueryVentasVendedor(Filtro,pagina);
 public string UrlExportar(string formato)=>UrlPagina(Filtro.Pagina)+"&handler=Exportar&formato="+Uri.EscapeDataString(formato);
 public async Task<IActionResult> OnGetAsync()
 {
  if(string.IsNullOrEmpty(Token))return Challenge();
  Vendedores=await api.CatalogoVentasVendedor(Filtro.IncluirInactivos,Token,HttpContext.RequestAborted);
  if(!ModelState.IsValid)return Page();
  try{Datos=await api.VentasVendedor(Filtro,Token,HttpContext.RequestAborted);}catch(ValidationException e){ModelState.AddModelError("",e.Message);}
  return Page();
 }
 public async Task<IActionResult> OnGetExportarAsync(string formato)
 {
  if(string.IsNullOrEmpty(Token))return Challenge();
  if(ModelState.IsValid){try{var archivo=await api.ExportarVentasVendedor(Filtro,formato,Token,HttpContext.RequestAborted);return File(archivo.Contenido,formato=="Pdf"?"application/pdf":"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",archivo.NombreArchivo);}catch(ValidationException e){ModelState.AddModelError("",e.Message);}}
  Vendedores=await api.CatalogoVentasVendedor(Filtro.IncluirInactivos,Token,HttpContext.RequestAborted);
  if(Validator.TryValidateObject(Filtro,new ValidationContext(Filtro),new List<ValidationResult>(),true))try{Datos=await api.VentasVendedor(Filtro,Token,HttpContext.RequestAborted);}catch(ValidationException){}
  return Page();
 }
}
