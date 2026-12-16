using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
namespace API.Controllers;
[ApiController,Route("api/Contacto/catalogo-ventas"),Authorize(Roles="Administrador,Vendedor")]
public sealed class CatalogoVentasController(IContactoFlujo contactos,IUsuarioFlujo usuarios):ControllerBase{
 [HttpGet]public async Task<IActionResult> Clientes(){
  if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var actor)||actor<=0)return Unauthorized();
  var empresa=await usuarios.ObtenerEmpresaUsuarioActivo(actor);if(empresa is null or <=0)return Unauthorized();
  var filas=await contactos.Obtener(empresa.Value,new ContactoFiltro());
  return Ok(filas.Where(c=>c.IdCliente.HasValue&&string.Equals(c.Estado,"Activo",StringComparison.OrdinalIgnoreCase)).Select(c=>new{c.IdCliente,c.IdContacto,c.Nombre,c.RolContacto,c.IdEstado,c.Estado,c.IdTerminoPagoVentas,c.TerminoPagoVentas}));
 }
}
