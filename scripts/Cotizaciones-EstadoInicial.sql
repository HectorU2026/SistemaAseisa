-- PREPARADO; NO EJECUTADO. Solo habilita el estado inicial del registro de cotizaciones.
USE [ASEISA_BD];
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))<>N'JACP-DESKTOP130'
   OR DB_NAME()<>N'ASEISA_BD' OR DB_ID()<>5
    THROW 51000,'Instancia o base inesperada.',1;
IF @@TRANCOUNT<>0
    THROW 51000,'Ejecute sin otra transacción abierta.',1;
BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @filas bigint;
    SELECT @filas=COUNT_BIG(*) FROM dbo.ESTADO_COTIZACION WITH(TABLOCKX,HOLDLOCK);
    IF (SELECT COUNT(*) FROM dbo.ESTADO_COTIZACION WHERE LTRIM(RTRIM(nombre_estado))=N'Cotización')>1
        THROW 51000,'El estado inicial está duplicado. Revise antes de continuar.',1;
    INSERT dbo.ESTADO_COTIZACION(nombre_estado)
    SELECT N'Cotización'
    WHERE NOT EXISTS(SELECT 1 FROM dbo.ESTADO_COTIZACION WHERE LTRIM(RTRIM(nombre_estado))=N'Cotización');
    DECLARE @insertados int=@@ROWCOUNT;
    COMMIT TRANSACTION;
    SELECT @insertados EstadosIncorporados;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
