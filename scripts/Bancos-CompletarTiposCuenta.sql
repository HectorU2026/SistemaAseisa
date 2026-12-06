-- PREPARADO. NO EJECUTADO. Revise y respalde antes de aplicar personalmente.
USE [ASEISA_BD];
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))<>N'JACP-DESKTOP130' OR DB_NAME()<>N'ASEISA_BD' OR DB_ID()<>5
 THROW 51000,'Instancia o base inesperada.',1;
IF @@TRANCOUNT<>0 THROW 51000,'Cierre otras transacciones antes de continuar.',1;
-- Catálogo bancario: conservar identificadores y no reactivar tipos existentes silenciosamente.
BEGIN TRY
 BEGIN TRANSACTION;
 DECLARE @bloqueo_tipo INT,@estado_activo_banco INT;
 SELECT @bloqueo_tipo=COUNT(*) FROM dbo.ESTADO WITH(TABLOCKX,HOLDLOCK);
 SELECT @bloqueo_tipo=COUNT(*) FROM dbo.TIPO_CUENTA WITH(TABLOCKX,HOLDLOCK);
 IF NOT EXISTS(SELECT 1 FROM dbo.ESTADO WHERE nombre_estado='Activo')
     INSERT dbo.ESTADO(nombre_estado) VALUES('Activo');
 IF (SELECT COUNT(*) FROM dbo.ESTADO WHERE nombre_estado='Activo')<>1
     THROW 51508,'El catálogo requiere un único estado Activo.',1;
 SELECT @estado_activo_banco=id_estado FROM dbo.ESTADO WHERE nombre_estado='Activo';
 IF EXISTS(SELECT nombre FROM dbo.TIPO_CUENTA WHERE nombre IN('Cuenta corriente','Cuenta de ahorros') GROUP BY nombre HAVING COUNT(*)>1)
     THROW 51508,'Hay tipos de cuenta duplicados. Revise el catálogo.',1;
 IF EXISTS(SELECT 1 FROM dbo.TIPO_CUENTA WHERE nombre IN('Cuenta corriente','Cuenta de ahorros') AND id_estado<>@estado_activo_banco)
     THROW 51508,'Un tipo de cuenta inicial está inactivo; revise antes de continuar.',1;
 INSERT dbo.TIPO_CUENTA(nombre,id_estado)
 SELECT n.nombre,@estado_activo_banco FROM(VALUES('Cuenta corriente'),('Cuenta de ahorros')) n(nombre)
 WHERE NOT EXISTS(SELECT 1 FROM dbo.TIPO_CUENTA t WHERE t.nombre=n.nombre);
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;
