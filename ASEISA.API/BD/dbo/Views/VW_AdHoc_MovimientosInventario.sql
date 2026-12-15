
-- MOVIMIENTOS INVENTARIO
CREATE   VIEW dbo.VW_AdHoc_MovimientosInventario AS
SELECT
    mi.id_movimiento_inventario AS AdHocId1, CAST(0 AS int) AS AdHocId2,
    p.id_empresa AS IdEmpresa,
    mi.fecha_movimiento AS FechaMovimiento,
    mi.tipo_movimiento AS TipoMovimiento,
    p.codigo AS CodigoProducto,
    p.nombre AS Producto,
    b.nombre AS Bodega,
    mi.cantidad AS Cantidad,
    mi.costo_unitario AS CostoUnitario,
    mi.cantidad * mi.costo_unitario AS CostoTotal,
    mi.documento_origen AS DocumentoOrigen,
    mi.observacion AS Observacion,
    CONCAT(u.nombre, ' ', u.primer_apellido) AS Usuario,
    e.nombre_estado AS Estado
FROM dbo.MOVIMIENTO_INVENTARIO mi
INNER JOIN dbo.PRODUCTO p ON p.id_producto = mi.id_producto
INNER JOIN dbo.BODEGA b   ON b.id_bodega = mi.id_bodega AND b.id_empresa=p.id_empresa
LEFT  JOIN dbo.USUARIO u  ON u.id_usuario = mi.id_usuario AND u.id_empresa=p.id_empresa
LEFT  JOIN dbo.ESTADO e   ON e.id_estado = mi.id_estado;