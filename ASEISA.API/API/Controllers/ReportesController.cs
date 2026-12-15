using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using Flujo;
using Flujo.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Servicio;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Claims;
using System.Text.Json;

namespace API.Controllers
{
    [Route("api/[controller]")]
    [ApiController,Authorize(Roles="Administrador,Contador")]
    public class ReportesController : Controller
    {
        private readonly IUsuarioFlujo _usuarioFlujo;
        private readonly IReportesFlujo _reportesFlujo;
        private readonly InstantaneasAdHoc _instantaneas;

        public ReportesController(IReportesFlujo reportesFlujo, IUsuarioFlujo usuarioFlujo, InstantaneasAdHoc? instantaneas=null)
        {
            _instantaneas=instantaneas??new InstantaneasAdHoc();
            _usuarioFlujo = usuarioFlujo;
            _reportesFlujo = reportesFlujo;
        }

        [HttpGet("ObtenerFlujoEfectivo")]
        [Authorize(Roles="Administrador,Contador")]
        public async Task<IActionResult> ObtenerFlujoEfectivo([FromQuery] FlujoEfectivoRequest request)
        {
            var contexto = await ObtenerContextoUsuario();
            if (!contexto.HasValue)
                return Unauthorized("Usuario no registrado");

            try
            {
                var resultado = await _reportesFlujo.ObtenerFlujoEfectivo(contexto.Value.IdEmpresa, request);
                return Ok(resultado);
            }
            catch (ValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
            }
        }


        [HttpGet("ExportarFlujoEfectivoPdf")]
        [Authorize(Roles = "Administrador,Contador")]
        public async Task<IActionResult> ExportarFlujoEfectivoPdf([FromQuery] FlujoEfectivoRequest request)
        {
            var contexto = await ObtenerContextoUsuario();
            if (!contexto.HasValue)
                return Unauthorized("Usuario no registrado");

            try
            {
                var resultado = await _reportesFlujo.ObtenerFlujoEfectivo(contexto.Value.IdEmpresa, request);
                if (resultado == null || resultado.Resumen.SinMovimientos)
                {
                    return BadRequest(resultado?.Resumen.Mensaje ?? "No hay movimientos de efectivo en el período seleccionado para exportar.");
                }

                var pdfBytes = ExportadorFlujoEfectivo.Pdf(resultado, request);
                var nombreArchivo = $"FlujoEfectivo_{request.FechaInicio:yyyyMMdd}_{request.FechaFin:yyyyMMdd}_{DateTime.Now:HHmm}.pdf";

                return File(pdfBytes, "application/pdf", nombreArchivo);
            }
            catch (ValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
            }
        }

        [HttpGet("ObtenerBalanceGeneral")]
        [Authorize(Roles = "Administrador,Contador")]
        public async Task<IActionResult> ObtenerBalanceGeneral([FromQuery] BalanceGeneralFiltro filtro)
        {
            var contexto = await ObtenerContextoUsuario();
            if (!contexto.HasValue)
                return Unauthorized("Usuario no registrado");

            try
            {
                var resultado = await _reportesFlujo.ObtenerBalanceGeneral(contexto.Value.IdEmpresa, filtro);
                if (resultado == null)
                {
                    return NotFound("No se encontraron resultados para el balance general");
                }
                return Ok(resultado);
            }
            catch (ValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
            }
        }


        [HttpGet("ExportarBalanceGeneralPdf")]
        [Authorize(Roles = "Administrador,Contador")]
        public async Task<IActionResult> ExportarBalanceGeneralPdf([FromQuery] BalanceGeneralFiltro filtro)
        {
            var contexto = await ObtenerContextoUsuario();
            if (!contexto.HasValue)
                return Unauthorized("Usuario no registrado");

            try
            {
                var resultado = await _reportesFlujo.ObtenerBalanceGeneral(contexto.Value.IdEmpresa, filtro);
                if (resultado == null || (!resultado.Detalle.Any() && !resultado.Totales.Any()))
                {
                    return BadRequest("No existen datos para exportar el Balance General con los filtros seleccionados.");
                }

                var pdfBytes = ExportadorBalanceGeneral.Pdf(resultado, filtro);
                var nombreArchivo = $"BalanceGeneral_{filtro.FechaCorte1:yyyyMMdd}_{DateTime.Now:HHmm}.pdf";

                return File(pdfBytes, "application/pdf", nombreArchivo);
            }
            catch (ValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
            }
        }

        [HttpGet("ObtenerLibroMayor")]
        [Authorize(Roles="Administrador,Contador")]
        public async Task<IActionResult> ObtenerLibroMayor([FromQuery] LibroMayorRequest request)
        {
            var contexto = await ObtenerContextoUsuario();
            if (!contexto.HasValue)
                return Unauthorized("Usuario no registrado");

            try
            {
                var resultado = await _reportesFlujo.ObtenerLibroMayor(contexto.Value.IdEmpresa, request);
                if (resultado == null)
                {
                    return NotFound("No se encontraron resultados para el libro mayor");
                }
                return Ok(resultado);
            }
            catch (ValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
            }
        }


        [HttpGet("ExportarLibroMayorPdf")]
        [Authorize(Roles = "Administrador,Contador")]
        public async Task<IActionResult> ExportarLibroMayorPdf([FromQuery] LibroMayorRequest request)
        {
            var contexto = await ObtenerContextoUsuario();
            if (!contexto.HasValue)
                return Unauthorized("Usuario no registrado");

            try
            {
                var resultado = await _reportesFlujo.ObtenerLibroMayor(contexto.Value.IdEmpresa, request);
                if (resultado == null || string.IsNullOrEmpty(resultado.Cuenta.CodigoCuenta))
                {
                    return BadRequest("No se encontraron resultados del Libro Mayor para la cuenta y fechas seleccionadas.");
                }

                var pdfBytes = ExportadorLibroMayor.Pdf(resultado, request);
                var codigoLimpio = new string(resultado.Cuenta.CodigoCuenta.Where(c => char.IsLetterOrDigit(c) || c == '-').ToArray());
                var nombreArchivo = $"LibroMayor_{(string.IsNullOrEmpty(codigoLimpio) ? request.IdCuentaContable.ToString() : codigoLimpio)}_{request.FechaInicio:yyyyMMdd}_{request.FechaFin:yyyyMMdd}.pdf";

                return File(pdfBytes, "application/pdf", nombreArchivo);
            }
            catch (ValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
            }
        }

        [HttpGet("ObtenerReporteCuentaPorPagar")]
        [Authorize(Roles="Administrador,Contador")]
        public async Task<IActionResult> ObtenerReporteCuentaPorPagar([FromQuery] ReporteCuentaPorPagarRequest request)
        {
            if (Request.Query.TryGetValue("FechaCorte", out var fecha) && string.IsNullOrWhiteSpace(fecha.ToString()))
                return BadRequest("Indique una fecha de referencia completa y válida.");
            var contexto = await ObtenerContextoUsuario();
            if (!contexto.HasValue)
                return Unauthorized("Usuario no registrado");

            try
            {
                var resultado = await _reportesFlujo.ObtenerReporteCuentaPorPagar(contexto.Value.IdEmpresa, request);
                if (resultado == null)
                {
                    return NotFound("No se encontraron resultados para el reporte de cuentas por pagar");
                }
                return Ok(resultado);
            }
            catch (ValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
            }
        }

        [HttpGet("ExportarCuentasPorPagarPdf")]
        [Authorize(Roles = "Administrador,Contador")]
        public async Task<IActionResult> ExportarCuentasPorPagarPdf([FromQuery] ReporteCuentaPorPagarRequest request)
        {
            if (Request.Query.TryGetValue("FechaCorte", out var fecha) && string.IsNullOrWhiteSpace(fecha.ToString()))
                return BadRequest("Indique una fecha de referencia completa y válida.");
            var contexto = await ObtenerContextoUsuario();
            if (!contexto.HasValue)
                return Unauthorized("Usuario no registrado");

            try
            {
                var resultado = await _reportesFlujo.ObtenerReporteCuentaPorPagar(contexto.Value.IdEmpresa, request);
                if (resultado == null || resultado.Proveedores == null)
                {
                    return BadRequest("No fue posible generar el reporte de cuentas por pagar.");
                }

                var pdfBytes = ExportadorCuentasPorPagar.Pdf(resultado, request);
                var fechaArchivo = (request.FechaCorte ?? resultado.Resumen.FechaCorte).ToString("yyyyMMdd");
                var nombreArchivo = $"CuentasPorPagar_{fechaArchivo}_{DateTime.Now:HHmm}.pdf";

                return File(pdfBytes, "application/pdf", nombreArchivo);
            }
            catch (ValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
            }
        }

        [HttpGet("ObtenerEstadoResultados")]
        [Authorize(Roles = "Administrador,Contador")]
        public async Task<IActionResult> ObtenerEstadoResultados([FromQuery] EstadoResultadosFiltro filtro)
        {
            var contexto = await ObtenerContextoUsuario();
            if (!contexto.HasValue)
                return Unauthorized("Usuario no registrado");

            try
            {
                var resultado = await _reportesFlujo.ObtenerEstadoResultados(contexto.Value.IdEmpresa, filtro);
                return Ok(resultado);
            }
            catch (ValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
            }
        }


        [HttpGet("ExportarEstadoResultadosPdf")]
        [Authorize(Roles = "Administrador,Contador")]
        public async Task<IActionResult> ExportarEstadoResultadosPdf([FromQuery] EstadoResultadosFiltro filtro)
        {
            var contexto = await ObtenerContextoUsuario();
            if (!contexto.HasValue)
                return Unauthorized("Usuario no registrado");

            try
            {
                var resultado = await _reportesFlujo.ObtenerEstadoResultados(contexto.Value.IdEmpresa, filtro);
                if (resultado == null || (!resultado.Detalle.Any() && !resultado.Resumen.TieneMovimientos))
                {
                    return BadRequest("No existen movimientos para exportar el Estado de Resultados en el período seleccionado.");
                }

                var pdfBytes = ExportadorEstadoResultados.Pdf(resultado, filtro);
                var nombreArchivo = $"EstadoResultados_{filtro.FechaInicio1:yyyyMMdd}_{filtro.FechaFin1:yyyyMMdd}_{DateTime.Now:HHmm}.pdf";

                return File(pdfBytes, "application/pdf", nombreArchivo);
            }
            catch (ValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
            }
        }

        [HttpGet("ObtenerBalanceComprobacion")]
        [Authorize(Roles = "Administrador,Contador")]
        public async Task<IActionResult> ObtenerBalanceComprobacion([FromQuery] BalanceComprobacionFiltro filtro)
        {
            var contexto = await ObtenerContextoUsuario();
            if (!contexto.HasValue)
                return Unauthorized("Usuario no registrado");

            try
            {
                var resultado = await _reportesFlujo.ObtenerBalanceComprobacion(contexto.Value.IdEmpresa, filtro);
                return Ok(resultado);
            }
            catch (ValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
            }
        }

        [HttpGet("ExportarBalanceComprobacionPdf")]
        [Authorize(Roles = "Administrador,Contador")]
        public async Task<IActionResult> ExportarBalanceComprobacionPdf([FromQuery] BalanceComprobacionFiltro filtro)
        {
            var contexto = await ObtenerContextoUsuario();
            if (!contexto.HasValue)
                return Unauthorized("Usuario no registrado");

            try
            {
                var resultado = await _reportesFlujo.ObtenerBalanceComprobacion(contexto.Value.IdEmpresa, filtro);
                if (resultado == null || (!resultado.Detalle.Any() && !resultado.Resumen.TieneMovimientos))
                {
                    return BadRequest("No existen movimientos para exportar el Balance de Comprobación con los filtros seleccionados.");
                }

                var pdfBytes = ExportadorBalanceComprobacion.Pdf(resultado, filtro);
                var nombreArchivo = $"BalanceComprobacion_{filtro.FechaInicio:yyyyMMdd}_{filtro.FechaFin:yyyyMMdd}_{DateTime.Now:HHmm}.pdf";

                return File(pdfBytes, "application/pdf", nombreArchivo);
            }
            catch (ValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
            }
        }

        [HttpGet("ObtenerReporteCuentaPorCobrar")]
        [Authorize(Roles = "Administrador,Contador")]
        public async Task<IActionResult> ObtenerReporteCuentaPorCobrar([FromQuery] ReporteCuentaPorCobrarRequest request)
        {
            if (Request.Query.TryGetValue("FechaCorte", out var fecha) && string.IsNullOrWhiteSpace(fecha.ToString()))
                return BadRequest("Indique una fecha de referencia completa y válida.");
            var contexto = await ObtenerContextoUsuario();
            if (!contexto.HasValue)
                return Unauthorized("Usuario no registrado");

            try
            {
                var resultado = await _reportesFlujo.ObtenerReporteCuentaPorCobrar(contexto.Value.IdEmpresa, request);
                return Ok(resultado);
            }
            catch (ValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
            }
        }

        [HttpGet("ExportarCuentasPorCobrarPdf")]
        [Authorize(Roles = "Administrador,Contador")]
        public async Task<IActionResult> ExportarCuentasPorCobrarPdf([FromQuery] ReporteCuentaPorCobrarRequest request)
        {
            if (Request.Query.TryGetValue("FechaCorte", out var fecha) && string.IsNullOrWhiteSpace(fecha.ToString()))
                return BadRequest("Indique una fecha de referencia completa y válida.");
            var contexto = await ObtenerContextoUsuario();
            if (!contexto.HasValue)
                return Unauthorized("Usuario no registrado");

            try
            {
                var resultado = await _reportesFlujo.ObtenerReporteCuentaPorCobrar(contexto.Value.IdEmpresa, request);
                if (resultado == null || resultado.Clientes == null)
                {
                    return BadRequest("No fue posible generar el reporte de cuentas por cobrar.");
                }

                var pdfBytes = ExportadorCuentasPorCobrar.Pdf(resultado, request);
                var fechaArchivo = (request.FechaCorte ?? resultado.Resumen.FechaCorte).ToString("yyyyMMdd");
                var nombreArchivo = $"CuentasPorCobrar_{fechaArchivo}_{DateTime.Now:HHmm}.pdf";

                return File(pdfBytes, "application/pdf", nombreArchivo);
            }
            catch (ValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
            }
        }

        [HttpGet("ExportarExcel")]
        [Authorize]
        public async Task<IActionResult> ExportarExcel(
            [FromQuery] string reporte,
            [FromQuery] Dictionary<string, string> filtros)
        {
            var contexto = await ObtenerContextoUsuario();
            if (contexto == null) return Unauthorized("No se pudo identificar al usuario.");

            var (idEmpresa, _) = contexto.Value;

            try
            {
                byte[] excelBytes;
                string nombreArchivo;

                if (reporte.ToLower() == "adhoc")
                {
                    if (!filtros.TryGetValue("columnas", out var columnasJson) || string.IsNullOrEmpty(columnasJson))
                        return BadRequest("Debe enviar las columnas para el reporte Ad-Hoc.");

                    var columnas = JsonSerializer.Deserialize<List<AdHocColumnaRequest>>(columnasJson);
                    var requestAdHoc = new AdHocRequest { Columnas = columnas! };

                    requestAdHoc.ConsultaId=filtros.GetValueOrDefault("consultaId");
                    using var reserva=_instantaneas.Exportar();
                    var consulta=_instantaneas.Leer(idEmpresa,contexto.Value.IdUsuario,requestAdHoc);
                    var datosAdHoc=consulta.Filas;requestAdHoc.Truncado=consulta.Truncado;

                    excelBytes = ExportadorReporteAdHoc.Excel(datosAdHoc, requestAdHoc, consulta.Empresa, consulta.Diccionario);
                    nombreArchivo = $"AdHoc_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";
                }
                else
                {
                    if(!User.IsInRole("Administrador")&&!User.IsInRole("Contador"))return Forbid();
                    excelBytes = await _reportesFlujo.ExportarExcelAsync(reporte, idEmpresa, filtros);
                    nombreArchivo = $"{reporte}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";
                }

                return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombreArchivo);
            }
            catch (ValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            // Los errores técnicos se traducen y registran mediante el manejo centralizado.
        }

        [HttpPost("ExportarAdHoc")]
        public async Task<IActionResult> ExportarAdHoc([FromBody] AdHocRequest request)
        {
            var contexto = await ObtenerContextoUsuario();
            if (contexto == null) return Unauthorized();

            var (idEmpresa, _) = contexto.Value;

            try
            {
                using var reserva=_instantaneas.Exportar();
                var consulta = _instantaneas.Leer(idEmpresa, contexto.Value.IdUsuario, request);
                var datos=consulta.Filas;request.Truncado=consulta.Truncado;

                byte[] excelBytes = ExportadorReporteAdHoc.Excel(datos, request, consulta.Empresa, consulta.Diccionario);
                string nombreArchivo = $"AdHoc_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";

                return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombreArchivo);
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { codigo = (ex as ValidacionAdHocException)?.Codigo ?? "ADHOC_CONFIGURACION" });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
            }
        }


        [HttpPost("ExportarAdHocPdf")]
        public async Task<IActionResult> ExportarAdHocPdf([FromBody] AdHocRequest request)
        {
            var contexto = await ObtenerContextoUsuario();
            if (contexto == null) return Unauthorized();

            var (idEmpresa, _) = contexto.Value;

            try
            {
                using var reserva=_instantaneas.Exportar();
                var consulta = _instantaneas.Leer(idEmpresa, contexto.Value.IdUsuario, request);
                var datos=consulta.Filas;request.Truncado=consulta.Truncado;

                byte[] pdfBytes = ExportadorReporteAdHoc.Pdf(datos, request, consulta.Empresa, consulta.Diccionario);
                string nombreArchivo = $"AdHoc_{DateTime.Now:yyyyMMdd_HHmm}.pdf";

                return File(pdfBytes, "application/pdf", nombreArchivo);
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { codigo = (ex as ValidacionAdHocException)?.Codigo ?? "ADHOC_CONFIGURACION" });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
            }
        }

        [HttpGet("Diccionario")]
        public async Task<IActionResult> ObtenerDiccionario()
        {
            var diccionario = await _reportesFlujo.ObtenerDiccionarioAsync();
            return Ok(diccionario);
        }

        [HttpPost("Ejecutar")]
        public async Task<IActionResult> Ejecutar([FromBody] AdHocRequest request)
        {
            var contexto = await ObtenerContextoUsuario();
            if (!contexto.HasValue)
                return Unauthorized("Usuario no registrado");

            try
            {
                var resultado = await _reportesFlujo.EjecutarReporteAsync(contexto.Value.IdEmpresa, request);
                var datos=new InstantaneasAdHoc.Datos(resultado,await _reportesFlujo.ObtenerDiccionarioAsync(),await _reportesFlujo.EmpresaAdHoc(contexto.Value.IdEmpresa),request.Truncado);
                Response.Headers["X-AdHoc-Consulta"]=_instantaneas.Guardar(contexto.Value.IdEmpresa,contexto.Value.IdUsuario,request,datos);
                Response.Headers["X-AdHoc-Truncado"]=request.Truncado?"true":"false";
                return Ok(resultado);
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { codigo = (ex as ValidacionAdHocException)?.Codigo ?? "ADHOC_CONFIGURACION" });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
            }
        }


        [HttpPost("TablaDinamica")]
        [Authorize(Roles = "Administrador,Contador")]
        public async Task<IActionResult> GenerarTablaDinamica([FromBody] TablaDinamicaRequest request)
        {
            var contexto = await ObtenerContextoUsuario();
            if (!contexto.HasValue) return Unauthorized("Usuario no registrado");

            try
            {
                var resultado = await _reportesFlujo.GenerarTablaDinamicaAsync(contexto.Value.IdEmpresa, request);
                return Ok(resultado);
            }
            catch (ValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
            }
        }

        [HttpPost("ExportarTablaDinamicaExcel")]
        [Authorize(Roles = "Administrador,Contador")]
        public async Task<IActionResult> ExportarTablaDinamicaExcel([FromBody] TablaDinamicaRequest request)
        {
            var contexto = await ObtenerContextoUsuario();
            if (!contexto.HasValue) return Unauthorized("Usuario no registrado");

            try
            {
                var resultado = await _reportesFlujo.GenerarTablaDinamicaAsync(contexto.Value.IdEmpresa, request);
                if (!resultado.Filas.Any())
                    return BadRequest("No existen datos para exportar con la configuración seleccionada.");

                var bytes = ExportadorTablaDinamica.Excel(resultado, request);
                return File(bytes,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"TablaDinamica_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
            }
            catch (ValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
            }
        }

        [HttpPost("ExportarTablaDinamicaPdf")]
        [Authorize(Roles = "Administrador,Contador")]
        public async Task<IActionResult> ExportarTablaDinamicaPdf([FromBody] TablaDinamicaRequest request)
        {
            var contexto = await ObtenerContextoUsuario();
            if (!contexto.HasValue) return Unauthorized("Usuario no registrado");

            try
            {
                var resultado = await _reportesFlujo.GenerarTablaDinamicaAsync(contexto.Value.IdEmpresa, request);
                if (!resultado.Filas.Any())
                    return BadRequest("No existen datos para exportar con la configuración seleccionada.");

                var bytes = ExportadorTablaDinamica.Pdf(resultado, request);
                return File(bytes, "application/pdf", $"TablaDinamica_{DateTime.Now:yyyyMMdd_HHmm}.pdf");
            }
            catch (ValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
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
