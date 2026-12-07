using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
﻿using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using Flujo;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles="Administrador,Contador,Auxiliar")]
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
        [HttpGet("estados")]
        public async Task<ActionResult<IEnumerable<EstadoCuentaPorPagar>>> Estados()
        {
            if(User.IsInRole("Superadministrador")||!int.TryParse(User.FindFirstValue("Empresa"),out var empresa)||empresa<=0||!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var actor)||actor<=0)return Forbid();
            return Ok(await _cuentasPorPagarFlujo.ObtenerEstados());
        }

        [HttpGet("ObtenerCuentasPorPagar")]
        public async Task<ActionResult<IEnumerable<CuentaPorPagar>>> ObtenerCuentasPorPagar(
            string? busqueda = null,
            int? idEstado = null,
            DateTime? fechaVencimiento = null)
        {
            if(User.IsInRole("Superadministrador")||!int.TryParse(User.FindFirstValue("Empresa"),out var empresa)||empresa<=0||!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var actor)||actor<=0)return Forbid();
            var resultado = await _cuentasPorPagarFlujo.ObtenerCuentasPorPagar(empresa,busqueda,idEstado,fechaVencimiento);
            return Ok(resultado);
        }
    }
}