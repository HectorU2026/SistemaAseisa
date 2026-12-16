
-- COMPRAS
CREATE   VIEW dbo.VW_AdHoc_Compras AS
SELECT
    oc.id_orden_compra AS AdHocId1, CAST(0 AS int) AS AdHocId2,
    oc.id_empresa AS IdEmpresa,
    oc.numero_orden AS NumeroOrden,
    oc.fecha_emision AS FechaEmision,
    oc.fecha_requerida AS FechaRequerida,
    pr.nombre_razon_social AS Proveedor,
    e.nombre_estado AS Estado,
    CONCAT(u.nombre, ' ', u.primer_apellido) AS Solicitante,
    oc.termino_pago_nombre AS TerminoPago,
    oc.dias_credito AS DiasCredito,
    oc.subtotal AS Subtotal,
    oc.monto_descuento AS MontoDescuento,
    oc.impuesto AS IVA,
    oc.total AS Total,
    oc.confirmacion_llegada AS LlegadaConfirmada
FROM dbo.ORDEN_COMPRA oc
INNER JOIN dbo.PROVEEDOR pr ON pr.id_proveedor = oc.id_proveedor AND pr.id_empresa=oc.id_empresa
INNER JOIN dbo.ESTADO e     ON e.id_estado = oc.id_estado
LEFT  JOIN dbo.USUARIO u    ON u.id_usuario = oc.id_usuario_solicitante AND u.id_empresa=oc.id_empresa;