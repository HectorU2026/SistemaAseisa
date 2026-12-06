-- Preparado; no ejecutado. Sólo definiciones de lectura; sin cambios de catálogos ni cuentas.
USE [ASEISA_BD];
GO
SET XACT_ABORT ON;
IF CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))<>N'JACP-DESKTOP130' OR DB_NAME()<>N'ASEISA_BD' OR DB_ID()<>5
 THROW 51000,'Instancia o base inesperada.',1;
IF @@TRANCOUNT<>0 THROW 51000,'Cierre otras transacciones antes de continuar.',1;
BEGIN TRY
 BEGIN TRANSACTION;
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.ObtenerEstadosCuentasPorPagar
AS
BEGIN
 SET NOCOUNT ON;
 -- El catálogo ESTADO es compartido: sólo estas denominaciones pertenecen al filtro de CxP.
 SELECT id_estado AS IdEstado,LTRIM(RTRIM(nombre_estado)) AS NombreEstado
 FROM dbo.ESTADO
 WHERE LTRIM(RTRIM(nombre_estado)) IN(N''Pendiente'',N''Pagada'',N''Vencida'',N''Abono'')
 ORDER BY CASE LTRIM(RTRIM(nombre_estado)) WHEN N''Pendiente'' THEN 0 WHEN N''Pagada'' THEN 1 WHEN N''Vencida'' THEN 2 ELSE 3 END,id_estado;
END;
';
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.ObtenerCuentasPorPagar
    @id_empresa INT,
    @busqueda VARCHAR(150) = NULL,
    @id_estado INT = NULL,
    @fecha_vencimiento DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT 
        cxp.id_cuenta_pagar AS IdCuentaPagar,
        COALESCE(NULLIF(TRIM(fp.numero_factura),''''),oc.numero_orden) AS ConsecutivoFactura,
        prov.nombre_razon_social AS Proveedor,
        cxp.fecha_emision   AS FechaEmision,
        cxp.fecha_vencimiento AS FechaVencimiento,
        cxp.monto_original  AS MontoTotal,
        cxp.saldo_pendiente AS SaldoPendiente,
        e.nombre_estado     AS Estado
    FROM CUENTA_POR_PAGAR cxp
    INNER JOIN ORDEN_COMPRA oc ON oc.id_orden_compra = cxp.id_orden_compra
    INNER JOIN PROVEEDOR prov ON prov.id_proveedor = cxp.id_proveedor AND prov.id_empresa=oc.id_empresa
    INNER JOIN ESTADO e ON e.id_estado = cxp.id_estado
    LEFT JOIN dbo.FACTURA_PROVEEDOR fp ON fp.id_cuenta_pagar=cxp.id_cuenta_pagar
        AND fp.id_orden_compra=oc.id_orden_compra AND fp.id_empresa=oc.id_empresa
        AND fp.id_proveedor=prov.id_proveedor
    WHERE oc.id_empresa = @id_empresa

      AND (
          @busqueda IS NULL 
          OR fp.numero_factura LIKE ''%'' + @busqueda + ''%''
          OR oc.numero_orden LIKE ''%'' + @busqueda + ''%''
          OR prov.nombre_razon_social LIKE ''%'' + @busqueda + ''%''
      )
      
      AND (
          @id_estado IS NULL 
          OR cxp.id_estado = @id_estado
      )

      AND (
          @fecha_vencimiento IS NULL 
          OR CAST(cxp.fecha_vencimiento AS DATE) = @fecha_vencimiento
      )
    ORDER BY cxp.fecha_vencimiento ASC;
END;';
 COMMIT;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK;
 THROW;
END CATCH;
