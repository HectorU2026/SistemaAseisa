using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Servicio;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
namespace API.Controllers;

[ApiController]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
[Route("api/Reportes/Existencias")]
[Authorize(Roles="Administrador,Contador,Auxiliar")]
public sealed class ExistenciasController(IExistenciasFlujo flujo,IUsuarioFlujo usuarios):ControllerBase
{
 private async Task<int?> Empresa()
 {
  if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var usuario)||usuario<=0)return null;
  var empresa=await usuarios.ObtenerEmpresaUsuarioActivo(usuario);
  return empresa>0 ? empresa : null;
 }
 [HttpGet]
 public async Task<IActionResult> Consultar([FromQuery] ExistenciasFiltro filtro,CancellationToken ct)
 {
  var empresa=await Empresa();if(!empresa.HasValue)return Unauthorized();
  try{return Ok(await flujo.Consultar(empresa.Value,filtro,false,ct));}
  catch(ValidationException e){return BadRequest(new {mensaje=e.Message});}
 }
 [HttpGet("Catalogos")]
 public async Task<IActionResult> Catalogos(CancellationToken ct)
 {
  var empresa=await Empresa();if(!empresa.HasValue)return Unauthorized();
  return Ok(await flujo.Catalogos(empresa.Value,ct));
 }
 [HttpGet("Excel"),Authorize(Roles="Administrador,Contador")]
 public Task<IActionResult> Excel([FromQuery] ExistenciasFiltro filtro,CancellationToken ct)=>Exportar(filtro,false,ct);
 [HttpGet("Pdf"),Authorize(Roles="Administrador,Contador")]
 public Task<IActionResult> Pdf([FromQuery] ExistenciasFiltro filtro,CancellationToken ct)=>Exportar(filtro,true,ct);
 private async Task<IActionResult> Exportar(ExistenciasFiltro filtro,bool pdf,CancellationToken ct)
 {
  var empresa=await Empresa();if(!empresa.HasValue)return Unauthorized();
  try {
   var datos=await flujo.Consultar(empresa.Value,filtro,true,ct);
   if(datos.Resumen.TotalFilas==0)return BadRequest(new {mensaje="No existen resultados para exportar con los filtros seleccionados."});
   return File(pdf ? ExportadorExistencias.Pdf(datos,filtro) : ExportadorExistencias.Excel(datos,filtro),
    pdf ? "application/pdf" : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
    PresentacionReporteVentas.NombreArchivo(datos.Empresa,DateTime.Now,pdf ? "pdf" : "xlsx").Replace("AnalisisVentas_","Existencias_"));
  }catch(ValidationException e){return BadRequest(new {mensaje=e.Message});}
 }
}
