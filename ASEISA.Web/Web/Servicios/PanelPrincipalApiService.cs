using Abstracciones.Modelos;
using System.Net.Http.Headers;
using System.Net.Http.Json;
namespace Web.Servicios;
public sealed class PanelPrincipalApiService(HttpClient cliente,IConfiguration configuracion){
 public async Task<PanelPrincipalResponse> Consultar(string token,CancellationToken ct){
  var raiz=configuracion["ApiEndPoints:UrlBase"]??throw new InvalidOperationException("Servicio no configurado.");
  using var req=new HttpRequestMessage(HttpMethod.Get,raiz.TrimEnd('/')+"/PanelPrincipal");req.Headers.Authorization=new AuthenticationHeaderValue("Bearer",token);
  using var res=await cliente.SendAsync(req,ct);res.EnsureSuccessStatusCode();return await res.Content.ReadFromJsonAsync<PanelPrincipalResponse>(cancellationToken:ct)??throw new HttpRequestException("Respuesta no disponible.",null,System.Net.HttpStatusCode.ServiceUnavailable);
 }
}
