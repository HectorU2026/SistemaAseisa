using Abstracciones.Interfaces.DA;
using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using Flujo.Helpers;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace Flujo
{
    public class ReportesFlujo : IReportesFlujo
    {
        private readonly IReportesDA _reportesDA;

        public ReportesFlujo(IReportesDA reportesDA)
        {
            _reportesDA = reportesDA;
        }

        private static void ValidarContextoYPermisosFiltro(int idEmpresa, int? idUsuario = null)
        {
            if (idEmpresa <= 0)
                throw new UnauthorizedAccessException("No se cuenta con una empresa autorizada para consultar los reportes.");

            if (idUsuario.HasValue && idUsuario.Value <= 0)
                throw new UnauthorizedAccessException("El usuario no tiene permisos válidos para aplicar este filtro.");
        }

        public async Task<FlujoEfectivoResponse> ObtenerFlujoEfectivo(int idEmpresa, FlujoEfectivoRequest request)
        {
            ValidarContextoYPermisosFiltro(idEmpresa);
            ValidarRangoFechas(request.FechaInicio, request.FechaFin);

            return await _reportesDA.ObtenerFlujoEfectivo(idEmpresa, request);
        }

        public async Task<BalanceGeneralResponse> ObtenerBalanceGeneral(int idEmpresa, BalanceGeneralFiltro filtro)
        {
            ValidarContextoYPermisosFiltro(idEmpresa);
            ValidarFechas(filtro.FechaCorte1, filtro.FechaCorte2);

            return await _reportesDA.ObtenerBalanceGeneral(idEmpresa, filtro);
        }

        public async Task<LibroMayorResponse> ObtenerLibroMayor(int idEmpresa, LibroMayorRequest request)
        {
            ValidarContextoYPermisosFiltro(idEmpresa);
            ValidarRangoFechas(request.FechaInicio, request.FechaFin);

            return await _reportesDA.ObtenerLibroMayor(idEmpresa, request);
        }

        public async Task<ReporteCuentaPorPagarResponse> ObtenerReporteCuentaPorPagar(int idEmpresa, ReporteCuentaPorPagarRequest request)
        {
            ValidarContextoYPermisosFiltro(idEmpresa);
            ValidarFechaCorte(request.FechaCorte);

            return await _reportesDA.ObtenerReporteCuentaPorPagar(idEmpresa, request);
        }

        public async Task<EstadoResultadosResponse> ObtenerEstadoResultados(int idEmpresa, EstadoResultadosFiltro filtro)
        {
            ValidarContextoYPermisosFiltro(idEmpresa);
            ArgumentNullException.ThrowIfNull(filtro);

            ValidarRangoFechas(filtro.FechaInicio1, filtro.FechaFin1);

            if (filtro.FechaInicio2.HasValue || filtro.FechaFin2.HasValue)
            {
                if (!filtro.FechaInicio2.HasValue || !filtro.FechaFin2.HasValue)
                    throw new ValidationException("Para comparar períodos debe indicar tanto la fecha de inicio como la fecha de fin del período comparativo.");

                ValidarRangoFechas(filtro.FechaInicio2.Value, filtro.FechaFin2.Value);
            }

            return await _reportesDA.ObtenerEstadoResultados(idEmpresa, filtro);
        }

        public async Task<BalanceComprobacionResponse> ObtenerBalanceComprobacion(int idEmpresa, BalanceComprobacionFiltro filtro)
        {
            ValidarContextoYPermisosFiltro(idEmpresa);
            ArgumentNullException.ThrowIfNull(filtro);

            ValidarRangoFechas(filtro.FechaInicio, filtro.FechaFin);

            filtro.CodigoCuentaInicio = Limpiar(filtro.CodigoCuentaInicio);
            filtro.CodigoCuentaFin = Limpiar(filtro.CodigoCuentaFin);

            if (!string.IsNullOrEmpty(filtro.CodigoCuentaInicio) &&
                !string.IsNullOrEmpty(filtro.CodigoCuentaFin) &&
                string.Compare(filtro.CodigoCuentaInicio, filtro.CodigoCuentaFin, StringComparison.OrdinalIgnoreCase) > 0)
            {
                throw new ValidationException("La cuenta inicial no puede ser mayor que la cuenta final.");
            }

            return await _reportesDA.ObtenerBalanceComprobacion(idEmpresa, filtro);
        }

        public async Task<ReporteCuentaPorCobrarResponse> ObtenerReporteCuentaPorCobrar(int idEmpresa, ReporteCuentaPorCobrarRequest request)
        {
            ValidarContextoYPermisosFiltro(idEmpresa);
            ArgumentNullException.ThrowIfNull(request);

            if (request.IdCliente.HasValue && request.IdCliente.Value <= 0)
                throw new ValidationException("El cliente seleccionado no es válido.");

            ValidarFechaCorte(request.FechaCorte);
            return await _reportesDA.ObtenerReporteCuentaPorCobrar(idEmpresa, request);
        }

        public async Task<byte[]> ExportarExcelAsync(string tipoReporte, int idEmpresa, Dictionary<string, string> filtros)
        {
            ValidarContextoYPermisosFiltro(idEmpresa);

            string nombreSP;
            string tituloReporte;

            switch (tipoReporte.ToLower())
            {
                case "flujoefectivo":
                    nombreSP = "ObtenerFlujoEfectivo";
                    tituloReporte = "Flujo de Efectivo";
                    break;
                case "cuentasporpagar":
                    nombreSP = "ObtenerReporteCuentasPorPagar";
                    tituloReporte = "Cuentas por Pagar";
                    break;
                case "balancegeneral":
                    nombreSP = "ObtenerBalanceGeneralDetalle";
                    tituloReporte = "Balance General";
                    break;
                case "libromayor":
                    nombreSP = "ObtenerLibroMayor";
                    tituloReporte = "Libro Mayor";
                    break;
                case "estadoresultados":
                    nombreSP = "ObtenerEstadoResultados";
                    tituloReporte = "Estado de Resultados";
                    break;
                case "balancecomprobacion":
                    nombreSP = "ObtenerBalanceComprobacion";
                    tituloReporte = "Balance de Comprobación";
                    break;
                case "cuentasporcobrar":
                    nombreSP = "ObtenerReporteCuentasPorCobrar";
                    tituloReporte = "Cuentas por Cobrar";
                    break;
                default:
                    throw new ValidationException("El tipo de reporte no es válido.");
            }

            var parametros = new Dictionary<string, object>
            {
                { "id_empresa", idEmpresa }
            };

            foreach (var filtro in filtros)
            {
                if (filtro.Key.Equals("reporte", StringComparison.OrdinalIgnoreCase))
                    continue;

                parametros[filtro.Key] = ConvertirValor(filtro.Value);
            }

            if (tipoReporte.ToLower() == "cuentasporpagar" && !parametros.ContainsKey("fecha_corte"))
            {
                parametros["fecha_corte"] = DateTime.Today;
            }
            if (tipoReporte.ToLower() == "cuentasporcobrar" && !parametros.ContainsKey("fecha_corte"))
            {
                parametros["fecha_corte"] = DateTime.Today;
            }

            var datos = await _reportesDA.EjecutarSP(nombreSP, parametros);

            if (datos == null || datos.Count == 0)
                throw new ValidationException("No existen datos para exportar con los filtros seleccionados.");

            string nombreEmpresa = "ASEISA";
            byte[] excelBytes = ExcelHelper.GenerarExcelGenerico(datos, tituloReporte, nombreEmpresa);

            return excelBytes;
        }

        public async Task<List<DiccionarioVista>> ObtenerDiccionarioAsync()
        {
            return await _reportesDA.ObtenerDiccionarioAsync();
        }

        public async Task<List<Dictionary<string, object>>> EjecutarReporteAsync(int idEmpresa, AdHocRequest request)
        {
            ValidarContextoYPermisosFiltro(idEmpresa);

            if (request.Columnas == null || !request.Columnas.Any())
                throw new ValidationException("Debe seleccionar al menos una columna.");

            var diccionario = await _reportesDA.ObtenerDiccionarioAsync();

            foreach (var col in request.Columnas)
            {
                var existe = diccionario.Any(v =>
                    v.Vista.Equals(col.Vista, StringComparison.OrdinalIgnoreCase) &&
                    v.Columnas.Any(c => c.Columna.Equals(col.Columna, StringComparison.OrdinalIgnoreCase)));

                if (!existe)
                    throw new ValidationException($"La columna '{col.Columna}' de la vista '{col.Vista}' no está permitida.");
            }

            try
            {
                return await _reportesDA.EjecutarAsync(idEmpresa, request);
            }
            catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number == 50001)
            {
                throw new ValidationException("Una de las columnas seleccionadas no es válida. Recargue la página e intente de nuevo.");
            }
            catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number == 50003)
            {
                throw new ValidationException("Las tablas seleccionadas no tienen relación entre sí. Por favor, seleccione columnas de tablas que compartan datos (Ej: Facturas y Clientes).");
            }
        }

        #region "Helpers"

        private static string? Limpiar(string? valor) =>
            string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

        private static void ValidarFechas(DateTime fecha1, DateTime? fecha2)
        {
            if (fecha1 == default(DateTime))
                throw new ValidationException("La fecha de corte es obligatoria");

            if (fecha1.Date > DateTime.Today)
                throw new ValidationException("La fecha de corte no puede ser posterior a la fecha actual");

            if (fecha2.HasValue)
            {
                if (fecha2.Value == default(DateTime))
                    throw new ValidationException("La fecha del periodo comparativo no es válida");

                if (fecha2.Value.Date > DateTime.Today)
                    throw new ValidationException("La fecha del periodo comparativo no puede ser posterior a la fecha actual");

                if (fecha2.Value.Date >= fecha1.Date)
                    throw new ValidationException("La fecha del periodo comparativo debe ser anterior a la fecha de corte principal");
            }
        }

        private static void ValidarFechaCorte(DateTime? fecha)
        {
            if (fecha.HasValue)
            {
                if (fecha.Value == default(DateTime))
                    throw new ValidationException("La fecha de corte no es válida.");

                if (fecha.Value.Date > DateTime.Today)
                    throw new ValidationException("La fecha de corte no puede ser posterior a la fecha actual.");
            }
        }

        private static void ValidarRangoFechas(DateTime inicio, DateTime fin)
        {
            if (inicio == default(DateTime) || fin == default(DateTime))
                throw new ValidationException("Debe indicar la fecha de inicio y la fecha de fin");

            if (inicio.Date > fin.Date)
                throw new ValidationException("La fecha de inicio no puede ser posterior a la fecha de fin");
        }

        private static object ConvertirValor(string valor)
        {
            if (string.IsNullOrEmpty(valor)) return null!;
            if (bool.TryParse(valor, out var b)) return b;
            if (int.TryParse(valor, out var i)) return i;
            if (decimal.TryParse(valor, out var d)) return d;
            if (DateTime.TryParse(valor, out var dt)) return dt;
            return valor;
        }

        #endregion
    }
}