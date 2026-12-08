using ASEISA.Errores;
using Microsoft.AspNetCore.Http;
namespace Web.Errores;
public sealed class ErrorPaginaVista
{
    public ErrorSistema Error{get;init;}=MensajesErrores.Estado(500);
    public bool Sesion{get;init;}
    public bool ConfirmarSalida{get;init;}
    public string Retorno{get;init;}="/";
    public string Referencia{get;init;}="";
    public bool Consulta{get;init;}
    public string Titulo=>ConfirmarSalida?"Cerrar sesión":Sesion?"No pudimos verificar su sesión":Error.Estado==404?"Página no encontrada":Error.Titulo;
}
public static class RutasError
{
    public static bool EsJson(HttpRequest request)=>request.Headers.Accept.Any(v=>v?.Contains("application/json",StringComparison.OrdinalIgnoreCase)==true||v?.Contains("application/problem+json",StringComparison.OrdinalIgnoreCase)==true)
        ||request.Headers["X-Requested-With"]=="XMLHttpRequest"||request.ContentType?.StartsWith("application/json",StringComparison.OrdinalIgnoreCase)==true||request.Path.StartsWithSegments("/api")||request.Headers.Authorization.ToString().StartsWith("Bearer ",StringComparison.OrdinalIgnoreCase);
    public static string Local(string? ruta)
    {
        if(string.IsNullOrWhiteSpace(ruta)||ruta.Length>2000||!ruta.StartsWith('/')||ruta.StartsWith("//")||ruta.Contains('\\')||ruta.Any(char.IsControl))return "/";
        var decodificada=Uri.UnescapeDataString(ruta);
        if(decodificada.StartsWith("//")||decodificada.Contains('\\')||decodificada.Any(char.IsControl)||decodificada.Contains("token=",StringComparison.OrdinalIgnoreCase)||decodificada.Contains("contrasena",StringComparison.OrdinalIgnoreCase))return "/";
        var path=decodificada.Split('?','#')[0];
        if(path.StartsWith("/Seguridad/AccesoDenegado",StringComparison.OrdinalIgnoreCase)||path.StartsWith("/Error",StringComparison.OrdinalIgnoreCase)||path.StartsWith("/Seguridad/Reintentar",StringComparison.OrdinalIgnoreCase)||path.StartsWith("/Seguridad/Logout",StringComparison.OrdinalIgnoreCase)||path.StartsWith("/Seguridad/Login",StringComparison.OrdinalIgnoreCase))return "/";
        return ruta;
    }
    public static string Retorno(HttpRequest request)=>request.Path.StartsWithSegments("/Seguridad/Reintentar")?Local(request.Query["returnUrl"]):Local(request.PathBase+request.Path+(HttpMethods.IsGet(request.Method)?request.QueryString.ToString():""));
}