using Abstracciones.Modelos;
using System.Globalization;

namespace Servicio;

public static class ExportadorEstadoResultados
{
    private static readonly CultureInfo CulturaCr = CultureInfo.GetCultureInfo("es-CR");

    public static byte[] Pdf(EstadoResultadosResponse datos, EstadoResultadosFiltro filtro, string empresa = "ASEISA")
    {
        var res = datos.Resumen;
        bool esComparativo = res.EsComparativo && filtro.FechaInicio2.HasValue && filtro.FechaFin2.HasValue;

        var filtros = new Dictionary<string, string>
        {
            ["Período principal"] = $"{filtro.FechaInicio1:dd/MM/yyyy} al {filtro.FechaFin1:dd/MM/yyyy}",
            ["Período comparativo"] = esComparativo
                ? $"{filtro.FechaInicio2!.Value:dd/MM/yyyy} al {filtro.FechaFin2!.Value:dd/MM/yyyy}"
                : "Sin comparación",
            ["Incluir cuentas sin movimiento"] = filtro.IncluirSinMovimiento ? "Sí" : "No",
            ["Resultado del ejercicio"] = $"{res.TipoResultadoActual} ({FormatearMoneda(res.ResultadoNetoActual)})"
        };

        var indicadores = new List<IndicadorReportePdf>
        {
            new(
                "Total Ingresos",
                FormatearMoneda(res.TotalIngresosActual),
                esComparativo
                    ? $"Anterior: {FormatearMoneda(res.TotalIngresosAnterior)} · Var: {FormatearMoneda(res.TotalIngresosActual - res.TotalIngresosAnterior)}"
                    : $"{filtro.FechaInicio1:dd/MM/yyyy} al {filtro.FechaFin1:dd/MM/yyyy}"
            ),
            new(
                "Total Costos",
                FormatearMoneda(res.TotalCostosActual),
                esComparativo
                    ? $"Anterior: {FormatearMoneda(res.TotalCostosAnterior)} · Var: {FormatearMoneda(res.TotalCostosActual - res.TotalCostosAnterior)}"
                    : $"{filtro.FechaInicio1:dd/MM/yyyy} al {filtro.FechaFin1:dd/MM/yyyy}"
            ),
            new(
                "Total Gastos",
                FormatearMoneda(res.TotalGastosActual),
                esComparativo
                    ? $"Anterior: {FormatearMoneda(res.TotalGastosAnterior)} · Var: {FormatearMoneda(res.TotalGastosActual - res.TotalGastosAnterior)}"
                    : $"{filtro.FechaInicio1:dd/MM/yyyy} al {filtro.FechaFin1:dd/MM/yyyy}"
            ),
            new(
                $"Resultado ({res.TipoResultadoActual})",
                FormatearMoneda(res.ResultadoNetoActual),
                esComparativo
                    ? $"Anterior: {FormatearMoneda(res.ResultadoNetoAnterior)} ({res.TipoResultadoAnterior}) · Var: {FormatearMoneda(res.VariacionNeta)} ({res.PorcentajeVariacionNeta:N2}%)"
                    : "Ingresos - Costos - Gastos"
            )
        };

        ColumnaReportePdf[] columnas = esComparativo
            ? [
                new("Clasificación", 1.1f, Destacar: true),
                new("Código", 0.9f),
                new("Cuenta contable", 2.25f),
                new("Período Actual", 1.25f, Monetaria: true, Destacar: true),
                new("Período Anterior", 1.25f, Monetaria: true),
                new("Variación", 1.15f, Monetaria: true, Destacar: true),
                new("% Var.", 0.75f, Monetaria: true)
              ]
            : [
                new("Clasificación", 1.25f, Destacar: true),
                new("Código", 1.05f),
                new("Cuenta contable", 2.8f),
                new("Período Actual", 1.5f, Monetaria: true, Destacar: true)
              ];

        var filas = new List<string[]>();
        var secciones = new[] { "Ingresos", "Costos", "Gastos" };

        foreach (var seccion in secciones)
        {
            var cuentas = datos.Detalle
                .Where(x => x.Clasificacion.Equals(seccion, StringComparison.OrdinalIgnoreCase))
                .ToList();

            decimal subtotalActual = seccion == "Ingresos" ? res.TotalIngresosActual
                                   : seccion == "Costos" ? res.TotalCostosActual
                                   : res.TotalGastosActual;

            decimal subtotalAnterior = seccion == "Ingresos" ? res.TotalIngresosAnterior
                                     : seccion == "Costos" ? res.TotalCostosAnterior
                                     : res.TotalGastosAnterior;

            decimal variacionSeccion = subtotalActual - subtotalAnterior;
            decimal pctSeccion = subtotalAnterior != 0m ? (variacionSeccion / Math.Abs(subtotalAnterior)) * 100m : 0m;

            foreach (var item in cuentas)
            {
                string sangria = item.Nivel > 1 ? new string(' ', (item.Nivel - 1) * 3) : string.Empty;
                if (esComparativo)
                {
                    filas.Add([
                        item.Clasificacion,
                        item.CodigoCuenta,
                        sangria + item.NombreCuenta,
                        FormatearMoneda(item.MontoActual),
                        FormatearMoneda(item.MontoAnterior),
                        FormatearMoneda(item.Variacion),
                        $"{item.PorcentajeVariacion:N2}%"
                    ]);
                }
                else
                {
                    filas.Add([
                        item.Clasificacion,
                        item.CodigoCuenta,
                        sangria + item.NombreCuenta,
                        FormatearMoneda(item.MontoActual)
                    ]);
                }
            }

            if (esComparativo)
            {
                filas.Add([
                    $"TOTAL {seccion.ToUpperInvariant()}",
                    "—",
                    $"Subtotal {seccion}",
                    FormatearMoneda(subtotalActual),
                    FormatearMoneda(subtotalAnterior),
                    FormatearMoneda(variacionSeccion),
                    $"{pctSeccion:N2}%"
                ]);
            }
            else
            {
                filas.Add([
                    $"TOTAL {seccion.ToUpperInvariant()}",
                    "—",
                    $"Subtotal {seccion}",
                    FormatearMoneda(subtotalActual)
                ]);
            }
        }

        // Fila final de Resultado Neto
        if (esComparativo)
        {
            filas.Add([
                $"RESULTADO NETO ({res.TipoResultadoActual.ToUpperInvariant()})",
                "—",
                "Ingresos - Costos - Gastos",
                FormatearMoneda(res.ResultadoNetoActual),
                FormatearMoneda(res.ResultadoNetoAnterior),
                FormatearMoneda(res.VariacionNeta),
                $"{res.PorcentajeVariacionNeta:N2}%"
            ]);
        }
        else
        {
            filas.Add([
                $"RESULTADO NETO ({res.TipoResultadoActual.ToUpperInvariant()})",
                "—",
                "Ingresos - Costos - Gastos",
                FormatearMoneda(res.ResultadoNetoActual)
            ]);
        }

        return DocumentoReportePdf.Generar(
            "Estado de Resultados",
            empresa,
            filtros,
            indicadores,
            columnas,
            filas,
            "Desglose por clasificación contable"
        );
    }

    private static string FormatearMoneda(decimal valor) =>
        $"₡{valor.ToString("N2", CulturaCr)}";
}