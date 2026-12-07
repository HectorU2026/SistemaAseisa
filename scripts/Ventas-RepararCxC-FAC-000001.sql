-- PREPARADO PARA REVISIÓN. NO EJECUTADO POR CODEX.
USE [ASEISA_BD];
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))<>N'JACP-DESKTOP130'
    OR DB_NAME()<>N'ASEISA_BD' OR DB_ID()<>5
    THROW 51000,'Instancia o base inesperada.',1;
IF @@TRANCOUNT<>0 THROW 51000,'Cierre otras transacciones antes de continuar.',1;
-- Ejecute primero Ventas-ActualizarConfirmacionYCobros.sql y revise su respaldo.
-- Sustituya NULL por el ID real de un actor empresarial vigente y autorizado.
DECLARE @id_usuario INT=NULL;
IF @id_usuario IS NULL THROW 51000,'Indique un administrador o contador vigente de la empresa 1 para auditar la reparación.',1;
IF OBJECT_ID('dbo.AsegurarCuentaPorCobrarFactura','P') IS NULL
    THROW 51000,'Instale primero el procedimiento de aseguramiento de CxC.',1;
BEGIN TRY
 BEGIN TRANSACTION;
 -- Nunca reemitir, regenerar XML, repetir el asiento o volver a facturar.
 IF NOT EXISTS(SELECT 1 FROM dbo.FACTURA f WITH(UPDLOCK,HOLDLOCK)
     JOIN dbo.ESTADO_FACTURA e ON e.id_estado_factura=f.id_estado_factura
     JOIN dbo.VENTAS v ON v.id_venta=f.id_venta AND v.id_empresa=f.id_empresa
     WHERE f.id_factura=1 AND f.id_empresa=1 AND f.id_venta=1 AND f.numero_factura='FAC-000001'
       AND e.nombre_estado='Emitida' AND f.total=33900.00 AND f.saldo_pendiente=33900.00
       AND v.id_cliente=2 AND v.condicion_venta COLLATE Latin1_General_CI_AI IN ('Credito','02')
       AND f.fecha_emision='2026-12-04T14:23:25' AND f.fecha_vencimiento='2027-01-03T14:23:25')
     THROW 51000,'FAC-000001 cambió respecto al diagnóstico: detenga y revise.',1;
 DECLARE @antes INT=(SELECT COUNT(*) FROM dbo.CUENTA_POR_COBRAR WITH(UPDLOCK,HOLDLOCK) WHERE id_venta=1),@id INT;
 EXEC dbo.AsegurarCuentaPorCobrarFactura @id_factura=1,@id_empresa=1,@id_usuario=@id_usuario,@id_cuenta_cobrar=@id OUTPUT;
 IF @id IS NULL THROW 51000,'No se aseguró la cuenta a crédito esperada.',1;
 COMMIT TRANSACTION;
 SELECT @id IdCuentaCobrar,CASE WHEN @antes=0 THEN 'Creada' ELSE 'Ya existía y coincide' END Resultado;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;
