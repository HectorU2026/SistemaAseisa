using Abstracciones.Modelos;
using System.Globalization;

namespace Servicio;

public static class ExportadorLibroMayor
{
    private static readonly CultureInfo CulturaCr = CultureInfo.GetCultureInfo("es-CR");

    public static byte[] Pdf(LibroMayorResponse datos, LibroMayorRequest request, string empresa = "ASEISA")
    {
        var cta = datos.Cuenta;

        var filtros = new Dictionary<string, string>
        {
            ["Cuenta contable"] = $"{cta.CodigoCuenta} - {cta.NombreCuenta}",
            ["Naturaleza"] = cta.Naturaleza,
            ["Período"] = $"{request.FechaInicio:dd/MM/yyyy} al {request.FechaFin:dd/MM/yyyy}",
            ["Movimientos incluidos"] = $"{datos.Movimientos.Count:N0}"
        };

        var indicadores = new List<IndicadorReportePdf>
        {
            new(
                "Saldo Inicial",
                FormatearMoneda(cta.SaldoInicial),
                $"Al {request.FechaInicio:dd/MM/yyyy}"
            ),
            new(
                "Total Débitos",
                FormatearMoneda(cta.TotalDebito),
                $"Total Créditos: {FormatearMoneda(cta.TotalCredito)}"
            ),
            new(
                "Saldo Final",
                FormatearMoneda(cta.SaldoFinal),
                $"Naturaleza: {cta.Naturaleza}"
            )
        };

        ColumnaReportePdf[] columnas =
        [
            new("Fecha", 0.95f),
            new("Referencia", 1.15f, Destacar: true),
            new("Descripción", 2.5f),
            new("Débito", 1.2f, Monetaria: true),
            new("Crédito", 1.2f, Monetaria: true),
            new("Saldo Acumulado", 1.35f, Monetaria: true, Destacar: true)
        ];

        var filas = new List<string[]>();

        foreach (var mov in datos.Movimientos)
        {
            filas.Add([
                mov.Fecha.ToString("dd/MM/yyyy"),
                mov.Referencia,
                string.IsNullOrWhiteSpace(mov.Descripcion) ? "-" : mov.Descripcion,
                mov.Debito > 0m ? FormatearMoneda(mov.Debito) : "-",
                mov.Credito > 0m ? FormatearMoneda(mov.Credito) : "-",
                FormatearMoneda(mov.SaldoAcumulado)
            ]);
        }

        // Fila final de totales del período
        filas.Add([
            "TOTALES",
            $"{datos.Movimientos.Count} mov.",
            $"Resumen {cta.CodigoCuenta} - {cta.NombreCuenta}",
            FormatearMoneda(cta.TotalDebito),
            FormatearMoneda(cta.TotalCredito),
            FormatearMoneda(cta.SaldoFinal)
        ]);

        return DocumentoReportePdf.Generar(
            "Libro Mayor",
            empresa,
            filtros,
            indicadores,
            columnas,
            filas,
            $"Movimientos de la cuenta {cta.CodigoCuenta} · {cta.NombreCuenta}"
        );
    }

    private static string FormatearMoneda(decimal valor) =>
        $"₡{valor.ToString("N2", CulturaCr)}";
}