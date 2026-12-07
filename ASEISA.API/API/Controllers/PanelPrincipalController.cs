using Abstracciones.Modelos;
using Abstracciones.Interfaces.Flujo;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
namespace API.Controllers;
[ApiController,Route("api/PanelPrincipal"),Authorize,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class PanelPrincipalController(IPanelPrincipalFlujo flujo,IUsuarioFlujo usuarios):ControllerBase{
 [HttpGet]public async Task<IActionResult> Consultar(CancellationToken ct){
  if(User.IsInRole("Superadministrador"))return Forbid();if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var actor)||actor<=0)return Unauthorized();
  var empresa=await usuarios.ObtenerEmpresaUsuarioActivo(actor);if(empresa is null or <=0)return Unauthorized();
  return Ok(await flujo.Consultar(empresa.Value,PermisosPanel.Desde(User),ct));
 }
}
