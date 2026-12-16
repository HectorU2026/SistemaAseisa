using Abstracciones.Modelos;
using System.Globalization;

namespace Servicio;

public static class ExportadorCuentasPorCobrar
{
    private static readonly CultureInfo CulturaCr = CultureInfo.GetCultureInfo("es-CR");

    public static byte[] Pdf(ReporteCuentaPorCobrarResponse datos, ReporteCuentaPorCobrarRequest request, string empresa = "ASEISA")
    {
        var res = datos.Resumen;
        var cantidadClientes=datos.Clientes.Select(c=>c.IdCliente).Distinct().Count();
        DateTime fechaCorte = request.FechaCorte ?? res.FechaCorte;

        string clienteFiltro = "Todos los clientes";
        if (request.IdCliente.HasValue && request.IdCliente.Value > 0)
        {
            var encontrado = datos.Clientes.FirstOrDefault(c => c.IdCliente == request.IdCliente.Value);
            clienteFiltro = encontrado != null ? encontrado.NombreCliente : $"Cliente #{request.IdCliente.Value}";
        }

        var filtros = new Dictionary<string, string>
        {
            ["Referencia de vencimiento"] = fechaCorte.ToString("dd/MM/yyyy"),
            ["Cliente"] = clienteFiltro,
            ["Criterio"] = "Saldos actuales; la fecha sólo calcula vencimientos y atraso. No reconstruye saldos históricos.",
            ["Solo facturas vencidas"] = request.SoloVencidas ? "Sí" : "No",
            ["Resumen"] = $"{cantidadClientes:N0} {(cantidadClientes==1?"cliente":"clientes")} · {res.CantidadFacturas:N0} {(res.CantidadFacturas==1?"factura pendiente":"facturas pendientes")}"
        };

        var indicadores=datos.Resumen.TotalesPorMoneda.SelectMany(t=>new[]{
            new IndicadorReportePdf("Total por cobrar · "+t.Moneda,ConsolidacionCuentasPorCobrar.Importe(t.TotalPorCobrar,t.Moneda),$"{t.CantidadFacturas} {(t.CantidadFacturas==1?"factura":"facturas")}"),
            new IndicadorReportePdf("Saldo vigente · "+t.Moneda,ConsolidacionCuentasPorCobrar.Importe(t.TotalVigente,t.Moneda),"Vencimiento de referencia"),
            new IndicadorReportePdf("Total vencido · "+t.Moneda,ConsolidacionCuentasPorCobrar.Importe(t.TotalVencido,t.Moneda),"Saldo actual vencido")}).ToList();
        if (datos.Clientes.Count == 0)
        {
            var moneda = ConsolidacionCuentasPorCobrar.Moneda(res.MonedaBase);
            filtros["Moneda de referencia"] = moneda == "SIN DOCUMENTAR" ? "Sin documentar" : moneda;
            indicadores = new List<IndicadorReportePdf>
            {
                new IndicadorReportePdf("Total por cobrar", ConsolidacionCuentasPorCobrar.Importe(0, res.MonedaBase), "0 facturas pendientes"),
                new IndicadorReportePdf("Saldo vigente", ConsolidacionCuentasPorCobrar.Importe(0, res.MonedaBase), "0 clientes con saldo pendiente"),
                new IndicadorReportePdf("Total vencido", ConsolidacionCuentasPorCobrar.Importe(0, res.MonedaBase), "A la referencia seleccionada")
            };
        }

        ColumnaReportePdf[] columnas =
        [
            new("Cliente / Moneda", 1.85f, Destacar: true),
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
                    cli.NombreCliente+" · "+cli.Moneda,
                    fac.NumeroFactura,
                    $"{fac.FechaEmision:dd/MM/yyyy}\nVenc: {fac.FechaVencimiento:dd/MM/yyyy}",
                    ConsolidacionCuentasPorCobrar.Importe(fac.MontoOriginal,fac.Moneda),
                    ConsolidacionCuentasPorCobrar.Importe(fac.MontoPagado,fac.Moneda),
                    ConsolidacionCuentasPorCobrar.Importe(fac.SaldoPendiente,fac.Moneda),
                    estadoTexto
                ]);
            }

            // Fila de subtotal por cliente
            filas.Add([
                $"SUBTOTAL · {cli.NombreCliente} · {cli.Moneda}",
                $"{cli.Facturas.Count} fac.",
                "—",
                ConsolidacionCuentasPorCobrar.Importe(cli.Facturas.Sum(f => f.MontoOriginal),cli.Moneda),
                ConsolidacionCuentasPorCobrar.Importe(cli.Facturas.Sum(f => f.MontoPagado),cli.Moneda),
                ConsolidacionCuentasPorCobrar.Importe(cli.TotalAdeudado,cli.Moneda),
                cli.TotalVencido > 0m ? $"Venc: {ConsolidacionCuentasPorCobrar.Importe(cli.TotalVencido,cli.Moneda)}" : "Al día"
            ]);
        }

        if (datos.Clientes.Count == 0)
            filas.Add(["No existen cuentas por cobrar para los filtros seleccionados.", "—", "—", "—", "—", "—", "—"]);

        // No existe un total monetario general entre monedas distintas.
        foreach(var t in datos.Resumen.TotalesPorMoneda)
            filas.Add(["TOTAL · "+t.Moneda,t.CantidadFacturas+" fac.","—","—","—",ConsolidacionCuentasPorCobrar.Importe(t.TotalPorCobrar,t.Moneda),"—"]);
        return DocumentoReportePdf.Generar(
            "Reporte de Cuentas por Cobrar",
            empresa,
            filtros,
            indicadores,
            columnas,
            filas,
            "Detalle de facturas pendientes por cliente",
            modoCompacto: datos.Clientes.Count == 0
        );
    }

}