
-- CUENTAS POR PAGAR
CREATE   VIEW dbo.VW_AdHoc_CuentasPorPagar AS
SELECT
    cpp.id_cuenta_pagar AS AdHocId1, CAST(0 AS int) AS AdHocId2,
    oc.id_empresa AS IdEmpresa,
    pr.nombre_razon_social AS Proveedor,
    pr.identificacion AS IdentificacionProveedor,
    oc.numero_orden AS NumeroOrden,
    cpp.fecha_emision AS FechaEmision,
    cpp.fecha_vencimiento AS FechaVencimiento,
    e.nombre_estado AS Estado,
    cpp.monto_original AS MontoOriginal,
    cpp.saldo_pendiente AS SaldoPendiente,
    CASE WHEN cpp.saldo_pendiente > 0 AND cpp.fecha_vencimiento < SYSDATETIME()
         THEN DATEDIFF(DAY, cpp.fecha_vencimiento, SYSDATETIME()) ELSE 0 END AS DiasVencido
FROM dbo.CUENTA_POR_PAGAR cpp
INNER JOIN dbo.ORDEN_COMPRA oc ON oc.id_orden_compra = cpp.id_orden_compra
INNER JOIN dbo.PROVEEDOR pr    ON pr.id_proveedor = cpp.id_proveedor AND pr.id_proveedor=oc.id_proveedor AND pr.id_empresa=oc.id_empresa
INNER JOIN dbo.ESTADO e        ON e.id_estado = cpp.id_estado;