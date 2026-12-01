using Abstracciones.Interfaces.DA;
using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using Flujo.Helpers;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Flujo
{
    public class ReportesFlujo : IReportesFlujo
    {
        private IReportesDA _reportesDA;

        public ReportesFlujo(IReportesDA reportesDA)
        {
            _reportesDA = reportesDA;
        }


        public async Task<FlujoEfectivoResponse> ObtenerFlujoEfectivo(int idEmpresa, FlujoEfectivoRequest request)
        {
            ValidarId(idEmpresa, nameof(idEmpresa));
            ValidarRangoFechas(request.FechaInicio, request.FechaFin);

            return await _reportesDA.ObtenerFlujoEfectivo(idEmpresa, request);
        }


        public async Task<BalanceGeneralResponse> ObtenerBalanceGeneral(int idEmpresa, BalanceGeneralFiltro filtro)
        {
            ValidarId(idEmpresa, nameof(idEmpresa));
            ValidarFechas(filtro.FechaCorte1, filtro.FechaCorte2);
            
            return await _reportesDA.ObtenerBalanceGeneral(idEmpresa, filtro);
        }

        public async Task<LibroMayorResponse> ObtenerLibroMayor(int idEmpresa, LibroMayorRequest request)
        {
            ValidarId(idEmpresa, nameof(idEmpresa));
            ValidarRangoFechas(request.FechaInicio, request.FechaFin);

            return await _reportesDA.ObtenerLibroMayor(idEmpresa, request);
        }

        public async Task<ReporteCuentaPorPagarResponse> ObtenerReporteCuentaPorPagar(int idEmpresa, ReporteCuentaPorPagarRequest request)
        {
            ValidarId(idEmpresa, nameof(idEmpresa));    
            ValidarFechaCorte(request.FechaCorte);
            return await _reportesDA.ObtenerReporteCuentaPorPagar(idEmpresa, request);
        }


        public async Task<byte[]> ExportarExcelAsync(string tipoReporte, int idEmpresa, Dictionary<string, string> filtros)
        {
            if (idEmpresa <= 0)
                throw new ValidationException("El id de la empresa debe ser mayor que cero.");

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
            if (idEmpresa <= 0) throw new ValidationException("El id de la empresa es inválido.");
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

        private static void ValidarId(int valor, string nombre)
        {
            if (valor <= 0)
                throw new ValidationException($"{nombre} debe ser mayor que cero.");
        }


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
            if (string.IsNullOrEmpty(valor)) return null;
            if (bool.TryParse(valor, out var b)) return b;
            if (int.TryParse(valor, out var i)) return i;
            if (decimal.TryParse(valor, out var d)) return d;
            if (DateTime.TryParse(valor, out var dt)) return dt;
            return valor; 
        }

        #endregion
    }
}
