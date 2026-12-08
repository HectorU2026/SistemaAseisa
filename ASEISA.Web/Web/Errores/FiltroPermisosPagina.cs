using ASEISA.Autorizacion;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
namespace Web.Errores;
public sealed class FiltroPermisosPagina:IAsyncPageFilter{
 public Task OnPageHandlerSelectionAsync(PageHandlerSelectedContext c)=>Task.CompletedTask;
 public async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext c,PageHandlerExecutionDelegate next){
  var p=c.ActionDescriptor.ViewEnginePath;
  if(p.StartsWith("/Seguridad/",StringComparison.OrdinalIgnoreCase)||p=="/Error"){await next();return;}
  if(c.HttpContext.User.Identity?.IsAuthenticated!=true){c.Result=new ChallengeResult();return;}
  var h=c.HandlerMethod?.Name??"";
  if(!PermisosSistema.PuedePagina(c.HttpContext.User,p,c.HttpContext.Request.Method,h,c.RouteData.Values["apartado"]?.ToString())){c.Result=new ForbidResult();return;}
  await next();
 }
}
