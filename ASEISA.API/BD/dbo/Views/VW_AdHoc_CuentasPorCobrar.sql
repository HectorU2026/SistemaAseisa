
-- CUENTAS POR COBRAR
CREATE   VIEW dbo.VW_AdHoc_CuentasPorCobrar AS
SELECT
    cxc.id_cuenta_cobrar AS AdHocId1, CAST(0 AS int) AS AdHocId2,
    cl.id_empresa AS IdEmpresa,
    cl.nombre_razon_social AS Cliente,
    cl.identificacion AS IdentificacionCliente,
    fac.numero_factura AS NumeroFactura,
    cxc.fecha_emision AS FechaEmision,
    cxc.fecha_vencimiento AS FechaVencimiento,
    e.nombre_estado AS Estado,
    cxc.monto_original AS MontoOriginal,
    cxc.saldo_pendiente AS SaldoPendiente,
    CASE WHEN cxc.saldo_pendiente > 0 AND cxc.fecha_vencimiento < SYSDATETIME()
         THEN DATEDIFF(DAY, cxc.fecha_vencimiento, SYSDATETIME()) ELSE 0 END AS DiasVencido
FROM dbo.CUENTA_POR_COBRAR cxc
INNER JOIN dbo.VENTAS v ON v.id_venta=cxc.id_venta
INNER JOIN dbo.CLIENTE cl ON cl.id_cliente = cxc.id_cliente AND cl.id_cliente=v.id_cliente AND cl.id_empresa=v.id_empresa
INNER JOIN dbo.ESTADO e   ON e.id_estado = cxc.id_estado
OUTER APPLY (SELECT TOP (1) f.numero_factura
             FROM dbo.FACTURA f
             WHERE f.id_venta = cxc.id_venta AND f.id_empresa=v.id_empresa
             ORDER BY f.id_factura DESC) fac;