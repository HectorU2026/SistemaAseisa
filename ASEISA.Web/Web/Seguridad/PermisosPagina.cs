using ASEISA.Autorizacion;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
namespace Web.Seguridad;
public sealed class RequisitoPermisoPagina:IAuthorizationRequirement;
public sealed class ManejadorPermisoPagina(IHttpContextAccessor acceso):AuthorizationHandler<RequisitoPermisoPagina>{
 protected override Task HandleRequirementAsync(AuthorizationHandlerContext c,RequisitoPermisoPagina requisito){
  var http=c.Resource as HttpContext??acceso.HttpContext;if(http==null)return Task.CompletedTask;
  var pagina=http.GetEndpoint()?.Metadata.GetMetadata<PageActionDescriptor>()?.ViewEnginePath??http.Request.RouteValues["page"]?.ToString();
  if(pagina!=null&&PermisosSistema.PuedePagina(c.User,pagina,http.Request.Method,http.Request.Query["handler"].ToString(),http.Request.RouteValues["apartado"]?.ToString()))c.Succeed(requisito);
  return Task.CompletedTask;
 }
}
