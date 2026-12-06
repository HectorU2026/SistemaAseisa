-- PREPARADO. NO EJECUTADO. No modifica cotizaciones, facturas ni movimientos.
USE [ASEISA_BD];
SET NOCOUNT ON;SET XACT_ABORT ON;
IF CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))<>N'JACP-DESKTOP130' OR DB_NAME()<>N'ASEISA_BD' OR DB_ID()<>5
 THROW 51000,'Instancia o base inesperada.',1;
IF @@TRANCOUNT<>0 THROW 51000,'Ejecute sin otra transacción abierta.',1;
BEGIN TRY
 BEGIN TRAN;
 DECLARE @n BIGINT;
 SELECT @n=COUNT_BIG(*) FROM dbo.ESTADO_COTIZACION WITH(TABLOCKX,HOLDLOCK);
 SELECT @n=COUNT_BIG(*) FROM dbo.ESTADO WITH(TABLOCKX,HOLDLOCK);
 SELECT @n=COUNT_BIG(*) FROM dbo.ESTADO_FACTURA WITH(TABLOCKX,HOLDLOCK);
 IF EXISTS(SELECT nombre_estado FROM dbo.ESTADO_COTIZACION WHERE nombre_estado IN(N'Cotización',N'Cotización Enviada',N'Orden de Venta',N'Facturado',N'Cancelada',N'Rechazada') GROUP BY nombre_estado HAVING COUNT_BIG(*)>1)
 OR EXISTS(SELECT nombre_estado FROM dbo.ESTADO WHERE nombre_estado IN('Activo','Borrador','Emitida','Pendiente','Abierto','Cerrado','Contabilizado','Cancelado') GROUP BY nombre_estado HAVING COUNT_BIG(*)>1)
 OR EXISTS(SELECT nombre_estado FROM dbo.ESTADO_FACTURA WHERE nombre_estado IN('Borrador','Emitida','Inactiva','Pagada') GROUP BY nombre_estado HAVING COUNT_BIG(*)>1)
 THROW 51000,'Hay estados requeridos duplicados. Revise sin corregirlos automáticamente.',1;
 INSERT dbo.ESTADO_COTIZACION(nombre_estado)
 SELECT n.nombre FROM(VALUES(N'Cotización'),(N'Cotización Enviada'),(N'Orden de Venta'),(N'Facturado'),(N'Cancelada'),(N'Rechazada')) n(nombre)
 WHERE NOT EXISTS(SELECT 1 FROM dbo.ESTADO_COTIZACION e WHERE e.nombre_estado=n.nombre);
 DECLARE @cotizaciones INT=@@ROWCOUNT;
 INSERT dbo.ESTADO(nombre_estado)
 SELECT n.nombre FROM(VALUES('Activo'),('Borrador'),('Emitida'),('Pendiente'),('Abierto'),('Cerrado'),('Contabilizado'),('Cancelado')) n(nombre)
 WHERE NOT EXISTS(SELECT 1 FROM dbo.ESTADO e WHERE e.nombre_estado=n.nombre);
 DECLARE @generales INT=@@ROWCOUNT;
 INSERT dbo.ESTADO_FACTURA(nombre_estado)
 SELECT n.nombre FROM(VALUES('Borrador'),('Emitida'),('Inactiva'),('Pagada')) n(nombre)
 WHERE NOT EXISTS(SELECT 1 FROM dbo.ESTADO_FACTURA e WHERE e.nombre_estado=n.nombre);
 DECLARE @facturas INT=@@ROWCOUNT;
 COMMIT;
 SELECT @cotizaciones EstadosCotizacionAgregados,@generales EstadosGeneralesAgregados,@facturas EstadosFacturaAgregados;
END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
