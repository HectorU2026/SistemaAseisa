CREATE TRIGGER dbo.ProtegerResponsableCotizacion ON dbo.COTIZACION AFTER UPDATE AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM inserted i JOIN deleted d ON d.id_cotizacion=i.id_cotizacion
 WHERE EXISTS(SELECT i.id_vendedor_responsable EXCEPT SELECT d.id_vendedor_responsable)
 AND EXISTS(SELECT 1 FROM dbo.VENTAS v WITH(HOLDLOCK) WHERE v.id_cotizacion=i.id_cotizacion AND v.id_empresa=i.id_empresa))
 THROW 51703,N'No se puede reasignar una cotización ya facturada.',1;
END;
