using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Cryptography;
using System.Security.Claims;
using System.Text;
namespace Web.Servicios;
public static class BorradorCompras
{
    public static async Task<string> Scope(HttpContext contexto)
    {
        if(contexto.Items.TryGetValue("ComprasScope",out var valor))return valor as string??"";
        var sesion=await contexto.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        var usuario=contexto.User.FindFirstValue(ClaimTypes.NameIdentifier);var empresa=contexto.User.FindFirstValue("Empresa");
        var resultado=sesion.Succeeded&&sesion.Properties?.IssuedUtc is {} fecha&&!string.IsNullOrEmpty(usuario)&&!string.IsNullOrEmpty(empresa)
            ?Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(usuario+"|"+empresa+"|"+fecha.UtcTicks))):"";
        contexto.Items["ComprasScope"]=resultado;return resultado;
    }
}