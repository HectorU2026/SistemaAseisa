using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ASEISA.Errores;
using Web.Errores;
namespace Web.Pages;
[AllowAnonymous,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class ErrorModel:PageModel
{
    public ErrorPaginaVista Vista{get;private set;}=new();
    public void OnGet(int? codigo)
    {
        var error=MensajesErrores.Estado(codigo??500);Response.StatusCode=error.Estado;
        Response.Headers["Referrer-Policy"]="no-referrer";Vista=new(){Error=error,Referencia=HttpContext.TraceIdentifier};
    }
}