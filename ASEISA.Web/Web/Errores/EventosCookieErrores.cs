using Abstracciones.Interfaces.Reglas;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Web.Servicios;
namespace Web.Errores;
// Conserva la revalidación. El renderizador distingue navegación al login de respuestas JSON.
public sealed class EventosCookieErrores:CookieAuthenticationEvents
{
    private readonly SesionCookieEvents sesiones;private readonly RenderizadorErrores vistas;
    public EventosCookieErrores(SesionCookieEvents sesiones,RenderizadorErrores vistas){this.sesiones=sesiones;this.vistas=vistas;}
    public override Task ValidatePrincipal(CookieValidatePrincipalContext context)=>sesiones.ValidatePrincipal(context);
    public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context)=>vistas.Escribir(context.HttpContext,401,retorno:RutasError.Retorno(context.Request));
    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context)=>vistas.Escribir(context.HttpContext,403);
}