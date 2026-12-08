-- PREPARADO, NO EJECUTADO. Sólo definiciones revisadas tras el merge 10f2b79 (referencia f096cc24).
USE [ASEISA_BD];
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @aprobar BIT=0;
IF CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))<>N'JACP-DESKTOP130' OR DB_NAME()<>N'ASEISA_BD' OR DB_ID()<>5
 THROW 51000,'Instancia o base inesperada.',1;
IF @@TRANCOUNT<>0 THROW 51000,'Cierre otras transacciones.',1;
IF @aprobar<>1 BEGIN SELECT N'Revise y respalde antes de aprobar. No se modificó el esquema.' AS Resultado;RETURN;END;
BEGIN TRY
 BEGIN TRANSACTION;

 -- Fuente: ASEISA.API/BD/dbo/Stored Procedures/ObtenerCuentasPorCobrar.sql
 EXEC sys.sp_executesql N'
/* ============================================================================
   3. PROCEDIMIENTO DEL MÓDULO FINANZAS -> CUENTAS POR COBRAR
   ============================================================================ */
CREATE OR ALTER PROCEDURE [dbo].[ObtenerCuentasPorCobrar]
    @id_empresa INT,
    @id_usuario INT
AS
BEGIN
    SET NOCOUNT ON;
    EXEC dbo.ValidarActorContable @empresa=@id_empresa,@actor=@id_usuario,@administrar=1;
    DECLARE @hoy DATE=CAST(SYSDATETIME() AS DATE);


    -- No multiplicar obligaciones si hay datos históricos ambiguos; no repararlos al leer.
    IF EXISTS(SELECT 1 FROM dbo.CUENTA_POR_COBRAR x JOIN dbo.VENTAS v ON v.id_venta=x.id_venta
              WHERE v.id_empresa=@id_empresa GROUP BY x.id_venta HAVING COUNT(*)>1)
       OR EXISTS(SELECT 1 FROM dbo.FACTURA f WHERE f.id_empresa=@id_empresa
                 AND EXISTS(SELECT 1 FROM dbo.CUENTA_POR_COBRAR x WHERE x.id_venta=f.id_venta)
                 GROUP BY f.id_venta HAVING COUNT(*)>1)
       THROW 51506,''Las obligaciones requieren una revisión de integridad.'',1;

    -- 1. Insertar en bitácora la acción de consulta
    INSERT INTO dbo.BITACORA (id_usuario, id_empresa, tabla_afectada, accion)
    VALUES (@id_usuario, @id_empresa, ''CUENTA_POR_COBRAR'', ''CONSULTAR_LISTADO'');

    -- 2. Retornar el listado de cuentas por cobrar con días de atraso y estado CxC
    SELECT
        cpc.id_cuenta_cobrar AS IdCuentaCobrar,
        c.nombre_razon_social AS NombreCliente,
        f.numero_factura AS NumeroFactura,
        f.moneda AS Moneda,
        cpc.fecha_emision AS FechaEmision,
        cpc.fecha_vencimiento AS FechaVencimiento,
        cpc.monto_original AS MontoOriginal,
        cpc.saldo_pendiente AS SaldoPendiente,
        CASE
            WHEN cpc.saldo_pendiente > 0 AND CAST(cpc.fecha_vencimiento AS DATE) < @hoy THEN ''Atrasado''
            ELSE ''Al día''
        END AS EstadoMorosidad,
        CASE
            WHEN CAST(cpc.fecha_vencimiento AS DATE) < @hoy
            THEN DATEDIFF(DAY, cpc.fecha_vencimiento, SYSDATETIME())
            ELSE 0
        END AS DiasAtraso,
        CASE WHEN cpc.saldo_pendiente <= 0 THEN ''Pagada''
             WHEN CAST(cpc.fecha_vencimiento AS DATE) < @hoy THEN ''Vencida''
             WHEN cpc.saldo_pendiente < cpc.monto_original THEN ''Pagada Parcial''
             ELSE ''Pendiente'' END AS EstadoRegistro
    FROM dbo.CUENTA_POR_COBRAR cpc WITH (READCOMMITTEDLOCK)
    INNER JOIN dbo.CLIENTE c WITH (READCOMMITTEDLOCK)
        ON cpc.id_cliente = c.id_cliente
    INNER JOIN dbo.VENTAS v WITH (READCOMMITTEDLOCK)
        ON cpc.id_venta = v.id_venta
    INNER JOIN dbo.FACTURA f WITH (READCOMMITTEDLOCK)
        ON v.id_venta = f.id_venta
       AND f.id_empresa = v.id_empresa
    INNER JOIN dbo.ESTADO e WITH (READCOMMITTEDLOCK)
        ON cpc.id_estado = e.id_estado
    INNER JOIN dbo.ESTADO_FACTURA ef
        ON ef.id_estado_factura = f.id_estado_factura
    WHERE ef.nombre_estado IN (''Emitida'', ''Pagada Parcial'')
      AND cpc.id_cliente = v.id_cliente
      AND c.id_empresa = @id_empresa
      AND v.id_empresa = @id_empresa
      AND e.nombre_estado=''Activo''
      AND cpc.saldo_pendiente > 0
    ORDER BY c.nombre_razon_social ASC, cpc.fecha_vencimiento ASC;
END;';

 -- Fuente: ASEISA.API/BD/dbo/Stored Procedures/ObtenerReporteAdHoc.sql
 EXEC sys.sp_executesql N'
CREATE OR ALTER PROCEDURE dbo.ObtenerReporteAdHoc
    @columnas    NVARCHAR(MAX),
    @id_empresa  INT,
    @limite      INT = 1000,
    @col_empresa SYSNAME = ''IdEmpresa''
AS
BEGIN
    SET NOCOUNT ON;
    IF @id_empresa IS NULL OR @id_empresa<=0 THROW 50004,''Contexto empresarial no válido.'',1;
    IF @limite IS NULL OR @limite NOT BETWEEN 1 AND 10000 THROW 50002,''El límite debe estar entre 1 y 10000.'',1;
    IF @col_empresa NOT IN (''IdEmpresa'',''id_empresa'') OR @col_empresa IS NULL THROW 50004,''Columna de aislamiento no válida.'',1;

    IF @columnas IS NULL OR ISJSON(@columnas) <> 1
        THROW 50002, ''Debe enviar un JSON válido con las columnas seleccionadas.'', 1;

    CREATE TABLE #sel (
        orden INT, vista VARCHAR(100), columna VARCHAR(100),
        alias_tabla VARCHAR(10), alias_col NVARCHAR(200)
    );

    INSERT INTO #sel (orden, vista, columna)
    SELECT CAST([key] AS INT), JSON_VALUE(value, ''$.vista''), JSON_VALUE(value, ''$.columna'')
    FROM OPENJSON(@columnas);

    IF (SELECT COUNT(*) FROM #sel)>64 THROW 50002,''Seleccione como máximo 64 columnas.'',1;
    IF NOT EXISTS (SELECT 1 FROM #sel)
        THROW 50002, ''Debe seleccionar al menos una columna.'', 1;

    IF EXISTS (SELECT 1 FROM #sel s
               WHERE NOT EXISTS (SELECT 1 FROM dbo.DICCIONARIO_DATOS d
                                 WHERE d.vista = s.vista AND d.columna = s.columna))
        THROW 50001, ''Una o más columnas/vistas seleccionadas no son válidas.'', 1;

    CREATE TABLE #vistas (
        idx INT IDENTITY(1,1), vista VARCHAR(100), esquema SYSNAME, alias VARCHAR(10),
        unida BIT NOT NULL DEFAULT 0, orden_union INT NULL, condicion NVARCHAR(MAX) NULL,
        tiene_empresa BIT NULL, columna_empresa SYSNAME NULL
    );

    INSERT INTO #vistas (vista, esquema)
    SELECT s.vista, sc.name
    FROM (SELECT vista, MIN(orden) AS o FROM #sel GROUP BY vista) s
    JOIN sys.views   sv ON sv.name = s.vista
    JOIN sys.schemas sc ON sc.schema_id = sv.schema_id AND sc.name=''dbo''
    ORDER BY s.o;

    IF (SELECT COUNT(DISTINCT vista) FROM #sel) <> (SELECT COUNT(*) FROM #vistas)
        THROW 50001, ''Alguna de las vistas seleccionadas no existe en la base de datos.'', 1;

    IF EXISTS (SELECT 1 FROM #sel s JOIN #vistas v ON v.vista = s.vista
               WHERE COL_LENGTH(QUOTENAME(v.esquema) + ''.'' + QUOTENAME(v.vista), s.columna) IS NULL)
        THROW 50001, ''Alguna de las columnas seleccionadas no existe en su vista.'', 1;

    UPDATE #vistas
    SET alias = ''v'' + CAST(idx AS VARCHAR(5)),
        columna_empresa = CASE
          WHEN COL_LENGTH(QUOTENAME(esquema)+''.''+QUOTENAME(vista),''IdEmpresa'') IS NOT NULL THEN ''IdEmpresa''
          WHEN COL_LENGTH(QUOTENAME(esquema)+''.''+QUOTENAME(vista),''id_empresa'') IS NOT NULL THEN ''id_empresa'' END;
    UPDATE #vistas SET tiene_empresa=CASE WHEN columna_empresa IS NOT NULL THEN 1 ELSE 0 END;
    IF EXISTS(SELECT 1 FROM #vistas WHERE tiene_empresa=0)
        THROW 50004,''Todas las fuentes deben permitir aislamiento empresarial.'',1;

    UPDATE #vistas SET unida = 1, orden_union = 0 WHERE idx = 1;
    UPDATE s SET alias_tabla = v.alias FROM #sel s JOIN #vistas v ON v.vista = s.vista;

    UPDATE s
    SET alias_col = CASE WHEN (SELECT COUNT(*) FROM #sel s2
                               JOIN dbo.DICCIONARIO_DATOS d2 ON d2.vista = s2.vista AND d2.columna = s2.columna
                               WHERE d2.nombre_amigable = d.nombre_amigable) > 1
                         THEN d.nombre_amigable + '' ('' + RIGHT(s.vista, CHARINDEX(''_'', REVERSE(s.vista)) - 1) + '')''
                         ELSE d.nombre_amigable END
    FROM #sel s
    JOIN dbo.DICCIONARIO_DATOS d ON d.vista = s.vista AND d.columna = s.columna;

    DECLARE @n INT = 1, @ni INT, @ji INT, @cond NVARCHAR(MAX);

    WHILE EXISTS (SELECT 1 FROM #vistas WHERE unida = 0)
    BEGIN
        SET @ni = NULL; SET @ji = NULL; SET @cond = NULL;

        SELECT TOP (1) @ni = n.idx, @ji = j.idx
        FROM #vistas n
        JOIN #vistas j ON j.unida = 1
        JOIN dbo.DICCIONARIO_DATOS dn ON dn.vista = n.vista AND dn.llave IS NOT NULL
        JOIN dbo.DICCIONARIO_DATOS dj ON dj.vista = j.vista AND dj.llave = dn.llave
        WHERE n.unida = 0
        ORDER BY n.idx, j.idx;

        IF @ni IS NULL
            THROW 50003, ''Las vistas seleccionadas no tienen una relación definida entre sí.'', 1;

        SELECT @cond = STRING_AGG(
                   CAST(j.alias + ''.'' + QUOTENAME(dj.columna) + '' = '' + n.alias + ''.'' + QUOTENAME(dn.columna)
                        AS NVARCHAR(MAX)), '' AND '')
        FROM #vistas n
        JOIN #vistas j ON j.idx = @ji
        JOIN dbo.DICCIONARIO_DATOS dn ON dn.vista = n.vista AND dn.llave IS NOT NULL
        JOIN dbo.DICCIONARIO_DATOS dj ON dj.vista = j.vista AND dj.llave = dn.llave
        WHERE n.idx = @ni;

        UPDATE #vistas SET unida = 1, orden_union = @n, condicion = @cond WHERE idx = @ni;
        SET @n += 1;
    END

    DECLARE @select NVARCHAR(MAX), @from NVARCHAR(MAX), @joins NVARCHAR(MAX), @sql NVARCHAR(MAX);

    SELECT @select = STRING_AGG(
               CAST(alias_tabla + ''.'' + QUOTENAME(columna) + '' AS '' + QUOTENAME(alias_col) AS NVARCHAR(MAX)), '', '')
               WITHIN GROUP (ORDER BY orden)
    FROM #sel;

    SELECT @from = QUOTENAME(esquema) + ''.'' + QUOTENAME(vista) + '' '' + alias
    FROM #vistas WHERE orden_union = 0;

    SELECT @joins = STRING_AGG(
               CAST(''LEFT JOIN '' + QUOTENAME(esquema) + ''.'' + QUOTENAME(vista) + '' '' + alias
                    + '' ON '' + condicion
                    + CASE WHEN tiene_empresa = 1
                           THEN '' AND '' + alias + ''.'' + QUOTENAME(columna_empresa) + '' = @id_empresa''
                           ELSE '''' END AS NVARCHAR(MAX)), CHAR(10))
               WITHIN GROUP (ORDER BY orden_union)
    FROM #vistas WHERE orden_union > 0;

    DECLARE @columna_base SYSNAME=(SELECT columna_empresa FROM #vistas WHERE orden_union=0);
    SET @sql = N''SELECT TOP (@limite) '' + @select + CHAR(10)
             + N''FROM '' + @from + CHAR(10)
             + ISNULL(@joins, N'''') + CHAR(10)
             + N''WHERE v1.'' + QUOTENAME(@columna_base) + N'' = @id_empresa;'';

    EXEC sp_executesql @sql, N''@limite INT, @id_empresa INT'',
         @limite = @limite, @id_empresa = @id_empresa;
END';

 -- Fuente: ASEISA.API/BD/dbo/Stored Procedures/ObtenerReporteCuentasPorCobrar.sql
 EXEC sys.sp_executesql N'
/* ============================================================================
   4. PROCEDIMIENTO DEL REPORTE DE CUENTAS POR COBRAR (VISTA, EXCEL Y PDF)
   ============================================================================ */
CREATE OR ALTER PROCEDURE [dbo].[ObtenerReporteCuentasPorCobrar]
    @id_empresa         INT,
    @id_cliente         INT = NULL,
    @solo_vencidas      BIT = 0,
    @fecha_corte        DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @id_empresa IS NULL OR @id_empresa<=0 THROW 51501,''Contexto empresarial no válido.'',1;
    -- Saldos actuales: fecha_corte sólo es referencia de vencimiento, no saldo histórico.


    -- No multiplicar obligaciones si hay datos históricos ambiguos; no repararlos al leer.
    IF EXISTS(SELECT 1 FROM dbo.CUENTA_POR_COBRAR x JOIN dbo.VENTAS v ON v.id_venta=x.id_venta
              WHERE v.id_empresa=@id_empresa GROUP BY x.id_venta HAVING COUNT(*)>1)
       OR EXISTS(SELECT 1 FROM dbo.FACTURA f WHERE f.id_empresa=@id_empresa
                 AND EXISTS(SELECT 1 FROM dbo.CUENTA_POR_COBRAR x WHERE x.id_venta=f.id_venta)
                 GROUP BY f.id_venta HAVING COUNT(*)>1)
       THROW 51506,''Las obligaciones requieren una revisión de integridad.'',1;

    SET @fecha_corte = ISNULL(@fecha_corte, CAST(GETDATE() AS DATE));

    SELECT
        f.moneda AS Moneda,
        cl.id_cliente AS IdCliente,
        cl.nombre_razon_social AS Cliente,
        cxc.id_cuenta_cobrar AS IdCuentaCobrar,
        ISNULL(f.id_factura, 0) AS IdFactura,
        COALESCE(f.numero_factura, v.numero_comprobante, CONCAT(''VTA-'', v.id_venta)) AS NumeroFactura,
        cxc.fecha_emision AS FechaEmision,
        cxc.fecha_vencimiento AS FechaVencimiento,
        CAST(cxc.monto_original AS DECIMAL(18,2)) AS MontoOriginal,
        CAST(cxc.monto_original - cxc.saldo_pendiente AS DECIMAL(18,2)) AS MontoPagado,
        CAST(cxc.saldo_pendiente AS DECIMAL(18,2)) AS SaldoPendiente,
        CASE
            WHEN cxc.saldo_pendiente <= 0 THEN ''Pagada''
            WHEN cxc.fecha_vencimiento < @fecha_corte THEN ''Vencida''
            ELSE ''Vigente''
        END AS EstadoVencimiento,
        CASE
            WHEN cxc.fecha_vencimiento < @fecha_corte AND cxc.saldo_pendiente > 0
                THEN DATEDIFF(DAY, cxc.fecha_vencimiento, @fecha_corte)
            ELSE 0
        END AS DiasAtraso
    FROM dbo.CUENTA_POR_COBRAR cxc WITH (READCOMMITTEDLOCK)
    INNER JOIN dbo.VENTAS v WITH (READCOMMITTEDLOCK)
        ON v.id_venta = cxc.id_venta
       AND v.id_empresa = @id_empresa
    INNER JOIN dbo.CLIENTE cl WITH (READCOMMITTEDLOCK)
        ON cl.id_cliente = cxc.id_cliente
       AND cl.id_cliente = v.id_cliente
       AND cl.id_empresa = v.id_empresa
    INNER JOIN dbo.FACTURA f WITH (READCOMMITTEDLOCK)
        ON f.id_venta = v.id_venta
       AND f.id_empresa = v.id_empresa
    INNER JOIN dbo.ESTADO_FACTURA ef ON ef.id_estado_factura=f.id_estado_factura
    INNER JOIN dbo.ESTADO ec ON ec.id_estado=cxc.id_estado
    WHERE ef.nombre_estado IN (''Emitida'',''Pagada Parcial'')
      AND ec.nombre_estado=''Activo'' AND v.id_empresa = @id_empresa
      AND cxc.saldo_pendiente > 0
      AND (@id_cliente IS NULL OR cxc.id_cliente = @id_cliente)
      AND (@solo_vencidas = 0 OR cxc.fecha_vencimiento < @fecha_corte)
    ORDER BY cl.nombre_razon_social, cxc.fecha_vencimiento;
END;';

 -- Fuente: ASEISA.API/BD/dbo/Stored Procedures/SincronizarCuentasPorCobrar.sql
 EXEC sys.sp_executesql N'-- Reparación histórica EXPLÍCITA. Nunca invocar desde una consulta, reporte o exportación.
CREATE OR ALTER PROCEDURE dbo.SincronizarCuentasPorCobrar
 @id_empresa INT,
 @id_usuario INT=NULL,
 @id_factura INT=NULL,
 @aprobar BIT=0
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 EXEC dbo.ValidarActorContable @empresa=@id_empresa,@actor=@id_usuario,@administrar=1;
 IF @@TRANCOUNT<>0 THROW 51500,''Ejecute la reparación sin otra transacción.'',1;
 IF @aprobar=0
 BEGIN
  -- Previsualización sin escrituras, sin valores inferidos ni modificación de cuentas existentes.
  SELECT f.id_factura,f.numero_factura,f.id_venta,f.moneda,f.total,f.saldo_pendiente,e.nombre_estado,
         (SELECT COUNT(*) FROM dbo.CUENTA_POR_COBRAR c WHERE c.id_venta=f.id_venta) AS CuentasExistentes
  FROM dbo.FACTURA f JOIN dbo.ESTADO_FACTURA e ON e.id_estado_factura=f.id_estado_factura
  WHERE f.id_empresa=@id_empresa AND (@id_factura IS NULL OR f.id_factura=@id_factura);
  RETURN;
 END;
 IF @aprobar IS NULL OR @aprobar<>1 OR @id_factura IS NULL OR @id_factura<=0
  THROW 51502,''Indique una única factura revisada y apruebe expresamente la reparación.'',1;
 BEGIN TRY
  BEGIN TRANSACTION;
  DECLARE @cuenta INT;
  -- Reutiliza conciliación, unicidad, orden de bloqueos, crédito, fechas y reconocimiento contable.
  -- Ante abonos/ajustes o diferencias existentes falla; nunca sobrescribe saldos ni vencimientos.
  EXEC dbo.AsegurarCuentaPorCobrarFactura @id_factura=@id_factura,@id_empresa=@id_empresa,
       @id_usuario=@id_usuario,@id_cuenta_cobrar=@cuenta OUTPUT;
  IF @cuenta IS NULL THROW 51502,''La factura no requiere una cuenta por cobrar a crédito.'',1;
  COMMIT TRANSACTION;
  SELECT @cuenta AS IdCuentaCobrar;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
  THROW;
 END CATCH;
END;
';

 -- Fuente: ASEISA.API/BD/dbo/Views/VW_AdHoc_Asientos.sql
 EXEC sys.sp_executesql N'
-- ASIENTOS CONTABLES
CREATE OR ALTER VIEW dbo.VW_AdHoc_Asientos AS
SELECT
    ac.id_empresa AS IdEmpresa,
    ac.numero_asiento AS NumeroAsiento,
    ac.fecha_asiento AS FechaAsiento,
    ac.tipo_origen AS TipoOrigen,
    ac.descripcion AS DescripcionAsiento,
    es.nombre_estado AS Estado,
    cc.codigo AS CodigoCuenta,
    cc.nombre AS Cuenta,
    cc.tipo_cuenta AS TipoCuenta,
    da.descripcion AS DescripcionLinea,
    da.debe AS Debe,
    da.haber AS Haber,
    CONCAT(u.nombre, '' '', u.primer_apellido) AS Usuario
FROM dbo.DETALLE_ASIENTO da
INNER JOIN dbo.ASIENTO_CONTABLE ac ON ac.id_asiento = da.id_asiento
INNER JOIN dbo.CUENTA_CONTABLE cc  ON cc.id_cuenta_contable = da.id_cuenta_contable AND cc.id_empresa=ac.id_empresa
INNER JOIN dbo.ESTADO es           ON es.id_estado = ac.id_estado
LEFT  JOIN dbo.USUARIO u           ON u.id_usuario = ac.id_usuario AND u.id_empresa=ac.id_empresa
WHERE es.nombre_estado IN (''Contabilizado'',''Activo'',''Emitida'');
';

 -- Fuente: ASEISA.API/BD/dbo/Views/VW_AdHoc_Compras.sql
 EXEC sys.sp_executesql N'
-- COMPRAS
CREATE OR ALTER VIEW dbo.VW_AdHoc_Compras AS
SELECT
    oc.id_empresa AS IdEmpresa,
    oc.numero_orden AS NumeroOrden,
    oc.fecha_emision AS FechaEmision,
    oc.fecha_requerida AS FechaRequerida,
    pr.nombre_razon_social AS Proveedor,
    e.nombre_estado AS Estado,
    CONCAT(u.nombre, '' '', u.primer_apellido) AS Solicitante,
    oc.termino_pago_nombre AS TerminoPago,
    oc.dias_credito AS DiasCredito,
    oc.subtotal AS Subtotal,
    oc.monto_descuento AS MontoDescuento,
    oc.impuesto AS IVA,
    oc.total AS Total,
    oc.confirmacion_llegada AS LlegadaConfirmada
FROM dbo.ORDEN_COMPRA oc
INNER JOIN dbo.PROVEEDOR pr ON pr.id_proveedor = oc.id_proveedor AND pr.id_empresa=oc.id_empresa
INNER JOIN dbo.ESTADO e     ON e.id_estado = oc.id_estado
LEFT  JOIN dbo.USUARIO u    ON u.id_usuario = oc.id_usuario_solicitante AND u.id_empresa=oc.id_empresa;';

 -- Fuente: ASEISA.API/BD/dbo/Views/VW_AdHoc_CuentasPorCobrar.sql
 EXEC sys.sp_executesql N'
-- CUENTAS POR COBRAR
CREATE OR ALTER VIEW dbo.VW_AdHoc_CuentasPorCobrar AS
SELECT
    cl.id_empresa AS IdEmpresa,
    cl.nombre_razon_social AS Cliente,
    cl.identificacion AS IdentificacionCliente,
    fac.numero_factura AS NumeroFactura,
    cxc.fecha_emision AS FechaEmision,
    cxc.fecha_vencimiento AS FechaVencimiento,
    e.nombre_estado AS Estado,
    cxc.monto_original AS MontoOriginal,
    cxc.saldo_pendiente AS SaldoPendiente,
    CASE WHEN cxc.saldo_pendiente > 0 AND cxc.fecha_vencimiento < SYSDATETIME()
         THEN DATEDIFF(DAY, cxc.fecha_vencimiento, SYSDATETIME()) ELSE 0 END AS DiasVencido
FROM dbo.CUENTA_POR_COBRAR cxc
INNER JOIN dbo.VENTAS v ON v.id_venta=cxc.id_venta
INNER JOIN dbo.CLIENTE cl ON cl.id_cliente = cxc.id_cliente AND cl.id_cliente=v.id_cliente AND cl.id_empresa=v.id_empresa
INNER JOIN dbo.ESTADO e   ON e.id_estado = cxc.id_estado
OUTER APPLY (SELECT TOP (1) f.numero_factura
             FROM dbo.FACTURA f
             WHERE f.id_venta = cxc.id_venta AND f.id_empresa=v.id_empresa
             ORDER BY f.id_factura DESC) fac;';

 -- Fuente: ASEISA.API/BD/dbo/Views/VW_AdHoc_CuentasPorPagar.sql
 EXEC sys.sp_executesql N'
-- CUENTAS POR PAGAR
CREATE OR ALTER VIEW dbo.VW_AdHoc_CuentasPorPagar AS
SELECT
    oc.id_empresa AS IdEmpresa,
    pr.nombre_razon_social AS Proveedor,
    pr.identificacion AS IdentificacionProveedor,
    oc.numero_orden AS NumeroOrden,
    cpp.fecha_emision AS FechaEmision,
    cpp.fecha_vencimiento AS FechaVencimiento,
    e.nombre_estado AS Estado,
    cpp.monto_original AS MontoOriginal,
    cpp.saldo_pendiente AS SaldoPendiente,
    CASE WHEN cpp.saldo_pendiente > 0 AND cpp.fecha_vencimiento < SYSDATETIME()
         THEN DATEDIFF(DAY, cpp.fecha_vencimiento, SYSDATETIME()) ELSE 0 END AS DiasVencido
FROM dbo.CUENTA_POR_PAGAR cpp
INNER JOIN dbo.ORDEN_COMPRA oc ON oc.id_orden_compra = cpp.id_orden_compra
INNER JOIN dbo.PROVEEDOR pr    ON pr.id_proveedor = cpp.id_proveedor AND pr.id_proveedor=oc.id_proveedor AND pr.id_empresa=oc.id_empresa
INNER JOIN dbo.ESTADO e        ON e.id_estado = cpp.id_estado;';

 -- Fuente: ASEISA.API/BD/dbo/Views/VW_AdHoc_DetalleFacturas.sql
 EXEC sys.sp_executesql N'
-- DETALLE FACTURAS
CREATE OR ALTER VIEW dbo.VW_AdHoc_DetalleFacturas AS
SELECT
    f.id_empresa AS IdEmpresa,
    f.numero_factura AS NumeroFactura,
    f.fecha_emision AS FechaEmision,
    cl.nombre_razon_social AS Cliente,
    ef.nombre_estado AS Estado,
    p.codigo AS CodigoProducto,
    p.nombre AS Producto,
    p.tipo_producto AS TipoProducto,
    df.cantidad AS Cantidad,
    df.precio_unitario AS PrecioUnitario,
    df.porcentaje_descuento AS PorcentajeDescuento,
    df.porcentaje_impuesto AS PorcentajeImpuesto,
    df.subtotal AS Subtotal
FROM dbo.DETALLE_FACTURA df
INNER JOIN dbo.FACTURA f         ON f.id_factura = df.id_factura
INNER JOIN dbo.VENTAS v          ON v.id_venta = f.id_venta AND v.id_empresa=f.id_empresa
INNER JOIN dbo.CLIENTE cl        ON cl.id_cliente = v.id_cliente AND cl.id_empresa=v.id_empresa
INNER JOIN dbo.ESTADO_FACTURA ef ON ef.id_estado_factura = f.id_estado_factura
INNER JOIN dbo.PRODUCTO p        ON p.id_producto = df.id_producto AND p.id_empresa=f.id_empresa;';

 -- Fuente: ASEISA.API/BD/dbo/Views/VW_AdHoc_Facturas.sql
 EXEC sys.sp_executesql N'-- FACTURAS
CREATE OR ALTER VIEW dbo.VW_AdHoc_Facturas AS
SELECT
    f.id_empresa AS IdEmpresa,
    f.numero_factura AS NumeroFactura,
    f.fecha_emision AS FechaEmision,
    f.fecha_vencimiento AS FechaVencimiento,
    f.tipo_factura AS TipoFactura,
    v.condicion_venta AS CondicionVenta,
    f.termino_pago_nombre AS TerminoPago,
    cl.nombre_razon_social AS Cliente,
    cl.identificacion AS IdentificacionCliente,
    ef.nombre_estado AS Estado,
    CONCAT(u.nombre, '' '', u.primer_apellido) AS Usuario,
    f.moneda AS Moneda,
    f.subtotal AS Subtotal,
    f.impuesto AS IVA,
    f.descuento AS Descuento,
    f.total AS Total,
    f.saldo_pendiente AS SaldoPendiente
FROM dbo.FACTURA f
INNER JOIN dbo.VENTAS v          ON v.id_venta = f.id_venta AND v.id_empresa=f.id_empresa
INNER JOIN dbo.CLIENTE cl        ON cl.id_cliente = v.id_cliente AND cl.id_empresa=v.id_empresa
INNER JOIN dbo.ESTADO_FACTURA ef ON ef.id_estado_factura = f.id_estado_factura
LEFT  JOIN dbo.USUARIO u         ON u.id_usuario = f.id_usuario AND u.id_empresa=f.id_empresa;';

 -- Fuente: ASEISA.API/BD/dbo/Views/VW_AdHoc_Inventario.sql
 EXEC sys.sp_executesql N'
-- INVENTARIO
CREATE OR ALTER VIEW dbo.VW_AdHoc_Inventario AS
SELECT
    p.id_empresa AS IdEmpresa,
    p.codigo AS CodigoProducto,
    p.nombre AS Producto,
    p.tipo_producto AS TipoProducto,
    p.unidad_medida AS UnidadMedida,
    b.nombre AS Bodega,
    ex.cantidad_disponible AS CantidadDisponible,
    ex.cantidad_reservada AS CantidadReservada,
    ex.costo_promedio AS CostoPromedio,
    ex.cantidad_disponible * ex.costo_promedio AS ValorInventario,
    ex.fecha_actualizacion AS FechaActualizacion
FROM dbo.EXISTENCIA ex
INNER JOIN dbo.PRODUCTO p ON p.id_producto = ex.id_producto
INNER JOIN dbo.BODEGA b   ON b.id_bodega = ex.id_bodega AND b.id_empresa=p.id_empresa;';

 -- Fuente: ASEISA.API/BD/dbo/Views/VW_AdHoc_MovimientosInventario.sql
 EXEC sys.sp_executesql N'
-- MOVIMIENTOS INVENTARIO
CREATE OR ALTER VIEW dbo.VW_AdHoc_MovimientosInventario AS
SELECT
    p.id_empresa AS IdEmpresa,
    mi.fecha_movimiento AS FechaMovimiento,
    mi.tipo_movimiento AS TipoMovimiento,
    p.codigo AS CodigoProducto,
    p.nombre AS Producto,
    b.nombre AS Bodega,
    mi.cantidad AS Cantidad,
    mi.costo_unitario AS CostoUnitario,
    mi.cantidad * mi.costo_unitario AS CostoTotal,
    mi.documento_origen AS DocumentoOrigen,
    mi.observacion AS Observacion,
    CONCAT(u.nombre, '' '', u.primer_apellido) AS Usuario,
    e.nombre_estado AS Estado
FROM dbo.MOVIMIENTO_INVENTARIO mi
INNER JOIN dbo.PRODUCTO p ON p.id_producto = mi.id_producto
INNER JOIN dbo.BODEGA b   ON b.id_bodega = mi.id_bodega AND b.id_empresa=p.id_empresa
LEFT  JOIN dbo.USUARIO u  ON u.id_usuario = mi.id_usuario AND u.id_empresa=p.id_empresa
LEFT  JOIN dbo.ESTADO e   ON e.id_estado = mi.id_estado;';

 -- Fuente: ASEISA.API/BD/dbo/Views/VW_AdHoc_Ventas.sql
 EXEC sys.sp_executesql N'
CREATE OR ALTER VIEW dbo.VW_AdHoc_Ventas
AS
SELECT
    v.id_empresa AS id_empresa, -- <--- Necesario para el WHERE del SP
    v.numero_comprobante AS NumeroFactura,
    v.tipo_comprobante AS TipoComprobante,
    v.fecha_emision AS FechaEmision,
    c.nombre_razon_social AS Cliente,
    c.identificacion AS CedulaCliente,
    v.condicion_venta AS CondicionVenta,
    v.moneda AS Moneda,
    v.subtotal AS Subtotal,
    v.impuesto AS IVA,
    v.descuento AS Descuento,
    v.total AS Total,
    e.nombre_estado AS Estado,
    u.nombre + '' '' + u.primer_apellido AS Vendedor
FROM VENTAS v
INNER JOIN CLIENTE c ON v.id_cliente = c.id_cliente AND c.id_empresa=v.id_empresa
INNER JOIN ESTADO e ON v.id_estado = e.id_estado
INNER JOIN USUARIO u ON v.id_usuario = u.id_usuario AND u.id_empresa=v.id_empresa;';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;
