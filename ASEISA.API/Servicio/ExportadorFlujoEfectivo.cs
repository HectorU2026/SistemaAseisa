using Abstracciones.Modelos;
using System.Globalization;

namespace Servicio;

public static class ExportadorFlujoEfectivo
{
    private static readonly CultureInfo CulturaCr = CultureInfo.GetCultureInfo("es-CR");

    public static byte[] Pdf(FlujoEfectivoResponse datos, FlujoEfectivoRequest request, string empresa = "ASEISA")
    {
        var res = datos.Resumen;
        string moneda = string.IsNullOrWhiteSpace(res.Moneda) ? "CRC" : res.Moneda.Trim().ToUpperInvariant();

        var categoriasVisibles = datos.Categorias
            .Where(c => !(c.Categoria == "Sin clasificar" && c.Entradas == 0m && c.Salidas == 0m))
            .ToList();

        decimal totalEntradas = categoriasVisibles.Sum(c => c.Entradas);
        decimal totalSalidas = categoriasVisibles.Sum(c => c.Salidas);
        decimal totalNeto = categoriasVisibles.Sum(c => c.FlujoNeto);

        var filtros = new Dictionary<string, string>
        {
            ["Período"] = $"{request.FechaInicio:dd/MM/yyyy} al {request.FechaFin:dd/MM/yyyy}",
            ["Movimientos pendientes de conciliación"] = request.IncluirPendientes ? "Incluidos" : "Excluidos",
            ["Moneda"] = moneda
        };

        var indicadores = new List<IndicadorReportePdf>
        {
            new(
                "Saldo Inicial",
                FormatearMoneda(res.SaldoInicial, moneda),
                $"Al {request.FechaInicio:dd/MM/yyyy}"
            ),
            new(
                "Variación Neta",
                FormatearMoneda(res.VariacionNeta, moneda),
                $"Entradas: {FormatearMoneda(totalEntradas, moneda)} · Salidas: {FormatearMoneda(totalSalidas, moneda)}"
            ),
            new(
                "Saldo Final",
                FormatearMoneda(res.SaldoFinal, moneda),
                $"Al {request.FechaFin:dd/MM/yyyy}"
            )
        };

        ColumnaReportePdf[] columnas =
        [
            new("Actividad / Detalle", 2.6f, Destacar: true),
            new("Entradas", 1.35f, Monetaria: true),
            new("Salidas", 1.35f, Monetaria: true),
            new("Flujo Neto", 1.4f, Monetaria: true, Destacar: true)
        ];

        var filas = new List<string[]>();

        foreach (var c in categoriasVisibles)
        {
            filas.Add([
                EtiquetaActividad(c.Categoria),
                FormatearMoneda(c.Entradas, moneda),
                FormatearMoneda(c.Salidas, moneda),
                FormatearMoneda(c.FlujoNeto, moneda)
            ]);
        }

        filas.Add([
            "VARIACIÓN NETA DEL EFECTIVO",
            FormatearMoneda(totalEntradas, moneda),
            FormatearMoneda(totalSalidas, moneda),
            FormatearMoneda(totalNeto, moneda)
        ]);

        if (datos.Conciliacion.Any())
        {
            filas.Add(["ESTADO DE CONCILIACIÓN", "Movimientos", "Estado en reporte", "Neto"]);

            foreach (var e in datos.Conciliacion)
            {
                filas.Add([
                    e.EstadoConciliacion,
                    e.Movimientos.ToString("N0"),
                    e.Incluido ? "Incluido" : "Excluido",
                    FormatearMoneda(e.Neto, moneda)
                ]);
            }
        }

        return DocumentoReportePdf.Generar(
            "Estado de Flujo de Efectivo",
            empresa,
            filtros,
            indicadores,
            columnas,
            filas,
            "Flujo de efectivo por actividad"
        );
    }

    private static string EtiquetaActividad(string categoria) => categoria switch
    {
        "Operacion" => "Actividades de operación",
        "Inversion" => "Actividades de inversión",
        "Financiamiento" => "Actividades de financiamiento",
        _ => categoria
    };

    private static string FormatearMoneda(decimal valor, string moneda)
    {
        string simbolo = moneda == "USD" ? "$" : "₡";
        return $"{simbolo}{valor.ToString("N2", CulturaCr)}";
    }
}