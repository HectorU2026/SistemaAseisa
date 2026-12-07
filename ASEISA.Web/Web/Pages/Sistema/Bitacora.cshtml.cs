using Abstracciones.Modelos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Web.Servicios;
namespace Web.Pages.Sistema;
[Authorize(Roles="Administrador,Contador"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class BitacoraModel(BitacoraOperacionesApiService api):PageModel{
 [BindProperty(SupportsGet=true,Name="")]public BitacoraFiltro Filtro{get;set;}=new();
 public BitacoraResponse Datos{get;set;}=new();public int Paginas=>(int)Math.Ceiling(Datos.TotalRegistros/(double)Math.Max(1,Filtro.TamanoPagina));
 public string UrlPagina(int pagina)=>"/Sistema/Bitacora?"+BitacoraOperacionesApiService.Query(Filtro,pagina);
 public async Task<IActionResult> OnGetAsync(){
  if(User.IsInRole("Superadministrador"))return Forbid();var token=User.FindFirst("Token")?.Value;if(string.IsNullOrWhiteSpace(token))return Challenge();
  if(ModelState.IsValid){try{Datos=await api.Consultar(Filtro,token,HttpContext.RequestAborted);return Page();}catch(HttpRequestException e)when(e.StatusCode==System.Net.HttpStatusCode.BadRequest){ModelState.AddModelError("","Seleccione filtros disponibles para su empresa y sus permisos.");}}
  Datos=await api.Consultar(new BitacoraFiltro(),token,HttpContext.RequestAborted);Datos.Filas=[];Datos.TotalRegistros=0;return Page();
 }
}
