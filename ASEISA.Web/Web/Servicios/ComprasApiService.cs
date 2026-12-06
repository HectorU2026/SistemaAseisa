using Abstracciones.Interfaces.Reglas;
using Abstracciones.Modelos;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
namespace Web.Servicios;
public sealed class ComprasApiService(HttpClient http,IConfiguracion configuracion)
{
    private async Task<T> Enviar<T>(HttpMethod metodo,string ruta,string token,object? datos=null)
    {
        var baseApi=configuracion.ObtenerValor("ApiEndPoints:UrlBase");
        if(!Uri.TryCreate(baseApi,UriKind.Absolute,out var url)||url.Scheme!="https"||!string.IsNullOrEmpty(url.UserInfo))throw new HttpRequestException("Servicio no configurado.",null,HttpStatusCode.ServiceUnavailable);
        using var request=new HttpRequestMessage(metodo,url.AbsoluteUri.TrimEnd('/')+"/Compra"+ruta);
        request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",token);
        if(datos!=null)request.Content=JsonContent.Create(datos);
        using var response=await http.SendAsync(request);
                if(response.StatusCode==HttpStatusCode.Conflict){
            var texto=await response.Content.ReadAsStringAsync();
            try{using var json=JsonDocument.Parse(texto);if(json.RootElement.TryGetProperty("codigoCompra",out var codigo)){if(codigo.GetString()=="VERSION_OBSOLETA")throw new ConflictoVersionCompraException();if(codigo.GetString()=="OPERACIONES_ASOCIADAS")throw new ConflictoReglasCompraException("La compra tiene una recepción u obligación financiera asociada y no admite esta operación.");if(codigo.GetString()=="ESTADO_NO_PERMITIDO")throw new ConflictoReglasCompraException("El estado actual de la compra no permite esta operación. Consulte el detalle y utilice sus acciones disponibles.");}}catch(JsonException){}
        }
        if(!response.IsSuccessStatusCode)throw new HttpRequestException(await ASEISA.Errores.MensajesErrores.Leer(response),null,response.StatusCode);
        try{return await response.Content.ReadFromJsonAsync<T>()??throw new JsonException();}
        catch(JsonException){throw new HttpRequestException("Respuesta inesperada del servicio.",null,HttpStatusCode.ServiceUnavailable);}
    }
    public Task<CompraPaginaResponse> Listar(CompraFiltro f,string token)=>Enviar<CompraPaginaResponse>(HttpMethod.Get,$"?pagina={f.Pagina}&tamanoPagina={f.TamanoPagina}&busqueda={Uri.EscapeDataString(f.Busqueda??"")}"+(f.IdEstado.HasValue?"&idEstado="+f.IdEstado:""),token);
    public Task<CompraResponse> Obtener(int id,string token)=>Enviar<CompraResponse>(HttpMethod.Get,"/"+id,token);
    public Task<CompraCatalogosResponse> Catalogos(string token)=>Enviar<CompraCatalogosResponse>(HttpMethod.Get,"/catalogos",token);
    public Task<CompraGuardadaResponse> Guardar(int? id,CompraRequest datos,string token)=>Enviar<CompraGuardadaResponse>(id.HasValue?HttpMethod.Put:HttpMethod.Post,id.HasValue?"/"+id:"",token,datos);
    public Task<ComprasFacturarResponse> Facturar(ComprasFacturarRequest datos,string token)=>Enviar<ComprasFacturarResponse>(HttpMethod.Post,"/FacturarOrdenCompra",token,datos);
    public Task<int> Anular(int id,string token)=>Enviar<int>(HttpMethod.Put,$"/{id}/anular",token);
    public Task<int> Estado(int id,CompraCambioEstadoRequest datos,string token)=>Enviar<int>(HttpMethod.Put,$"/{id}/estado",token,datos);
}
public sealed class ConflictoVersionCompraException:HttpRequestException { public ConflictoVersionCompraException():base("La compra fue modificada mientras estaba abierta. Vuelva a consultarla antes de guardar sus cambios.",null,HttpStatusCode.Conflict){} }

public sealed class ConflictoReglasCompraException(string mensaje):HttpRequestException(mensaje,null,HttpStatusCode.Conflict);
