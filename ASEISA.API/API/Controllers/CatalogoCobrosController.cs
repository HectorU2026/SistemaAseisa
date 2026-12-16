using Abstracciones.Interfaces.Flujo;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
namespace API.Controllers;
[ApiController,Route("api/Banco/catalogo-cobros"),Authorize(Roles="Administrador,Contador")]
public sealed class CatalogoCobrosController(ICuentaPorCobrarFlujo cartera,IUsuarioFlujo usuarios):ControllerBase{
 [HttpGet]public async Task<IActionResult> Consultar(){
  if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var actor)||actor<=0)return Unauthorized();
  var empresa=await usuarios.ObtenerEmpresaUsuarioActivo(actor);if(empresa is null or <=0)return Unauthorized();
  var filas=await cartera.ObtenerCuentasPorCobrar(empresa.Value,actor);
  return Ok(filas.Where(c=>c.SaldoPendiente>0).Select(c=>new{c.IdCuentaCobrar,c.NombreCliente,c.NumeroFactura,c.Moneda,c.SaldoPendiente}));
 }
}
