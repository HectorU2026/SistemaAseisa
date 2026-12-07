using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Servicio;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
namespace API.Controllers;
[ApiController,Route("api/Reportes/VentasCliente"),Authorize(Roles="Administrador,Contador")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class VentasClienteController(IVentasClienteFlujo flujo,IUsuarioFlujo usuarios):ControllerBase
{
 private async Task<int?> Empresa()=>int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var actor)&&actor>0 ? await usuarios.ObtenerEmpresaUsuarioActivo(actor):null;
 [HttpGet] public async Task<IActionResult> Consultar([FromQuery]VentasClienteFiltro filtro,CancellationToken ct)
 {
  var empresa=await Empresa();if(empresa is null or <=0)return Unauthorized();
  try{return Ok(await flujo.Consultar(empresa.Value,filtro,false,ct));}catch(ValidationException e){return BadRequest(new{mensaje=e.Message});}
 }
 [HttpGet("Catalogos")] public async Task<IActionResult> Catalogos(CancellationToken ct,bool incluirInactivos=true)
 {
  var empresa=await Empresa();if(empresa is null or <=0)return Unauthorized();return Ok(await flujo.Catalogo(empresa.Value,incluirInactivos,ct));
 }
 [HttpGet("Excel")]public Task<IActionResult> Excel([FromQuery]VentasClienteFiltro filtro,CancellationToken ct)=>Exportar(filtro,false,ct);
 [HttpGet("Pdf")]public Task<IActionResult> Pdf([FromQuery]VentasClienteFiltro filtro,CancellationToken ct)=>Exportar(filtro,true,ct);
 private async Task<IActionResult> Exportar(VentasClienteFiltro filtro,bool pdf,CancellationToken ct)
 {
  var empresa=await Empresa();if(empresa is null or <=0)return Unauthorized();
  try{
   var datos=await flujo.Consultar(empresa.Value,filtro,true,ct);
   if(datos.TotalGrupos==0)return BadRequest(new{mensaje="No existen ventas asociadas a los filtros seleccionados para exportar."});
   var nombre=PresentacionReporteVentas.NombreArchivo(datos.Empresa,DateTime.Now,pdf?"pdf":"xlsx").Replace("AnalisisVentas_","VentasCliente_");
   return File(pdf?ExportadorVentasCliente.Pdf(datos,filtro):ExportadorVentasCliente.Excel(datos,filtro),pdf?"application/pdf":"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",nombre);
  }catch(ValidationException e){return BadRequest(new{mensaje=e.Message});}
 }
}
