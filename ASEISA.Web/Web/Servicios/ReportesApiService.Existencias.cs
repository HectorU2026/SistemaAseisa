using Abstracciones.Modelos;
using System.ComponentModel.DataAnnotations;
using System.Net.Http.Json;
namespace Web.Servicios;
public partial class ReportesApiService{
 public static string QueryExistencias(ExistenciasFiltro f,int? pagina=null){
  var valores=new Dictionary<string,string>{{"IdProducto",f.IdProducto?.ToString()??""},{"IdBodega",f.IdBodega?.ToString()??""},{"Tipo",f.Tipo??""},{"SinExistencias",f.SinExistencias.ToString()},{"Busqueda",f.Busqueda??""},{"Orden",f.Orden},{"Descendente",f.Descendente.ToString()},{"Pagina",(pagina??f.Pagina).ToString()},{"TamanoPagina",f.TamanoPagina.ToString()}};
  return string.Join("&",valores.Select(x=>Uri.EscapeDataString(x.Key)+"="+Uri.EscapeDataString(x.Value)));
 }
 public async Task<ExistenciasResponse> Existencias(ExistenciasFiltro filtro,string token,CancellationToken ct){
  using var respuesta=await EnviarAsync(HttpMethod.Get,"Reportes/Existencias?"+QueryExistencias(filtro),token,ct);await ValidarRespuestaAnalisis(respuesta,ct);
  return await respuesta.Content.ReadFromJsonAsync<ExistenciasResponse>(_jsonOptions,ct)??throw new HttpRequestException("Respuesta inesperada del servicio.",null,System.Net.HttpStatusCode.ServiceUnavailable);
 }
 public async Task<CatalogosExistencias> CatalogosExistencias(string token,CancellationToken ct){
  using var respuesta=await EnviarAsync(HttpMethod.Get,"Reportes/Existencias/Catalogos",token,ct);respuesta.EnsureSuccessStatusCode();return await respuesta.Content.ReadFromJsonAsync<CatalogosExistencias>(_jsonOptions,ct)??new();
 }
 public async Task<(byte[] Contenido,string NombreArchivo)> ExportarExistencias(ExistenciasFiltro filtro,string formato,string token,CancellationToken ct){
  if(formato is not ("Excel" or "Pdf"))throw new ValidationException("Seleccione un formato válido.");
  using var respuesta=await EnviarAsync(HttpMethod.Get,"Reportes/Existencias/"+formato+"?"+QueryExistencias(filtro),token,ct);await ValidarRespuestaAnalisis(respuesta,ct);
  return(await respuesta.Content.ReadAsByteArrayAsync(ct),respuesta.Content.Headers.ContentDisposition?.FileNameStar??PresentacionReporteVentas.NombreArchivo("Empresa",DateTime.Now,formato=="Pdf"?"pdf":"xlsx").Replace("AnalisisVentas_","Existencias_"));
 }
}
