using Abstracciones.Modelos;
using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Http.Json;
namespace Web.Servicios;
public partial class ReportesApiService
{
 public static string QueryAnalisisVentas(AnalisisVentasFiltro filtro,int? pagina=null)
 {
  var valores=new List<KeyValuePair<string,string>>{
   new("Desde",filtro.Desde.ToString("yyyy-MM-dd")),new("Hasta",filtro.Hasta.ToString("yyyy-MM-dd")),
   new("Busqueda",filtro.Busqueda??""),new("Orden",filtro.Orden),new("Descendente",filtro.Descendente.ToString()),
   new("Pagina",(pagina??filtro.Pagina).ToString()),new("TamanoPagina",filtro.TamanoPagina.ToString())};
  valores.AddRange((filtro.Estados??[]).Select(x=>new KeyValuePair<string,string>("Estados",x)));
  return string.Join("&",valores.Select(x=>Uri.EscapeDataString(x.Key)+"="+Uri.EscapeDataString(x.Value)));
 }
 public async Task<AnalisisVentasResponse> AnalisisVentas(AnalisisVentasFiltro filtro,string token,CancellationToken ct)
 {
  using var respuesta=await EnviarAsync(HttpMethod.Get,"Reportes/AnalisisVentas?"+QueryAnalisisVentas(filtro),token,ct);
  await ValidarRespuestaAnalisis(respuesta,ct);
  return await respuesta.Content.ReadFromJsonAsync<AnalisisVentasResponse>(_jsonOptions,ct)??throw new HttpRequestException("Respuesta inesperada del servicio.",null,HttpStatusCode.ServiceUnavailable);
 }
 public async Task<List<EstadoReporteVentas>> EstadosAnalisisVentas(string token,CancellationToken ct)
 {
  using var respuesta=await EnviarAsync(HttpMethod.Get,"Reportes/AnalisisVentas/Catalogos",token,ct);
  respuesta.EnsureSuccessStatusCode();
  return await respuesta.Content.ReadFromJsonAsync<List<EstadoReporteVentas>>(_jsonOptions,ct)??[];
 }
 public async Task<(byte[] Contenido,string NombreArchivo)> ExportarAnalisisVentas(AnalisisVentasFiltro filtro,string formato,string token,CancellationToken ct)
 {
  if(formato is not ("Excel" or "Pdf"))throw new ValidationException("Seleccione un formato válido.");
  using var respuesta=await EnviarAsync(HttpMethod.Get,"Reportes/AnalisisVentas/"+formato+"?"+QueryAnalisisVentas(filtro),token,ct);
  await ValidarRespuestaAnalisis(respuesta,ct);
  return (await respuesta.Content.ReadAsByteArrayAsync(ct),respuesta.Content.Headers.ContentDisposition?.FileNameStar??PresentacionReporteVentas.NombreArchivo("Empresa",DateTime.Now,formato=="Pdf"?"pdf":"xlsx"));
 }
 private static async Task ValidarRespuestaAnalisis(HttpResponseMessage respuesta,CancellationToken ct)
 {
  if(respuesta.StatusCode==HttpStatusCode.BadRequest){
   var mensaje="Revise las fechas y los estados seleccionados e intente nuevamente.";
   try{using var json=System.Text.Json.JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync(ct));
    if(json.RootElement.TryGetProperty("mensaje",out var texto)&&texto.ValueKind==System.Text.Json.JsonValueKind.String)mensaje=texto.GetString()??mensaje;
   }catch(System.Text.Json.JsonException){}
   throw new ValidationException(mensaje);
  }
  respuesta.EnsureSuccessStatusCode();
 }
}
