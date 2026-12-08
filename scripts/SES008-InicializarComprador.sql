-- Preparado para revisión manual; NO ejecutado por Codex.
-- Catálogo exclusivamente: nunca modifica usuarios, ROL_USUARIO ni PERMISO/ROL_PERMISO.
-- Si ya existe Comprador activo con nombre canónico, no realiza cambios.
USE [ASEISA_BD];
SET NOCOUNT ON;
DECLARE @aprobar BIT=0;
IF CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))<>N'JACP-DESKTOP130' OR DB_NAME()<>N'ASEISA_BD' OR DB_ID()<>5
 THROW 51000,'Instancia o base inesperada. Revise el destino antes de continuar.',1;
IF @@TRANCOUNT<>0 THROW 51000,'Cierre otras transacciones antes de continuar.',1;
IF COALESCE(@aprobar,0)<>1
BEGIN
 SELECT N'Sólo revisión; no se modificó el catálogo. Cambie @aprobar a 1 tras revisar el destino y respaldar.' AS Resultado;
 SELECT r.id_rol,r.nombre,e.nombre_estado FROM dbo.ROL r JOIN dbo.ESTADO e ON e.id_estado=r.id_estado
 WHERE LTRIM(RTRIM(r.nombre)) COLLATE Latin1_General_100_CI_AI='Comprador';
 RETURN;
END;
-- SES008-COMPRADOR-INICIO
-- Semilla de catálogo: no asigna permisos a usuarios ni reactiva roles existentes.
SET XACT_ABORT ON;
BEGIN TRY
 BEGIN TRANSACTION;
 DECLARE @activo_rol_comprador INT,@cantidad_rol_comprador INT,@bloqueo_rol_comprador INT;
 -- ROL no tiene unicidad por nombre: serializar comprobación e inserción del catálogo.
 SELECT @bloqueo_rol_comprador=COUNT(*) FROM dbo.ESTADO WITH(TABLOCKX,HOLDLOCK);
 SELECT @bloqueo_rol_comprador=COUNT(*) FROM dbo.ROL WITH(TABLOCKX,HOLDLOCK);
 IF (SELECT COUNT(*) FROM dbo.ESTADO WHERE LTRIM(RTRIM(nombre_estado))='Activo')<>1
  THROW 51508,'Configure un único estado Activo antes de inicializar Comprador.',1;
 SELECT @activo_rol_comprador=id_estado FROM dbo.ESTADO WHERE LTRIM(RTRIM(nombre_estado))='Activo';
 SELECT @cantidad_rol_comprador=COUNT(*) FROM dbo.ROL
 WHERE LTRIM(RTRIM(nombre)) COLLATE Latin1_General_100_CI_AI='Comprador';
 IF @cantidad_rol_comprador>1
  THROW 51508,'Hay roles Comprador duplicados; revise el catálogo sin reasignar usuarios automáticamente.',1;
 IF EXISTS(SELECT 1 FROM dbo.ROL WHERE LTRIM(RTRIM(nombre)) COLLATE Latin1_General_100_CI_AI='Comprador'
           AND (id_estado<>@activo_rol_comprador OR CONVERT(VARBINARY(100),nombre)<>CONVERT(VARBINARY(100),'Comprador')))
  THROW 51508,'El rol Comprador existente no está activo o su nombre no es canónico; revíselo expresamente.',1;
 IF @cantidad_rol_comprador=0
  INSERT dbo.ROL(nombre,id_estado) VALUES('Comprador',@activo_rol_comprador);
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;
-- SES008-COMPRADOR-FIN
