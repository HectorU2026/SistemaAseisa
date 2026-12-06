using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Web.Servicios;
namespace Web.Pages.Contabilidad;
[Authorize(Roles="Administrador,Contador,Auxiliar"),CulturaContabilidad]
public abstract class ContabilidadPageModel(ContabilidadApiService servicio):PageModel{
 protected ContabilidadApiService Api=servicio;
 protected string Token=>User.FindFirst("Token")?.Value??"";
 public bool Administrar=>User.IsInRole("Administrador")||User.IsInRole("Contador");
 protected IActionResult Fallo(Exception e){if(e is HttpRequestException{StatusCode:System.Net.HttpStatusCode.Unauthorized})return Challenge();if(e is HttpRequestException{StatusCode:System.Net.HttpStatusCode.Forbidden})return Forbid();if(e is HttpRequestException{StatusCode:System.Net.HttpStatusCode.NotFound})return NotFound();Response.StatusCode=e is HttpRequestException h?(int)(h.StatusCode??System.Net.HttpStatusCode.ServiceUnavailable):503;ModelState.AddModelError("",e is ErrorContableHttp?e.Message:"No fue posible confirmar el resultado. Verifique los registros antes de repetir la operación.");return Page();}
}
public sealed class CulturaContabilidadAttribute:Attribute,Microsoft.AspNetCore.Mvc.Filters.IAsyncResourceFilter{
 public async Task OnResourceExecutionAsync(Microsoft.AspNetCore.Mvc.Filters.ResourceExecutingContext c,Microsoft.AspNetCore.Mvc.Filters.ResourceExecutionDelegate next){var previa=System.Globalization.CultureInfo.CurrentCulture;try{System.Globalization.CultureInfo.CurrentCulture=System.Globalization.CultureInfo.InvariantCulture;await next();}finally{System.Globalization.CultureInfo.CurrentCulture=previa;}}
}