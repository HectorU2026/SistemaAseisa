-- PREPARADO. NO EJECUTADO. Panel y bitácora; no modifica tablas ni datos.
USE [ASEISA_BD];
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @aprobar BIT=0;
IF CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))<>N'JACP-DESKTOP130' OR DB_NAME()<>N'ASEISA_BD' OR DB_ID()<>5
 THROW 52000,N'Instancia o base inesperada.',1;
IF @@TRANCOUNT<>0 THROW 52000,N'Cierre otras transacciones antes de continuar.',1;
IF ISNULL(@aprobar,0)<>1 BEGIN PRINT N'Revisión solamente. Revise los tres objetos antes de cambiar @aprobar a 1.';RETURN;END;
BEGIN TRY
 BEGIN TRANSACTION;
 EXEC sys.sp_executesql N'CREATE OR ALTER VIEW dbo.VW_BitacoraEmpresarialSegura AS
-- Proyección pública controlada. Nunca se leen valores anterior/nuevo ni descripciones libres.
SELECT b.id_bitacora Id,b.id_empresa IdEmpresa,u.id_usuario IdUsuario,u.nombre_usuario Usuario,b.fecha_accion Fecha,
 CASE WHEN b.tabla_afectada=''ORDEN_COMPRA'' AND b.accion=''RECIBIR_PRODUCTO'' THEN N''Inventario'' ELSE m.Modulo END Modulo,CONVERT(BIT,m.Financiera) EsFinanciera,
 CONVERT(BIT,CASE WHEN m.Modulo=N''Inventario'' OR(b.tabla_afectada=''ORDEN_COMPRA'' AND b.accion=''RECIBIR_PRODUCTO'') THEN 1 ELSE 0 END) EsInventario,
 a.Operacion,a.Operacion+N'' en ''+(CASE WHEN b.tabla_afectada=''ORDEN_COMPRA'' AND b.accion=''RECIBIR_PRODUCTO'' THEN N''Inventario'' ELSE m.Modulo END) Descripcion,
 CASE WHEN b.tabla_afectada=''FACTURA'' THEN f.numero_factura
 WHEN b.tabla_afectada=''ORDEN_COMPRA'' THEN o.numero_orden
 WHEN b.tabla_afectada=''FACTURA_PROVEEDOR'' THEN fp.numero_factura
 WHEN b.tabla_afectada=''COTIZACION'' THEN c.numero_cotizacion
 WHEN b.tabla_afectada=''VENTAS'' THEN v.numero_comprobante WHEN b.tabla_afectada=''ASIENTO_CONTABLE'' THEN ac.numero_asiento WHEN b.tabla_afectada=''CUENTA_POR_PAGAR'' THEN op.numero_orden END Referencia
FROM dbo.BITACORA b
JOIN dbo.USUARIO u ON u.id_usuario=b.id_usuario AND u.id_empresa=b.id_empresa AND u.es_plataforma=0
JOIN (VALUES
 (''FACTURA'',N''Facturación'',1),(''VENTAS'',N''Ventas'',0),(''COTIZACION'',N''Ventas'',0),
 (''ORDEN_COMPRA'',N''Compras'',0),(''FACTURA_PROVEEDOR'',N''Compras'',1),
 (''CUENTA_POR_PAGAR'',N''Cuentas por pagar'',1),(''CUENTA_POR_COBRAR'',N''Cuentas por cobrar'',1),(''PAGO_CLIENTE'',N''Bancos'',1),(''PAGO_PROVEEDOR'',N''Bancos'',1),(''MOVIMIENTO_BANCARIO'',N''Bancos'',1),(''CUENTA_BANCARIA'',N''Bancos'',1),
 (''ASIENTO_CONTABLE'',N''Contabilidad'',1),(''DIARIO_CONTABLE'',N''Contabilidad'',1),(''PERIODO_CONTABLE'',N''Contabilidad'',1),(''IMPUESTO'',N''Contabilidad'',1),(''CONFIGURACION_CONTABLE'',N''Contabilidad'',1),(''CUENTA_CONTABLE'',N''Contabilidad'',1),(''DISTRIBUCION_ANALITICA'',N''Contabilidad'',1),
 (''INGRESO_PRODUCTO'',N''Inventario'',0),(''INVENTARIO_FISICO'',N''Inventario'',0),(''PRODUCTO'',N''Inventario'',0),
 (''USUARIO'',N''Usuarios'',0),(''ROL_USUARIO'',N''Usuarios'',0),(''TERMINO_PAGO'',N''Configuración'',0),(''METODO_PAGO'',N''Configuración'',0)
) m(Tabla,Modulo,Financiera) ON m.Tabla=b.tabla_afectada
JOIN (VALUES
 (''REGISTRAR_USUARIO'',N''Registro de usuario''),(''EDITAR_USUARIO'',N''Edición de usuario''),(''REGISTRAR_PAGO_FACTURA'',N''Cobro de factura''),(''CREAR_FACTURA_COMPRA_MANUAL'',N''Registro de obligación''),(''FACTURAR_COMPRA_CREDITO'',N''Facturación a crédito''),(''GENERAR_ANIO'',N''Apertura de períodos''),(''CERRAR'',N''Cierre de período''),(''REABRIR'',N''Reapertura de período''),(''HABILITAR'',N''Habilitación''),(''INHABILITAR'',N''Inhabilitación''),(''CONTABILIZAR_REVERSION'',N''Contabilización de reversión''),(''CONTABILIZAR_CORRECCION'',N''Corrección contable''),(''CORREGIR'',N''Corrección contable''),(''CANCELAR_BORRADOR'',N''Anulación de borrador''),
 (''REGISTRAR'',N''Registro''),(''CREAR'',N''Registro''),(''GUARDAR'',N''Actualización''),(''EDITAR'',N''Actualización''),(''ACTUALIZAR'',N''Actualización''),
 (''CONFIRMAR'',N''Confirmación''),(''CONFIRMAR_FACTURA'',N''Confirmación''),(''EMITIR'',N''Emisión''),(''REGISTRAR_PAGO'',N''Pago o cobro''),(''PAGAR'',N''Pago o cobro''),
 (''RECIBIR_PRODUCTO'',N''Recepción''),(''ANULAR'',N''Anulación''),(''CANCELAR'',N''Anulación''),(''CONTABILIZAR'',N''Contabilización''),(''GENERAR_BORRADOR'',N''Generación de borrador''),
 (''REVERTIR'',N''Reversión''),(''REVERSAR'',N''Reversión''),(''AJUSTAR'',N''Ajuste''),(''CAMBIAR_ESTADO'',N''Cambio de estado''),(''FACTURAR'',N''Facturación''),(''FACTURAR_MANUAL'',N''Facturación''),
 (''ACTIVAR'',N''Activación''),(''DESACTIVAR'',N''Desactivación''),(''APROBAR'',N''Aprobación''),(''RECHAZAR'',N''Rechazo''),(''AGREGAR_ROL'',N''Asignación de rol''),(''RETIRAR_ROL'',N''Retiro de rol'')
) a(Accion,Operacion) ON a.Accion=b.accion
LEFT JOIN dbo.FACTURA f ON b.tabla_afectada=''FACTURA'' AND f.id_factura=TRY_CONVERT(INT,b.registro_id) AND f.id_empresa=b.id_empresa
LEFT JOIN dbo.ORDEN_COMPRA o ON b.tabla_afectada=''ORDEN_COMPRA'' AND o.id_orden_compra=TRY_CONVERT(INT,b.registro_id) AND o.id_empresa=b.id_empresa
LEFT JOIN dbo.FACTURA_PROVEEDOR fp ON b.tabla_afectada=''FACTURA_PROVEEDOR'' AND fp.id_factura_proveedor=TRY_CONVERT(INT,b.registro_id) AND fp.id_empresa=b.id_empresa
LEFT JOIN dbo.COTIZACION c ON b.tabla_afectada=''COTIZACION'' AND c.id_cotizacion=TRY_CONVERT(INT,b.registro_id) AND c.id_empresa=b.id_empresa
LEFT JOIN dbo.VENTAS v ON b.tabla_afectada=''VENTAS'' AND v.id_venta=TRY_CONVERT(INT,b.registro_id) AND v.id_empresa=b.id_empresa
LEFT JOIN dbo.ASIENTO_CONTABLE ac ON b.tabla_afectada=''ASIENTO_CONTABLE'' AND ac.id_asiento=TRY_CONVERT(INT,b.registro_id) AND ac.id_empresa=b.id_empresa
LEFT JOIN dbo.CUENTA_POR_PAGAR cp ON b.tabla_afectada=''CUENTA_POR_PAGAR'' AND cp.id_cuenta_pagar=TRY_CONVERT(INT,b.registro_id)
LEFT JOIN dbo.ORDEN_COMPRA op ON op.id_orden_compra=cp.id_orden_compra AND op.id_empresa=b.id_empresa AND op.id_proveedor=cp.id_proveedor
WHERE b.id_empresa IS NOT NULL AND b.id_empresa_objetivo IS NULL;
';
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.ObtenerBitacoraOperaciones
 @id_empresa INT,@solo_finanzas BIT,@desde DATE,@hasta DATE,@id_usuario INT=NULL,@modulo NVARCHAR(60)=NULL,@operacion NVARCHAR(60)=NULL,@busqueda NVARCHAR(150)=NULL,
 @orden VARCHAR(20)=''fecha'',@descendente BIT=1,@pagina INT=1,@tamano_pagina INT=20
AS
BEGIN
 SET NOCOUNT ON;
 IF @id_empresa IS NULL OR NOT EXISTS(SELECT 1 FROM dbo.EMPRESA WHERE id_empresa=@id_empresa) OR @solo_finanzas IS NULL
 OR @desde IS NULL OR @hasta IS NULL OR @desde<''19000101'' OR @hasta>=''99991231'' OR @desde>@hasta
 OR @pagina IS NULL OR @pagina<1 OR @tamano_pagina IS NULL OR @tamano_pagina NOT BETWEEN 1 AND 100
 OR @orden IS NULL OR @orden NOT IN(''fecha'',''usuario'',''modulo'',''operacion'',''referencia'')
 THROW 52011,N''Revise el período y los filtros de la bitácora.'',1;
 SET @modulo=NULLIF(LTRIM(RTRIM(@modulo)),N'''');SET @operacion=NULLIF(LTRIM(RTRIM(@operacion)),N'''');SET @busqueda=NULLIF(LTRIM(RTRIM(@busqueda)),N'''');
 -- Los catálogos provienen únicamente del alcance autorizado, incluso cuando el período no tiene filas.
 SELECT DISTINCT IdUsuario,Usuario Nombre INTO #usuarios FROM dbo.VW_BitacoraEmpresarialSegura WHERE IdEmpresa=@id_empresa AND(@solo_finanzas=0 OR EsFinanciera=1);
 SELECT DISTINCT Modulo INTO #modulos FROM dbo.VW_BitacoraEmpresarialSegura WHERE IdEmpresa=@id_empresa AND(@solo_finanzas=0 OR EsFinanciera=1);
 SELECT DISTINCT Operacion INTO #operaciones FROM dbo.VW_BitacoraEmpresarialSegura WHERE IdEmpresa=@id_empresa AND(@solo_finanzas=0 OR EsFinanciera=1);
 IF(@id_usuario IS NOT NULL AND NOT EXISTS(SELECT 1 FROM #usuarios WHERE IdUsuario=@id_usuario))
 OR(@modulo IS NOT NULL AND NOT EXISTS(SELECT 1 FROM #modulos WHERE Modulo=@modulo))
 OR(@operacion IS NOT NULL AND NOT EXISTS(SELECT 1 FROM #operaciones WHERE Operacion=@operacion))
 THROW 52011,N''Seleccione filtros disponibles para su ámbito autorizado.'',1;
 SELECT COALESCE(NULLIF(razon_social,''''),nombre_comercial) Empresa FROM dbo.EMPRESA WHERE id_empresa=@id_empresa;
 SELECT * FROM #usuarios ORDER BY Nombre,IdUsuario;SELECT Modulo FROM #modulos ORDER BY Modulo;SELECT Operacion FROM #operaciones ORDER BY Operacion;
 SELECT Id,Fecha,Usuario,Modulo,Operacion,Descripcion,Referencia,
 ROW_NUMBER() OVER(ORDER BY
 CASE WHEN @orden=''fecha'' AND @descendente=0 THEN Fecha END ASC,CASE WHEN @orden=''fecha'' AND @descendente=1 THEN Fecha END DESC,
 CASE WHEN @orden=''usuario'' AND @descendente=0 THEN Usuario END ASC,CASE WHEN @orden=''usuario'' AND @descendente=1 THEN Usuario END DESC,
 CASE WHEN @orden=''modulo'' AND @descendente=0 THEN Modulo END ASC,CASE WHEN @orden=''modulo'' AND @descendente=1 THEN Modulo END DESC,
 CASE WHEN @orden=''operacion'' AND @descendente=0 THEN Operacion END ASC,CASE WHEN @orden=''operacion'' AND @descendente=1 THEN Operacion END DESC,
 CASE WHEN @orden=''referencia'' AND @descendente=0 THEN Referencia END ASC,CASE WHEN @orden=''referencia'' AND @descendente=1 THEN Referencia END DESC,Id DESC) Fila
 INTO #filtradas FROM dbo.VW_BitacoraEmpresarialSegura
 WHERE IdEmpresa=@id_empresa AND(@solo_finanzas=0 OR EsFinanciera=1)
 AND Fecha>=@desde AND Fecha<DATEADD(DAY,1,@hasta)
 AND(@id_usuario IS NULL OR IdUsuario=@id_usuario) AND(@modulo IS NULL OR Modulo=@modulo) AND(@operacion IS NULL OR Operacion=@operacion)
 AND(@busqueda IS NULL OR CHARINDEX(@busqueda,Usuario)>0 OR CHARINDEX(@busqueda,Modulo)>0 OR CHARINDEX(@busqueda,Operacion)>0 OR CHARINDEX(@busqueda,Descripcion)>0 OR CHARINDEX(@busqueda,COALESCE(Referencia,N''''))>0);
 DECLARE @inicio BIGINT=(CONVERT(BIGINT,@pagina)-1)*@tamano_pagina;
 SELECT Fecha,Usuario,Modulo,Operacion,Descripcion,Referencia FROM #filtradas WHERE Fila BETWEEN @inicio+1 AND @inicio+@tamano_pagina ORDER BY Fila;
 SELECT COUNT(*) FROM #filtradas;
END;
';
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.ObtenerPanelPrincipal
 @id_empresa INT,@hoy DATE,@finanzas BIT=0,@productos BIT=0,@inventario BIT=0,@estado_inventario BIT=0,@administrador BIT=0
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.EMPRESA WHERE id_empresa=@id_empresa) OR @hoy IS NULL OR @hoy<''00010601'' OR @hoy>=''99991201''
 THROW 52001,N''Contexto del panel no válido.'',1;
 DECLARE @mes DATE=DATEFROMPARTS(YEAR(@hoy),MONTH(@hoy),1),@inicio DATE,@fin DATE,@pendientes INT=NULL,@activos INT=NULL;
 SET @inicio=DATEADD(MONTH,-5,@mes);SET @fin=DATEADD(MONTH,1,@mes);
 CREATE TABLE #ventas(Moneda NVARCHAR(20) COLLATE DATABASE_DEFAULT,Fecha DATETIME2,Total DECIMAL(18,2));
 CREATE TABLE #compras(Moneda NVARCHAR(20) COLLATE DATABASE_DEFAULT,Fecha DATETIME2,Total DECIMAL(18,2));
 IF @finanzas=1
 BEGIN
  -- Mismo grano y estados de REP-001/002/003: una fila por factura, nunca por pago o detalle.
  INSERT #ventas SELECT COALESCE(NULLIF(UPPER(LTRIM(RTRIM(f.moneda))),''''),''SIN DOCUMENTAR''),f.fecha_emision,f.total
  FROM dbo.FACTURA f JOIN dbo.VENTAS v ON v.id_venta=f.id_venta AND v.id_empresa=f.id_empresa
  JOIN dbo.CLIENTE c ON c.id_cliente=v.id_cliente AND c.id_empresa=@id_empresa
  JOIN dbo.ESTADO_FACTURA e ON e.id_estado_factura=f.id_estado_factura
  WHERE f.id_empresa=@id_empresa AND e.nombre_estado IN(N''Emitida'',N''Pagada'') AND f.fecha_emision>=@inicio AND f.fecha_emision<@fin;
  -- REP-004 filtra por fecha de emisión de la orden, no por fecha de pago o recepción.
  INSERT #compras SELECT COALESCE(NULLIF(UPPER(LTRIM(RTRIM(fp.moneda))),''''),''SIN DOCUMENTAR''),o.fecha_emision,fp.total
  FROM dbo.FACTURA_PROVEEDOR fp JOIN dbo.ORDEN_COMPRA o ON o.id_orden_compra=fp.id_orden_compra AND o.id_empresa=fp.id_empresa AND o.id_proveedor=fp.id_proveedor
  JOIN dbo.PROVEEDOR pr ON pr.id_proveedor=o.id_proveedor AND pr.id_empresa=@id_empresa JOIN dbo.ESTADO e ON e.id_estado=o.id_estado
  WHERE fp.id_empresa=@id_empresa AND e.nombre_estado COLLATE Latin1_General_CI_AI<>N''Cancelada'' AND o.fecha_emision>=@inicio AND o.fecha_emision<@fin;
  -- Incluye saldos pendientes antiguos, sin limitar la antigüedad a los seis meses del gráfico.
  SELECT @pendientes=COUNT(*) FROM dbo.FACTURA f JOIN dbo.VENTAS v ON v.id_venta=f.id_venta AND v.id_empresa=f.id_empresa
  JOIN dbo.CLIENTE c ON c.id_cliente=v.id_cliente AND c.id_empresa=@id_empresa JOIN dbo.ESTADO_FACTURA e ON e.id_estado_factura=f.id_estado_factura
  WHERE f.id_empresa=@id_empresa AND e.nombre_estado IN(N''Emitida'',N''Pagada'') AND f.saldo_pendiente>0;
 END;
 IF @productos=1 SELECT @activos=COUNT(*) FROM dbo.PRODUCTO p JOIN dbo.ESTADO e ON e.id_estado=p.id_estado WHERE p.id_empresa=@id_empresa AND e.nombre_estado=N''Activo'';
 SELECT COALESCE(NULLIF(razon_social,''''),nombre_comercial) Empresa,@mes MesActual,@pendientes FacturasPendientes,@activos ProductosActivos FROM dbo.EMPRESA WHERE id_empresa=@id_empresa;
 SELECT Moneda,CASE WHEN Moneda=''SIN DOCUMENTAR'' THEN NULL ELSE SUM(Total) END Total,COUNT(*) Documentos FROM #ventas WHERE Fecha>=@mes GROUP BY Moneda ORDER BY Moneda;
 SELECT Moneda,CASE WHEN Moneda=''SIN DOCUMENTAR'' THEN NULL ELSE SUM(Total) END Total,COUNT(*) Documentos FROM #compras WHERE Fecha>=@mes GROUP BY Moneda ORDER BY Moneda;
 ;WITH meses AS(SELECT DATEADD(MONTH,n,@inicio) Mes FROM(VALUES(0),(1),(2),(3),(4),(5)) v(n)),monedas AS(SELECT DISTINCT Moneda FROM #ventas)
 SELECT m.Mes,c.Moneda,CASE WHEN c.Moneda=''SIN DOCUMENTAR'' THEN NULL ELSE COALESCE(SUM(v.Total),0) END Total,COUNT(v.Fecha) Documentos
 FROM meses m CROSS JOIN monedas c LEFT JOIN #ventas v ON v.Moneda=c.Moneda AND v.Fecha>=m.Mes AND v.Fecha<DATEADD(MONTH,1,m.Mes)
 GROUP BY m.Mes,c.Moneda ORDER BY c.Moneda,m.Mes;
 SELECT TOP(5) Modulo,Operacion Accion,Referencia,Fecha FROM dbo.VW_BitacoraEmpresarialSegura
 WHERE IdEmpresa=@id_empresa AND(@administrador=1 OR(@finanzas=1 AND EsFinanciera=1) OR(@finanzas=0 AND @inventario=1 AND EsInventario=1))
 ORDER BY Fecha DESC,Id DESC;
 ;WITH meses AS(SELECT DATEADD(MONTH,n,@inicio) Mes FROM(VALUES(0),(1),(2),(3),(4),(5)) v(n)),monedas AS(SELECT DISTINCT Moneda FROM #compras)
 SELECT m.Mes,c.Moneda,CASE WHEN c.Moneda=''SIN DOCUMENTAR'' THEN NULL ELSE COALESCE(SUM(v.Total),0) END Total,COUNT(v.Fecha) Documentos
 FROM meses m CROSS JOIN monedas c LEFT JOIN #compras v ON v.Moneda=c.Moneda AND v.Fecha>=m.Mes AND v.Fecha<DATEADD(MONTH,1,m.Mes)
 GROUP BY m.Mes,c.Moneda ORDER BY c.Moneda,m.Mes;
 -- Categorías excluyentes por saldo; sólo facturas vigentes emitidas este mes.
 SELECT COALESCE(SUM(CASE WHEN f.saldo_pendiente=0 THEN 1 ELSE 0 END),0) Pagadas,
 COALESCE(SUM(CASE WHEN f.saldo_pendiente>0 THEN 1 ELSE 0 END),0) Pendientes,
 COALESCE(SUM(CASE WHEN f.saldo_pendiente<0 THEN 1 ELSE 0 END),0) PorRevisar
 FROM dbo.FACTURA f JOIN dbo.VENTAS v ON v.id_venta=f.id_venta AND v.id_empresa=f.id_empresa
 JOIN dbo.CLIENTE c ON c.id_cliente=v.id_cliente AND c.id_empresa=@id_empresa JOIN dbo.ESTADO_FACTURA e ON e.id_estado_factura=f.id_estado_factura
 WHERE @finanzas=1 AND f.id_empresa=@id_empresa AND e.nombre_estado IN(N''Emitida'',N''Pagada'') AND f.fecha_emision>=@mes AND f.fecha_emision<@fin;
 -- REP-005: un producto, no una fila por bodega; no se descuentan reservas otra vez.
 ;WITH productos AS(SELECT p.id_producto,p.inventariable,
 CASE WHEN EXISTS(SELECT 1 FROM dbo.EXISTENCIA x JOIN dbo.BODEGA b ON b.id_bodega=x.id_bodega AND b.id_empresa=@id_empresa WHERE x.id_producto=p.id_producto AND x.cantidad_disponible>0) THEN 1 ELSE 0 END TieneDisponible
 FROM dbo.PRODUCTO p WHERE @estado_inventario=1 AND p.id_empresa=@id_empresa)
 SELECT COALESCE(SUM(CASE WHEN inventariable=1 AND TieneDisponible=1 THEN 1 ELSE 0 END),0) ConExistencias,
 COALESCE(SUM(CASE WHEN inventariable=1 AND TieneDisponible=0 THEN 1 ELSE 0 END),0) SinExistencias,
 COALESCE(SUM(CASE WHEN inventariable=0 THEN 1 ELSE 0 END),0) NoInventariables FROM productos;

END;
';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;
