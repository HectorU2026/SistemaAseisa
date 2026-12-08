using Abstracciones.Modelos;
using System.Globalization;

namespace Servicio;

public static class ExportadorCuentasPorCobrar
{
    private static readonly CultureInfo CulturaCr = CultureInfo.GetCultureInfo("es-CR");

    public static byte[] Pdf(ReporteCuentaPorCobrarResponse datos, ReporteCuentaPorCobrarRequest request, string empresa = "ASEISA")
    {
        var res = datos.Resumen;
        DateTime fechaCorte = request.FechaCorte ?? res.FechaCorte;

        string clienteFiltro = "Todos los clientes";
        if (request.IdCliente.HasValue && request.IdCliente.Value > 0)
        {
            var encontrado = datos.Clientes.FirstOrDefault(c => c.IdCliente == request.IdCliente.Value);
            clienteFiltro = encontrado != null ? encontrado.NombreCliente : $"Cliente #{request.IdCliente.Value}";
        }

        var filtros = new Dictionary<string, string>
        {
            ["Fecha de corte"] = fechaCorte.ToString("dd/MM/yyyy"),
            ["Cliente"] = clienteFiltro,
            ["Solo facturas vencidas"] = request.SoloVencidas ? "Sí" : "No",
            ["Resumen"] = $"{datos.Clientes.Count:N0} clientes · {res.CantidadFacturas:N0} facturas pendientes"
        };

        var indicadores = new List<IndicadorReportePdf>
        {
            new(
                "Total por Cobrar",
                FormatearMoneda(res.TotalPorCobrar),
                $"{res.CantidadFacturas:N0} facturas pendientes"
            ),
            new(
                "Saldo Vigente",
                FormatearMoneda(res.TotalVigente),
                $"Al {fechaCorte:dd/MM/yyyy}"
            ),
            new(
                "Total Vencido",
                FormatearMoneda(res.TotalVencido),
                $"{datos.Clientes.Count(c => c.TotalVencido > 0m):N0} clientes con saldo vencido"
            )
        };

        ColumnaReportePdf[] columnas =
        [
            new("Cliente", 1.85f, Destacar: true),
            new("Factura", 1.05f),
            new("Emisión / Venc.", 1.2f),
            new("Monto Original", 1.15f, Monetaria: true),
            new("Monto Pagado", 1.15f, Monetaria: true),
            new("Saldo Pendiente", 1.25f, Monetaria: true, Destacar: true),
            new("Estado", 1.05f, ColorTexto: texto =>
                texto.StartsWith("Vencida", StringComparison.OrdinalIgnoreCase) ? "#F2382F" :
                texto.Equals("Vigente", StringComparison.OrdinalIgnoreCase) ? "#16804b" : "#202535")
        ];

        var filas = new List<string[]>();

        foreach (var cli in datos.Clientes)
        {
            foreach (var fac in cli.Facturas)
            {
                string estadoTexto = fac.EstadoVencimiento == "Vencida"
                    ? $"Vencida ({fac.DiasAtraso} d)"
                    : "Vigente";

                filas.Add([
                    cli.NombreCliente,
                    fac.NumeroFactura,
                    $"{fac.FechaEmision:dd/MM/yyyy}\nVenc: {fac.FechaVencimiento:dd/MM/yyyy}",
                    FormatearMoneda(fac.MontoOriginal),
                    FormatearMoneda(fac.MontoPagado),
                    FormatearMoneda(fac.SaldoPendiente),
                    estadoTexto
                ]);
            }

            // Fila de subtotal por cliente
            filas.Add([
                $"SUBTOTAL · {cli.NombreCliente}",
                $"{cli.Facturas.Count} fac.",
                "—",
                FormatearMoneda(cli.Facturas.Sum(f => f.MontoOriginal)),
                FormatearMoneda(cli.Facturas.Sum(f => f.MontoPagado)),
                FormatearMoneda(cli.TotalAdeudado),
                cli.TotalVencido > 0m ? $"Venc: {FormatearMoneda(cli.TotalVencido)}" : "Al día"
            ]);
        }

        // Fila final de totales generales
        filas.Add([
            "TOTAL GENERAL",
            $"{res.CantidadFacturas} fac.",
            "—",
            FormatearMoneda(datos.Clientes.SelectMany(c => c.Facturas).Sum(f => f.MontoOriginal)),
            FormatearMoneda(datos.Clientes.SelectMany(c => c.Facturas).Sum(f => f.MontoPagado)),
            FormatearMoneda(res.TotalPorCobrar),
            $"Venc: {FormatearMoneda(res.TotalVencido)}"
        ]);

        return DocumentoReportePdf.Generar(
            "Reporte de Cuentas por Cobrar",
            empresa,
            filtros,
            indicadores,
            columnas,
            filas,
            "Detalle de facturas pendientes por cliente"
        );
    }

    private static string FormatearMoneda(decimal valor) =>
        $"₡{valor.ToString("N2", CulturaCr)}";
}