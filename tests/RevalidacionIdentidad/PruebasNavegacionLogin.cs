using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using Web.Errores;
using Web.Servicios;
internal static class PruebasNavegacionLogin
{
    public static async Task<int> Ejecutar()
    {
        int total=0;void Caso(bool ok,string nombre){if(!ok)throw new Exception(nombre);Console.WriteLine("OK "+nombre);total++;}
        var servicios=new ServiceCollection();servicios.AddLogging();servicios.AddDataProtection().UseEphemeralDataProtectionProvider();
        servicios.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o=>{
            o.LoginPath="/Seguridad/Login";o.Events=new CookieAuthenticationEvents{
                OnRedirectToLogin=c=>new EventosCookieErrores(null!,new RenderizadorErrores(null!,null!,null!)).RedirectToLogin(c),
                OnRedirectToAccessDenied=c=>new EventosCookieErrores(null!,new RenderizadorErrores(null!,null!,null!)).RedirectToAccessDenied(c)};
        });
        using var proveedor=servicios.BuildServiceProvider();
        DefaultHttpContext Contexto(string ruta="/"){var c=new DefaultHttpContext{RequestServices=proveedor.CreateScope().ServiceProvider};c.Request.Scheme="https";c.Request.Host=new("localhost",7148);c.Request.Path=ruta;c.Request.Method="GET";c.Response.Body=new MemoryStream();return c;}
        var opciones=proveedor.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get("Cookies");
        string Cookie(bool expirada,string rol="Administrador"){
            var identidad=new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,"7"),new Claim(ClaimTypes.Role,rol)},"Cookies");
            return opciones.Cookie.Name+"="+opciones.TicketDataFormat.Protect(new AuthenticationTicket(new ClaimsPrincipal(identidad),new AuthenticationProperties{ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(expirada?-10:10)},"Cookies"));
        }
        foreach(var ruta in new[]{"/","/Usuarios/Index","/Plataforma"}){
            var c=Contexto(ruta);await c.ChallengeAsync("Cookies");
            Caso(c.Response.StatusCode==302&&c.Response.Headers.Location.ToString().StartsWith("/Seguridad/Login?ReturnUrl=")&&!c.Response.Headers.Location.ToString().Contains("aviso="),"Navegación anónima al login: "+ruta);
        }
        foreach(var rol in new[]{"Administrador","Superadministrador"}){
            var c=Contexto();c.Request.Headers.Cookie=Cookie(false,rol);var autenticacion=await c.AuthenticateAsync("Cookies");
            Caso(autenticacion.Succeeded&&autenticacion.Principal!.IsInRole(rol)&&!c.Response.Headers.ContainsKey("Location"),"Cookie vigente conserva identidad "+rol);
        }
        var vencida=Contexto();vencida.Request.Headers.Cookie=Cookie(true);var expirada=await vencida.AuthenticateAsync("Cookies");await vencida.ChallengeAsync("Cookies");
        Caso(!expirada.Succeeded&&vencida.Response.StatusCode==302&&vencida.Response.Headers.SetCookie.ToString().Contains("expires=")&&vencida.Response.Headers.Location.ToString().Contains("aviso=sesion-finalizada"),"Cookie expirada real se elimina y redirige con aviso");
        var apiVencida=Contexto("/api/usuarios");apiVencida.Request.Headers.Cookie=Cookie(true);await apiVencida.ChallengeAsync("Cookies");
        Caso(apiVencida.Response.StatusCode==401&&!apiVencida.Response.Headers.ContainsKey("Location")&&apiVencida.Response.Headers.SetCookie.ToString().Contains("expires="),"Cookie expirada API se elimina sin redirección");
        var denegada=Contexto();denegada.Request.Headers.Accept="application/json";await denegada.ForbidAsync("Cookies");
        Caso(denegada.Response.StatusCode==403&&!denegada.Response.Headers.ContainsKey("Location"),"Forbid real conserva 403 sin redirección");
        var revocada=Contexto();revocada.Items[SesionCookieEvents.Revocada]=true;await revocada.ChallengeAsync("Cookies");
        Caso(revocada.Response.StatusCode==302&&revocada.Response.Headers.Location.ToString().Contains("aviso=sesion-finalizada"),"Revocación conserva aviso aunque ya se eliminó la cookie");
        foreach(var tipo in new[]{"ajax","json","api","bearer","contenido"}){
            var c=Contexto(tipo=="api"?"/api/usuarios":"/Usuarios/Index");
            if(tipo=="ajax")c.Request.Headers["X-Requested-With"]="XMLHttpRequest";
            if(tipo=="json")c.Request.Headers.Accept="application/json";
            if(tipo=="bearer")c.Request.Headers.Authorization="Bearer sintetico";
            if(tipo=="contenido")c.Request.ContentType="application/json";
            await c.ChallengeAsync("Cookies");
            Caso(c.Response.StatusCode==401&&!c.Response.Headers.ContainsKey("Location")&&c.Response.ContentType!.Contains("json"),"401 sin redirección: "+tipo);
        }
        foreach(var estado in new[]{403,503}){
            var c=Contexto();c.Request.Headers.Accept="application/json";await new RenderizadorErrores(null!,null!,null!).Escribir(c,estado,sesion:estado==503);
            Caso(c.Response.StatusCode==estado&&!c.Response.Headers.ContainsKey("Location")&&!c.Response.Headers.ContainsKey("Set-Cookie"),"HTTP "+estado+" conserva estado y cookie");
        }
        foreach(var ruta in new[]{"/Seguridad/Login?ReturnUrl=/","/Seguridad/Logout","/Error/401","/Seguridad/Reintentar","//externo.invalid","/%2fexterno.invalid"}){
            var c=Contexto();await NavegacionAutenticacion.PrepararRespuesta401(c,ruta);
            Caso(c.Response.Headers.Location.ToString()=="/Seguridad/Login?ReturnUrl=%2F","Retorno inseguro/recursivo se sustituye por raíz: "+ruta);
        }
        Caso(new ErrorPaginaVista{Sesion=true}.Titulo=="No pudimos verificar su sesión","Título de indisponibilidad utiliza ustedeo");
        return total;
    }
}