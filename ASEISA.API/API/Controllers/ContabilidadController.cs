using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Data.SqlClient;
namespace API.Controllers;
[ApiController,Route("api/Contabilidad"),Authorize(Roles="Administrador,Contador,Auxiliar"),ErroresContabilidad]
public sealed class ContabilidadController(IContabilidadFlujo flujo):ControllerBase {
 private (int E,int A) Contexto()=> (int.Parse(User.FindFirstValue("Empresa")??"0"),int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)??"0"));
 [HttpGet("catalogos")]public async Task<IActionResult> Catalogos(){var c=Contexto();return Ok(await flujo.Catalogos(c.E,c.A));}
 [HttpGet("asientos")]public async Task<IActionResult> Asientos([FromQuery]FiltroAsientos f){var c=Contexto();return Ok(await flujo.Asientos(c.E,c.A,f));}
 [HttpGet("asientos/{id:int:min(1)}")]public async Task<IActionResult> Asiento(int id){var c=Contexto();var p=await flujo.Asientos(c.E,c.A,new(),id);return p.Elementos.SingleOrDefault() is {} d?Ok(d):NotFound();}
 [HttpPost("impuestos")]public async Task<IActionResult> CrearImpuesto(ImpuestoContable d){var c=Contexto();return Ok(await flujo.Impuesto(c.E,c.A,null,d));}
 [HttpPut("impuestos/{id:int:min(1)}")]public async Task<IActionResult> Impuesto(int id,ImpuestoContable d){var c=Contexto();return Ok(await flujo.Impuesto(c.E,c.A,id,d));}
 [HttpPost("diarios")]public async Task<IActionResult> CrearDiario(DiarioContable d){var c=Contexto();return Ok(await flujo.Diario(c.E,c.A,null,d));}
 [HttpPut("diarios/{id:int:min(1)}")]public async Task<IActionResult> Diario(int id,DiarioContable d){var c=Contexto();return Ok(await flujo.Diario(c.E,c.A,id,d));}
 [HttpPost("periodos/{anio:int}") ,Authorize(Roles="Administrador,Contador")]public async Task<IActionResult> Generar(int anio){var c=Contexto();return Ok(await flujo.Periodo(c.E,c.A,null,anio,null,null));}
 [HttpPut("periodos/{id:int:min(1)}"),Authorize(Roles="Administrador,Contador")]public async Task<IActionResult> Periodo(int id,AccionContable d){if(d.Accion is not("cerrar" or "abrir"))return BadRequest();var c=Contexto();return Ok(await flujo.Periodo(c.E,c.A,id,null,d.Accion=="cerrar",d.Version));}
 [HttpPut("configuracion"),Authorize(Roles="Administrador,Contador")]public async Task<IActionResult> Configuracion(ConfiguracionContable d){var c=Contexto();return Ok(await flujo.Configuracion(c.E,c.A,d));}
 [HttpPut("asientos/{id:int:min(1)}")]public async Task<IActionResult> Editar(int id,AsientoContable d){var c=Contexto();return Ok(await flujo.Asiento(c.E,c.A,id,d));}
 [HttpPut("asientos/{id:int:min(1)}/estado")]public async Task<IActionResult> Accion(int id,AccionContable d){if((d.Accion=="revertir"||d.Accion=="corregir")&&!User.IsInRole("Administrador")&&!User.IsInRole("Contador"))return Forbid();var c=Contexto();return Ok(await flujo.Accion(c.E,c.A,id,d));}
}
public sealed class ErroresContabilidadAttribute:ExceptionFilterAttribute {
 public override void OnException(ExceptionContext c){
 if(c.Exception is ValidationException v){c.Result=new BadRequestObjectResult(new{mensaje=v.Message});c.ExceptionHandled=true;return;}
 if(c.Exception is not SqlException e||e.Number<51500||e.Number>51509)return;
 var codigo=e.Number;var estado=codigo switch{51501=>403,51504=>404,51502=>400,51508 or 51509=>503,51500=>500,_=>409};
 // Códigos exclusivos del módulo, con mensajes controlados; no enviar texto SQL.
 var mensaje=codigo switch{51502=>"Revise los datos: cuentas, líneas, importes y campos obligatorios.",51503=>"El registro fue modificado. Vuelva a consultarlo antes de guardar.",51505=>"El período no está abierto o tiene borradores pendientes. Revise los períodos contables.",51506=>"Ya existe un registro con ese nombre, prefijo u operación de origen.",51507=>"El estado o la operación asociada impide este cambio. Los asientos de factura se gestionan con Facturación.",51508=>"Complete la configuración contable: estados, cuentas, diario y distribución.",_=>"No fue posible completar la operación contable."};
 c.Result=new ObjectResult(new{codigo="CONTABILIDAD_"+codigo,mensaje}){StatusCode=estado};c.ExceptionHandled=true;
 }
}