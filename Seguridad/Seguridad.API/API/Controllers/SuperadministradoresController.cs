using ASEISA.Plataforma;
using Abstracciones.Flujo;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.IdentityModel.Tokens.Jwt;
namespace API.Controllers;
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
[ApiController,Authorize(Roles="Superadministrador"),Route("api/Plataforma/superadministradores")]
public sealed class SuperadministradoresController:ControllerBase
{
    private readonly ISuperadministradoresFlujo flujo;
    public SuperadministradoresController(ISuperadministradoresFlujo flujo){this.flujo=flujo;}
    private int Actor=>int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private byte[] Sesion()
    {
        var texto=Request.Headers.Authorization.ToString();
        if(!texto.StartsWith("Bearer ",StringComparison.OrdinalIgnoreCase))throw new HttpRequestException("Sesion no disponible.",null,System.Net.HttpStatusCode.Unauthorized);
        var token=texto[7..];var jwt=new JwtSecurityTokenHandler().ReadJwtToken(token);
        if(string.IsNullOrWhiteSpace(jwt.Id))throw new HttpRequestException("Inicie sesion nuevamente.",null,System.Net.HttpStatusCode.Unauthorized);
        return SHA256.HashData(Encoding.UTF8.GetBytes(token));
    }
    [HttpGet]public async Task<IActionResult> Consultar([FromQuery]int? usuario,CancellationToken ct)=>Ok(await flujo.Consultar(Actor,usuario,ct));
    [HttpPost("confirmacion")]public async Task<IActionResult> Confirmacion(OperacionSuper datos,CancellationToken ct)=>Ok(await flujo.Crear(Actor,Sesion(),datos,ct));
    [HttpPost("ejecutar")]public async Task<IActionResult> Ejecutar(EjecucionSuper datos,CancellationToken ct)=>Ok(await flujo.Ejecutar(Actor,Sesion(),datos,ct));
    [HttpPut("datos")]public async Task<IActionResult> Editar(OperacionSuper datos,CancellationToken ct)=>Ok(await flujo.Editar(Actor,Sesion(),datos,ct));
}