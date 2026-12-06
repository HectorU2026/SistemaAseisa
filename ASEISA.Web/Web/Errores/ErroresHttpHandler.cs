using ASEISA.Errores;
using System.Net;
using System.Text.RegularExpressions;
namespace Web.Errores;
public sealed class ErroresHttpHandler:DelegatingHandler
{
    public const string Fallo="FalloDependenciaHttp";
    public static readonly HttpRequestOptionsKey<bool> CredencialesLogin=new("CredencialesLogin");
    private readonly ILogger<ErroresHttpHandler> logger;private readonly IHttpContextAccessor? contexto;
    public ErroresHttpHandler(ILogger<ErroresHttpHandler> logger,IHttpContextAccessor? contexto=null){this.logger=logger;this.contexto=contexto;}
    private void Registrar(int estado){if(contexto?.HttpContext is {} http)http.Items[Fallo]=estado;}
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage solicitud,CancellationToken ct)
    {
        // Un único envío: jamás repetir escrituras ni seguir un login HTML como si fuera JSON.
        HttpResponseMessage respuesta;
        try{respuesta=await base.SendAsync(solicitud,ct);}
        catch(Exception ex)when(ex is HttpRequestException or OperationCanceledException){
            var estado=ex is OperationCanceledException?504:503;Registrar(estado);
            logger.LogError(new EventId(1012,"FalloTransporte"),"No se recibió respuesta. Método {Metodo}; tipo {Tipo}; referencia {Referencia}.",solicitud.Method.Method,ex.GetType().Name,contexto?.HttpContext?.TraceIdentifier);
            throw;
        }
        // Una API que redirige no devolvió el contrato esperado; nunca seguirla como HTML.
        if((int)respuesta.StatusCode is >=300 and <400){Registrar(503);respuesta.Dispose();throw new HttpRequestException("Respuesta inesperada del servicio.",null,HttpStatusCode.ServiceUnavailable);}
        if(respuesta.IsSuccessStatusCode&&respuesta.Content.Headers.ContentType?.MediaType?.Contains("html",StringComparison.OrdinalIgnoreCase)==true)
        {Registrar(503);respuesta.Dispose();throw new HttpRequestException("Respuesta inesperada del servicio.",null,HttpStatusCode.ServiceUnavailable);}
        var credenciales=respuesta.StatusCode==HttpStatusCode.Unauthorized&&solicitud.Options.TryGetValue(CredencialesLogin,out var login)&&login;
        if(!respuesta.IsSuccessStatusCode){
            // Sólo el 401 esperado del POST de credenciales se presenta dentro de su formulario.
            if(!credenciales)Registrar((int)respuesta.StatusCode);
            var referencia=respuesta.Headers.TryGetValues("X-Correlation-ID",out var valores)?valores.FirstOrDefault():null;
            if(referencia==null||!Regex.IsMatch(referencia,@"^[A-Za-z0-9:-]{1,100}$"))referencia="no disponible";
            logger.LogWarning(new EventId(1011,"RespuestaApiNoExitosa"),"Dependencia devolvió estado {Estado}; método {Metodo}; referencia API {Referencia}; referencia Web {ReferenciaWeb}.",(int)respuesta.StatusCode,solicitud.Method.Method,referencia,contexto?.HttpContext?.TraceIdentifier);
        }
        // Los cuerpos 4xx se conservan para consumidores que interpretan códigos de negocio.
        if((int)respuesta.StatusCode>=500){
            var estado=respuesta.StatusCode;var codigo=MensajesErrores.Estado((int)estado).Codigo;
            // Solo conservar códigos funcionales explícitamente conocidos; nunca propagar texto técnico.
            if(estado==HttpStatusCode.ServiceUnavailable){try{using var json=System.Text.Json.JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync(ct));if(json.RootElement.ValueKind==System.Text.Json.JsonValueKind.Object&&json.RootElement.TryGetProperty("codigo",out var valor)&&valor.ValueKind==System.Text.Json.JsonValueKind.String&&valor.GetString()=="CATALOGO_COTIZACION_NO_CONFIGURADO")codigo="CATALOGO_COTIZACION_NO_CONFIGURADO";}catch(System.Text.Json.JsonException){}}
            respuesta.Dispose();throw new HttpRequestException(codigo,null,estado);
        }
        return respuesta;
    }
}