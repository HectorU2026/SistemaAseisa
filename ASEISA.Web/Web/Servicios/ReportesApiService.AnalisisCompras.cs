using Abstracciones.Modelos;
using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Http.Json;
namespace Web.Servicios;
public partial class ReportesApiService
{
 public static string QueryAnalisisCompras(AnalisisComprasFiltro filtro,int? pagina=null)
 {
  var valores=new List<KeyValuePair<string,string>>{
   new("Desde",filtro.Desde.ToString("yyyy-MM-dd")),new("Hasta",filtro.Hasta.ToString("yyyy-MM-dd")),
   new("IdProveedor",filtro.IdProveedor?.ToString()??""),new("Busqueda",filtro.Busqueda??""),new("Orden",filtro.Orden),new("Descendente",filtro.Descendente.ToString()),
   new("Pagina",(pagina??filtro.Pagina).ToString()),new("TamanoPagina",filtro.TamanoPagina.ToString())};
  valores.AddRange((filtro.Estados??[]).Select(x=>new KeyValuePair<string,string>("Estados",x.ToString())));
  return string.Join("&",valores.Select(x=>Uri.EscapeDataString(x.Key)+"="+Uri.EscapeDataString(x.Value)));
 }
 public async Task<AnalisisComprasResponse> AnalisisCompras(AnalisisComprasFiltro filtro,string token,CancellationToken ct)
 {
  using var respuesta=await EnviarAsync(HttpMethod.Get,"Reportes/AnalisisCompras?"+QueryAnalisisCompras(filtro),token,ct);
  await ValidarRespuestaAnalisis(respuesta,ct);
  return await respuesta.Content.ReadFromJsonAsync<AnalisisComprasResponse>(_jsonOptions,ct)??throw new HttpRequestException("Respuesta inesperada del servicio.",null,HttpStatusCode.ServiceUnavailable);
 }
 public async Task<CatalogosComprasReporte> CatalogosAnalisisCompras(string token,CancellationToken ct)
 {
  using var respuesta=await EnviarAsync(HttpMethod.Get,"Reportes/AnalisisCompras/Catalogos",token,ct);
  respuesta.EnsureSuccessStatusCode();
  return await respuesta.Content.ReadFromJsonAsync<CatalogosComprasReporte>(_jsonOptions,ct)??new();
 }
 public async Task<(byte[] Contenido,string NombreArchivo)> ExportarAnalisisCompras(AnalisisComprasFiltro filtro,string formato,string token,CancellationToken ct)
 {
  if(formato is not ("Excel" or "Pdf"))throw new ValidationException("Seleccione un formato válido.");
  using var respuesta=await EnviarAsync(HttpMethod.Get,"Reportes/AnalisisCompras/"+formato+"?"+QueryAnalisisCompras(filtro),token,ct);
  await ValidarRespuestaAnalisis(respuesta,ct);
  return (await respuesta.Content.ReadAsByteArrayAsync(ct),respuesta.Content.Headers.ContentDisposition?.FileNameStar??PresentacionReporteVentas.NombreArchivo("Empresa",DateTime.Now,formato=="Pdf"?"pdf":"xlsx").Replace("AnalisisVentas_","AnalisisCompras_"));
 }
}
