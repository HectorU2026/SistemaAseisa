-- PREPARADO, NO EJECUTADO. Revisar antes de aplicar.
-- Justificación: CXP-001/CXP-003 del Excel oficial contemplan sin pagar/Pendiente,
-- pagado/Pagada, abono realizado/Abono y Vencida; CXP-003 permite estados sin cuentas.
-- Sólo completa ESTADO. No registra pagos ni reclasifica cuentas existentes.
-- No implementa el cálculo de vencimiento ni las transiciones financieras pendientes.
USE [ASEISA_BD];
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))<>N'JACP-DESKTOP130'
 OR DB_NAME()<>N'ASEISA_BD' OR DB_ID()<>5
 THROW 51000,'Instancia o base inesperada.',1;
IF @@TRANCOUNT<>0 THROW 51000,'Cierre otras transacciones antes de continuar.',1;
DECLARE @aplicar BIT=0; -- Cambiar únicamente después de revisar y aprobar la carga del catálogo.
DECLARE @requeridos TABLE(nombre VARCHAR(100) NOT NULL PRIMARY KEY);
INSERT @requeridos VALUES('Pendiente'),('Pagada'),('Vencida'),('Abono');
SELECT r.nombre AS Estado, e.id_estado AS IdActual,
 CASE WHEN e.id_estado IS NULL THEN 'Falta en catálogo' ELSE 'Ya existe' END AS Situacion
FROM @requeridos r LEFT JOIN dbo.ESTADO e ON LTRIM(RTRIM(e.nombre_estado))=r.nombre
ORDER BY r.nombre;
IF @aplicar=0 RETURN;
BEGIN TRY
 BEGIN TRANSACTION;
 DECLARE @bloqueo INT;
 SELECT @bloqueo=COUNT(*) FROM dbo.ESTADO WITH(TABLOCKX,HOLDLOCK);
 IF EXISTS(SELECT LTRIM(RTRIM(e.nombre_estado)) FROM dbo.ESTADO e
  JOIN @requeridos r ON r.nombre=LTRIM(RTRIM(e.nombre_estado))
  GROUP BY LTRIM(RTRIM(e.nombre_estado)) HAVING COUNT(*)>1)
  THROW 51000,'Hay estados aplicables duplicados. Revise el catálogo antes de continuar.',1;
 INSERT dbo.ESTADO(nombre_estado)
 SELECT r.nombre FROM @requeridos r
 WHERE NOT EXISTS(SELECT 1 FROM dbo.ESTADO e WHERE LTRIM(RTRIM(e.nombre_estado))=r.nombre);
 COMMIT;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK;
 THROW;
END CATCH;
SELECT e.id_estado,e.nombre_estado FROM dbo.ESTADO e
JOIN @requeridos r ON r.nombre=LTRIM(RTRIM(e.nombre_estado)) ORDER BY r.nombre;
