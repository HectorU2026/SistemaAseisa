
-- INVENTARIO
CREATE   VIEW dbo.VW_AdHoc_Inventario AS
SELECT
    ex.id_existencia AS AdHocId1, CAST(0 AS int) AS AdHocId2,
    p.id_empresa AS IdEmpresa,
    p.codigo AS CodigoProducto,
    p.nombre AS Producto,
    p.tipo_producto AS TipoProducto,
    p.unidad_medida AS UnidadMedida,
    b.nombre AS Bodega,
    ex.cantidad_disponible AS CantidadDisponible,
    ex.cantidad_reservada AS CantidadReservada,
    ex.costo_promedio AS CostoPromedio,
    ex.cantidad_disponible * ex.costo_promedio AS ValorInventario,
    ex.fecha_actualizacion AS FechaActualizacion
FROM dbo.EXISTENCIA ex
INNER JOIN dbo.PRODUCTO p ON p.id_producto = ex.id_producto
INNER JOIN dbo.BODEGA b   ON b.id_bodega = ex.id_bodega AND b.id_empresa=p.id_empresa;