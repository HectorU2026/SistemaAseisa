using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
namespace ASEISA.Autorizacion;
public sealed class FiltroPermisosApi(bool seguridad=false):IAsyncAuthorizationFilter{
 public Task OnAuthorizationAsync(AuthorizationFilterContext c){
  if(c.ActionDescriptor is not ControllerActionDescriptor d)return Task.CompletedTask;
  if(c.HttpContext.User.IsInRole(PermisosSistema.S)&&d.ControllerName is not("Plataforma" or "Superadministradores" or "Sesion")){c.Result=new ForbidResult();return Task.CompletedTask;}
  if(PermisosSistema.PublicoApi(d.ControllerName,d.ActionName,seguridad))return Task.CompletedTask;
  if(c.HttpContext.User.Identity?.IsAuthenticated!=true){c.Result=new UnauthorizedResult();return Task.CompletedTask;}
  if(!PermisosSistema.Tiene(c.HttpContext.User,PermisosSistema.Api(d.ControllerName,d.ActionName,seguridad)))c.Result=new ForbidResult();
  return Task.CompletedTask;
 }
}
