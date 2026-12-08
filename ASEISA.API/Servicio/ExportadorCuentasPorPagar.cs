using Abstracciones.Modelos;
using System.Globalization;

namespace Servicio;

public static class ExportadorCuentasPorPagar
{
    private static readonly CultureInfo CulturaCr = CultureInfo.GetCultureInfo("es-CR");

    public static byte[] Pdf(ReporteCuentaPorPagarResponse datos, ReporteCuentaPorPagarRequest request, string empresa = "ASEISA")
    {
        var res = datos.Resumen;
        DateTime fechaCorte = request.FechaCorte ?? res.FechaCorte;

        string proveedorFiltro = "Todos los proveedores";
        if (request.IdProveedor.HasValue && request.IdProveedor.Value > 0)
        {
            var encontrado = datos.Proveedores.FirstOrDefault(p => p.IdProveedor == request.IdProveedor.Value);
            proveedorFiltro = encontrado != null ? encontrado.NombreProveedor : $"Proveedor #{request.IdProveedor.Value}";
        }

        var filtros = new Dictionary<string, string>
        {
            ["Fecha de corte"] = fechaCorte.ToString("dd/MM/yyyy"),
            ["Proveedor"] = proveedorFiltro,
            ["Solo facturas vencidas"] = request.SoloVencidas ? "Sí" : "No",
            ["Resumen"] = $"{datos.Proveedores.Count:N0} proveedores · {res.CantidadFacturas:N0} facturas pendientes"
        };

        var indicadores = new List<IndicadorReportePdf>
        {
            new(
                "Deuda Total",
                FormatearMoneda(res.TotalPorPagar),
                $"{res.CantidadFacturas:N0} facturas pendientes"
            ),
            new(
                "Por Vencer",
                FormatearMoneda(res.TotalPorVencer),
                $"Al {fechaCorte:dd/MM/yyyy}"
            ),
            new(
                "Total Vencido",
                FormatearMoneda(res.TotalVencido),
                $"{datos.Proveedores.Count(p => p.TotalVencido > 0m):N0} proveedores con saldo vencido"
            )
        };

        ColumnaReportePdf[] columnas =
        [
            new("Proveedor", 1.85f, Destacar: true),
            new("Factura", 1.05f),
            new("Emisión / Venc.", 1.2f),
            new("Monto Total", 1.15f, Monetaria: true),
            new("Pagado", 1.15f, Monetaria: true),
            new("Saldo Pendiente", 1.25f, Monetaria: true, Destacar: true),
            new("Estado", 1.05f, ColorTexto: texto =>
                texto.StartsWith("Vencida", StringComparison.OrdinalIgnoreCase) ? "#F2382F" :
                texto.Equals("Por Vencer", StringComparison.OrdinalIgnoreCase) ? "#16804b" : "#202535")
        ];

        var filas = new List<string[]>();

        foreach (var prov in datos.Proveedores)
        {
            foreach (var fac in prov.Facturas)
            {
                string estadoTexto = fac.EstadoVencimiento == "Vencida"
                    ? $"Vencida ({fac.DiasAtraso} d)"
                    : "Por Vencer";

                filas.Add([
                    prov.NombreProveedor,
                    fac.NumeroFacturaCompra,
                    $"{fac.FechaEmision:dd/MM/yyyy}\nVenc: {fac.FechaVencimiento:dd/MM/yyyy}",
                    FormatearMoneda(fac.MontoTotal),
                    FormatearMoneda(fac.PagosAplicados),
                    FormatearMoneda(fac.SaldoPendiente),
                    estadoTexto
                ]);
            }

            // Fila de subtotal por proveedor
            filas.Add([
                $"SUBTOTAL · {prov.NombreProveedor}",
                $"{prov.Facturas.Count} fac.",
                "—",
                FormatearMoneda(prov.Facturas.Sum(f => f.MontoTotal)),
                FormatearMoneda(prov.Facturas.Sum(f => f.PagosAplicados)),
                FormatearMoneda(prov.TotalAdeudado),
                prov.TotalVencido > 0m ? $"Venc: {FormatearMoneda(prov.TotalVencido)}" : "Al día"
            ]);
        }

        // Mensaje informativo cuando no existen facturas
        if (filas.Count == 0)
        {
            filas.Add([
                "No existen cuentas por pagar para los filtros seleccionados.",
        "—",
        "—",
        "—",
        "—",
        "—",
        "—"
            ]);
        }
        // Fila final de totales generales
        filas.Add([
            "TOTAL GENERAL",
            $"{res.CantidadFacturas} fac.",
            "—",
            FormatearMoneda(datos.Proveedores.SelectMany(p => p.Facturas).Sum(f => f.MontoTotal)),
            FormatearMoneda(datos.Proveedores.SelectMany(p => p.Facturas).Sum(f => f.PagosAplicados)),
            FormatearMoneda(res.TotalPorPagar),
            $"Venc: {FormatearMoneda(res.TotalVencido)}"
        ]);

        return DocumentoReportePdf.Generar(
            "Reporte de Cuentas por Pagar",
            empresa,
            filtros,
            indicadores,
            columnas,
            filas,
            "Detalle de obligaciones pendientes por proveedor",
            modoCompacto: true
        );
    }

    private static string FormatearMoneda(decimal valor) =>
        $"₡{valor.ToString("N2", CulturaCr)}";
}