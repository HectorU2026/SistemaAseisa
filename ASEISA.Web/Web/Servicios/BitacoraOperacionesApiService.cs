using Abstracciones.Modelos;
using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
namespace Web.Servicios;
public sealed class BitacoraOperacionesApiService(HttpClient cliente,IConfiguration configuracion){
 public static string Query(BitacoraFiltro f,int? pagina=null)=>string.Join("&",new Dictionary<string,string?>{
 ["Desde"]=f.Desde.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),["Hasta"]=f.Hasta.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),["IdUsuario"]=f.IdUsuario?.ToString(CultureInfo.InvariantCulture),["Modulo"]=f.Modulo,["Operacion"]=f.Operacion,["Busqueda"]=f.Busqueda,["Orden"]=f.Orden,["Descendente"]=f.Descendente.ToString(),["Pagina"]=(pagina??f.Pagina).ToString(CultureInfo.InvariantCulture),["TamanoPagina"]=f.TamanoPagina.ToString(CultureInfo.InvariantCulture)
 }.Where(p=>!string.IsNullOrWhiteSpace(p.Value)).Select(p=>Uri.EscapeDataString(p.Key)+"="+Uri.EscapeDataString(p.Value!)));
 public async Task<BitacoraResponse> Consultar(BitacoraFiltro filtro,string token,CancellationToken ct){
  var raiz=configuracion["ApiEndPoints:UrlBase"]??throw new InvalidOperationException("Servicio no configurado.");
  using var req=new HttpRequestMessage(HttpMethod.Get,raiz.TrimEnd('/')+"/BitacoraOperaciones?"+Query(filtro));req.Headers.Authorization=new AuthenticationHeaderValue("Bearer",token);
  using var res=await cliente.SendAsync(req,ct);res.EnsureSuccessStatusCode();return await res.Content.ReadFromJsonAsync<BitacoraResponse>(cancellationToken:ct)??throw new HttpRequestException("Respuesta no disponible.",null,System.Net.HttpStatusCode.ServiceUnavailable);
 }
}
