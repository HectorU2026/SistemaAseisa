using Abstracciones.Modelos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text.Json;
using Web.Servicios;
namespace Web.Pages.Reportes;
public sealed class ReporteAdHocModel(ReportesApiService api):PageModel
{
 public List<DiccionarioVista> Diccionario {get;set;}=new();
 public List<Dictionary<string,object>> Resultados {get;set;}=new();
 public List<ColumnaAdHoc> Columnas {get;set;}=new();
 [BindProperty] public List<string> ColumnasSeleccionadasJson {get;set;}=new();
 [BindProperty] public string? Modulo {get;set;}
 [BindProperty] public string? ConsultaId {get;set;}
 public bool Truncado {get;set;}
 public string Estado {get;set;}="inicial";
 public string? MensajeError {get;set;}
 public string SeleccionJson=>JsonSerializer.Serialize(ColumnasSeleccionadasJson);
 string Token=>User.FindFirst("Token")?.Value??"";
 public async Task<IActionResult> OnGetAsync(){if(Token=="")return Challenge();await Cargar();return Page();}
 async Task Cargar()=>Diccionario=await api.ObtenerDiccionarioAdHocAsync(Token,HttpContext.RequestAborted);
 AdHocRequest Solicitud(){
  if(ColumnasSeleccionadasJson.Count==0)throw new InvalidOperationException("Debe seleccionar al menos una columna.");
  if(!ModelState.IsValid)throw new InvalidOperationException("Revise la configuración seleccionada.");
  if(ColumnasSeleccionadasJson.Count>64)throw new InvalidOperationException("Seleccione como máximo 64 columnas.");
  var r=new AdHocRequest{Columnas=ColumnasSeleccionadasJson.Select(s=>JsonSerializer.Deserialize<AdHocColumnaRequest>(s)??throw new JsonException()).ToList()};
  var modulos=r.Columnas.Select(c=>Diccionario.FirstOrDefault(v=>v.Vista==c.Vista)?.Modulo).ToList();
  if(modulos.Any(m=>m is null)||modulos.Distinct().Count()!=1)throw new InvalidOperationException("Seleccione columnas permitidas de un mismo módulo.");
  if(string.IsNullOrEmpty(Modulo))Modulo=modulos[0]!;
  if(modulos.Any(m=>m!=Modulo))throw new InvalidOperationException("Las columnas no corresponden al módulo seleccionado.");
  Columnas=PresentacionAdHoc.Columnas(r,Diccionario);return r;
 }
 public async Task<IActionResult> OnPostEjecutarAsync(){
  if(Token=="")return Challenge();
  try{await Cargar();var r=Solicitud();Resultados=await api.EjecutarReporteAdHocAsync(r,Token,HttpContext.RequestAborted);ConsultaId=r.ConsultaId;Truncado=r.Truncado;Estado=Resultados.Count==0?"vacia":"resultados";}
  catch(Exception e) when(e is InvalidOperationException or JsonException){Estado="fallida";MensajeError=e is JsonException?"Revise la configuración seleccionada.":e.Message;}
  return Page();
 }
 public Task<IActionResult> OnPostExportarExcelAsync(string columnasJson)=>Exportar(columnasJson,false);
 public Task<IActionResult> OnPostExportarPdfAsync(string columnasJson)=>Exportar(columnasJson,true);
 async Task<IActionResult> Exportar(string columnasJson,bool pdf){
  if(Token=="")return Challenge();
  try{await Cargar();ColumnasSeleccionadasJson=JsonSerializer.Deserialize<List<string>>(columnasJson??"")??new();var r=Solicitud();r.ConsultaId=ConsultaId;
   var archivo=pdf?await api.ExportarAdHocPdfAsync(r,Token,HttpContext.RequestAborted):await api.ExportarAdHocAsync(r,Token,HttpContext.RequestAborted);
   if(archivo is null)throw new InvalidOperationException("No se pudo completar la exportación. Conserve su selección e intente nuevamente.");
   return File(archivo.Value.Contenido,pdf?"application/pdf":"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",archivo.Value.NombreArchivo);
  }catch(Exception e) when(e is InvalidOperationException or JsonException){Estado="fallida";MensajeError=e is JsonException?"Revise la configuración seleccionada.":e.Message;return Page();}
 }
}
