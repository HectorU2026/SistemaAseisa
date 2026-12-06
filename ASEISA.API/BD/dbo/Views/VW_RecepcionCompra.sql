CREATE VIEW dbo.VW_RecepcionCompra AS
SELECT o.id_empresa,d.id_orden_compra,d.id_producto,CONVERT(DECIMAL(18,4),d.cantidad) solicitada,
 COALESCE(SUM(CASE WHEN e.nombre_estado='Listo' AND i.tipo_operacion='recepcion' THEN i.cantidad ELSE 0 END),0) recibida
FROM dbo.ORDEN_COMPRA o JOIN dbo.DETALLE_ORDEN_COMPRA d ON d.id_orden_compra=o.id_orden_compra
LEFT JOIN dbo.INGRESO_PRODUCTO i ON i.id_orden_compra=d.id_orden_compra AND i.id_producto=d.id_producto AND i.id_empresa=o.id_empresa
LEFT JOIN dbo.ESTADO e ON e.id_estado=i.id_estado
GROUP BY o.id_empresa,d.id_orden_compra,d.id_producto,d.cantidad;
