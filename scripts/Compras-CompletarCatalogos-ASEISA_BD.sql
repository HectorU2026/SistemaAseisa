-- PREPARADO PARA REVISIÓN. NO EJECUTADO.
USE [ASEISA_BD];
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF CONVERT(nvarchar(128), SERVERPROPERTY('ServerName')) <> N'JACP-DESKTOP130'
   OR DB_NAME() <> N'ASEISA_BD'
   OR DB_ID() <> 5
    THROW 51000, 'Instancia o base de datos inesperada.', 1;

IF @@TRANCOUNT <> 0
    THROW 51000, 'Ejecute el script sin otra transacción abierta.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    -- Serializa ejecuciones simultáneas de este script.
    DECLARE @filas bigint;
    SELECT @filas = COUNT_BIG(*)
    FROM dbo.ESTADO WITH (TABLOCKX, HOLDLOCK);

    IF EXISTS (
        SELECT nombre_estado
        FROM dbo.ESTADO
        WHERE nombre_estado IN ('Facturada', 'Pendiente', 'Listo')
        GROUP BY nombre_estado
        HAVING COUNT_BIG(*) > 1
    )
        THROW 51000, 'Existen estados requeridos duplicados. Revise antes de continuar.', 1;

    INSERT INTO dbo.ESTADO (nombre_estado)
    SELECT n.nombre
    FROM (VALUES ('Facturada'), ('Pendiente'), ('Listo')) AS n(nombre)
    WHERE NOT EXISTS (
        SELECT 1
        FROM dbo.ESTADO AS e
        WHERE e.nombre_estado = n.nombre
    );

    DECLARE @insertados int = @@ROWCOUNT;
    COMMIT TRANSACTION;

    SELECT @insertados AS EstadosIncorporados;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
