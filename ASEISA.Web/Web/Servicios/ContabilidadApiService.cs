using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Abstracciones.Modelos;
namespace Web.Servicios;
public sealed class ContabilidadApiService(HttpClient http,IConfiguration configuracion){
 private async Task<T> Enviar<T>(HttpMethod metodo,string ruta,string token,object? datos=null){
 var baseUrl=configuracion["ApiEndPoints:UrlBase"]??throw new InvalidOperationException("Servicio no configurado.");
 using var req=new HttpRequestMessage(metodo,baseUrl.TrimEnd('/')+"/Contabilidad/"+ruta);req.Headers.Authorization=new AuthenticationHeaderValue("Bearer",token);if(datos!=null)req.Content=JsonContent.Create(datos);
 using var res=await http.SendAsync(req);
 if(!res.IsSuccessStatusCode){var mensaje=await ASEISA.Errores.MensajesErrores.Leer(res);try{using var j=JsonDocument.Parse(await res.Content.ReadAsStringAsync());if(j.RootElement.TryGetProperty("codigo",out var code)&&code.GetString()?.StartsWith("CONTABILIDAD_",StringComparison.Ordinal)==true&&j.RootElement.TryGetProperty("mensaje",out var m))mensaje=m.GetString()??mensaje;}catch(JsonException){}throw new ErrorContableHttp(mensaje,res.StatusCode);}
 return await res.Content.ReadFromJsonAsync<T>()??throw new HttpRequestException("El servicio devolvió una respuesta inválida.",null,HttpStatusCode.ServiceUnavailable);
 }
 public Task<CatalogosContabilidad> Catalogos(string t)=>Enviar<CatalogosContabilidad>(HttpMethod.Get,"catalogos",t);
 public Task<int> Guardar(string apartado,int? id,object datos,string t)=>Enviar<int>(id.HasValue||apartado=="configuracion"?HttpMethod.Put:HttpMethod.Post,apartado+(id.HasValue?"/"+id:""),t,datos);
 public Task<int> Generar(int anio,string t)=>Enviar<int>(HttpMethod.Post,"periodos/"+anio,t);
 public Task<int> Accion(string apartado,int id,AccionContable datos,string t)=>Enviar<int>(HttpMethod.Put,apartado+"/"+id+(apartado=="asientos"?"/estado":""),t,datos);
 public Task<AsientoContable> Asiento(int id,string t)=>Enviar<AsientoContable>(HttpMethod.Get,"asientos/"+id,t);
 public Task<PaginaAsientos> Asientos(FiltroAsientos f,string t){var q=$"asientos?pagina={f.Pagina}&busqueda={Uri.EscapeDataString(f.Busqueda??"")}&estado={Uri.EscapeDataString(f.Estado??"")}&origen={Uri.EscapeDataString(f.Origen??"")}";if(f.Diario.HasValue)q+="&diario="+f.Diario;if(f.Desde.HasValue)q+="&desde="+f.Desde.Value.ToString("yyyy-MM-dd");if(f.Hasta.HasValue)q+="&hasta="+f.Hasta.Value.ToString("yyyy-MM-dd");return Enviar<PaginaAsientos>(HttpMethod.Get,q,t);}
}
public sealed class ErrorContableHttp(string mensaje,HttpStatusCode estado):HttpRequestException(mensaje,null,estado);