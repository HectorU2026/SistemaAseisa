-- Preparado; no ejecutado. Solo actualiza la consulta del reporte.
USE [ASEISA_BD];
GO
SET XACT_ABORT ON;
IF CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))<>N'JACP-DESKTOP130' OR DB_NAME()<>N'ASEISA_BD' OR DB_ID()<>5
 THROW 51000,'Instancia o base inesperada.',1;
IF @@TRANCOUNT<>0 THROW 51000,'Cierre otras transacciones antes de continuar.',1;
BEGIN TRY
 BEGIN TRANSACTION;
 EXEC sys.sp_executesql N'
CREATE OR ALTER PROCEDURE [dbo].[ObtenerReporteCuentasPorPagar]
    @id_empresa        INT,
    @id_proveedor      INT = NULL,
    @solo_vencidas     BIT = 0,
    @fecha_corte       DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
 
    SET @fecha_corte = ISNULL(@fecha_corte, CAST(GETDATE() AS DATE));
 
    SELECT 
    p.id_proveedor AS IdProveedor,
    p.nombre_razon_social AS Proveedor,
    cpp.id_cuenta_pagar AS IdCuentaPagar,
    COALESCE(NULLIF(TRIM(fp.numero_factura), ''''), CONCAT(N''Orden '', oc.numero_orden, N'' (sin factura documentada)'')) AS NumeroFacturaCompra,
    cpp.fecha_emision AS FechaEmision,
    cpp.fecha_vencimiento AS FechaVencimiento,
    cpp.monto_original AS MontoTotal,
    (cpp.monto_original - cpp.saldo_pendiente) AS PagosAplicados,
    cpp.saldo_pendiente AS SaldoPendiente,
    CASE 
        WHEN cpp.saldo_pendiente = 0 THEN ''Pagada''
        WHEN cpp.fecha_vencimiento < @fecha_corte THEN ''Vencida''
        ELSE ''Por Vencer''
    END AS EstadoVencimiento,
    CASE 
        WHEN cpp.fecha_vencimiento < @fecha_corte AND cpp.saldo_pendiente > 0 
        THEN DATEDIFF(DAY, cpp.fecha_vencimiento, @fecha_corte)
        ELSE 0
    END AS DiasAtraso
    FROM dbo.CUENTA_POR_PAGAR cpp
    INNER JOIN dbo.ORDEN_COMPRA oc ON oc.id_orden_compra = cpp.id_orden_compra
    INNER JOIN dbo.PROVEEDOR p ON p.id_proveedor = cpp.id_proveedor
        AND p.id_proveedor = oc.id_proveedor
        AND p.id_empresa = oc.id_empresa
    LEFT JOIN dbo.FACTURA_PROVEEDOR fp ON fp.id_cuenta_pagar = cpp.id_cuenta_pagar
        AND fp.id_orden_compra = oc.id_orden_compra
        AND fp.id_proveedor = p.id_proveedor
        AND fp.id_empresa = oc.id_empresa
    WHERE oc.id_empresa = @id_empresa
      AND cpp.saldo_pendiente > 0
      AND (@id_proveedor IS NULL OR cpp.id_proveedor = @id_proveedor)
      AND (@solo_vencidas = 0 OR cpp.fecha_vencimiento < @fecha_corte)
    ORDER BY p.nombre_razon_social, cpp.fecha_vencimiento;
 
    IF NOT EXISTS (
        SELECT 1 
        FROM dbo.CUENTA_POR_PAGAR cpp
        INNER JOIN dbo.ORDEN_COMPRA oc ON oc.id_orden_compra = cpp.id_orden_compra
        INNER JOIN dbo.PROVEEDOR p ON p.id_proveedor = cpp.id_proveedor
            AND p.id_proveedor = oc.id_proveedor
            AND p.id_empresa = oc.id_empresa
        WHERE oc.id_empresa = @id_empresa
          AND cpp.saldo_pendiente > 0
          AND (@id_proveedor IS NULL OR cpp.id_proveedor = @id_proveedor)
          AND (@solo_vencidas = 0 OR cpp.fecha_vencimiento < @fecha_corte)
    )
    BEGIN
        SELECT 
            ''No hay cuentas por pagar registradas para los filtros seleccionados'' AS Mensaje;
    END;
END;';
 COMMIT;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK;
 THROW;
END CATCH;
