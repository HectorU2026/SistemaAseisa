-- DIAGNOSTICO EXCLUSIVAMENTE DE LECTURA. NO ejecutado por Codex.
-- SSMS, conectado a ASEISA_BD de Azure. Un lote; no requiere SQLCMD.
-- No llama procedimientos, no crea tablas temporales ni modifica datos/esquema.
-- Ejecutar preferiblemente sin operaciones simultáneas: los resultsets no son una instantánea conjunta.
DECLARE @empresa INT=NULL; -- Sólo completar manualmente si FAC-000001 existe en varias empresas.
DECLARE @numero_factura VARCHAR(50)='FAC-000001',@numero_orden VARCHAR(50)='OC-0000000002';
DECLARE @factura INT,@venta INT,@cotizacion INT,@orden INT,@productos NVARCHAR(MAX),@moneda VARCHAR(10);
IF DB_NAME()<>N'ASEISA_BD' OR CONVERT(INT,SERVERPROPERTY('EngineEdition'))<>5
 OR LOWER(CONVERT(NVARCHAR(128),SERVERPROPERTY('ServerName'))) NOT IN(N'aseisa-sql-server',N'aseisa-sql-server.database.windows.net')
 THROW 51930,'Destino inesperado: conecte a ASEISA_BD de aseisa-sql-server, Azure SQL.',1;
IF @empresa IS NULL
 SELECT @empresa=MIN(f.id_empresa) FROM dbo.FACTURA f
 WHERE f.numero_factura=@numero_factura
 AND EXISTS(SELECT 1 FROM dbo.ORDEN_COMPRA o WHERE o.id_empresa=f.id_empresa AND o.numero_orden=@numero_orden)
 HAVING COUNT(DISTINCT f.id_empresa)=1;
IF @empresa IS NULL OR NOT EXISTS(SELECT 1 FROM dbo.EMPRESA WHERE id_empresa=@empresa)
 THROW 51930,'No se identifica una empresa única. Revise factura/orden y seleccione explícitamente su empresa.',1;
IF (SELECT COUNT(*) FROM dbo.FACTURA WHERE id_empresa=@empresa AND numero_factura=@numero_factura)<>1
 OR (SELECT COUNT(*) FROM dbo.ORDEN_COMPRA WHERE id_empresa=@empresa AND numero_orden=@numero_orden)<>1
 THROW 51930,'Factura u orden ausente/duplicada dentro de la empresa elegida.',1;
SELECT @factura=f.id_factura,@venta=f.id_venta,@cotizacion=v.id_cotizacion FROM dbo.FACTURA f
 JOIN dbo.VENTAS v ON v.id_venta=f.id_venta AND v.id_empresa=f.id_empresa
 WHERE f.id_empresa=@empresa AND f.numero_factura=@numero_factura;
IF @factura IS NULL THROW 51930,'Factura y venta no presentan un vínculo empresarial válido.',1;
SELECT @orden=id_orden_compra FROM dbo.ORDEN_COMPRA WHERE id_empresa=@empresa AND numero_orden=@numero_orden;
SELECT @moneda=moneda_base FROM dbo.EMPRESA WHERE id_empresa=@empresa;
SELECT @productos=STRING_AGG(CONVERT(NVARCHAR(MAX),p.id_producto),',') FROM dbo.PRODUCTO p WHERE p.id_empresa=@empresa
 AND (p.codigo IN('PROD-001','PROD-002') OR EXISTS(SELECT 1 FROM dbo.DETALLE_FACTURA d WHERE d.id_factura=@factura AND d.id_producto=p.id_producto)
 OR EXISTS(SELECT 1 FROM dbo.DETALLE_ORDEN_COMPRA d WHERE d.id_orden_compra=@orden AND d.id_producto=p.id_producto));
SELECT N'01 Contexto' Seccion,SERVERPROPERTY('ServerName') Servidor,DB_NAME() BaseDatos,SYSUTCDATETIME() LecturaUTC,
 @empresa IdEmpresa,@factura IdFactura,@venta IdVenta,@cotizacion IdCotizacion,@orden IdOrden,@moneda MonedaBaseActual;

SELECT N'02 Productos y cuentas actuales (no prueba de configuración histórica)' Seccion,
 p.id_producto,p.codigo,p.nombre,p.tipo_producto,p.inventariable,p.politica_facturacion,p.fecha_creacion,p.fecha_modificacion,
 p.costo_promedio CostoCatalogoActual,p.precio_venta,p.id_cuenta_ingreso,ci.codigo CodigoIngreso,ci.nombre CuentaIngreso,
 p.id_cuenta_gasto,cg.codigo CodigoAdquisicion,cg.nombre CuentaAdquisicion,cg.tipo_cuenta TipoCuentaAdquisicion
FROM dbo.PRODUCTO p LEFT JOIN dbo.CUENTA_CONTABLE ci ON ci.id_cuenta_contable=p.id_cuenta_ingreso AND ci.id_empresa=p.id_empresa
LEFT JOIN dbo.CUENTA_CONTABLE cg ON cg.id_cuenta_contable=p.id_cuenta_gasto AND cg.id_empresa=p.id_empresa
WHERE p.id_empresa=@empresa AND p.id_producto IN(SELECT TRY_CONVERT(INT,value) FROM STRING_SPLIT(@productos,','));
SELECT N'03 Existencias actuales por bodega' Seccion,p.id_producto,p.codigo,p.nombre,e.id_existencia,b.id_bodega,b.nombre Bodega,
 e.cantidad_disponible,e.cantidad_reservada,e.costo_promedio CostoExistenciaActual,
 e.cantidad_disponible*e.costo_promedio ValorOperativoNominal,@moneda MonedaBaseActual_NoDemuestraMonedaHistorica,
 e.fecha_actualizacion
FROM dbo.PRODUCTO p LEFT JOIN dbo.EXISTENCIA e ON e.id_producto=p.id_producto
LEFT JOIN dbo.BODEGA b ON b.id_bodega=e.id_bodega AND b.id_empresa=p.id_empresa
WHERE p.id_empresa=@empresa AND p.id_producto IN(SELECT TRY_CONVERT(INT,value) FROM STRING_SPLIT(@productos,','))
ORDER BY p.id_producto,e.id_bodega;
SELECT N'04 Movimientos brutos (cantidad ya tiene signo; no volver a negarla)' Seccion,
 m.id_movimiento_inventario,p.codigo,m.id_producto,m.id_bodega,b.id_empresa EmpresaBodega,m.tipo_movimiento,m.cantidad,
 m.costo_unitario,m.cantidad*m.costo_unitario ValorNominalMovimiento,m.fecha_movimiento,m.documento_origen,m.observacion,
 e.nombre_estado EstadoMovimiento,CASE WHEN b.id_empresa=@empresa THEN N'Bodega compatible' ELSE N'Revisar: bodega incompatible/ausente' END Ambito
FROM dbo.MOVIMIENTO_INVENTARIO m JOIN dbo.PRODUCTO p ON p.id_producto=m.id_producto
LEFT JOIN dbo.BODEGA b ON b.id_bodega=m.id_bodega LEFT JOIN dbo.ESTADO e ON e.id_estado=m.id_estado
WHERE p.id_empresa=@empresa AND p.id_producto IN(SELECT TRY_CONVERT(INT,value) FROM STRING_SPLIT(@productos,','))
ORDER BY m.fecha_movimiento,m.id_movimiento_inventario;
SELECT N'05 Conteo bruto frente a Ad-Hoc (no asume que la vista excluye salidas)' Seccion,p.codigo,
 (SELECT COUNT(*) FROM dbo.MOVIMIENTO_INVENTARIO m WHERE m.id_producto=p.id_producto) MovimientosBrutos,
 (SELECT COUNT(*) FROM dbo.VW_AdHoc_MovimientosInventario v WHERE v.IdEmpresa=@empresa AND v.CodigoProducto=p.codigo) FilasAdHocPorCodigo,
 N'La vista une producto/bodega de la misma empresa; no filtra estado ni tipo. Códigos duplicados requieren revisar IDs.' Nota
FROM dbo.PRODUCTO p WHERE p.id_empresa=@empresa AND p.id_producto IN(SELECT TRY_CONVERT(INT,value) FROM STRING_SPLIT(@productos,','));
SELECT N'06 Documentos recepción/entrega y vínculo convencional con movimiento' Seccion,
 i.id_ingreso_producto,i.id_producto,i.id_bodega,i.tipo_operacion,i.cantidad,e.nombre_estado Estado,
 i.id_orden_compra,i.id_cotizacion,i.fecha_entrega,i.fecha_creacion,i.clave_operacion,
 m.id_movimiento_inventario,m.cantidad CantidadMovimiento,m.costo_unitario,m.fecha_movimiento,
 N'Cruce por tipo+documento_origen+producto+bodega; no es una FK de movimiento a documento.' Nota
FROM dbo.INGRESO_PRODUCTO i LEFT JOIN dbo.ESTADO e ON e.id_estado=i.id_estado
LEFT JOIN dbo.MOVIMIENTO_INVENTARIO m ON m.documento_origen=CONVERT(VARCHAR(100),i.id_ingreso_producto)
 AND m.tipo_movimiento=i.tipo_operacion AND m.id_producto=i.id_producto AND m.id_bodega=i.id_bodega
WHERE i.id_empresa=@empresa AND i.id_producto IN(SELECT TRY_CONVERT(INT,value) FROM STRING_SPLIT(@productos,','))
ORDER BY i.fecha_creacion,i.id_ingreso_producto,m.id_movimiento_inventario;
SELECT N'07 Ajustes físicos' Seccion,f.*,p.codigo FROM dbo.INVENTARIO_FISICO f
JOIN dbo.PRODUCTO p ON p.id_producto=f.id_producto JOIN dbo.BODEGA b ON b.id_bodega=f.id_bodega AND b.id_empresa=p.id_empresa
WHERE p.id_empresa=@empresa AND p.id_producto IN(SELECT TRY_CONVERT(INT,value) FROM STRING_SPLIT(@productos,','))
ORDER BY f.fecha_ajuste,f.id_inventario_fisico;
SELECT N'08 Conciliación incompleta de cantidades (no inferir apertura)' Seccion,p.id_producto,p.codigo,e.id_bodega,
 e.cantidad_disponible,e.cantidad_reservada,mo.SumaMovimientos,
 e.cantidad_disponible-COALESCE(mo.SumaMovimientos,0) Residuo_NoEsExistenciaInicialConfirmada,
 N'El residuo puede incluir apertura, descuento directo al aceptar órdenes, reversos, cambios de bodega o movimientos faltantes.' Nota
FROM dbo.PRODUCTO p JOIN dbo.EXISTENCIA e ON e.id_producto=p.id_producto
OUTER APPLY(SELECT SUM(m.cantidad) SumaMovimientos FROM dbo.MOVIMIENTO_INVENTARIO m WHERE m.id_producto=p.id_producto AND m.id_bodega=e.id_bodega) mo
WHERE p.id_empresa=@empresa AND p.id_producto IN(SELECT TRY_CONVERT(INT,value) FROM STRING_SPLIT(@productos,','));

SELECT N'09 Orden y costos de adquisición históricos registrados' Seccion,o.numero_orden,o.fecha_emision,o.fecha_modificacion,
 es.nombre_estado EstadoOrden,o.confirmacion_llegada,o.dias_credito,d.*,p.codigo
FROM dbo.ORDEN_COMPRA o JOIN dbo.DETALLE_ORDEN_COMPRA d ON d.id_orden_compra=o.id_orden_compra
JOIN dbo.PRODUCTO p ON p.id_producto=d.id_producto AND p.id_empresa=o.id_empresa
LEFT JOIN dbo.ESTADO es ON es.id_estado=o.id_estado WHERE o.id_empresa=@empresa AND o.id_orden_compra=@orden;
SELECT N'10 Recepción verificable de compra' Seccion,r.* FROM dbo.VW_RecepcionCompra r WHERE r.id_empresa=@empresa AND r.id_orden_compra=@orden;
SELECT N'11 Factura de proveedor y obligación (sin multiplicar encabezado por líneas)' Seccion,
 f.id_factura_proveedor,f.numero_factura,f.fecha_factura,f.moneda,f.subtotal,f.impuesto,f.total,f.id_cuenta_pagar,f.id_asiento,cp.saldo_pendiente
FROM dbo.FACTURA_PROVEEDOR f LEFT JOIN dbo.CUENTA_POR_PAGAR cp ON cp.id_cuenta_pagar=f.id_cuenta_pagar
WHERE f.id_empresa=@empresa AND f.id_orden_compra=@orden;
SELECT N'12 Detalles proveedor: costo histórico de compra, no costo histórico de salida' Seccion,d.*
FROM dbo.DETALLE_FACTURA_PROVEEDOR d JOIN dbo.FACTURA_PROVEEDOR f ON f.id_factura_proveedor=d.id_factura_proveedor
WHERE f.id_empresa=@empresa AND f.id_orden_compra=@orden;

SELECT N'13 Venta/factura/cotización' Seccion,v.id_venta,v.numero_comprobante NumeroVenta,v.id_cotizacion,
 ev.nombre_estado EstadoVenta,v.id_vendedor_responsable,v.fecha_emision FechaVenta,v.moneda MonedaVenta,v.tipo_cambio CambioVenta,
 f.id_factura,f.numero_factura,ef.nombre_estado EstadoFactura,f.fecha_emision,f.moneda MonedaFactura,f.tipo_cambio CambioFactura,
 f.subtotal,f.impuesto,f.total,f.saldo_pendiente,c.id_estado_cotizacion,ec.nombre_estado EstadoCotizacion
FROM dbo.FACTURA f JOIN dbo.VENTAS v ON v.id_venta=f.id_venta AND v.id_empresa=f.id_empresa
LEFT JOIN dbo.COTIZACION c ON c.id_cotizacion=v.id_cotizacion AND c.id_empresa=v.id_empresa
LEFT JOIN dbo.ESTADO ev ON ev.id_estado=v.id_estado LEFT JOIN dbo.ESTADO_FACTURA ef ON ef.id_estado_factura=f.id_estado_factura
LEFT JOIN dbo.ESTADO_COTIZACION ec ON ec.id_estado_cotizacion=c.id_estado_cotizacion
WHERE f.id_empresa=@empresa AND f.id_factura=@factura;
SELECT N'14 Detalles de cotización: cantidades descontadas potencialmente al aceptar, no prueba del evento' Seccion,d.*
FROM dbo.DETALLE_COTIZACION d JOIN dbo.COTIZACION c ON c.id_cotizacion=d.id_cotizacion WHERE c.id_empresa=@empresa AND c.id_cotizacion=@cotizacion;
SELECT N'15 Detalles de venta (precio de venta, no costo de adquisición)' Seccion,d.* FROM dbo.DETALLE_VENTA d
JOIN dbo.VENTAS v ON v.id_venta=d.id_venta WHERE v.id_empresa=@empresa AND v.id_venta=@venta;
SELECT N'16 Detalles de factura y comparación indicativa de costo ACTUAL' Seccion,d.*,p.codigo,
 p.costo_promedio CostoCatalogoActual_NoHistorico,ca.CostoMinimoBodegaActual,ca.CostoMaximoBodegaActual,
 CASE WHEN ca.CostoMinimoBodegaActual=ca.CostoMaximoBodegaActual THEN d.cantidad*ca.CostoMinimoBodegaActual END EstimacionActual_NoCostoHistorico,
 N'No se conoce la bodega/lote histórico de salida sólo con esta comparación; no usar para un asiento de reparación.' Nota
FROM dbo.DETALLE_FACTURA d JOIN dbo.FACTURA f ON f.id_factura=d.id_factura
JOIN dbo.PRODUCTO p ON p.id_producto=d.id_producto AND p.id_empresa=f.id_empresa
OUTER APPLY(SELECT MIN(e.costo_promedio) CostoMinimoBodegaActual,MAX(e.costo_promedio) CostoMaximoBodegaActual FROM dbo.EXISTENCIA e
 JOIN dbo.BODEGA b ON b.id_bodega=e.id_bodega AND b.id_empresa=p.id_empresa WHERE e.id_producto=p.id_producto) ca
WHERE f.id_empresa=@empresa AND f.id_factura=@factura;
SELECT N'17 Entregas vinculadas a la cotización' Seccion,i.id_ingreso_producto,i.id_producto,i.cantidad,i.id_bodega,i.fecha_entrega,e.nombre_estado Estado
FROM dbo.INGRESO_PRODUCTO i LEFT JOIN dbo.ESTADO e ON e.id_estado=i.id_estado
WHERE i.id_empresa=@empresa AND i.id_cotizacion=@cotizacion AND i.tipo_operacion='entrega';
SELECT N'18 Bodegas candidatas (el TOP 1 operativo no conserva cuál se eligió)' Seccion,b.id_bodega,b.codigo,b.nombre,e.nombre_estado Estado
FROM dbo.BODEGA b LEFT JOIN dbo.ESTADO e ON e.id_estado=b.id_estado WHERE b.id_empresa=@empresa ORDER BY b.id_bodega;

SELECT N'19 Configuración actual, no histórica' Seccion,co.clave,co.id_cuenta_contable,cc.codigo,cc.nombre,cc.tipo_cuenta,
 co.id_diario,j.nombre Diario,j.tipo TipoDiario,j.activo,co.id_distribucion_analitica
FROM dbo.CONFIGURACION_CONTABLE co LEFT JOIN dbo.CUENTA_CONTABLE cc ON cc.id_cuenta_contable=co.id_cuenta_contable AND cc.id_empresa=co.id_empresa
LEFT JOIN dbo.DIARIO_CONTABLE j ON j.id_diario=co.id_diario AND j.id_empresa=co.id_empresa
WHERE co.id_empresa=@empresa ORDER BY co.clave;
SELECT N'20 Asientos vinculados por origen o convención histórica, incluidas reversiones' Seccion,
 a.id_asiento,a.numero_asiento,a.tipo_origen,a.origen_id,a.fecha_asiento,e.nombre_estado Estado,a.es_vigente,
 a.id_asiento_revertido,a.id_asiento_anterior,a.moneda_documento,a.tipo_cambio_historico,a.referencia,a.total_debe,a.total_haber,
 cc.codigo,cc.nombre,cc.tipo_cuenta,cc.naturaleza,da.id_linea,da.debe,da.haber,da.descripcion
FROM dbo.ASIENTO_CONTABLE a LEFT JOIN dbo.ESTADO e ON e.id_estado=a.id_estado
JOIN dbo.DETALLE_ASIENTO da ON da.id_asiento=a.id_asiento JOIN dbo.CUENTA_CONTABLE cc ON cc.id_cuenta_contable=da.id_cuenta_contable AND cc.id_empresa=a.id_empresa
WHERE a.id_empresa=@empresa AND
 (a.tipo_origen='Compra' AND a.origen_id=@orden OR a.tipo_origen='Factura' AND (a.origen_id=@factura OR a.numero_asiento=CONCAT('AST-FAC-',@factura))
 OR a.numero_asiento IN('COM-1','AST-FAC-1','BAN-1','BAN-2')
 OR a.id_asiento_revertido IN(SELECT x.id_asiento FROM dbo.ASIENTO_CONTABLE x WHERE x.id_empresa=@empresa AND x.numero_asiento IN('COM-1','AST-FAC-1','BAN-1','BAN-2')))
ORDER BY a.id_asiento,da.id_linea;
SELECT N'21 Catálogo de Inventarios/Costos: selección por códigos informados, no clasificación por nombre' Seccion,
 cc.id_cuenta_contable,cc.codigo,cc.nombre,cc.tipo_cuenta,cc.naturaleza,cc.id_cuenta_principal,cc.permite_movimientos
FROM dbo.CUENTA_CONTABLE cc WHERE cc.id_empresa=@empresa AND (cc.codigo IN('1.04','5.01') OR cc.codigo LIKE '1.04.%' OR cc.codigo LIKE '5.01.%');
SELECT N'22 Mayor reconocido por cuenta y moneda documentada (sin sumar monedas distintas)' Seccion,
 cc.codigo,cc.nombre,cc.tipo_cuenta,cc.naturaleza,COALESCE(a.moneda_reporte,'SIN DOCUMENTAR') Moneda,
 SUM(da.debe) Debe,SUM(da.haber) Haber,SUM(da.debe-da.haber) SaldoDeudor
FROM dbo.VW_AsientosReconocidos a JOIN dbo.DETALLE_ASIENTO da ON da.id_asiento=a.id_asiento
JOIN dbo.CUENTA_CONTABLE cc ON cc.id_cuenta_contable=da.id_cuenta_contable AND cc.id_empresa=a.id_empresa
WHERE a.id_empresa=@empresa AND (cc.codigo IN('1.04','5.01') OR cc.codigo LIKE '1.04.%' OR cc.codigo LIKE '5.01.%')
GROUP BY cc.codigo,cc.nombre,cc.tipo_cuenta,cc.naturaleza,a.moneda_reporte;
-- La diferencia nominal siguiente NO determina ajuste, contrapartida ni costo histórico.
SELECT N'23 Comparación nominal actual, no propuesta de asiento' Seccion,@moneda MonedaBaseActual,
 v.ValorOperativoActual,v.CostosNoDocumentados,lc.SaldoInventariosMonedaBase,lc.LineasOtraMonedaODesconocida,
 CASE WHEN v.CostosNoDocumentados=0 AND lc.LineasOtraMonedaODesconocida=0 THEN v.ValorOperativoActual-lc.SaldoInventariosMonedaBase END DiferenciaNominal_SujetaAConfirmarProcedenciaMonetaria,
 N'Costo operativo sin moneda histórica explícita; una diferencia nominal no autoriza registrar un ajuste. No incluye cuentas de activo con otros códigos.' Nota
FROM (SELECT CASE WHEN SUM(CASE WHEN e.costo_promedio IS NULL THEN 1 ELSE 0 END)>0 THEN NULL ELSE SUM(e.cantidad_disponible*e.costo_promedio) END ValorOperativoActual,
 SUM(CASE WHEN e.costo_promedio IS NULL THEN 1 ELSE 0 END) CostosNoDocumentados FROM dbo.EXISTENCIA e JOIN dbo.PRODUCTO p ON p.id_producto=e.id_producto
 JOIN dbo.BODEGA b ON b.id_bodega=e.id_bodega AND b.id_empresa=p.id_empresa WHERE p.id_empresa=@empresa) v
CROSS APPLY(SELECT COALESCE(SUM(CASE WHEN a.moneda_reporte=@moneda THEN da.debe-da.haber ELSE 0 END),0) SaldoInventariosMonedaBase,
 COALESCE(SUM(CASE WHEN a.moneda_reporte IS NULL OR a.moneda_reporte<>@moneda THEN 1 ELSE 0 END),0) LineasOtraMonedaODesconocida
 FROM dbo.VW_AsientosReconocidos a JOIN dbo.DETALLE_ASIENTO da ON da.id_asiento=a.id_asiento JOIN dbo.CUENTA_CONTABLE cc ON cc.id_cuenta_contable=da.id_cuenta_contable AND cc.id_empresa=a.id_empresa
 WHERE a.id_empresa=@empresa AND (cc.codigo='1.04' OR cc.codigo LIKE '1.04.%')) lc;

SELECT TOP(200) N'24 Auditoría disponible: sin cuerpos completos ni datos personales' Seccion,
 b.id_bitacora,b.fecha_accion,b.tabla_afectada,b.registro_id,b.accion,
 COALESCE(JSON_VALUE(CASE WHEN ISJSON(b.valor_nuevo)=1 THEN b.valor_nuevo ELSE '{}' END,'$.cantidad'),JSON_VALUE(CASE WHEN ISJSON(b.valor_nuevo)=1 THEN b.valor_nuevo ELSE '{}' END,'$.Cantidad')) CantidadSiFueAuditada,
 COALESCE(JSON_VALUE(CASE WHEN ISJSON(b.valor_nuevo)=1 THEN b.valor_nuevo ELSE '{}' END,'$.costo_promedio'),JSON_VALUE(CASE WHEN ISJSON(b.valor_nuevo)=1 THEN b.valor_nuevo ELSE '{}' END,'$.CostoPromedio')) CostoSiFueAuditado
FROM dbo.BITACORA b WHERE b.id_empresa=@empresa AND
 (b.tabla_afectada IN('PRODUCTO','EXISTENCIA','INGRESO_PRODUCTO','INVENTARIO_FISICO','MOVIMIENTO_INVENTARIO')
 OR b.tabla_afectada='COTIZACION' AND b.registro_id=CONVERT(VARCHAR(100),@cotizacion)
 OR b.tabla_afectada='FACTURA' AND b.registro_id=CONVERT(VARCHAR(100),@factura)
 OR b.tabla_afectada='ORDEN_COMPRA' AND b.registro_id=CONVERT(VARCHAR(100),@orden)) ORDER BY b.fecha_accion,b.id_bitacora;
SELECT N'25 Metadatos de costos/reservas/apertura, no prueba de valores históricos' Seccion,
 OBJECT_NAME(c.object_id) Tabla,c.name Columna,t.name Tipo,c.is_nullable
FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id
WHERE c.object_id IN(OBJECT_ID('dbo.EXISTENCIA'),OBJECT_ID('dbo.PRODUCTO'),OBJECT_ID('dbo.DETALLE_FACTURA'),OBJECT_ID('dbo.DETALLE_VENTA'),OBJECT_ID('dbo.MOVIMIENTO_INVENTARIO'),OBJECT_ID('dbo.DETALLE_FACTURA_PROVEEDOR'))
ORDER BY Tabla,c.column_id;
SELECT N'26 Definiciones instaladas: exportar para contrastar, no ejecutarlas' Seccion,
 SCHEMA_NAME(o.schema_id) Esquema,o.name Objeto,o.type_desc,DATALENGTH(m.definition) Bytes,
 CONVERT(VARCHAR(64),HASHBYTES('SHA2_256',CONVERT(VARBINARY(MAX),m.definition)),2) HuellaTextoSinNormalizar,m.definition Definicion
FROM sys.objects o LEFT JOIN sys.sql_modules m ON m.object_id=o.object_id
WHERE o.schema_id=SCHEMA_ID('dbo') AND o.name IN
 ('RegistrarProducto','EditarProducto','AvanzarCotizacionAOrdenDeVenta','RetrocederCotizacionAEnviada','ValidarInventarioCotizacion',
 'FacturarOrdenDeVenta','ConfirmarFactura','InactivarFactura','RegistrarIngresoProducto','ConfirmarIngresoProducto','RegistrarInventarioFisico',
 'RegistrarFacturaCompraManual','GenerarAsientoOperacion','GuardarConfiguracionContable','AnularCompra','CompraRecepcionCompleta','VW_RecepcionCompra',
 'VW_AdHoc_MovimientosInventario','VW_AdHoc_Inventario','VW_AsientosReconocidos','ObtenerEstadoResultados','TR_RecepcionCompraInmutable')
ORDER BY o.type_desc,o.name;
-- Si Definicion es NULL, comprobar permiso VIEW DEFINITION; no suponer que el objeto falta.
-- Una huella textual distinta puede deberse a CREATE/ALTER, comentarios, BOM o saltos de línea.

SELECT N'27 Estructuras de reserva/apertura/devolución, si existen' Seccion,SCHEMA_NAME(t.schema_id) Esquema,t.name Tabla
FROM sys.tables t WHERE t.is_ms_shipped=0 AND (t.name LIKE '%RESERV%' OR t.name LIKE '%APERTURA%' OR t.name LIKE '%DEVOL%');
SELECT N'28 Restricciones de cuentas y existencias' Seccion,OBJECT_NAME(c.parent_object_id) Tabla,c.name,c.definition,c.is_disabled,c.is_not_trusted
FROM sys.check_constraints c WHERE c.parent_object_id IN(OBJECT_ID('dbo.CUENTA_CONTABLE'),OBJECT_ID('dbo.EXISTENCIA'),OBJECT_ID('dbo.PRODUCTO'));
SELECT N'29 Candidatos de CxC/cobros de la venta (no asignar a una factura arbitraria si hay varias)' Seccion,
 cc.id_cuenta_cobrar,cc.monto_original,cc.saldo_pendiente,pc.id_pago_cliente,pc.monto,pc.fecha_pago,pc.referencia,
 (SELECT COUNT(*) FROM dbo.FACTURA fx WHERE fx.id_empresa=@empresa AND fx.id_venta=@venta) FacturasDeLaVenta
FROM dbo.CUENTA_POR_COBRAR cc JOIN dbo.VENTAS v ON v.id_venta=cc.id_venta AND v.id_empresa=@empresa
LEFT JOIN dbo.PAGO_CLIENTE pc ON pc.id_cuenta_cobrar=cc.id_cuenta_cobrar WHERE v.id_venta=@venta;
