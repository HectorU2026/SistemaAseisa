using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class CuentasPorCobrarController : ControllerBase
    {
        private readonly ICuentaPorCobrarFlujo _cuentaPorCobrarFlujo;

        public CuentasPorCobrarController(ICuentaPorCobrarFlujo cuentaPorCobrarFlujo)
        {
            _cuentaPorCobrarFlujo = cuentaPorCobrarFlujo;
        }

        [HttpGet("empresa/{idEmpresa}/usuario/{idUsuario}")]
        public async Task<ActionResult<IEnumerable<CuentaPorCobrarResponse>>> ObtenerCuentasPorCobrar(int idEmpresa, int idUsuario)
        {
            if (idEmpresa <= 0 || idUsuario <= 0)
            {
                return BadRequest("Los identificadores de empresa y usuario son inválidos.");
            }

            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actor)
                || !int.TryParse(User.FindFirstValue("Empresa"), out var empresa)
                || actor <= 0 || empresa <= 0)
                return Unauthorized("No se pudo identificar el contexto empresarial.");
            if (idEmpresa != empresa || idUsuario != actor)
                return Forbid();

            var resultado = await _cuentaPorCobrarFlujo.ObtenerCuentasPorCobrar(empresa, actor);
            return Ok(resultado);
        }
    }
}
