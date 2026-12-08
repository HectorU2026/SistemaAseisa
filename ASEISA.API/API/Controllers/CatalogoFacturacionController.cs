using Abstracciones.Interfaces.Flujo;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
namespace API.Controllers;
[ApiController,Route("api/TerminoPago/catalogo-facturacion"),Authorize(Roles="Administrador,Vendedor,Contador")]
public sealed class CatalogoFacturacionController(ITerminoPagoFlujo terminos,IUsuarioFlujo usuarios):ControllerBase{
 [HttpGet]public async Task<IActionResult> Consultar(){
  if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var actor)||actor<=0)return Unauthorized();
  var empresa=await usuarios.ObtenerEmpresaUsuarioActivo(actor);if(empresa is null or <=0)return Unauthorized();
  var filas=await terminos.Obtener(empresa.Value,actor);
  return Ok(filas.Where(t=>t.Activo==true).Select(t=>new{t.IdTerminoPago,t.Nombre,t.DiasCredito,t.Activo}));
 }
}
