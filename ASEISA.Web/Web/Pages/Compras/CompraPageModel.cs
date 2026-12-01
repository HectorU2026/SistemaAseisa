using Abstracciones.Modelos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net;
using Web.Servicios;
using Web.Modelos;
namespace Web.Pages.Compras;
[Authorize, CulturaCompras]
public abstract class CompraPageModel(ComprasApiService api):PageModel
{
    protected readonly ComprasApiService Api=api;
    protected string Token=>User.FindFirst("Token")?.Value??"";
    public string? MensajeError{get;set;}
    public bool PuedeAnular=>User.IsInRole("Administrador")||User.IsInRole("Contador");
    public string Retorno(string? ruta)=>Web.Errores.RutasError.Local(ruta) is string local&&local.Split('?','#')[0].Equals("/Compras/Listado",StringComparison.OrdinalIgnoreCase)?local:"/Compras/Listado";
    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        if(User.IsInRole("Superadministrador")||string.IsNullOrEmpty(User.FindFirst("Empresa")?.Value)||!User.Claims.Any(c=>c.Type==System.Security.Claims.ClaimTypes.Role&&c.Value!="Cliente"))context.Result=Forbid();
    }
    protected IActionResult Fallo(Exception error)
    {
        var estado=error is HttpRequestException h?(int)(h.StatusCode??HttpStatusCode.ServiceUnavailable):error is OperationCanceledException?504:503;
        if(estado==401)return Challenge();if(estado==403)return Forbid();if(estado==404)return NotFound();
        Response.StatusCode=estado;MensajeError=error is ConflictoVersionCompraException or ConflictoReglasCompraException?error.Message:ASEISA.Errores.MensajesErrores.DesdeExcepcion(error,!HttpMethods.IsGet(Request.Method));
        ModelState.AddModelError("",MensajeError);return Page();
    }
}