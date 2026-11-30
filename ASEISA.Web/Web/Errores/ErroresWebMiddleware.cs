using ASEISA.Errores;
using Web.Servicios;
namespace Web.Errores;
public sealed class ErroresWebMiddleware
{
    private readonly RequestDelegate siguiente;private readonly ILogger<ErroresWebMiddleware> logger;
    public ErroresWebMiddleware(RequestDelegate siguiente,ILogger<ErroresWebMiddleware> logger){this.siguiente=siguiente;this.logger=logger;}
    public async Task InvokeAsync(HttpContext contexto,RenderizadorErrores vistas)
    {
        try{await siguiente(contexto);}
        catch(OperationCanceledException)when(contexto.RequestAborted.IsCancellationRequested){}
        catch(Exception ex)when(!contexto.Response.HasStarted)
        {
            // Algunos servicios anteriores expresan un 403 HTTP como InvalidOperationException.
            // Exigir evidencia del transporte y origen en el servicio; no reinterpretar fallos de las páginas.
            var rechazoServicio=ex is InvalidOperationException&&ex.TargetSite?.DeclaringType?.Namespace=="Web.Servicios"
                &&contexto.Items.TryGetValue(ErroresHttpHandler.Fallo,out var registrado)&&registrado is 403;
            var estado=rechazoServicio?403:ex is UsuariosApiException usuarios?(int)usuarios.Estado:
                ex is HttpRequestException http?http.StatusCode.HasValue?(int)http.StatusCode.Value:503:
                ex is UnauthorizedAccessException?401:ex is KeyNotFoundException?404:
                ex is OperationCanceledException or TimeoutException?504:ex is System.Text.Json.JsonException?503:500;
            logger.LogError(new EventId(1010,"ErrorWeb"),"Solicitud Web no completada. Estado {Estado}; tipo {Tipo}; ubicación {Ubicacion}; referencia {Referencia}.",estado,ex.GetType().Name,MensajesErrores.Ubicacion(ex),contexto.TraceIdentifier);
            contexto.Response.Clear();await vistas.Escribir(contexto,estado,retorno:RutasError.Retorno(contexto.Request));
        }
        catch(Exception ex)
        {
            logger.LogError(new EventId(1013,"RespuestaWebInterrumpida"),"La respuesta ya había comenzado. Tipo {Tipo}; referencia {Referencia}.",ex.GetType().Name,contexto.TraceIdentifier);
            contexto.Abort();
        }
    }
}