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
[Route("api/Reportes/AnalisisCompras")]
[Authorize(Roles="Administrador,Contador")]
public sealed class AnalisisComprasController(IAnalisisComprasFlujo flujo,IUsuarioFlujo usuarios):ControllerBase
{
 private async Task<int?> Empresa()
 {
  if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var usuario)||usuario<=0)return null;
  var empresa=await usuarios.ObtenerEmpresaUsuarioActivo(usuario);
  return empresa>0 ? empresa : null;
 }
 [HttpGet]
 public async Task<IActionResult> Consultar([FromQuery] AnalisisComprasFiltro filtro,CancellationToken ct)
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
 [HttpGet("Excel")]
 public Task<IActionResult> Excel([FromQuery] AnalisisComprasFiltro filtro,CancellationToken ct)=>Exportar(filtro,false,ct);
 [HttpGet("Pdf")]
 public Task<IActionResult> Pdf([FromQuery] AnalisisComprasFiltro filtro,CancellationToken ct)=>Exportar(filtro,true,ct);
 private async Task<IActionResult> Exportar(AnalisisComprasFiltro filtro,bool pdf,CancellationToken ct)
 {
  var empresa=await Empresa();if(!empresa.HasValue)return Unauthorized();
  try {
   var datos=await flujo.Consultar(empresa.Value,filtro,true,ct);
   if(datos.TotalRegistros==0)return BadRequest(new {mensaje="No existen resultados para exportar con los filtros seleccionados."});
   return File(pdf ? ExportadorAnalisisCompras.Pdf(datos,filtro) : ExportadorAnalisisCompras.Excel(datos,filtro),
    pdf ? "application/pdf" : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
    PresentacionReporteVentas.NombreArchivo(datos.Empresa,DateTime.Now,pdf ? "pdf" : "xlsx").Replace("AnalisisVentas_","AnalisisCompras_"));
  }catch(ValidationException e){return BadRequest(new {mensaje=e.Message});}
 }
}
