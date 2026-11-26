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

        public async Task<BalanceGeneralResponse> ObtenerBalanceGeneral(int idEmpresa, BalanceGeneralFiltro filtro)
        {
            ValidarId(idEmpresa, nameof(idEmpresa));
            ValidarFechas(filtro.FechaCorte1, filtro.FechaCorte2);new BalanceGeneralResponse();
            
            return await _reportesDA.ObtenerBalanceGeneral(idEmpresa, filtro);
        }

        public async Task<LibroMayorResponse> ObtenerLibroMayor(int idEmpresa, LibroMayorRequest request)
        {
            ValidarId(idEmpresa, nameof(idEmpresa));
            ValidarFechas(request.FechaInicio, request.FechaFin);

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
                case "cuentasporpagar":
                    nombreSP = "ObtenerReporteCuentasPorPagar";
                    tituloReporte = "Cuentas por Pagar";
                    break;
                // ...
                default:
                    throw new ValidationException("El tipo de reporte no es válido.");
            }

            var parametros = new Dictionary<string, object>
    {
        { "id_empresa", idEmpresa }
    };

            // 1. Agregamos los filtros convirtiendo su valor
            foreach (var filtro in filtros)
            {
                // 2. FILTRO DE SEGURIDAD: Ignoramos la llave "reporte" o cualquier otra que no sea un filtro real
                if (filtro.Key.Equals("reporte", StringComparison.OrdinalIgnoreCase))
                    continue;

                parametros[filtro.Key] = ConvertirValor(filtro.Value);
            }

            // 3. Aseguramos que el SP reciba la fecha de corte si es obligatoria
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
