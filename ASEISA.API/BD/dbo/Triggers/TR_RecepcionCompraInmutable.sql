CREATE TRIGGER dbo.TR_RecepcionCompraInmutable ON dbo.INGRESO_PRODUCTO AFTER UPDATE,DELETE AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM deleted WHERE id_orden_compra IS NOT NULL)
 THROW 51226,'Una recepción vinculada no puede modificarse ni eliminarse: requiere un proceso de reversión coordinado.',1;
END;
