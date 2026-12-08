using ASEISA.Errores;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;
using System.Data.Common;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
namespace ASEISA.Errores.Api;
public static class RespuestaErrorApi
{
    public static ProblemDetails Crear(HttpContext contexto,ErrorSistema error)
    {
        var p=new ProblemDetails{Status=error.Estado,Type="about:blank",Title=error.Titulo,Detail=error.Mensaje};
        p.Extensions["codigo"]=error.Codigo;p.Extensions["mensaje"]=error.Mensaje;p.Extensions["traceId"]=contexto.TraceIdentifier;
        return p;
    }
    public static async Task Escribir(HttpContext contexto,ErrorSistema error)
    {
        if(contexto.Response.HasStarted || contexto.RequestAborted.IsCancellationRequested)return;
        contexto.Response.StatusCode=error.Estado;contexto.Response.Headers.CacheControl="no-store";
        contexto.Response.Headers["X-Correlation-ID"]=contexto.TraceIdentifier;
        if(error.Estado==401)contexto.Response.Headers.WWWAuthenticate="Bearer";
        try
        {
            await contexto.Response.WriteAsJsonAsync(Crear(contexto,error),options:(JsonSerializerOptions?)null,contentType:"application/problem+json",cancellationToken:contexto.RequestAborted);
        }
        catch(OperationCanceledException) when(contexto.RequestAborted.IsCancellationRequested)
        {
            // El error original ya fue registrado; no escribir otra respuesta al cliente desconectado.
        }
    }
}
public class MiddlewareErroresApi
{
    private readonly RequestDelegate siguiente;private readonly ILogger logger;
    public MiddlewareErroresApi(RequestDelegate siguiente,ILogger logger){this.siguiente=siguiente;this.logger=logger;}
    public async Task InvokeAsync(HttpContext contexto)
    {
        try{await siguiente(contexto);}
        catch(OperationCanceledException)when(contexto.RequestAborted.IsCancellationRequested){/* Cliente desconectado: no escribir otra respuesta. */}
        catch(Exception ex)when(!contexto.Response.HasStarted)
        {
            var numero=ex is DbException?(int?)(ex.GetType().GetProperty("Number")?.GetValue(ex)):null;
            var procedimiento=ex is DbException?ex.GetType().GetProperty("Procedure")?.GetValue(ex) as string:null;
            var error=numero.HasValue?ErroresSql.Traducir(numero.Value,procedimiento):
                ex is HttpRequestException h?MensajesErrores.Codigo(h.Message,h.StatusCode.HasValue?(int)h.StatusCode.Value:503):
                ex is OperationCanceledException or TimeoutException?MensajesErrores.Estado(504):
                ex is ValidationException or ArgumentException?MensajesErrores.Estado(400):
                ex is KeyNotFoundException?MensajesErrores.Estado(404):MensajesErrores.Estado(500);
            // No registrar Message, SQL, parámetros, URL, body, tokens ni la excepción completa.
            logger.Log(error.Estado>=500?LogLevel.Error:LogLevel.Warning,new EventId(1004,"SolicitudRechazada"),
                "Solicitud no completada. Estado {Estado}; tipo {Tipo}; numero {Numero}; ubicación {Ubicacion}; referencia {Referencia}.",error.Estado,ex.GetType().Name,numero,MensajesErrores.Ubicacion(ex),contexto.TraceIdentifier);
            contexto.Response.Clear();await RespuestaErrorApi.Escribir(contexto,error);
        }
        catch(Exception ex)
        {
            logger.LogError(new EventId(1013,"RespuestaInterrumpida"),"La respuesta ya había comenzado. Tipo {Tipo}; referencia {Referencia}.",ex.GetType().Name,contexto.TraceIdentifier);
            contexto.Abort(); // No concatenar HTML o detalles técnicos a JSON/PDF ya enviado.
        }
    }
}
public sealed class FiltroErroresApi:IAsyncAlwaysRunResultFilter
{
    private readonly ILogger<FiltroErroresApi>? logger;
    public FiltroErroresApi(ILogger<FiltroErroresApi>? logger=null){this.logger=logger;}
    public async Task OnResultExecutionAsync(ResultExecutingContext contexto,ResultExecutionDelegate siguiente)
    {
        if(contexto.Result is ObjectResult objeto && (objeto.StatusCode??(objeto.Value as ProblemDetails)?.Status??200)>=400)
        {
            var estado=objeto.StatusCode??(objeto.Value as ProblemDetails)?.Status??500;
            var error=MensajesErrores.Estado(estado);var texto=objeto.Value as string;
            if(objeto.Value is ProblemDetails detalle && objeto.Value is not ValidationProblemDetails){texto=detalle.Detail??detalle.Title;}
            if(texto!=null)error=error with {Mensaje=MensajesErrores.Sanear(texto,estado)};
            if(objeto.Value is not string && objeto.Value is not ProblemDetails){
                try{var json=JsonSerializer.SerializeToElement(objeto.Value,new JsonSerializerOptions(JsonSerializerDefaults.Web));if(json.TryGetProperty("codigo",out var codigo)&&codigo.ValueKind==JsonValueKind.String)error=MensajesErrores.Codigo(codigo.GetString(),estado);else if(json.TryGetProperty("mensaje",out var mensaje)&&mensaje.ValueKind==JsonValueKind.String)error=error with {Mensaje=MensajesErrores.Sanear(mensaje.GetString(),estado)};}catch(JsonException){}catch(NotSupportedException){}
            }
            // Una excepción técnica que un controlador convirtió en BadRequest no es validación de formulario.
            if(estado==400 && texto!=null && MensajesErrores.EsTecnico(texto) && !string.IsNullOrWhiteSpace(texto))error=MensajesErrores.Estado(500);
            var problema=RespuestaErrorApi.Crear(contexto.HttpContext,error);
            if(objeto.Value is ValidationProblemDetails validacion){
                problema.Status=estado;problema.Extensions["errors"]=validacion.Errors.ToDictionary(e=>e.Key,e=>e.Value.Select(v=>MensajesErrores.Sanear(v,400)).ToArray());
            }
            contexto.HttpContext.Response.Headers.CacheControl="no-store";
            contexto.HttpContext.Response.Headers["X-Correlation-ID"]=contexto.HttpContext.TraceIdentifier;
            if(problema.Status>=500)logger?.LogError(new EventId(1005,"RespuestaErrorControlada"),"Respuesta de error controlada. Estado {Estado}; referencia {Referencia}.",problema.Status,contexto.HttpContext.TraceIdentifier);
            contexto.Result=new ObjectResult(problema){StatusCode=problema.Status,ContentTypes={"application/problem+json"}};
        }
        await siguiente();
    }
}
