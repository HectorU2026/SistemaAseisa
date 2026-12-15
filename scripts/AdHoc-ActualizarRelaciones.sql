-- Preparado, NO ejecutado. Un solo lote, no requiere SQLCMD.
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @aprobar bit=0;
IF DB_NAME()<>N'ASEISA_BD' OR CONVERT(int,SERVERPROPERTY('EngineEdition'))<>5
 OR LOWER(CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))) NOT IN(N'aseisa-sql-server',N'aseisa-sql-server.database.windows.net')
 THROW 51920,'Destino inesperado. Conecte a ASEISA_BD de aseisa-sql-server en Azure SQL.',1;
IF @@TRANCOUNT<>0 THROW 51920,'Cierre otras transacciones antes de continuar.',1;
IF @aprobar<>1 BEGIN SELECT N'Revisión: aprobación desactivada; no se modifica el esquema.' AS Resultado; RETURN; END;
BEGIN TRY
 BEGIN TRANSACTION;
 IF OBJECT_ID(N'dbo.VW_AdHoc_Asientos') IS NULL THROW 51920,'Falta un objeto previo requerido.',1;
 -- Fuente: ASEISA.API/BD/dbo/Views/VW_AdHoc_Asientos.sql
 EXEC sys.sp_executesql N'
-- ASIENTOS CONTABLES
CREATE OR ALTER VIEW dbo.VW_AdHoc_Asientos AS
SELECT
    da.id_linea AS AdHocId1, CAST(0 AS int) AS AdHocId2,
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
 IF OBJECT_ID(N'dbo.VW_AdHoc_Compras') IS NULL THROW 51920,'Falta un objeto previo requerido.',1;
 -- Fuente: ASEISA.API/BD/dbo/Views/VW_AdHoc_Compras.sql
 EXEC sys.sp_executesql N'
-- COMPRAS
CREATE OR ALTER VIEW dbo.VW_AdHoc_Compras AS
SELECT
    oc.id_orden_compra AS AdHocId1, CAST(0 AS int) AS AdHocId2,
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
 IF OBJECT_ID(N'dbo.VW_AdHoc_CuentasPorCobrar') IS NULL THROW 51920,'Falta un objeto previo requerido.',1;
 -- Fuente: ASEISA.API/BD/dbo/Views/VW_AdHoc_CuentasPorCobrar.sql
 EXEC sys.sp_executesql N'
-- CUENTAS POR COBRAR
CREATE OR ALTER VIEW dbo.VW_AdHoc_CuentasPorCobrar AS
SELECT
    cxc.id_cuenta_cobrar AS AdHocId1, CAST(0 AS int) AS AdHocId2,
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
 IF OBJECT_ID(N'dbo.VW_AdHoc_CuentasPorPagar') IS NULL THROW 51920,'Falta un objeto previo requerido.',1;
 -- Fuente: ASEISA.API/BD/dbo/Views/VW_AdHoc_CuentasPorPagar.sql
 EXEC sys.sp_executesql N'
-- CUENTAS POR PAGAR
CREATE OR ALTER VIEW dbo.VW_AdHoc_CuentasPorPagar AS
SELECT
    cpp.id_cuenta_pagar AS AdHocId1, CAST(0 AS int) AS AdHocId2,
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
 IF OBJECT_ID(N'dbo.VW_AdHoc_DetalleFacturas') IS NULL THROW 51920,'Falta un objeto previo requerido.',1;
 -- Fuente: ASEISA.API/BD/dbo/Views/VW_AdHoc_DetalleFacturas.sql
 EXEC sys.sp_executesql N'
-- DETALLE FACTURAS
CREATE OR ALTER VIEW dbo.VW_AdHoc_DetalleFacturas AS
SELECT
    df.id_factura AS AdHocId1, df.id_producto AS AdHocId2, df.id_factura AS AdHocFacturaId,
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
 IF OBJECT_ID(N'dbo.VW_AdHoc_Facturas') IS NULL THROW 51920,'Falta un objeto previo requerido.',1;
 -- Fuente: ASEISA.API/BD/dbo/Views/VW_AdHoc_Facturas.sql
 EXEC sys.sp_executesql N'-- FACTURAS
CREATE OR ALTER VIEW dbo.VW_AdHoc_Facturas AS
SELECT
    f.id_factura AS AdHocId1, CAST(0 AS int) AS AdHocId2, f.id_factura AS AdHocFacturaId, f.id_venta AS AdHocVentaId,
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
 IF OBJECT_ID(N'dbo.VW_AdHoc_Inventario') IS NULL THROW 51920,'Falta un objeto previo requerido.',1;
 -- Fuente: ASEISA.API/BD/dbo/Views/VW_AdHoc_Inventario.sql
 EXEC sys.sp_executesql N'
-- INVENTARIO
CREATE OR ALTER VIEW dbo.VW_AdHoc_Inventario AS
SELECT
    ex.id_existencia AS AdHocId1, CAST(0 AS int) AS AdHocId2,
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
 IF OBJECT_ID(N'dbo.VW_AdHoc_MovimientosInventario') IS NULL THROW 51920,'Falta un objeto previo requerido.',1;
 -- Fuente: ASEISA.API/BD/dbo/Views/VW_AdHoc_MovimientosInventario.sql
 EXEC sys.sp_executesql N'
-- MOVIMIENTOS INVENTARIO
CREATE OR ALTER VIEW dbo.VW_AdHoc_MovimientosInventario AS
SELECT
    mi.id_movimiento_inventario AS AdHocId1, CAST(0 AS int) AS AdHocId2,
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
 IF OBJECT_ID(N'dbo.VW_AdHoc_Ventas') IS NULL THROW 51920,'Falta un objeto previo requerido.',1;
 -- Fuente: ASEISA.API/BD/dbo/Views/VW_AdHoc_Ventas.sql
 EXEC sys.sp_executesql N'
CREATE OR ALTER VIEW dbo.VW_AdHoc_Ventas
AS
SELECT
    v.id_venta AS AdHocId1, CAST(0 AS int) AS AdHocId2, v.id_venta AS AdHocVentaId,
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
INNER JOIN USUARIO u ON v.id_usuario = u.id_usuario AND u.id_empresa=v.id_empresa;
';
 IF OBJECT_ID(N'dbo.ObtenerDiccionarioDatos') IS NULL THROW 51920,'Falta un objeto previo requerido.',1;
 -- Fuente: ASEISA.API/BD/dbo/Stored Procedures/ObtenerDiccionarioDatos.sql
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.ObtenerDiccionarioDatos
AS
BEGIN
    SELECT
        modulo AS Modulo,
        vista AS Vista,
        columna AS Columna,
        nombre_amigable AS NombreAmigable,
        tipo_dato AS TipoDato,
        es_medida AS EsMedida
    FROM dbo.DICCIONARIO_DATOS
    WHERE columna NOT LIKE ''AdHoc%''
    ORDER BY modulo, vista, columna;
END';
 IF OBJECT_ID(N'dbo.ObtenerReporteAdHoc') IS NULL THROW 51920,'Falta un objeto previo requerido.',1;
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

    -- Relaciones explícitas: no se infieren de nombres ni de DICCIONARIO_DATOS.llave.
    DECLARE @cantidad INT=(SELECT COUNT(*) FROM #vistas);
    IF EXISTS(SELECT 1 FROM #vistas WHERE vista NOT IN
      (''VW_AdHoc_Asientos'',''VW_AdHoc_Compras'',''VW_AdHoc_CuentasPorCobrar'',''VW_AdHoc_CuentasPorPagar'',
       ''VW_AdHoc_DetalleFacturas'',''VW_AdHoc_Facturas'',''VW_AdHoc_Inventario'',''VW_AdHoc_MovimientosInventario'',''VW_AdHoc_Ventas''))
      THROW 50001,''Origen no autorizado.'',1;
    IF @cantidad>1 AND (@cantidad<>2 OR NOT EXISTS(SELECT 1 FROM #vistas WHERE vista=''VW_AdHoc_Facturas'')
       OR NOT EXISTS(SELECT 1 FROM #vistas WHERE vista IN(''VW_AdHoc_DetalleFacturas'',''VW_AdHoc_Ventas'')))
      THROW 50003,''Esta combinación no tiene una relación autorizada.'',1;
    -- Base canónica: detalle para 1:N; factura para N:1; conserva cada fila física.
    DECLARE @base VARCHAR(100)=CASE WHEN EXISTS(SELECT 1 FROM #vistas WHERE vista=''VW_AdHoc_DetalleFacturas'')
       THEN ''VW_AdHoc_DetalleFacturas'' WHEN EXISTS(SELECT 1 FROM #vistas WHERE vista=''VW_AdHoc_Facturas'')
       THEN ''VW_AdHoc_Facturas'' ELSE (SELECT TOP(1) vista FROM #vistas) END;
    UPDATE #vistas SET orden_union=CASE WHEN vista=@base THEN 0 ELSE 1 END;
    DECLARE @aliasbase VARCHAR(10)=(SELECT alias FROM #vistas WHERE vista=@base);
    UPDATE #vistas SET condicion=@aliasbase+''.''+QUOTENAME(CASE WHEN @base=''VW_AdHoc_DetalleFacturas'' THEN ''AdHocFacturaId'' ELSE ''AdHocVentaId'' END)
      +'' = ''+alias+''.''+QUOTENAME(CASE WHEN @base=''VW_AdHoc_DetalleFacturas'' THEN ''AdHocFacturaId'' ELSE ''AdHocVentaId'' END)
      WHERE orden_union=1;
    IF EXISTS(SELECT 1 FROM #sel WHERE columna LIKE ''AdHoc%'') THROW 50001,''Columna técnica no seleccionable.'',1;
    IF EXISTS(SELECT vista,columna FROM #sel GROUP BY vista,columna HAVING COUNT(*)>1)
      THROW 50002,''Columna repetida.'',1;
    IF EXISTS(SELECT alias_col FROM #sel GROUP BY alias_col HAVING COUNT(*)>1)
      THROW 50002,''Alias de salida repetido.'',1;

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
    SET @sql = N''SELECT TOP (@limite_lectura) '' + @select + CHAR(10)
             + N''FROM '' + @from + CHAR(10)
             + ISNULL(@joins, N'''') + CHAR(10)
             + N''WHERE ''+@aliasbase+''.'' + QUOTENAME(@columna_base) + N'' = @id_empresa ORDER BY ''+@aliasbase+''.[AdHocId1],''+@aliasbase+''.[AdHocId2];'';

    DECLARE @limite_lectura INT=@limite+1;
    EXEC sp_executesql @sql, N''@limite_lectura INT, @id_empresa INT'',
         @limite_lectura = @limite_lectura, @id_empresa = @id_empresa;
END';
 IF COL_LENGTH(N'dbo.VW_AdHoc_Asientos',N'AdHocId1') IS NULL OR COL_LENGTH(N'dbo.VW_AdHoc_Asientos',N'AdHocId2') IS NULL THROW 51920,'Verificación de claves técnicas fallida.',1;
 IF COL_LENGTH(N'dbo.VW_AdHoc_Compras',N'AdHocId1') IS NULL OR COL_LENGTH(N'dbo.VW_AdHoc_Compras',N'AdHocId2') IS NULL THROW 51920,'Verificación de claves técnicas fallida.',1;
 IF COL_LENGTH(N'dbo.VW_AdHoc_CuentasPorCobrar',N'AdHocId1') IS NULL OR COL_LENGTH(N'dbo.VW_AdHoc_CuentasPorCobrar',N'AdHocId2') IS NULL THROW 51920,'Verificación de claves técnicas fallida.',1;
 IF COL_LENGTH(N'dbo.VW_AdHoc_CuentasPorPagar',N'AdHocId1') IS NULL OR COL_LENGTH(N'dbo.VW_AdHoc_CuentasPorPagar',N'AdHocId2') IS NULL THROW 51920,'Verificación de claves técnicas fallida.',1;
 IF COL_LENGTH(N'dbo.VW_AdHoc_DetalleFacturas',N'AdHocId1') IS NULL OR COL_LENGTH(N'dbo.VW_AdHoc_DetalleFacturas',N'AdHocId2') IS NULL THROW 51920,'Verificación de claves técnicas fallida.',1;
 IF COL_LENGTH(N'dbo.VW_AdHoc_Facturas',N'AdHocId1') IS NULL OR COL_LENGTH(N'dbo.VW_AdHoc_Facturas',N'AdHocId2') IS NULL THROW 51920,'Verificación de claves técnicas fallida.',1;
 IF COL_LENGTH(N'dbo.VW_AdHoc_Inventario',N'AdHocId1') IS NULL OR COL_LENGTH(N'dbo.VW_AdHoc_Inventario',N'AdHocId2') IS NULL THROW 51920,'Verificación de claves técnicas fallida.',1;
 IF COL_LENGTH(N'dbo.VW_AdHoc_MovimientosInventario',N'AdHocId1') IS NULL OR COL_LENGTH(N'dbo.VW_AdHoc_MovimientosInventario',N'AdHocId2') IS NULL THROW 51920,'Verificación de claves técnicas fallida.',1;
 IF COL_LENGTH(N'dbo.VW_AdHoc_Ventas',N'AdHocId1') IS NULL OR COL_LENGTH(N'dbo.VW_AdHoc_Ventas',N'AdHocId2') IS NULL THROW 51920,'Verificación de claves técnicas fallida.',1;
 COMMIT TRANSACTION;
 SELECT N'Actualización de definiciones completada; sin cambios de datos comerciales.' AS Resultado;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;
