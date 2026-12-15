-- FACTURAS
CREATE   VIEW dbo.VW_AdHoc_Facturas AS
SELECT
    f.id_factura AS AdHocId1, CAST(0 AS int) AS AdHocId2, f.id_factura AS AdHocFacturaId, f.id_venta AS AdHocVentaId,
    f.id_empresa AS IdEmpresa,
    f.numero_factura AS NumeroFactura,
    f.fecha_emision AS FechaEmision,
    f.fecha_vencimiento AS FechaVencimiento,
    f.tipo_factura AS TipoFactura,
    v.condicion_venta AS CondicionVenta,
    f.termino_pago_nombre AS TerminoPago,
    cl.nombre_razon_social AS Cliente,
    cl.identificacion AS IdentificacionCliente,
    ef.nombre_estado AS Estado,
    CONCAT(u.nombre, ' ', u.primer_apellido) AS Usuario,
    f.moneda AS Moneda,
    f.subtotal AS Subtotal,
    f.impuesto AS IVA,
    f.descuento AS Descuento,
    f.total AS Total,
    f.saldo_pendiente AS SaldoPendiente
FROM dbo.FACTURA f
INNER JOIN dbo.VENTAS v          ON v.id_venta = f.id_venta AND v.id_empresa=f.id_empresa
INNER JOIN dbo.CLIENTE cl        ON cl.id_cliente = v.id_cliente AND cl.id_empresa=v.id_empresa
INNER JOIN dbo.ESTADO_FACTURA ef ON ef.id_estado_factura = f.id_estado_factura
LEFT  JOIN dbo.USUARIO u         ON u.id_usuario = f.id_usuario AND u.id_empresa=f.id_empresa;