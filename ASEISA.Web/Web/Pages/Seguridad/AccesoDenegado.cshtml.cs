using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ASEISA.Errores;
using Web.Errores;
namespace Web.Pages.Seguridad;
[AllowAnonymous]
public sealed class AccesoDenegadoModel:PageModel
{
    public ErrorPaginaVista Vista{get;private set;}=new();
    public void OnGet(){Response.StatusCode=403;Response.Headers.CacheControl="no-store";Vista=new(){Error=MensajesErrores.Estado(403),Referencia=HttpContext.TraceIdentifier};}
}