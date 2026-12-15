
-- DETALLE FACTURAS
CREATE   VIEW dbo.VW_AdHoc_DetalleFacturas AS
SELECT
    df.id_factura AS AdHocId1, df.id_producto AS AdHocId2, df.id_factura AS AdHocFacturaId,
    f.id_empresa AS IdEmpresa,
    f.numero_factura AS NumeroFactura,
    f.fecha_emision AS FechaEmision,
    cl.nombre_razon_social AS Cliente,
    ef.nombre_estado AS Estado,
    p.codigo AS CodigoProducto,
    p.nombre AS Producto,
    p.tipo_producto AS TipoProducto,
    df.cantidad AS Cantidad,
    df.precio_unitario AS PrecioUnitario,
    df.porcentaje_descuento AS PorcentajeDescuento,
    df.porcentaje_impuesto AS PorcentajeImpuesto,
    df.subtotal AS Subtotal
FROM dbo.DETALLE_FACTURA df
INNER JOIN dbo.FACTURA f         ON f.id_factura = df.id_factura
INNER JOIN dbo.VENTAS v          ON v.id_venta = f.id_venta AND v.id_empresa=f.id_empresa
INNER JOIN dbo.CLIENTE cl        ON cl.id_cliente = v.id_cliente AND cl.id_empresa=v.id_empresa
INNER JOIN dbo.ESTADO_FACTURA ef ON ef.id_estado_factura = f.id_estado_factura
INNER JOIN dbo.PRODUCTO p        ON p.id_producto = df.id_producto AND p.id_empresa=f.id_empresa;