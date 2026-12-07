using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
namespace API.Controllers;
[ApiController,Route("api/BitacoraOperaciones"),Authorize(Roles="Administrador,Contador"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class BitacoraOperacionesController(IBitacoraOperacionesFlujo flujo,IUsuarioFlujo usuarios):ControllerBase{
 [HttpGet]public async Task<IActionResult> Consultar([FromQuery]BitacoraFiltro filtro,CancellationToken ct){
  if(User.IsInRole("Superadministrador"))return Forbid();
  if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var actor)||actor<=0)return Unauthorized();
  var empresa=await usuarios.ObtenerEmpresaUsuarioActivo(actor);if(empresa is null or <=0)return Unauthorized();
  return Ok(await flujo.Consultar(empresa.Value,!User.IsInRole("Administrador"),filtro,ct));
 }
}
