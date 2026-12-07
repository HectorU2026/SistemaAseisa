using Abstracciones.Modelos;
using Flujo.Helpers;
using System.Globalization;

namespace Servicio;

public static class ExportadorTablaDinamica
{
    private static readonly CultureInfo CulturaCr = CultureInfo.GetCultureInfo("es-CR");

    public static byte[] Pdf(TablaDinamicaResponse datos, TablaDinamicaRequest request, string empresa = "ASEISA")
    {
        bool esConteo = datos.FuncionResumen.Equals("Conteo", StringComparison.OrdinalIgnoreCase);

        var filtros = new Dictionary<string, string>
        {
            ["Módulo / Fuente"] = $"{datos.Modulo} · {datos.Vista.Replace("VW_AdHoc_", string.Empty)}",
            ["Cálculo"] = $"{datos.FuncionResumen} de {datos.EtiquetaValor}",
            ["Filas"] = datos.EncabezadosFilas.Any() ? string.Join(" > ", datos.EncabezadosFilas) : "Resumen general",
            ["Columnas"] = request.Columnas.Any() ? string.Join(" · ", request.Columnas) : "Sin desglose horizontal",
            ["Filtros aplicados"] = request.Filtros.Any(f => !string.IsNullOrWhiteSpace(f.Valor))
                ? string.Join("; ", request.Filtros.Where(f => !string.IsNullOrWhiteSpace(f.Valor)).Select(f => $"{f.Columna} {f.Operador} {f.Valor}"))
                : "Ninguno"
        };

        var indicadores = new List<IndicadorReportePdf>
        {
            new(
                $"{datos.FuncionResumen} ({datos.EtiquetaValor})",
                FormatearNumero(datos.TotalGeneral, esConteo),
                $"Sobre {datos.RegistrosProcesados:N0} registros"
            ),
            new(
                "Filas Agrupadas",
                datos.Filas.Count.ToString("N0"),
                datos.EncabezadosFilas.Any() ? string.Join(", ", datos.EncabezadosFilas) : "Total único"
            ),
            new(
                "Columnas Cruzadas",
                datos.EncabezadosColumnas.Count.ToString("N0"),
                request.Columnas.Any() ? string.Join(", ", request.Columnas) : "Columna única"
            )
        };

        var columnasPdf = new List<ColumnaReportePdf>();
        foreach (var encFila in datos.EncabezadosFilas)
            columnasPdf.Add(new(encFila, 1.4f, Destacar: true));

        if (!datos.EncabezadosFilas.Any())
            columnasPdf.Add(new("Agrupación", 1.4f, Destacar: true));

        foreach (var encCol in datos.EncabezadosColumnas)
            columnasPdf.Add(new(encCol, 1.05f, Monetaria: true));

        if (request.Columnas.Any())
            columnasPdf.Add(new($"Total ({datos.FuncionResumen})", 1.15f, Monetaria: true, Destacar: true));

        var filasPdf = new List<string[]>();
        foreach (var fila in datos.Filas)
        {
            var celdas = new List<string>(fila.EtiquetasFila);
            foreach (var col in datos.EncabezadosColumnas)
            {
                celdas.Add(fila.Celdas.TryGetValue(col, out var val) && val.HasValue
                    ? FormatearNumero(val.Value, esConteo)
                    : "—");
            }
            if (request.Columnas.Any())
                celdas.Add(FormatearNumero(fila.TotalFila, esConteo));

            filasPdf.Add(celdas.ToArray());
        }

        // Fila final de totales generales
        var filaTotal = new List<string> { $"TOTAL ({datos.FuncionResumen.ToUpperInvariant()})" };
        for (int i = 1; i < Math.Max(1, datos.EncabezadosFilas.Count); i++)
            filaTotal.Add(string.Empty);

        foreach (var col in datos.EncabezadosColumnas)
        {
            var totCol = datos.TotalesPorColumna.TryGetValue(col, out var v) ? v : 0m;
            filaTotal.Add(FormatearNumero(totCol, esConteo));
        }

        if (request.Columnas.Any())
            filaTotal.Add(FormatearNumero(datos.TotalGeneral, esConteo));

        filasPdf.Add(filaTotal.ToArray());

        return DocumentoReportePdf.Generar(
            "Reporte de Tabla Dinámica",
            empresa,
            filtros,
            indicadores,
            columnasPdf.ToArray(),
            filasPdf,
            $"{datos.FuncionResumen} de {datos.EtiquetaValor}"
        );
    }

    public static byte[] Excel(TablaDinamicaResponse datos, TablaDinamicaRequest request)
    {
        var filasExcel = new List<Dictionary<string, object>>();
        var encabezadosFila = datos.EncabezadosFilas.Any() ? datos.EncabezadosFilas : new List<string> { "Agrupación" };

        foreach (var fila in datos.Filas)
        {
            var dic = new Dictionary<string, object>();
            for (int i = 0; i < encabezadosFila.Count; i++)
                dic[encabezadosFila[i]] = i < fila.EtiquetasFila.Count ? fila.EtiquetasFila[i] : string.Empty;

            foreach (var col in datos.EncabezadosColumnas)
                dic[col] = fila.Celdas.TryGetValue(col, out var val) && val.HasValue ? val.Value : 0m;

            if (request.Columnas.Any())
                dic[$"Total ({datos.FuncionResumen})"] = fila.TotalFila;

            filasExcel.Add(dic);
        }

        var resumen = new List<Dictionary<string, object>>
        {
            new() { ["Concepto"] = "Módulo", ["Valor"] = datos.Modulo },
            new() { ["Concepto"] = "Fuente", ["Valor"] = datos.Vista.Replace("VW_AdHoc_", string.Empty) },
            new() { ["Concepto"] = "Función de resumen", ["Valor"] = $"{datos.FuncionResumen} ({datos.EtiquetaValor})" },
            new() { ["Concepto"] = "Registros procesados", ["Valor"] = datos.RegistrosProcesados },
            new() { ["Concepto"] = "Total general", ["Valor"] = datos.TotalGeneral }
        };

        var filtrosTexto = new Dictionary<string, string>
        {
            ["vista"] = datos.Vista,
            ["funcion"] = datos.FuncionResumen,
            ["campo_valor"] = datos.CampoValor
        };

        return ExcelHelper.GenerarExcelContable(filasExcel, resumen, filtrosTexto, "Tabla Dinámica");
    }

    private static string FormatearNumero(decimal valor, bool esConteo) =>
        esConteo ? valor.ToString("N0", CulturaCr) : valor.ToString("N2", CulturaCr);
}