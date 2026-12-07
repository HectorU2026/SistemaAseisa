CREATE TRIGGER dbo.ProtegerResponsableVenta ON dbo.VENTAS AFTER UPDATE AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM inserted i JOIN deleted d ON d.id_venta=i.id_venta
 WHERE EXISTS(SELECT i.id_vendedor_responsable EXCEPT SELECT d.id_vendedor_responsable))
 THROW 51703,N'La atribución de una venta facturada es histórica y no admite modificación ordinaria.',1;
END;
