using Abstracciones.Modelos;
using System.Globalization;
using System.Text.Json;

namespace Servicio;

public static class ExportadorReporteAdHoc
{
    private static readonly CultureInfo CulturaCr = CultureInfo.GetCultureInfo("es-CR");

    public static byte[] Pdf(List<Dictionary<string, object>> datos, AdHocRequest request, string empresa = "ASEISA")
    {
        var nombresColumnas = datos.First().Keys.ToList();

        var vistas = request.Columnas
            .Select(c => c.Vista.Replace("VW_AdHoc_", string.Empty))
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Distinct()
            .ToList();

        var filtros = new Dictionary<string, string>
        {
            ["Origen de datos"] = vistas.Any() ? string.Join(", ", vistas) : "Consulta personalizada",
            ["Columnas seleccionadas"] = string.Join(", ", nombresColumnas),
            ["Límite de consulta"] = $"{request.Limite:N0} registros"
        };

        var indicadores = new List<IndicadorReportePdf>
        {
            new(
                "Registros Exportados",
                datos.Count.ToString("N0"),
                $"Límite configurado: {request.Limite:N0}"
            ),
            new(
                "Columnas Incluidas",
                nombresColumnas.Count.ToString("N0"),
                vistas.Count == 1 ? $"Vista: {vistas[0]}" : $"{vistas.Count} vistas consultadas"
            )
        };

        // Detectar columnas numéricas para alinearlas a la derecha en la tabla PDF
        var columnas = nombresColumnas.Select(col =>
        {
            bool esNumerica = datos.Take(20).Any(fila =>
                fila.TryGetValue(col, out var val) && EsValorNumerico(val));

            return new ColumnaReportePdf(col, 1f, Monetaria: esNumerica);
        }).ToArray();

        var filas = datos.Select(fila =>
            nombresColumnas.Select(col =>
                fila.TryGetValue(col, out var valor) ? FormatearValor(valor) : string.Empty
            ).ToArray()
        );

        return DocumentoReportePdf.Generar(
            "Reporte Ad-Hoc",
            empresa,
            filtros,
            indicadores,
            columnas,
            filas,
            "Resultados de consulta personalizada"
        );
    }

    private static bool EsValorNumerico(object? valor) => valor switch
    {
        null => false,
        byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal => true,
        JsonElement je => je.ValueKind == JsonValueKind.Number,
        _ => false
    };

    private static string FormatearValor(object? valor)
    {
        if (valor is null) return string.Empty;

        if (valor is JsonElement je)
        {
            return je.ValueKind switch
            {
                JsonValueKind.Null or JsonValueKind.Undefined => string.Empty,
                JsonValueKind.String => je.GetString() ?? string.Empty,
                JsonValueKind.True => "Sí",
                JsonValueKind.False => "No",
                JsonValueKind.Number => je.TryGetDecimal(out var dec)
                    ? (dec % 1m == 0m ? dec.ToString("N0", CulturaCr) : dec.ToString("N2", CulturaCr))
                    : je.GetRawText(),
                _ => je.GetRawText()
            };
        }

        return valor switch
        {
            DateTime dt => dt.TimeOfDay == TimeSpan.Zero ? dt.ToString("dd/MM/yyyy") : dt.ToString("dd/MM/yyyy HH:mm"),
            bool b => b ? "Sí" : "No",
            decimal d => d % 1m == 0m ? d.ToString("N0", CulturaCr) : d.ToString("N2", CulturaCr),
            double db => db % 1d == 0d ? db.ToString("N0", CulturaCr) : db.ToString("N2", CulturaCr),
            float fl => fl % 1f == 0f ? fl.ToString("N0", CulturaCr) : fl.ToString("N2", CulturaCr),
            _ => valor.ToString() ?? string.Empty
        };
    }
}