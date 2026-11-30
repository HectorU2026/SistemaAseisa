namespace API.Seguridad;
public sealed class ErroresUsuariosMiddleware:ASEISA.Errores.Api.MiddlewareErroresApi
{
    public ErroresUsuariosMiddleware(RequestDelegate siguiente,ILogger<ErroresUsuariosMiddleware> logger):base(siguiente,logger){}
}