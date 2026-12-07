using Abstracciones.Modelos;
using System.Net.Http.Json;
namespace Web.Servicios;
public partial class ReportesApiService
{
 public static string QueryVentasCliente(VentasClienteFiltro f,int? pagina=null)
 {
  var valores=new Dictionary<string,string>{{"Desde",f.Desde.ToString("yyyy-MM-dd")},{"Hasta",f.Hasta.ToString("yyyy-MM-dd")},{"IdCliente",f.IdCliente?.ToString()??""},
   {"IncluirInactivos",f.IncluirInactivos.ToString()},{"Busqueda",f.Busqueda??""},{"Orden",f.Orden},{"Descendente",f.Descendente.ToString()},{"Pagina",(pagina??f.Pagina).ToString()},{"TamanoPagina",f.TamanoPagina.ToString()}};
  return string.Join("&",valores.Select(x=>Uri.EscapeDataString(x.Key)+"="+Uri.EscapeDataString(x.Value)));
 }
 public async Task<VentasClienteResponse> VentasCliente(VentasClienteFiltro filtro,string token,CancellationToken ct)
 {
  using var respuesta=await EnviarAsync(HttpMethod.Get,"Reportes/VentasCliente?"+QueryVentasCliente(filtro),token,ct);
  await ValidarRespuestaAnalisis(respuesta,ct);return await respuesta.Content.ReadFromJsonAsync<VentasClienteResponse>(_jsonOptions,ct)??new();
 }
 public async Task<List<ClienteReporteItem>> CatalogoVentasCliente(bool inactivos,string token,CancellationToken ct)
 {
  using var respuesta=await EnviarAsync(HttpMethod.Get,"Reportes/VentasCliente/Catalogos?incluirInactivos="+inactivos,token,ct);respuesta.EnsureSuccessStatusCode();
  return await respuesta.Content.ReadFromJsonAsync<List<ClienteReporteItem>>(_jsonOptions,ct)??[];
 }
 public async Task<(byte[] Contenido,string NombreArchivo)> ExportarVentasCliente(VentasClienteFiltro filtro,string formato,string token,CancellationToken ct)
 {
  if(formato is not ("Excel" or "Pdf"))throw new System.ComponentModel.DataAnnotations.ValidationException("Seleccione un formato válido.");
  using var respuesta=await EnviarAsync(HttpMethod.Get,"Reportes/VentasCliente/"+formato+"?"+QueryVentasCliente(filtro),token,ct);await ValidarRespuestaAnalisis(respuesta,ct);
  return(await respuesta.Content.ReadAsByteArrayAsync(ct),respuesta.Content.Headers.ContentDisposition?.FileNameStar??("VentasCliente_Empresa_"+DateTime.Today.ToString("yyyyMMdd")+(formato=="Pdf"?".pdf":".xlsx")));
 }
}
