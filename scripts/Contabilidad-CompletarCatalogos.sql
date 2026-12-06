/* PREPARADO, NO EJECUTADO. Requiere autorización posterior.
   Solo incorpora los nombres requeridos por Script.PostDeployment.sql.
   Destino verificado: JACP-DESKTOP130 / ASEISA_BD / ID 5.
   No recrea restricciones ni modifica estados existentes. */
USE [ASEISA_BD];
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))<>N'JACP-DESKTOP130'
   OR DB_NAME()<>N'ASEISA_BD' OR DB_ID()<>5
    THROW 51000,'Destino inesperado. No se modificaron catálogos.',1;
BEGIN TRY
    BEGIN TRANSACTION;
    -- Catálogos pequeños: bloqueo exclusivo hasta COMMIT para evitar inserciones concurrentes.
    DECLARE @filas bigint;
    SELECT @filas=COUNT_BIG(*) FROM dbo.ESTADO WITH(TABLOCKX,HOLDLOCK);
    SELECT @filas=COUNT_BIG(*) FROM dbo.ESTADO_FACTURA WITH(TABLOCKX,HOLDLOCK);
    IF EXISTS(SELECT nombre_estado FROM dbo.ESTADO
              WHERE nombre_estado IN('Abierto','Cerrado','Borrador','Contabilizado','Cancelado')
              GROUP BY nombre_estado HAVING COUNT_BIG(*)>1)
       OR EXISTS(SELECT nombre_estado FROM dbo.ESTADO_FACTURA
              WHERE nombre_estado IN('Borrador','Emitida','Inactiva','Pagada')
              GROUP BY nombre_estado HAVING COUNT_BIG(*)>1)
        THROW 51000,'Hay estados requeridos duplicados. Revisar sin corregir automáticamente.',1;
    INSERT dbo.ESTADO(nombre_estado)
    SELECT n.nombre FROM(VALUES('Abierto'),('Cerrado'),('Borrador'),('Contabilizado'),('Cancelado')) n(nombre)
    WHERE NOT EXISTS(SELECT 1 FROM dbo.ESTADO e WHERE e.nombre_estado=n.nombre);
    DECLARE @estados int=@@ROWCOUNT;
    INSERT dbo.ESTADO_FACTURA(nombre_estado)
    SELECT n.nombre FROM(VALUES('Borrador'),('Emitida'),('Inactiva'),('Pagada')) n(nombre)
    WHERE NOT EXISTS(SELECT 1 FROM dbo.ESTADO_FACTURA e WHERE e.nombre_estado=n.nombre);
    DECLARE @factura int=@@ROWCOUNT;
    COMMIT TRANSACTION;
    SELECT @estados EstadosIncorporados,@factura EstadosFacturaIncorporados;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;