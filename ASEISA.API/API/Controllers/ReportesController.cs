using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using Flujo;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ReportesController : Controller
    {
        private readonly IUsuarioFlujo _usuarioFlujo;
        private IReportesFlujo _reportesFlujo;


        public ReportesController(IReportesFlujo reportesFlujo, IUsuarioFlujo usuarioFlujo)
        {
            _usuarioFlujo = usuarioFlujo;
            _reportesFlujo = reportesFlujo;
        }

        [HttpGet("ObtenerBalanceGeneral")]
        public async Task<IActionResult> ObtenerBalanceGeneral([FromQuery] BalanceGeneralFiltro filtro)
        {
            var contexto = await ObtenerContextoUsuario();
            if (!contexto.HasValue)
                return Unauthorized("Usuario no registrado");

            var resultado = await _reportesFlujo.ObtenerBalanceGeneral(contexto.Value.IdEmpresa, filtro);
            if (resultado == null)
            {
                return NotFound("No se encontraron resultados para el balance general");
            }
            return Ok(resultado);
        }


        [HttpGet("ObtenerLibroMayor")]
        public async Task<IActionResult> ObtenerLibroMayor([FromQuery] LibroMayorRequest request)
        {
            var contexto = await ObtenerContextoUsuario();
            if (!contexto.HasValue)
                return Unauthorized("Usuario no registrado");

            var resultado = await _reportesFlujo.ObtenerLibroMayor(contexto.Value.IdEmpresa, request);
            if (resultado == null)
            {
                return NotFound("No se encontraron resultados para el libro mayor");
            }
            return Ok(resultado);
        }

        [HttpGet("ObtenerReporteCuentaPorPagar")]
        public async Task<IActionResult> ObtenerReporteCuentaPorPagar([FromQuery] ReporteCuentaPorPagarRequest request)
        {
            var contexto = await ObtenerContextoUsuario();
            if (!contexto.HasValue)
                return Unauthorized("Usuario no registrado");

            var resultado = await _reportesFlujo.ObtenerReporteCuentaPorPagar(contexto.Value.IdEmpresa, request);
            if (resultado == null)
            {
                return NotFound("No se encontraron resultados para el reporte de cuentas por pagar");
            }
            return Ok(resultado);
        }


        [HttpGet("ExportarExcel")]
        public async Task<IActionResult> ExportarExcel(
        [FromQuery] string reporte,
        [FromQuery] Dictionary<string, string> filtros)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var idUsuario) || idUsuario <= 0)
                return Unauthorized();

            var idEmpresa = await _usuarioFlujo.ObtenerEmpresaUsuarioActivo(idUsuario);
            if (idEmpresa is null or <= 0) return Forbid();

            try
            {
                // Pasamos el tipo de reporte, la empresa, y el diccionario de filtros
                byte[] excelBytes = await _reportesFlujo.ExportarExcelAsync(reporte, idEmpresa.Value, filtros);

                string nombreArchivo = $"{reporte}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";

                return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombreArchivo);
            }
            catch (ValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception)
            {
                return StatusCode(500, "Ocurrió un error al generar el archivo Excel.");
            }
        }



        #region "Helpers"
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
        #endregion
    }
}
