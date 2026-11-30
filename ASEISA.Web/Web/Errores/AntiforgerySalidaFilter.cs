using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Security.Claims;
namespace Web.Errores;
// Al fallar la revalidación, la pantalla de error genera un token antifalsificación anónimo.
// Logout permite validar ese token con su cookie CSRF sin usar la identidad no verificada para autorizar nada.
// No se desactiva el filtro antiforgery de Razor: después de éste vuelve a validar el mismo contexto.
public sealed class AntiforgerySalidaFilter:IAsyncAuthorizationFilter
{
    private readonly IAntiforgery antiforgery;
    public AntiforgerySalidaFilter(IAntiforgery antiforgery){this.antiforgery=antiforgery;}
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if(!HttpMethods.IsPost(context.HttpContext.Request.Method))return;
        try{await antiforgery.ValidateRequestAsync(context.HttpContext);return;}
        catch(AntiforgeryValidationException){}
        var anterior=context.HttpContext.User;context.HttpContext.User=new ClaimsPrincipal(new ClaimsIdentity());
        try{await antiforgery.ValidateRequestAsync(context.HttpContext);}
        catch(AntiforgeryValidationException){context.HttpContext.User=anterior;context.Result=new BadRequestResult();}
    }
}