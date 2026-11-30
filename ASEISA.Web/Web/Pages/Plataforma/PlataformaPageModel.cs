using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Web.Servicios;
using System.Net;
namespace Web.Pages.Plataforma;
public abstract class PlataformaPageModel:PageModel
{
    protected readonly PlataformaApiService Api;
    protected PlataformaPageModel(PlataformaApiService api){Api=api;}
    protected string Token=>User.FindFirst("Token")?.Value??"";
    protected IActionResult Error(Exception error)
    {
        if(error is UsuariosApiException api){if(api.Estado==HttpStatusCode.Unauthorized)return Challenge();if(api.Estado==HttpStatusCode.Forbidden)return Forbid();if(api.Estado==HttpStatusCode.NotFound)return NotFound();
            if(api.Estado==HttpStatusCode.Conflict || api.Estado==HttpStatusCode.BadRequest || api.Estado==HttpStatusCode.TooManyRequests){ModelState.AddModelError("",ASEISA.Errores.MensajesErrores.Codigo(api.Codigo,(int)api.Estado).Mensaje);return Page();}
}
        ModelState.AddModelError("","Servicio temporalmente no disponible. Verifique el resultado antes de reintentar.");return Page();
    }
}