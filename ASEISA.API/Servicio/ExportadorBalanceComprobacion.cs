using Abstracciones.Modelos;
using System.Globalization;

namespace Servicio;

public static class ExportadorBalanceComprobacion
{
    private static readonly CultureInfo CulturaCr = CultureInfo.GetCultureInfo("es-CR");

    public static byte[] Pdf(BalanceComprobacionResponse datos, BalanceComprobacionFiltro filtro, string empresa = "ASEISA")
    {
        var res = datos.Resumen;
        bool tieneRangoCuentas = !string.IsNullOrWhiteSpace(filtro.CodigoCuentaInicio) || !string.IsNullOrWhiteSpace(filtro.CodigoCuentaFin);

        var filtros = new Dictionary<string, string>
        {
            ["Período"] = $"{filtro.FechaInicio:dd/MM/yyyy} al {filtro.FechaFin:dd/MM/yyyy}",
            ["Rango de cuentas"] = tieneRangoCuentas
                ? $"{(string.IsNullOrWhiteSpace(filtro.CodigoCuentaInicio) ? "Inicio" : filtro.CodigoCuentaInicio.Trim())} al {(string.IsNullOrWhiteSpace(filtro.CodigoCuentaFin) ? "Fin" : filtro.CodigoCuentaFin.Trim())}"
                : "Todas las cuentas",
            ["Incluir cuentas sin movimiento"] = filtro.IncluirSinMovimiento ? "Sí" : "No",
            ["Verificación de igualdad"] = res.EstaCuadrado ? "Cuadrado" : $"Con diferencia ({FormatearMoneda(res.Diferencia)})"
        };

        var indicadores = new List<IndicadorReportePdf>
        {
            new(
                "Total Débitos",
                FormatearMoneda(res.TotalDebitos),
                $"Saldo inicial: {FormatearMoneda(res.TotalSaldoInicial)}"
            ),
            new(
                "Total Créditos",
                FormatearMoneda(res.TotalCreditos),
                $"Saldo final: {FormatearMoneda(res.TotalSaldoFinal)}"
            ),
            new(
                "Diferencia (Debe - Haber)",
                FormatearMoneda(res.Diferencia),
                res.EstaCuadrado ? "Estado: Cuadrado" : "Estado: Con diferencia"
            )
        };

        ColumnaReportePdf[] columnas =
        [
            new("Código", 0.95f, Destacar: true),
            new("Cuenta contable", 2.3f),
            new("Naturaleza", 0.95f),
            new("Saldo inicial", 1.25f, Monetaria: true),
            new("Débitos", 1.25f, Monetaria: true, Destacar: true),
            new("Créditos", 1.25f, Monetaria: true, Destacar: true),
            new("Saldo final", 1.3f, Monetaria: true, Destacar: true)
        ];

        var filas = new List<string[]>();

        foreach (var item in datos.Detalle)
        {
            string sangria = item.Nivel > 1 ? new string(' ', (item.Nivel - 1) * 3) : string.Empty;
            filas.Add([
                item.CodigoCuenta,
                sangria + item.NombreCuenta,
                item.Naturaleza,
                FormatearMoneda(item.SaldoInicial),
                FormatearMoneda(item.Debitos),
                FormatearMoneda(item.Creditos),
                FormatearMoneda(item.SaldoFinal)
            ]);
        }

        // Fila final de totales generales
        filas.Add([
            "TOTALES",
            $"Totales generales ({datos.Detalle.Count} cuentas)",
            "—",
            FormatearMoneda(res.TotalSaldoInicial),
            FormatearMoneda(res.TotalDebitos),
            FormatearMoneda(res.TotalCreditos),
            FormatearMoneda(res.TotalSaldoFinal)
        ]);

        return DocumentoReportePdf.Generar(
            "Balance de Comprobación",
            empresa,
            filtros,
            indicadores,
            columnas,
            filas,
            "Detalle de cuentas contables"
        );
    }

    private static string FormatearMoneda(decimal valor) =>
        $"₡{valor.ToString("N2", CulturaCr)}";
}