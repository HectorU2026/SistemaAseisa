
CREATE   VIEW dbo.VW_AdHoc_Ventas
AS
SELECT
    v.id_venta AS AdHocId1, CAST(0 AS int) AS AdHocId2, v.id_venta AS AdHocVentaId,
    v.id_empresa AS id_empresa, -- <--- Necesario para el WHERE del SP
    v.numero_comprobante AS NumeroFactura,
    v.tipo_comprobante AS TipoComprobante,
    v.fecha_emision AS FechaEmision,
    c.nombre_razon_social AS Cliente,
    c.identificacion AS CedulaCliente,
    v.condicion_venta AS CondicionVenta,
    v.moneda AS Moneda,
    v.subtotal AS Subtotal,
    v.impuesto AS IVA,
    v.descuento AS Descuento,
    v.total AS Total,
    e.nombre_estado AS Estado,
    u.nombre + ' ' + u.primer_apellido AS Vendedor
FROM VENTAS v
INNER JOIN CLIENTE c ON v.id_cliente = c.id_cliente AND c.id_empresa=v.id_empresa
INNER JOIN ESTADO e ON v.id_estado = e.id_estado
INNER JOIN USUARIO u ON v.id_usuario = u.id_usuario AND u.id_empresa=v.id_empresa;
