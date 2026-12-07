using Abstracciones.Modelos;
using System.Globalization;

namespace Servicio;

public static class ExportadorBalanceGeneral
{
    private static readonly CultureInfo CulturaCr = CultureInfo.GetCultureInfo("es-CR");

    public static byte[] Pdf(BalanceGeneralResponse datos, BalanceGeneralFiltro filtro, string empresa = "ASEISA")
    {
        bool esComparativo = filtro.FechaCorte2.HasValue;
        bool esProvisional = datos.Totales.Any() && datos.Totales.First().EsProvisional;

        var filtros = new Dictionary<string, string>
        {
            ["Fecha de corte"] = filtro.FechaCorte1.ToString("dd/MM/yyyy"),
            ["Comparar con"] = esComparativo ? filtro.FechaCorte2!.Value.ToString("dd/MM/yyyy") : "Sin comparación",
            ["Incluir cuentas sin movimiento"] = filtro.IncluirSinMovimiento ? "Sí" : "No",
            ["Estado del período"] = esProvisional ? "Período Provisional" : "Período Cerrado"
        };

        var totalActivo = datos.Totales.FirstOrDefault(x => x.Clasificacion == "Activo");
        var totalPasivo = datos.Totales.FirstOrDefault(x => x.Clasificacion == "Pasivo");
        var totalPatrimonio = datos.Totales.FirstOrDefault(x => x.Clasificacion == "Patrimonio");

        decimal sumaPasivoPatrimonio = (totalPasivo?.SaldoActual ?? 0m) + (totalPatrimonio?.SaldoActual ?? 0m);
        decimal sumaPasivoPatrimonioAnt = (totalPasivo?.SaldoAnterior ?? 0m) + (totalPatrimonio?.SaldoAnterior ?? 0m);

        var indicadores = new List<IndicadorReportePdf>
        {
            new(
                "Total Activo",
                FormatearMoneda(totalActivo?.SaldoActual ?? 0m),
                esComparativo
                    ? $"Corte anterior: {FormatearMoneda(totalActivo?.SaldoAnterior ?? 0m)} · Var: {FormatearMoneda(totalActivo?.Variacion ?? 0m)}"
                    : $"Corte al {filtro.FechaCorte1:dd/MM/yyyy}"
            ),
            new(
                "Total Pasivo",
                FormatearMoneda(totalPasivo?.SaldoActual ?? 0m),
                esComparativo
                    ? $"Corte anterior: {FormatearMoneda(totalPasivo?.SaldoAnterior ?? 0m)} · Var: {FormatearMoneda(totalPasivo?.Variacion ?? 0m)}"
                    : $"Corte al {filtro.FechaCorte1:dd/MM/yyyy}"
            ),
            new(
                "Total Patrimonio",
                FormatearMoneda(totalPatrimonio?.SaldoActual ?? 0m),
                esComparativo
                    ? $"Pasivo + Patrimonio: {FormatearMoneda(sumaPasivoPatrimonio)} (Ant: {FormatearMoneda(sumaPasivoPatrimonioAnt)})"
                    : $"Total Pasivo + Patrimonio: {FormatearMoneda(sumaPasivoPatrimonio)}"
            )
        };

        ColumnaReportePdf[] columnas = esComparativo
            ? [
                new("Clasificación", 1.15f, Destacar: true),
                new("Código", 0.95f),
                new("Cuenta contable", 2.4f),
                new($"Saldo al {filtro.FechaCorte1:dd/MM/yyyy}", 1.3f, Monetaria: true, Destacar: true),
                new($"Saldo al {filtro.FechaCorte2!.Value:dd/MM/yyyy}", 1.3f, Monetaria: true),
                new("Variación", 1.25f, Monetaria: true, Destacar: true)
              ]
            : [
                new("Clasificación", 1.25f, Destacar: true),
                new("Código", 1.05f),
                new("Cuenta contable", 2.8f),
                new($"Saldo al {filtro.FechaCorte1:dd/MM/yyyy}", 1.5f, Monetaria: true, Destacar: true)
              ];

        var filas = new List<string[]>();

        void AgregarBloque(string clasificacion, string etiquetaTotal, BalanceGeneralTotal? total)
        {
            var cuentas = datos.Detalle.Where(x => x.Clasificacion.Equals(clasificacion, StringComparison.OrdinalIgnoreCase));
            foreach (var item in cuentas)
            {
                string sangria = item.Nivel > 1 ? new string(' ', (item.Nivel - 1) * 3) : string.Empty;
                if (esComparativo)
                {
                    filas.Add([
                        item.Clasificacion,
                        item.CodigoCuenta,
                        sangria + item.NombreCuenta,
                        FormatearMoneda(item.SaldoActual),
                        FormatearMoneda(item.SaldoAnterior),
                        FormatearMoneda(item.Variacion)
                    ]);
                }
                else
                {
                    filas.Add([
                        item.Clasificacion,
                        item.CodigoCuenta,
                        sangria + item.NombreCuenta,
                        FormatearMoneda(item.SaldoActual)
                    ]);
                }
            }

            if (esComparativo)
            {
                filas.Add([
                    etiquetaTotal,
                    "—",
                    $"Subtotal {clasificacion}",
                    FormatearMoneda(total?.SaldoActual ?? 0m),
                    FormatearMoneda(total?.SaldoAnterior ?? 0m),
                    FormatearMoneda(total?.Variacion ?? 0m)
                ]);
            }
            else
            {
                filas.Add([
                    etiquetaTotal,
                    "—",
                    $"Subtotal {clasificacion}",
                    FormatearMoneda(total?.SaldoActual ?? 0m)
                ]);
            }
        }

        AgregarBloque("Activo", "TOTAL ACTIVO", totalActivo);
        AgregarBloque("Pasivo", "TOTAL PASIVO", totalPasivo);
        AgregarBloque("Patrimonio", "TOTAL PATRIMONIO", totalPatrimonio);

        // Fila final de cuadre: Total Pasivo + Patrimonio
        if (esComparativo)
        {
            filas.Add([
                "TOTAL PASIVO + PATRIMONIO",
                "—",
                "Ecuación contable (Pasivo + Patrimonio)",
                FormatearMoneda(sumaPasivoPatrimonio),
                FormatearMoneda(sumaPasivoPatrimonioAnt),
                FormatearMoneda(sumaPasivoPatrimonio - sumaPasivoPatrimonioAnt)
            ]);
        }
        else
        {
            filas.Add([
                "TOTAL PASIVO + PATRIMONIO",
                "—",
                "Ecuación contable (Pasivo + Patrimonio)",
                FormatearMoneda(sumaPasivoPatrimonio)
            ]);
        }

        return DocumentoReportePdf.Generar(
            "Balance General",
            empresa,
            filtros,
            indicadores,
            columnas,
            filas,
            "Detalle de cuentas por clasificación"
        );
    }

    private static string FormatearMoneda(decimal valor) =>
        $"₡{valor.ToString("N2", CulturaCr)}";
}