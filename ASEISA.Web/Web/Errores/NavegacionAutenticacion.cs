using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Web.Servicios;
namespace Web.Errores;
public static class NavegacionAutenticacion
{
    public static async Task PrepararRespuesta401(HttpContext context,string? retorno=null)
    {
        var options=context.RequestServices.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(CookieAuthenticationDefaults.AuthenticationScheme);
        var teniaCookie=options.Cookie.Name is string nombre&&context.Request.Cookies.ContainsKey(nombre);
        var revocada=context.Items.ContainsKey(SesionCookieEvents.Revocada);
        if(teniaCookie&&!revocada){
            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            context.Items[SesionCookieEvents.Revocada]=true;
        }
        context.Response.Headers.CacheControl="no-store";
        if(RutasError.EsJson(context.Request))return;
        var destino=QueryHelpers.AddQueryString(context.Request.PathBase+options.LoginPath,"ReturnUrl",RutasError.Local(retorno??RutasError.Retorno(context.Request)));
        if(teniaCookie||revocada)destino=QueryHelpers.AddQueryString(destino,"aviso","sesion-finalizada");
        context.Response.Redirect(destino);
    }
}