using ASEISA.Plataforma;
using Abstracciones.Interfaces.Servicio;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace API.Controllers;
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
[ApiController,Authorize(Roles="Superadministrador"),Route("api/Plataforma/superadministradores")]
public sealed class SuperadministradoresController:ControllerBase
{
    private readonly ISuperadministracionServicio servicio;
    public SuperadministradoresController(ISuperadministracionServicio servicio){this.servicio=servicio;}
    [HttpGet]public async Task<IActionResult> Consultar([FromQuery]int? usuario,CancellationToken ct)=>Ok(await servicio.Consultar(usuario,ct));
    [HttpPost("confirmacion")]public async Task<IActionResult> Confirmar(OperacionSuper datos,CancellationToken ct)=>Ok(await servicio.Confirmar(datos,ct));
    [HttpPost("ejecutar")]public async Task<IActionResult> Ejecutar(EjecucionSuper datos,CancellationToken ct)=>Ok(await servicio.Ejecutar(datos,ct));
    [HttpPut("datos")]public async Task<IActionResult> Editar(OperacionSuper datos,CancellationToken ct)=>Ok(await servicio.Editar(datos,ct));
}