using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
﻿using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using Flujo;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles="Administrador,Contador,Auxiliar")]
    public class CuentasPorPagarController : Controller
    {
        private ICuentasPorPagarFlujo _cuentasPorPagarFlujo;

        public CuentasPorPagarController(ICuentasPorPagarFlujo cuentasPorPagarFlujo)
        {
            _cuentasPorPagarFlujo = cuentasPorPagarFlujo;
        }


        [HttpGet("ObtenerCuentasPorPagar")]
        public async Task<ActionResult<IEnumerable<CuentaPorPagar>>> ObtenerCuentasPorPagar([FromQuery] int idEmpresa,string? busqueda = null,int? idEstado = null,DateTime? fechaVencimiento = null)
        {
            if(User.IsInRole("Superadministrador")||!int.TryParse(User.FindFirstValue("Empresa"),out var empresa)||empresa<=0||!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var actor)||actor<=0)return Forbid();
            if(idEmpresa!=0&&idEmpresa!=empresa)return Forbid();
            idEmpresa=empresa;
            var resultado = await _cuentasPorPagarFlujo.ObtenerCuentasPorPagar(idEmpresa, busqueda, idEstado, fechaVencimiento);
            return Ok(resultado);
        }
    }
}
