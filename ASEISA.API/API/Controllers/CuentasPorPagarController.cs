using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using Flujo;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CuentasPorPagarController : Controller
    {
        private readonly ICuentasPorPagarFlujo _cuentasPorPagarFlujo;
        private readonly IUsuarioFlujo _usuarioFlujo;

        public CuentasPorPagarController(ICuentasPorPagarFlujo cuentasPorPagarFlujo, IUsuarioFlujo usuarioFlujo)
        {
            _cuentasPorPagarFlujo = cuentasPorPagarFlujo;
            _usuarioFlujo = usuarioFlujo;
        }

        private async Task<(int IdEmpresa, int IdUsuario)?> ObtenerContextoUsuario()
        {
            var valor = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(valor, out var idUsuario) || idUsuario <= 0)
                return null;

            var idEmpresa = await _usuarioFlujo.ObtenerEmpresaUsuarioActivo(idUsuario);

            if (!idEmpresa.HasValue || idEmpresa.Value <= 0)
                return null;

            return (idEmpresa.Value, idUsuario);
        }

        [Authorize(Roles = "Administrador,Contador,Auxiliar")]
        [HttpGet("ObtenerCuentasPorPagar")]
        public async Task<ActionResult<IEnumerable<CuentaPorPagar>>> ObtenerCuentasPorPagar(
            string? busqueda = null,
            int? idEstado = null,
            DateTime? fechaVencimiento = null)
        {
            var contexto = await ObtenerContextoUsuario();
            if (contexto == null) return Unauthorized("No se pudo identificar al usuario.");

            var (idEmpresa, _) = contexto.Value;

            var resultado = await _cuentasPorPagarFlujo.ObtenerCuentasPorPagar(
                idEmpresa, busqueda, idEstado, fechaVencimiento);

            return Ok(resultado);
        }
    }
}