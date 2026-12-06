-- PREPARADO PARA REVISIÓN. NO EJECUTADO. Requiere respaldo y aprobación de publicación.
USE [ASEISA_BD];
SET NOCOUNT ON;SET XACT_ABORT ON;
IF CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))<>N'JACP-DESKTOP130' OR DB_NAME()<>N'ASEISA_BD' OR DB_ID()<>5
 THROW 51000,'Instancia o base inesperada.',1;
IF @@TRANCOUNT<>0 THROW 51000,'Cierre otras transacciones antes de continuar.',1;
BEGIN TRY
 BEGIN TRANSACTION;
 IF COL_LENGTH('dbo.ASIENTO_CONTABLE','es_vigente') IS NULL
  ALTER TABLE dbo.ASIENTO_CONTABLE ADD es_vigente BIT NOT NULL CONSTRAINT DF_ASIENTO_VIGENTE DEFAULT(1) WITH VALUES;
 IF COL_LENGTH('dbo.ASIENTO_CONTABLE','id_asiento_anterior') IS NULL
  ALTER TABLE dbo.ASIENTO_CONTABLE ADD id_asiento_anterior INT NULL CONSTRAINT FK_ASIENTO_ANTERIOR REFERENCES dbo.ASIENTO_CONTABLE(id_asiento);
 IF COL_LENGTH('dbo.ASIENTO_CONTABLE','conciliacion_origen') IS NULL
  ALTER TABLE dbo.ASIENTO_CONTABLE ADD conciliacion_origen NVARCHAR(MAX) NULL CONSTRAINT CK_ASIENTO_CONCILIACION CHECK(conciliacion_origen IS NULL OR ISJSON(conciliacion_origen)=1);
 EXEC sys.sp_executesql N'
-- Versiones históricas: mantenerlas en los reportes, pero no tratarlas como origen vigente.
UPDATE a SET es_vigente=0 FROM dbo.ASIENTO_CONTABLE a JOIN dbo.ESTADO e ON e.id_estado=a.id_estado
WHERE a.es_vigente=1 AND (e.nombre_estado=''Cancelado'' OR EXISTS(SELECT 1 FROM dbo.ASIENTO_CONTABLE r WHERE r.id_asiento_revertido=a.id_asiento));
';
 IF EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.ASIENTO_CONTABLE') AND name='UX_ASIENTO_ORIGEN'
  AND filter_definition NOT LIKE '%es_vigente%') DROP INDEX UX_ASIENTO_ORIGEN ON dbo.ASIENTO_CONTABLE;
 EXEC sys.sp_executesql N'IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(''dbo.ASIENTO_CONTABLE'') AND name=''UX_ASIENTO_ORIGEN'')
 CREATE UNIQUE INDEX UX_ASIENTO_ORIGEN ON dbo.ASIENTO_CONTABLE(id_empresa,tipo_origen,origen_id) WHERE origen_id IS NOT NULL AND es_vigente=1;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(''dbo.ASIENTO_CONTABLE'') AND name=''UX_ASIENTO_ANTERIOR'')
 CREATE UNIQUE INDEX UX_ASIENTO_ANTERIOR ON dbo.ASIENTO_CONTABLE(id_asiento_anterior) WHERE id_asiento_anterior IS NOT NULL;';
 IF OBJECT_ID('dbo.OPERACION_ASIENTO_CONTABLE','U') IS NULL
 BEGIN
 EXEC sys.sp_executesql N'CREATE TABLE dbo.OPERACION_ASIENTO_CONTABLE(
 clave UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_OPERACION_ASIENTO PRIMARY KEY,
 id_empresa INT NOT NULL CONSTRAINT FK_OPERACION_ASIENTO_EMPRESA REFERENCES dbo.EMPRESA(id_empresa),
 id_usuario INT NOT NULL CONSTRAINT FK_OPERACION_ASIENTO_ACTOR REFERENCES dbo.USUARIO(id_usuario),
 id_asiento INT NOT NULL CONSTRAINT FK_OPERACION_ASIENTO_ORIGINAL REFERENCES dbo.ASIENTO_CONTABLE(id_asiento),
 accion VARCHAR(20) NOT NULL,huella VARBINARY(32) NOT NULL,
 id_resultado INT NOT NULL CONSTRAINT FK_OPERACION_ASIENTO_RESULTADO REFERENCES dbo.ASIENTO_CONTABLE(id_asiento),
 fecha DATETIME2 NOT NULL CONSTRAINT DF_OPERACION_ASIENTO_FECHA DEFAULT SYSDATETIME()
);
';
 END;
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.ValidarConciliacionAsiento
 @empresa INT,@tipo VARCHAR(50),@origen INT,@lineas NVARCHAR(MAX),@snapshot NVARCHAR(MAX)=NULL OUTPUT
AS
BEGIN
 SET NOCOUNT ON;
 IF @@TRANCOUNT=0 THROW 51500,''La conciliación requiere una transacción.'',1;
 IF @tipo IS NULL OR @tipo NOT IN(''Compra'',''CobroVenta'') RETURN;
 DECLARE @total DECIMAL(18,2),@impuesto DECIMAL(18,2)=0,@control INT,@iva INT,@banco INT,@historico BIT=CASE WHEN @snapshot IS NULL THEN 0 ELSE 1 END;
 IF @tipo=''Compra''
 BEGIN
  IF (SELECT COUNT(*) FROM dbo.CUENTA_POR_PAGAR WHERE id_orden_compra=@origen)<>1
   THROW 51507,''La compra debe tener una única obligación.'',1;
  IF dbo.CompraRecepcionCompleta(@empresa,@origen)<>1 THROW 51507,''La compra requiere recepción completa.'',1;
  SELECT @total=oc.total FROM dbo.ORDEN_COMPRA oc WITH(HOLDLOCK)
   JOIN dbo.ESTADO e ON e.id_estado=oc.id_estado
   JOIN dbo.CUENTA_POR_PAGAR cp WITH(HOLDLOCK) ON cp.id_orden_compra=oc.id_orden_compra
   JOIN dbo.PROVEEDOR pr ON pr.id_proveedor=cp.id_proveedor AND pr.id_empresa=oc.id_empresa
   WHERE oc.id_empresa=@empresa AND oc.id_orden_compra=@origen AND e.nombre_estado=''Facturada''
    AND cp.monto_original=oc.total;
  SELECT @impuesto=COALESCE(SUM(impuesto),0) FROM dbo.DETALLE_ORDEN_COMPRA WHERE id_orden_compra=@origen;
  IF EXISTS(SELECT 1 FROM dbo.FACTURA_PROVEEDOR WHERE id_empresa=@empresa AND id_orden_compra=@origen)
   SELECT @impuesto=impuesto,@total=CASE WHEN total=@total THEN total END FROM dbo.FACTURA_PROVEEDOR WITH(HOLDLOCK) WHERE id_empresa=@empresa AND id_orden_compra=@origen;
  SELECT @control=id_cuenta_contable FROM dbo.CONFIGURACION_CONTABLE WITH(HOLDLOCK) WHERE id_empresa=@empresa AND clave=''CUENTA_CXP'';
  SELECT @iva=id_cuenta_contable FROM dbo.CONFIGURACION_CONTABLE WITH(HOLDLOCK) WHERE id_empresa=@empresa AND clave=''CUENTA_IVA_COMPRAS'';
 END
 ELSE
 BEGIN
  SELECT @total=p.monto,@banco=b.id_cuenta_contable FROM dbo.PAGO_CLIENTE p WITH(HOLDLOCK)
   JOIN dbo.CUENTA_POR_COBRAR c ON c.id_cuenta_cobrar=p.id_cuenta_cobrar
   JOIN dbo.VENTAS v ON v.id_venta=c.id_venta
   JOIN dbo.CLIENTE cl ON cl.id_cliente=c.id_cliente AND cl.id_cliente=v.id_cliente AND cl.id_empresa=v.id_empresa
   JOIN dbo.FACTURA f ON f.id_venta=v.id_venta AND f.id_empresa=v.id_empresa
   JOIN dbo.ESTADO_FACTURA ef ON ef.id_estado_factura=f.id_estado_factura
   JOIN dbo.ESTADO ep ON ep.id_estado=p.id_estado
   LEFT JOIN dbo.CUENTA_BANCARIA b ON b.id_cuenta_bancaria=p.id_cuenta_bancaria AND b.id_empresa=v.id_empresa
   WHERE p.id_pago_cliente=@origen AND v.id_empresa=@empresa AND ef.nombre_estado IN(''Emitida'',''Pagada'') AND ep.nombre_estado=''Activo'';
  SELECT @control=id_cuenta_contable FROM dbo.CONFIGURACION_CONTABLE WITH(HOLDLOCK) WHERE id_empresa=@empresa AND clave=''CUENTA_CXC'';
  IF @banco IS NULL AND EXISTS(SELECT 1 FROM dbo.PAGO_CLIENTE WHERE id_pago_cliente=@origen AND id_cuenta_bancaria IS NULL)
   SELECT @banco=id_cuenta_contable FROM dbo.CONFIGURACION_CONTABLE WITH(HOLDLOCK) WHERE id_empresa=@empresa AND clave=''CUENTA_EFECTIVO_COBRO'';
 END;
 IF @total IS NULL OR @total<=0 OR @impuesto<0 OR @impuesto>@total THROW 51507,''La operación comercial no permite conciliación.'',1;
 IF @historico=1
 BEGIN
  IF ISJSON(@snapshot)<>1 OR ISNULL(JSON_VALUE(@snapshot,''$.origen''),'''')<>@tipo
   OR ISNULL(TRY_CONVERT(INT,JSON_VALUE(@snapshot,''$.origenId'')),-1)<>@origen
   OR ISNULL(TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(@snapshot,''$.total'')),-1)<>@total
   OR ISNULL(TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(@snapshot,''$.impuesto'')),-1)<>@impuesto
   THROW 51507,''El origen cambió respecto a su conciliación histórica.'',1;
  SELECT @control=TRY_CONVERT(INT,JSON_VALUE(@snapshot,''$.cuentaControl'')),
   @iva=TRY_CONVERT(INT,JSON_VALUE(@snapshot,''$.cuentaImpuesto''));
  -- La cuenta bancaria del pago es parte de su origen, no una cuenta editable.
  IF @tipo=''CobroVenta'' AND ISNULL(@banco,0)<>ISNULL(TRY_CONVERT(INT,JSON_VALUE(@snapshot,''$.cuentaBanco'')),0)
   THROW 51507,''La cuenta bancaria del pago cambió.'',1;
 END;
 IF @control IS NULL OR (@tipo=''CobroVenta'' AND @banco IS NULL) THROW 51508,''Configure las cuentas de control del origen.'',1;
 IF @control=@iva OR @control=@banco THROW 51502,''Las cuentas de control deben ser diferentes.'',1;
 IF ISJSON(@lineas)<>1 THROW 51502,''Indique líneas contables válidas.'',1;
 DECLARE @l TABLE(cuenta INT,debe DECIMAL(18,2),haber DECIMAL(18,2));
 INSERT @l SELECT cuenta,debe,haber FROM OPENJSON(@lineas) WITH(cuenta INT,debe DECIMAL(18,2),haber DECIMAL(18,2));
 IF EXISTS(SELECT 1 FROM @l WHERE cuenta IS NULL OR debe IS NULL OR haber IS NULL OR debe<0 OR haber<0 OR (debe=0 AND haber=0) OR (debe>0 AND haber>0))
  THROW 51502,''Las líneas contables no son válidas.'',1;
 IF (SELECT COALESCE(SUM(debe),0) FROM @l)<>@total OR (SELECT COALESCE(SUM(haber),0) FROM @l)<>@total
  THROW 51502,''Los importes deben coincidir con la operación comercial.'',1;
 IF (SELECT COALESCE(SUM(haber),0) FROM @l WHERE cuenta=@control)<>@total
  OR (SELECT COALESCE(SUM(debe),0) FROM @l WHERE cuenta=@control)<>0
  THROW 51502,''La obligación o cuenta por cobrar debe conservar su cuenta e importe.'',1;
 IF @tipo=''Compra'' AND @iva IS NOT NULL AND
  ((SELECT COALESCE(SUM(debe),0) FROM @l WHERE cuenta=@iva)<>@impuesto OR (SELECT COALESCE(SUM(haber),0) FROM @l WHERE cuenta=@iva)<>0)
  THROW 51502,''El IVA debe conservar su cuenta e importe de origen.'',1;
 IF @tipo=''CobroVenta'' AND
  ((SELECT COALESCE(SUM(debe),0) FROM @l WHERE cuenta=@banco)<>@total OR (SELECT COALESCE(SUM(haber),0) FROM @l WHERE cuenta=@banco)<>0)
  THROW 51502,''El cobro debe conservar la cuenta bancaria o de efectivo y su importe.'',1;
 IF @historico=0
  SET @snapshot=(SELECT @tipo origen,@origen origenId,@total total,@impuesto impuesto,@control cuentaControl,@iva cuentaImpuesto,@banco cuentaBanco FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES);
END;
';
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.GuardarAsientoContable @empresa INT,@actor INT,@id INT=NULL,@diario INT,@fecha DATE,@referencia NVARCHAR(150)=NULL,@contacto NVARCHAR(200)=NULL,@descripcion VARCHAR(500)=NULL,@lineas NVARCHAR(MAX),@version BINARY(8)=NULL,@origen VARCHAR(50)=NULL,@origen_id INT=NULL,@id_resultado INT=NULL OUTPUT,@devolver BIT=1,@generacion_compra BIT=0,@conciliacion_base NVARCHAR(MAX)=NULL OUTPUT,@solo_validar BIT=0 AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 IF @generacion_compra=1 BEGIN
 IF @@TRANCOUNT=0 OR @id IS NOT NULL OR @origen<>''Compra'' OR @origen IS NULL OR @origen_id IS NULL
 THROW 51501,''La generación comercial requiere una compra verificada y una transacción activa.'',1;
 EXEC dbo.ValidarActorCompra @empresa,@actor;
 IF dbo.CompraRecepcionCompleta(@empresa,@origen_id)<>1 OR NOT EXISTS(SELECT 1 FROM dbo.ORDEN_COMPRA o JOIN dbo.ESTADO e ON e.id_estado=o.id_estado JOIN dbo.CUENTA_POR_PAGAR cp ON cp.id_orden_compra=o.id_orden_compra WHERE o.id_orden_compra=@origen_id AND o.id_empresa=@empresa AND o.dias_credito>0 AND e.nombre_estado=''Facturada'') THROW 51501,''La compra no acredita su reconocimiento.'',1;
 END ELSE EXEC dbo.ValidarActorContable @empresa,@actor;
 IF ISJSON(@lineas)<>1 OR @lineas IS NULL OR LEFT(LTRIM(@lineas),1)<>''['' THROW 51502,''Indique líneas contables válidas.'',1;
 DECLARE @l TABLE(cuenta INT,distribucion INT,descripcion VARCHAR(500),debe DECIMAL(18,2),haber DECIMAL(18,2));
 IF (SELECT COUNT(*) FROM OPENJSON(@lineas)) NOT BETWEEN 2 AND 500 THROW 51502,''El asiento requiere entre dos y 500 líneas.'',1;
 IF EXISTS(SELECT 1 FROM OPENJSON(@lineas) j WHERE j.type<>5 OR TRY_CONVERT(DECIMAL(28,8),JSON_VALUE(j.value,''$.debe''))<>TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(j.value,''$.debe'')) OR TRY_CONVERT(DECIMAL(28,8),JSON_VALUE(j.value,''$.haber''))<>TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(j.value,''$.haber'')))THROW 51502,''Los importes admiten dos decimales.'',1;
 INSERT @l SELECT cuenta,distribucion,descripcion,debe,haber FROM OPENJSON(@lineas) WITH(cuenta INT,distribucion INT,descripcion VARCHAR(500),debe DECIMAL(18,2),haber DECIMAL(18,2));
 IF EXISTS(SELECT 1 FROM @l WHERE cuenta IS NULL OR debe IS NULL OR haber IS NULL OR debe<0 OR haber<0 OR (debe=0 AND haber=0) OR (debe>0 AND haber>0))THROW 51502,''Cada línea debe contener un débito o un crédito positivo.'',1;
 DECLARE @debe DECIMAL(18,2),@haber DECIMAL(18,2);
 SELECT @debe=TRY_CONVERT(DECIMAL(18,2),SUM(debe)),@haber=TRY_CONVERT(DECIMAL(18,2),SUM(haber)) FROM @l;
 IF @debe IS NULL OR @haber IS NULL OR @debe<>@haber OR @debe<=0 THROW 51502,''El asiento debe estar balanceado y tener movimientos válidos.'',1;
 BEGIN TRY BEGIN TRAN;
 EXEC dbo.ValidarPeriodoContable @empresa,@fecha;
 DECLARE @snapshot NVARCHAR(MAX)=@conciliacion_base,@tipo VARCHAR(50)=@origen,@operacion INT=@origen_id;
 DECLARE @antes NVARCHAR(MAX),@fecha_original DATE,@borrador INT=(SELECT id_estado FROM dbo.ESTADO WHERE nombre_estado=''Borrador'');
 IF @borrador IS NULL THROW 51508,''Configure el estado Borrador.'',1;
 IF @id IS NOT NULL BEGIN
 SELECT @fecha_original=fecha_asiento FROM dbo.ASIENTO_CONTABLE WITH(UPDLOCK,HOLDLOCK) WHERE id_empresa=@empresa AND id_asiento=@id;
 IF @fecha_original IS NULL THROW 51504,''El asiento no existe.'',1;
 EXEC dbo.ValidarPeriodoContable @empresa,@fecha_original;
 IF NOT EXISTS(SELECT 1 FROM dbo.ASIENTO_CONTABLE WHERE id_empresa=@empresa AND id_asiento=@id AND version_fila=@version)THROW 51503,''El asiento cambió. Vuelva a consultarlo.'',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.ASIENTO_CONTABLE WHERE id_asiento=@id AND id_estado=@borrador AND es_vigente=1 AND tipo_origen<>''Reversion'')THROW 51507,''Sólo se pueden editar asientos en borrador.'',1;
 IF EXISTS(SELECT 1 FROM dbo.ASIENTO_CONTABLE WHERE id_asiento=@id AND tipo_origen=''Factura'')THROW 51507,''La edición de este asiento depende del flujo de Facturación. No se alterará su documento comercial.'',1;
 SELECT @tipo=tipo_origen,@operacion=origen_id,@snapshot=conciliacion_origen FROM dbo.ASIENTO_CONTABLE WHERE id_asiento=@id AND id_empresa=@empresa;
 SELECT @antes=(SELECT a.*,JSON_QUERY((SELECT * FROM dbo.DETALLE_ASIENTO WHERE id_asiento=@id FOR JSON PATH)) lineas FROM dbo.ASIENTO_CONTABLE a WHERE a.id_asiento=@id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 END ELSE IF @origen IS NULL OR @origen NOT IN(''Compra'',''CobroVenta'',''Reversion'') OR @origen_id IS NULL THROW 51502,''La creación requiere una operación de origen verificada.'',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.DIARIO_CONTABLE WITH(UPDLOCK,HOLDLOCK) WHERE id_empresa=@empresa AND id_diario=@diario AND activo=1)THROW 51508,''Seleccione un diario activo de su empresa.'',1;
 IF EXISTS(SELECT 1 FROM @l l WHERE NOT EXISTS(SELECT 1 FROM dbo.CUENTA_CONTABLE c WITH(HOLDLOCK) JOIN dbo.ESTADO e ON e.id_estado=c.id_estado WHERE c.id_empresa=@empresa AND c.id_cuenta_contable=l.cuenta AND c.permite_movimientos=1 AND e.nombre_estado=''Activo''))THROW 51502,''Las cuentas deben estar activas y pertenecer a su empresa.'',1;
 IF EXISTS(SELECT 1 FROM @l l WHERE l.distribucion IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.DISTRIBUCION_ANALITICA d WITH(HOLDLOCK) JOIN dbo.ESTADO e ON e.id_estado=d.id_estado WHERE d.id_empresa=@empresa AND d.id_distribucion_analitica=l.distribucion AND e.nombre_estado=''Activo''))THROW 51502,''Seleccione distribuciones activas de su empresa.'',1;
 EXEC dbo.ValidarConciliacionAsiento @empresa=@empresa,@tipo=@tipo,@origen=@operacion,@lineas=@lineas,@snapshot=@snapshot OUTPUT;
 IF @solo_validar=1 BEGIN
 IF @id IS NULL THROW 51502,''La validación requiere un asiento existente.'',1;
 SET @conciliacion_base=@snapshot;COMMIT;RETURN;
 END;
 IF @id IS NULL BEGIN
 IF EXISTS(SELECT 1 FROM dbo.ASIENTO_CONTABLE WITH(UPDLOCK,HOLDLOCK) WHERE id_empresa=@empresa AND tipo_origen=@origen AND origen_id=@origen_id AND es_vigente=1)THROW 51506,''La operación ya tiene un asiento.'',1;
 DECLARE @n BIGINT,@prefijo VARCHAR(15),@numero VARCHAR(50);
 UPDATE dbo.DIARIO_CONTABLE SET ultimo_numero=ultimo_numero+1 WHERE id_diario=@diario AND id_empresa=@empresa;
 SELECT @n=ultimo_numero,@prefijo=prefijo FROM dbo.DIARIO_CONTABLE WHERE id_diario=@diario AND id_empresa=@empresa;
 SET @numero=CONCAT(@prefijo,''-'',@n);
 IF EXISTS(SELECT 1 FROM dbo.ASIENTO_CONTABLE WITH(UPDLOCK,HOLDLOCK) WHERE id_empresa=@empresa AND numero_asiento=@numero)THROW 51506,''El consecutivo coincide con un asiento histórico. Revise el prefijo del diario.'',1;
 INSERT dbo.ASIENTO_CONTABLE(id_empresa,numero_asiento,fecha_asiento,descripcion,tipo_origen,total_debe,total_haber,id_estado,id_usuario,id_diario,referencia,contacto,origen_id)
 VALUES(@empresa,@numero,@fecha,@descripcion,@origen,@debe,@haber,@borrador,@actor,@diario,@referencia,@contacto,@origen_id);SET @id=CONVERT(INT,SCOPE_IDENTITY());
 END ELSE UPDATE dbo.ASIENTO_CONTABLE SET id_diario=@diario,fecha_asiento=@fecha,referencia=@referencia,contacto=@contacto,descripcion=@descripcion,total_debe=@debe,total_haber=@haber,fecha_modificacion=SYSDATETIME() WHERE id_empresa=@empresa AND id_asiento=@id;
 UPDATE dbo.ASIENTO_CONTABLE SET conciliacion_origen=@snapshot WHERE id_asiento=@id AND id_empresa=@empresa;
 DELETE dbo.DETALLE_ASIENTO WHERE id_asiento=@id;
 INSERT dbo.DETALLE_ASIENTO(id_asiento,id_cuenta_contable,id_distribucion_analitica,descripcion,debe,haber)SELECT @id,cuenta,distribucion,descripcion,debe,haber FROM @l;
 DECLARE @nuevo NVARCHAR(MAX)=(SELECT a.*,JSON_QUERY((SELECT * FROM dbo.DETALLE_ASIENTO WHERE id_asiento=@id FOR JSON PATH)) lineas FROM dbo.ASIENTO_CONTABLE a WHERE a.id_asiento=@id AND a.id_empresa=@empresa FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 INSERT dbo.BITACORA(id_empresa,id_usuario,tabla_afectada,registro_id,accion,valor_anterior,valor_nuevo)VALUES(@empresa,@actor,''ASIENTO_CONTABLE'',CONVERT(VARCHAR(100),@id),CASE WHEN @antes IS NULL THEN ''GENERAR_BORRADOR'' ELSE ''EDITAR'' END,@antes,@nuevo);
 SET @id_resultado=@id;COMMIT;IF @devolver=1 SELECT @id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH
END;';
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.GenerarAsientoOperacion @empresa INT,@actor INT,@tipo VARCHAR(50),@origen INT,@asiento INT=NULL OUTPUT AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 IF @@TRANCOUNT=0 THROW 51500,''La generación requiere la transacción de la operación comercial.'',1;
 IF @tipo=''Compra'' EXEC dbo.ValidarActorCompra @empresa,@actor; ELSE EXEC dbo.ValidarActorContable @empresa,@actor;
 DECLARE @fecha DATE,@referencia NVARCHAR(150),@contacto NVARCHAR(200),@diario INT,@distribucion INT,@cuenta INT,@iva INT,@gasto INT,@moneda VARCHAR(10),@base VARCHAR(10),@total DECIMAL(18,2),@lineas NVARCHAR(MAX);
 SELECT @base=moneda_base FROM dbo.EMPRESA WHERE id_empresa=@empresa;
 DECLARE @l TABLE(cuenta INT,distribucion INT,descripcion VARCHAR(500),debe DECIMAL(18,2),haber DECIMAL(18,2));
 IF @tipo=''Compra'' BEGIN
 IF dbo.CompraRecepcionCompleta(@empresa,@origen)<>1 OR NOT EXISTS(SELECT 1 FROM dbo.ORDEN_COMPRA o JOIN dbo.ESTADO e ON e.id_estado=o.id_estado JOIN dbo.CUENTA_POR_PAGAR cp ON cp.id_orden_compra=o.id_orden_compra WHERE o.id_orden_compra=@origen AND o.id_empresa=@empresa AND o.dias_credito>0 AND e.nombre_estado=''Facturada'') THROW 51225,''La compra requiere recepción completa y reconocimiento a crédito.'',1;
 SELECT @fecha=CONVERT(DATE,oc.fecha_modificacion),@referencia=oc.numero_orden,@contacto=p.nombre_razon_social,@total=oc.total FROM dbo.ORDEN_COMPRA oc WITH(UPDLOCK,HOLDLOCK) JOIN dbo.PROVEEDOR p ON p.id_proveedor=oc.id_proveedor AND p.id_empresa=oc.id_empresa WHERE oc.id_empresa=@empresa AND oc.id_orden_compra=@origen;
 -- Fecha real de la obligación, no la fecha de la cotización o la orden.
 SELECT @fecha=CONVERT(DATE,cp.fecha_emision) FROM dbo.CUENTA_POR_PAGAR cp WHERE cp.id_orden_compra=@origen;
 SELECT @cuenta=id_cuenta_contable,@diario=id_diario,@distribucion=id_distribucion_analitica FROM dbo.CONFIGURACION_CONTABLE WITH(HOLDLOCK) WHERE id_empresa=@empresa AND clave=''CUENTA_CXP'';
 SELECT @iva=id_cuenta_contable FROM dbo.CONFIGURACION_CONTABLE WITH(HOLDLOCK) WHERE id_empresa=@empresa AND clave=''CUENTA_IVA_COMPRAS'';
 SELECT @gasto=id_cuenta_contable FROM dbo.CONFIGURACION_CONTABLE WITH(HOLDLOCK) WHERE id_empresa=@empresa AND clave=''CUENTA_GASTO_COMPRAS'';
 SET @moneda=@base;
 IF @cuenta IS NULL OR @diario IS NULL OR @distribucion IS NULL THROW 51508,''Configure CUENTA_CXP, diario y distribución para compras.'',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.DIARIO_CONTABLE WHERE id_diario=@diario AND id_empresa=@empresa AND tipo=''Compras'' AND activo=1)THROW 51508,''Configure un diario activo de Compras.'',1;
 INSERT @l SELECT COALESCE(p.id_cuenta_gasto,@gasto),@distribucion,''Adquisición de compra'',SUM(COALESCE(d.total,d.subtotal))-CASE WHEN @iva IS NOT NULL THEN SUM(COALESCE(d.impuesto,0)) ELSE 0 END,0 FROM dbo.DETALLE_ORDEN_COMPRA d JOIN dbo.PRODUCTO p ON p.id_producto=d.id_producto AND p.id_empresa=@empresa WHERE d.id_orden_compra=@origen GROUP BY COALESCE(p.id_cuenta_gasto,@gasto) HAVING SUM(COALESCE(d.total,d.subtotal))-CASE WHEN @iva IS NOT NULL THEN SUM(COALESCE(d.impuesto,0)) ELSE 0 END>0;
 IF @iva IS NOT NULL AND EXISTS(SELECT 1 FROM dbo.DETALLE_ORDEN_COMPRA WHERE id_orden_compra=@origen AND impuesto>0)INSERT @l SELECT @iva,@distribucion,''IVA de compra'',SUM(impuesto),0 FROM dbo.DETALLE_ORDEN_COMPRA WHERE id_orden_compra=@origen;
 INSERT @l VALUES(@cuenta,@distribucion,''Obligación por factura de compra'',0,@total);
 END ELSE IF @tipo=''CobroVenta'' BEGIN
 DECLARE @banco INT,@cxc INT;
 SELECT @fecha=CONVERT(DATE,p.fecha_pago),@total=p.monto,@banco=p.id_cuenta_bancaria,@referencia=COALESCE(p.referencia,CONVERT(VARCHAR(30),p.id_pago_cliente)),@contacto=cl.nombre_razon_social,@moneda=v.moneda FROM dbo.PAGO_CLIENTE p WITH(UPDLOCK,HOLDLOCK) JOIN dbo.CUENTA_POR_COBRAR c ON c.id_cuenta_cobrar=p.id_cuenta_cobrar JOIN dbo.VENTAS v ON v.id_venta=c.id_venta JOIN dbo.CLIENTE cl ON cl.id_cliente=v.id_cliente AND cl.id_empresa=v.id_empresa WHERE p.id_pago_cliente=@origen AND v.id_empresa=@empresa;
 SELECT @cxc=id_cuenta_contable,@diario=id_diario,@distribucion=id_distribucion_analitica FROM dbo.CONFIGURACION_CONTABLE WITH(HOLDLOCK) WHERE id_empresa=@empresa AND clave=''CUENTA_CXC'';
 IF @cxc IS NULL OR @diario IS NULL OR @distribucion IS NULL THROW 51508,''Configure CUENTA_CXC, diario y distribución para cobros.'',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.DIARIO_CONTABLE WHERE id_diario=@diario AND id_empresa=@empresa AND tipo=''Bancos'' AND activo=1)THROW 51508,''Configure un diario activo de Bancos para cobros.'',1;
 IF @banco IS NOT NULL SELECT @cuenta=b.id_cuenta_contable FROM dbo.CUENTA_BANCARIA b JOIN dbo.ESTADO e ON e.id_estado=b.id_estado WHERE b.id_empresa=@empresa AND b.id_cuenta_bancaria=@banco AND e.nombre_estado=''Activo'';
 ELSE SELECT @cuenta=id_cuenta_contable FROM dbo.CONFIGURACION_CONTABLE WHERE id_empresa=@empresa AND clave=''CUENTA_EFECTIVO_COBRO'';
 IF @cuenta IS NULL THROW 51508,''Configure una cuenta bancaria válida o la cuenta de efectivo del cobro.'',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.PAGO_CLIENTE pc JOIN dbo.CUENTA_POR_COBRAR cc ON cc.id_cuenta_cobrar=pc.id_cuenta_cobrar JOIN dbo.FACTURA f ON f.id_venta=cc.id_venta JOIN dbo.ASIENTO_CONTABLE a ON a.id_empresa=f.id_empresa AND a.tipo_origen=''Factura'' AND a.numero_asiento=CONCAT(''AST-FAC-'',f.id_factura) JOIN dbo.ESTADO e ON e.id_estado=a.id_estado WHERE pc.id_pago_cliente=@origen AND f.id_empresa=@empresa AND e.nombre_estado IN(''Contabilizado'',''Activo'',''Emitida''))THROW 51508,''El cobro requiere una factura reconocida contablemente.'',1;
 -- No se dispone de una convención persistida de moneda de banco/base histórica para convertir con seguridad.
 IF NULLIF(@moneda,'''') IS NULL OR @moneda<>@base THROW 51508,''El cobro necesita conversión histórica de moneda antes de contabilizarse.'',1;
 INSERT @l VALUES(@cuenta,@distribucion,''Cobro de venta'',@total,0),(@cxc,@distribucion,''Cancelación de cuenta por cobrar'',0,@total);
 END ELSE THROW 51502,''El evento contable no está admitido.'',1;
 IF @fecha IS NULL OR @total IS NULL OR @total<=0 THROW 51502,''La operación contable de origen no es válida.'',1;
 EXEC dbo.ValidarPeriodoContable @empresa,@fecha;
 SELECT @asiento=id_asiento FROM dbo.ASIENTO_CONTABLE WITH(UPDLOCK,HOLDLOCK) WHERE id_empresa=@empresa AND tipo_origen=@tipo AND origen_id=@origen AND es_vigente=1;
 IF @asiento IS NOT NULL BEGIN
 IF EXISTS(SELECT 1 FROM dbo.ASIENTO_CONTABLE WHERE id_asiento_revertido=@asiento) THROW 51507,''El origen requiere resolver su corrección contable.'',1;
 RETURN;END;
 -- Una OC antigua ya contabilizada por el generador anterior no se vuelve a reconocer.
 IF @tipo=''Compra'' AND EXISTS(SELECT 1 FROM dbo.ASIENTO_CONTABLE WHERE id_empresa=@empresa AND tipo_origen=''Compra'' AND numero_asiento=CONCAT(''AST-CXP-'',@origen))THROW 51506,''La compra ya tiene un asiento histórico.'',1;
 SET @lineas=(SELECT * FROM @l FOR JSON PATH);
 DECLARE @comercial BIT=CASE WHEN @tipo=''Compra'' THEN 1 ELSE 0 END;
 EXEC dbo.GuardarAsientoContable @generacion_compra=@comercial,@empresa=@empresa,@actor=@actor,@diario=@diario,@fecha=@fecha,@referencia=@referencia,@contacto=@contacto,@lineas=@lineas,@origen=@tipo,@origen_id=@origen,@id_resultado=@asiento OUTPUT,@devolver=0;
 UPDATE dbo.ASIENTO_CONTABLE SET moneda_documento=@moneda,tipo_cambio_historico=1 WHERE id_asiento=@asiento AND id_empresa=@empresa;
END;';
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.CambiarEstadoAsientoContable
 @empresa INT,@actor INT,@id INT,@accion VARCHAR(20),@version BINARY(8),@fecha_reversion DATE=NULL,
 @clave_operacion UNIQUEIDENTIFIER=NULL,@lineas_correccion NVARCHAR(MAX)=NULL,@diario_correccion INT=NULL,
 @referencia_correccion NVARCHAR(150)=NULL,@contacto_correccion NVARCHAR(200)=NULL,@descripcion_correccion VARCHAR(500)=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 EXEC dbo.ValidarActorContable @empresa,@actor;
 IF @accion NOT IN(''contabilizar'',''cancelar'',''revertir'',''corregir'') OR @accion IS NULL
  THROW 51502,''La acción no está permitida.'',1;
 IF @clave_operacion IS NULL OR @clave_operacion=''00000000-0000-0000-0000-000000000000''
  THROW 51502,''Indique una clave de operación válida.'',1;
 IF @accion IN(''revertir'',''corregir'') EXEC dbo.ValidarActorContable @empresa,@actor,1;
 DECLARE @peticion NVARCHAR(MAX)=(SELECT @empresa empresa,@actor actor,@id id,@accion accion,
 CONVERT(VARCHAR(16),@version,2) version,@fecha_reversion fecha,@lineas_correccion lineas,@diario_correccion diario,
 @referencia_correccion referencia,@contacto_correccion contacto,@descripcion_correccion descripcion FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES);
 DECLARE @huella VARBINARY(32)=HASHBYTES(''SHA2_256'',@peticion);
 BEGIN TRY
 BEGIN TRANSACTION;
 DECLARE @lock INT,@recurso NVARCHAR(255)=CONCAT(''ACCION-ASIENTO-'',CONVERT(VARCHAR(36),@clave_operacion)),@resultado INT;
 EXEC @lock=sys.sp_getapplock @Resource=@recurso,@LockMode=''Exclusive'',@LockOwner=''Transaction'',@LockTimeout=8000;
 IF @lock<0 THROW 51509,''No fue posible bloquear la operación.'',1;
 IF EXISTS(SELECT 1 FROM dbo.OPERACION_ASIENTO_CONTABLE WHERE clave=@clave_operacion)
 BEGIN
  SELECT @resultado=id_resultado FROM dbo.OPERACION_ASIENTO_CONTABLE
   WHERE clave=@clave_operacion AND id_empresa=@empresa AND id_usuario=@actor AND id_asiento=@id AND huella=@huella;
  IF @resultado IS NULL THROW 51506,''La clave corresponde a otra operación.'',1;
  COMMIT;SELECT @resultado;RETURN;
 END;
 DECLARE @fecha DATE,@estado VARCHAR(100),@diario INT,@tipo VARCHAR(50),@operacion INT,@vigente BIT,
  @id_reversion INT,@lineas NVARCHAR(MAX),@texto VARCHAR(500),@referencia NVARCHAR(150),@contacto NVARCHAR(200),
  @descripcion VARCHAR(500),@total_original_debe DECIMAL(18,2),@total_original_haber DECIMAL(18,2),@snapshot NVARCHAR(MAX),@moneda VARCHAR(10),@cambio DECIMAL(18,6),@nuevo INT,@anterior INT;
 SELECT @fecha=fecha_asiento FROM dbo.ASIENTO_CONTABLE WHERE id_empresa=@empresa AND id_asiento=@id;
 IF @fecha IS NULL THROW 51504,''El asiento no existe.'',1;
 DECLARE @fecha_operacion DATE=CASE WHEN @accion IN(''revertir'',''corregir'') THEN @fecha_reversion ELSE @fecha END;
 EXEC dbo.ValidarPeriodoContable @empresa,@fecha_operacion;
 SELECT @estado=e.nombre_estado,@diario=a.id_diario,@referencia=a.referencia,@contacto=a.contacto,
  @total_original_debe=a.total_debe,@total_original_haber=a.total_haber,@descripcion=a.descripcion,@tipo=a.tipo_origen,@operacion=a.origen_id,@snapshot=a.conciliacion_origen,
  @moneda=a.moneda_documento,@cambio=a.tipo_cambio_historico,@vigente=a.es_vigente,@anterior=a.id_asiento_anterior
 FROM dbo.ASIENTO_CONTABLE a WITH(UPDLOCK,HOLDLOCK)
 JOIN dbo.ESTADO e ON e.id_estado=a.id_estado
 WHERE a.id_empresa=@empresa AND a.id_asiento=@id AND a.version_fila=@version;
 IF @estado IS NULL THROW 51503,''El asiento cambió. Vuelva a consultarlo.'',1;
 IF @tipo IS NULL OR @vigente<>1 OR @tipo IN(''Factura'',''Reversion'') OR EXISTS(SELECT 1 FROM dbo.ASIENTO_CONTABLE WHERE id_asiento_revertido=@id)
  THROW 51507,''El asiento está sustituido, revertido o requiere su flujo específico.'',1;
 SET @lineas=(SELECT id_cuenta_contable cuenta,id_distribucion_analitica distribucion,descripcion,debe,haber FROM dbo.DETALLE_ASIENTO WHERE id_asiento=@id ORDER BY id_linea FOR JSON PATH);
 IF @accion<>''cancelar'' AND
  ((SELECT SUM(debe) FROM dbo.DETALLE_ASIENTO WHERE id_asiento=@id)<>@total_original_debe
   OR (SELECT SUM(haber) FROM dbo.DETALLE_ASIENTO WHERE id_asiento=@id)<>@total_original_haber
   OR @total_original_debe<=0 OR @total_original_debe<>@total_original_haber)
  THROW 51502,''Revise la concordancia entre encabezado y líneas del asiento.'',1;
 IF @accion IN(''revertir'',''corregir'')
 BEGIN
  IF @estado NOT IN(''Contabilizado'',''Activo'',''Emitida'') OR @diario IS NULL THROW 51507,''Sólo se corrigen asientos contabilizados con diario.'',1;
  IF @accion=''revertir'' AND @tipo IN(''Compra'',''CobroVenta'') THROW 51507,''El origen comercial requiere corrección con reemplazo.'',1;
  IF @accion=''corregir'' AND (@tipo NOT IN(''Compra'',''CobroVenta'') OR @tipo IS NULL) THROW 51507,''La corrección requiere un origen comercial.'',1;
  IF NULLIF(TRIM(@moneda),'''') IS NULL OR @cambio IS NULL OR @cambio<=0 THROW 51507,''Revise los datos históricos de moneda antes de corregir.'',1;
  IF @accion=''corregir''
  BEGIN
   EXEC dbo.ValidarConciliacionAsiento @empresa,@tipo,@operacion,@lineas_correccion,@snapshot OUTPUT;
   IF @diario_correccion IS NULL THROW 51502,''Seleccione el diario de la corrección.'',1;
  END;
  DECLARE @inversas NVARCHAR(MAX)=(SELECT id_cuenta_contable cuenta,id_distribucion_analitica distribucion,descripcion,haber debe,debe haber FROM dbo.DETALLE_ASIENTO WHERE id_asiento=@id ORDER BY id_linea FOR JSON PATH);
  SET @texto=CONCAT(''Reversión del asiento '',@id);
  EXEC dbo.GuardarAsientoContable @empresa=@empresa,@actor=@actor,@diario=@diario,@fecha=@fecha_operacion,
   @referencia=@referencia,@contacto=@contacto,@descripcion=@texto,@lineas=@inversas,@origen=''Reversion'',@origen_id=@id,@id_resultado=@id_reversion OUTPUT,@devolver=0;
  SET @nuevo=(SELECT id_estado FROM dbo.ESTADO WHERE nombre_estado=''Contabilizado'');
  IF @nuevo IS NULL THROW 51508,''Configure el estado Contabilizado.'',1;
  UPDATE dbo.ASIENTO_CONTABLE SET id_asiento_revertido=@id,id_estado=@nuevo,moneda_documento=@moneda,tipo_cambio_historico=@cambio,
   fecha_modificacion=SYSDATETIME() WHERE id_asiento=@id_reversion AND id_empresa=@empresa;
  UPDATE dbo.ASIENTO_CONTABLE SET es_vigente=0,fecha_modificacion=SYSDATETIME() WHERE id_asiento=@id AND id_empresa=@empresa;
  INSERT dbo.BITACORA(id_empresa,id_usuario,tabla_afectada,registro_id,accion,valor_nuevo)
  VALUES(@empresa,@actor,''ASIENTO_CONTABLE'',CONVERT(VARCHAR(100),@id_reversion),''CONTABILIZAR_REVERSION'',CONCAT(''Origen '',@id,''; moneda '',@moneda,''; tipo de cambio '',@cambio));
  SET @resultado=@id_reversion;
  IF @accion=''corregir''
  BEGIN
   EXEC dbo.GuardarAsientoContable @empresa=@empresa,@actor=@actor,@diario=@diario_correccion,@fecha=@fecha_operacion,
    @referencia=@referencia_correccion,@contacto=@contacto_correccion,@descripcion=@descripcion_correccion,
    @lineas=@lineas_correccion,@origen=@tipo,@origen_id=@operacion,@conciliacion_base=@snapshot,@id_resultado=@resultado OUTPUT,@devolver=0;
   UPDATE dbo.ASIENTO_CONTABLE SET id_estado=@nuevo,id_asiento_anterior=@id,moneda_documento=@moneda,tipo_cambio_historico=@cambio,
    fecha_modificacion=SYSDATETIME() WHERE id_asiento=@resultado AND id_empresa=@empresa;
   INSERT dbo.BITACORA(id_empresa,id_usuario,tabla_afectada,registro_id,accion,valor_nuevo)
   VALUES(@empresa,@actor,''ASIENTO_CONTABLE'',CONVERT(VARCHAR(100),@resultado),''CONTABILIZAR_CORRECCION'',CONCAT(''Sustituye '',@id,''; reversión '',@id_reversion));
  END;
 END
 ELSE
 BEGIN
  IF @estado<>''Borrador'' THROW 51507,''Sólo se modifican borradores vigentes.'',1;
  IF @accion=''contabilizar''
  BEGIN
   -- Reutilizar el guardado valida origen, cuentas, distribución, importes y versión antes de contabilizar.
   EXEC dbo.GuardarAsientoContable @empresa=@empresa,@actor=@actor,@id=@id,@diario=@diario,@fecha=@fecha,
    @referencia=@referencia,@contacto=@contacto,@descripcion=@descripcion,@lineas=@lineas,@version=@version,@devolver=0,@solo_validar=1,@conciliacion_base=@snapshot OUTPUT;
   SET @nuevo=(SELECT id_estado FROM dbo.ESTADO WHERE nombre_estado=''Contabilizado'');
   IF @nuevo IS NULL THROW 51508,''Configure el estado Contabilizado.'',1;
   UPDATE dbo.ASIENTO_CONTABLE SET id_estado=@nuevo,conciliacion_origen=@snapshot,fecha_modificacion=SYSDATETIME() WHERE id_asiento=@id AND id_empresa=@empresa;
   SET @resultado=@id;
  END
  ELSE
  BEGIN
   SET @nuevo=(SELECT id_estado FROM dbo.ESTADO WHERE nombre_estado=''Cancelado'');
   IF @nuevo IS NULL THROW 51508,''Configure el estado Cancelado.'',1;
   -- Toda obligación comercial vigente conserva un borrador sustituto en la misma transacción.
   IF @tipo IN(''Compra'',''CobroVenta'') EXEC dbo.ValidarConciliacionAsiento @empresa,@tipo,@operacion,@lineas,@snapshot OUTPUT;
   UPDATE dbo.ASIENTO_CONTABLE SET id_estado=@nuevo,es_vigente=0,fecha_modificacion=SYSDATETIME() WHERE id_asiento=@id AND id_empresa=@empresa;
   SET @resultado=@id;
   IF @tipo IN(''Compra'',''CobroVenta'')
   BEGIN
    EXEC dbo.GuardarAsientoContable @empresa=@empresa,@actor=@actor,@diario=@diario,@fecha=@fecha,
     @referencia=@referencia,@contacto=@contacto,@descripcion=''Reemplazo de borrador cancelado'',@lineas=@lineas,
     @origen=@tipo,@origen_id=@operacion,@conciliacion_base=@snapshot,@id_resultado=@resultado OUTPUT,@devolver=0;
    UPDATE dbo.ASIENTO_CONTABLE SET id_asiento_anterior=@id,moneda_documento=@moneda,tipo_cambio_historico=@cambio WHERE id_asiento=@resultado AND id_empresa=@empresa;
   END;
  END;
 END;
 INSERT dbo.OPERACION_ASIENTO_CONTABLE(clave,id_empresa,id_usuario,id_asiento,accion,huella,id_resultado)
 VALUES(@clave_operacion,@empresa,@actor,@id,@accion,@huella,@resultado);
 INSERT dbo.BITACORA(id_empresa,id_usuario,tabla_afectada,registro_id,accion,valor_anterior,valor_nuevo)
 VALUES(@empresa,@actor,''ASIENTO_CONTABLE'',CONVERT(VARCHAR(100),@id),UPPER(@accion),@estado,
  CONCAT(''Resultado '',@resultado,''; reversión '',@id_reversion));
 COMMIT;SELECT @resultado;
 END TRY
 BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
';
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.ObtenerAsientosContables @empresa INT,@actor INT,@id INT=NULL,@pagina INT=1,@busqueda NVARCHAR(150)=NULL,@diario INT=NULL,@estado VARCHAR(100)=NULL,@origen VARCHAR(50)=NULL,@desde DATE=NULL,@hasta DATE=NULL AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.ValidarActorContable @empresa,@actor;
 IF @pagina NOT BETWEEN 1 AND 100000 OR (@desde IS NOT NULL AND @hasta IS NOT NULL AND @desde>@hasta)THROW 51502,''Revise los filtros de consulta.'',1;
 DECLARE @administrar BIT=CASE WHEN EXISTS(SELECT 1 FROM dbo.ROL_USUARIO ru JOIN dbo.ROL r ON r.id_rol=ru.id_rol
  JOIN dbo.ESTADO e ON e.id_estado=ru.id_estado JOIN dbo.ESTADO er ON er.id_estado=r.id_estado
  WHERE ru.id_usuario=@actor AND r.nombre IN(''Administrador'',''Contador'') AND e.nombre_estado=''Activo'' AND er.nombre_estado=''Activo'') THEN 1 ELSE 0 END;
 SELECT a.es_vigente EsVigente,a.id_asiento_anterior IdAsientoAnterior,a.conciliacion_origen ConciliacionJson,
  (SELECT MAX(id_asiento) FROM dbo.ASIENTO_CONTABLE WHERE id_asiento_revertido=a.id_asiento AND id_empresa=@empresa) IdReversion,
  (SELECT MAX(id_asiento) FROM dbo.ASIENTO_CONTABLE WHERE id_asiento_anterior=a.id_asiento AND id_empresa=@empresa) IdSustituto,
  CONVERT(BIT,CASE WHEN a.es_vigente=1 AND a.tipo_origen NOT IN(''Factura'',''Reversion'') AND e.nombre_estado=''Borrador''
   AND NOT EXISTS(SELECT 1 FROM dbo.ASIENTO_CONTABLE WHERE id_asiento_revertido=a.id_asiento)
   AND (SELECT COUNT(*) FROM dbo.PERIODO_CONTABLE p JOIN dbo.ESTADO ep ON ep.id_estado=p.id_estado WHERE p.id_empresa=@empresa AND a.fecha_asiento BETWEEN p.fecha_inicio AND p.fecha_fin AND ep.nombre_estado=''Abierto'')=1 THEN 1 ELSE 0 END) PuedeEditar,
  CONVERT(BIT,CASE WHEN @administrar=1 AND a.es_vigente=1 AND a.tipo_origen IN(''Compra'',''CobroVenta'') AND a.origen_id IS NOT NULL AND a.id_diario IS NOT NULL
   AND e.nombre_estado IN(''Contabilizado'',''Activo'',''Emitida'') AND NULLIF(TRIM(a.moneda_documento),'''') IS NOT NULL AND a.tipo_cambio_historico>0
   AND NOT EXISTS(SELECT 1 FROM dbo.ASIENTO_CONTABLE WHERE id_asiento_revertido=a.id_asiento) THEN 1 ELSE 0 END) PuedeCorregir,
  CONVERT(BIT,CASE WHEN @administrar=1 AND a.es_vigente=1 AND a.tipo_origen NOT IN(''Factura'',''Reversion'',''Compra'',''CobroVenta'')
   AND a.id_diario IS NOT NULL AND e.nombre_estado IN(''Contabilizado'',''Activo'',''Emitida'') AND a.moneda_documento IS NOT NULL AND a.tipo_cambio_historico>0
   AND NOT EXISTS(SELECT 1 FROM dbo.ASIENTO_CONTABLE WHERE id_asiento_revertido=a.id_asiento) THEN 1 ELSE 0 END) PuedeRevertir,
  a.moneda_documento Moneda,a.tipo_cambio_historico TipoCambio,a.id_usuario UsuarioId,a.fecha_creacion Creacion,a.fecha_modificacion Modificacion,a.id_asiento Id,a.numero_asiento Numero,a.fecha_asiento Fecha,a.id_diario Diario,a.referencia Referencia,a.contacto Contacto,a.descripcion Descripcion,e.nombre_estado Estado,a.tipo_origen Origen,a.origen_id OrigenId,a.id_asiento_revertido Revertido,a.total_debe TotalDebe,a.total_haber TotalHaber,a.version_fila Version
 INTO #asientos FROM dbo.ASIENTO_CONTABLE a JOIN dbo.ESTADO e ON e.id_estado=a.id_estado WHERE a.id_empresa=@empresa AND (@id IS NULL OR a.id_asiento=@id) AND (@busqueda IS NULL OR a.referencia LIKE ''%''+@busqueda+''%'' OR a.numero_asiento LIKE ''%''+@busqueda+''%'') AND (@diario IS NULL OR a.id_diario=@diario) AND (@estado IS NULL OR e.nombre_estado=@estado) AND (@origen IS NULL OR a.tipo_origen=@origen) AND (@desde IS NULL OR a.fecha_asiento>=@desde) AND (@hasta IS NULL OR a.fecha_asiento<=@hasta);
 SELECT (SELECT (SELECT COUNT(*) FROM #asientos) Total,JSON_QUERY((SELECT a.*,a.PuedeEditar PuedeCancelar,a.PuedeEditar PuedeContabilizar,(SELECT nombre_usuario FROM dbo.USUARIO WHERE id_usuario=a.UsuarioId) Usuario,JSON_QUERY((SELECT TOP(50) b.fecha_accion Fecha,u.nombre_usuario Actor,b.accion Accion FROM dbo.BITACORA b JOIN dbo.USUARIO u ON u.id_usuario=b.id_usuario WHERE b.id_empresa=@empresa AND b.tabla_afectada=''ASIENTO_CONTABLE'' AND b.registro_id=CONVERT(VARCHAR(100),a.Id) ORDER BY b.fecha_accion DESC,b.id_bitacora DESC FOR JSON PATH)) Historial,JSON_QUERY((SELECT l.id_cuenta_contable Cuenta,l.id_distribucion_analitica Distribucion,l.descripcion Descripcion,l.debe Debe,l.haber Haber FROM dbo.DETALLE_ASIENTO l JOIN dbo.CUENTA_CONTABLE c ON c.id_cuenta_contable=l.id_cuenta_contable AND c.id_empresa=@empresa WHERE l.id_asiento=a.Id ORDER BY l.id_linea FOR JSON PATH)) Lineas FROM #asientos a ORDER BY Fecha DESC,Id DESC OFFSET (@pagina-1)*20 ROWS FETCH NEXT 20 ROWS ONLY FOR JSON PATH)) Elementos FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) Datos;
END;';
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.ObtenerCompra
    @id_empresa INT,
    @id_usuario INT,
    @id_compra INT
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (
        SELECT 1 FROM dbo.USUARIO u
        INNER JOIN dbo.ESTADO e ON e.id_estado = u.id_estado
        WHERE u.id_usuario = @id_usuario AND u.id_empresa = @id_empresa
          AND LTRIM(RTRIM(e.nombre_estado)) = ''Activo'')
        THROW 51201, ''El usuario no esta activo o no pertenece a la empresa.'', 1;

    -- Materializar ambos resultados antes de devolverlos.
    SELECT o.id_orden_compra AS IdCompra,o.id_empresa AS IdEmpresa,
        em.moneda_base AS Moneda,em.nombre_comercial AS NombreComercial,em.razon_social AS NombreEmpresa,
        o.numero_orden AS NumeroOrden,o.id_proveedor AS IdProveedor,
        pr.nombre_razon_social AS Proveedor,o.id_usuario_solicitante AS IdUsuarioSolicitante,
        o.id_termino_pago AS IdTerminoPago,o.termino_pago_nombre AS TerminoPago,
        o.dias_credito AS DiasCredito,o.fecha_emision AS FechaRegistro,
        o.fecha_requerida AS FechaRequerida,o.fecha_creacion AS FechaCreacion,
        o.fecha_modificacion AS FechaModificacion,o.subtotal AS Subtotal,
        o.porcentaje_descuento AS PorcentajeDescuento,o.monto_descuento AS MontoDescuento,
        o.impuesto AS IVA,o.total AS Total,o.confirmacion_llegada AS ConfirmacionLlegada,
        (SELECT MIN(cp.id_cuenta_pagar) FROM dbo.CUENTA_POR_PAGAR cp WHERE cp.id_orden_compra=o.id_orden_compra) AS IdCuentaPagar,
        CAST(CASE WHEN EXISTS(SELECT 1 FROM dbo.INGRESO_PRODUCTO i WHERE i.id_orden_compra=o.id_orden_compra AND i.id_empresa=o.id_empresa) THEN 1 ELSE 0 END AS BIT) TieneRecepciones,
        dbo.CompraRecepcionCompleta(@id_empresa,@id_compra) RecepcionCompleta,
        o.id_estado AS IdEstado,e.nombre_estado AS Estado INTO #cabecera
    FROM dbo.ORDEN_COMPRA o
    INNER JOIN dbo.EMPRESA em ON em.id_empresa = o.id_empresa
    INNER JOIN dbo.PROVEEDOR pr ON pr.id_proveedor = o.id_proveedor AND pr.id_empresa = o.id_empresa
    INNER JOIN dbo.ESTADO e ON e.id_estado = o.id_estado
    WHERE o.id_empresa = @id_empresa AND o.id_orden_compra = @id_compra;
    SELECT dc.id_producto AS IdProducto,p.codigo AS Codigo,p.nombre AS Producto,
        dc.cantidad AS Cantidad,dc.precio_unitario AS PrecioUnitario,dc.subtotal AS Subtotal,
        dc.porcentaje_iva AS PorcentajeIVA,dc.monto_descuento AS MontoDescuento,
        dc.impuesto AS IVA,dc.total AS Total,
        COALESCE(rc.recibida,0) CantidadRecibida,CONVERT(DECIMAL(18,4),dc.cantidad)-COALESCE(rc.recibida,0) CantidadPendiente INTO #detalle
    FROM dbo.DETALLE_ORDEN_COMPRA dc
    INNER JOIN dbo.PRODUCTO p ON p.id_producto = dc.id_producto AND p.id_empresa = @id_empresa
    LEFT JOIN dbo.VW_RecepcionCompra rc ON rc.id_orden_compra=dc.id_orden_compra AND rc.id_producto=dc.id_producto AND rc.id_empresa=@id_empresa
    WHERE dc.id_orden_compra = @id_compra AND EXISTS (SELECT 1 FROM #cabecera);
    IF EXISTS (SELECT 1 FROM #cabecera)
        INSERT dbo.BITACORA(id_usuario,id_empresa,tabla_afectada,registro_id,accion)
        VALUES (@id_usuario,@id_empresa,''ORDEN_COMPRA'',CONVERT(VARCHAR(100),@id_compra),''CONSULTAR'');
    ALTER TABLE #cabecera ADD MotivoFacturacion NVARCHAR(300) NULL,PuedeFacturar BIT NULL;
    UPDATE c SET MotivoFacturacion=CASE
      WHEN EXISTS(SELECT 1 FROM dbo.FACTURA_PROVEEDOR WHERE id_orden_compra=@id_compra AND id_empresa=@id_empresa) THEN N''La compra ya está facturada.''
      WHEN EXISTS(SELECT 1 FROM dbo.CUENTA_POR_PAGAR WHERE id_orden_compra=@id_compra) THEN N''Existe una obligación anterior; requiere revisión financiera.''
      WHEN c.Estado COLLATE Latin1_General_CI_AI<>''Orden de compra'' THEN N''Confirme la orden antes de recibir y facturar.''
      WHEN ISNULL(c.DiasCredito,0)<=0 THEN N''La facturación de contado está bloqueada hasta integrar su liquidación financiera.''
      WHEN c.ConfirmacionLlegada=1 AND c.TieneRecepciones=0 THEN N''La recepción histórica no tiene vínculo verificable. Concilie Inventario antes de registrar nuevas recepciones.''
      WHEN c.RecepcionCompleta=0 THEN N''Complete las recepciones de todos los productos en Inventario.''
      WHEN NOT EXISTS(SELECT 1 FROM dbo.ESTADO WHERE nombre_estado=''Facturada'') OR NOT EXISTS(SELECT 1 FROM dbo.ESTADO WHERE nombre_estado=''Pendiente'') OR NOT EXISTS(SELECT 1 FROM dbo.ESTADO WHERE nombre_estado=''Borrador'') THEN N''Complete los catálogos de estados antes de facturar.''
      WHEN NOT EXISTS(SELECT 1 FROM dbo.CONFIGURACION_CONTABLE cfg JOIN dbo.DIARIO_CONTABLE di ON di.id_diario=cfg.id_diario AND di.id_empresa=cfg.id_empresa JOIN dbo.DISTRIBUCION_ANALITICA da ON da.id_distribucion_analitica=cfg.id_distribucion_analitica AND da.id_empresa=cfg.id_empresa JOIN dbo.ESTADO ed ON ed.id_estado=da.id_estado WHERE cfg.id_empresa=@id_empresa AND cfg.clave=''CUENTA_CXP'' AND di.activo=1 AND di.tipo=''Compras'' AND ed.nombre_estado=''Activo'') THEN N''Complete CUENTA_CXP, el diario de Compras y la distribución contable.''
      WHEN EXISTS(SELECT 1 FROM dbo.CONFIGURACION_CONTABLE cfg LEFT JOIN dbo.CUENTA_CONTABLE ca ON ca.id_cuenta_contable=cfg.id_cuenta_contable AND ca.id_empresa=cfg.id_empresa LEFT JOIN dbo.ESTADO ec ON ec.id_estado=ca.id_estado WHERE cfg.id_empresa=@id_empresa AND cfg.clave IN(''CUENTA_CXP'',''CUENTA_IVA_COMPRAS'',''CUENTA_GASTO_COMPRAS'') AND (ca.id_cuenta_contable IS NULL OR ca.permite_movimientos=0 OR ec.nombre_estado<>''Activo'')) THEN N''Revise las cuentas activas y de movimientos de la configuración de compras.''
      WHEN EXISTS(SELECT 1 FROM dbo.DETALLE_ORDEN_COMPRA d JOIN dbo.PRODUCTO p ON p.id_producto=d.id_producto AND p.id_empresa=@id_empresa LEFT JOIN dbo.CONFIGURACION_CONTABLE cfg ON cfg.id_empresa=@id_empresa AND cfg.clave=''CUENTA_GASTO_COMPRAS'' LEFT JOIN dbo.CUENTA_CONTABLE ca ON ca.id_cuenta_contable=COALESCE(p.id_cuenta_gasto,cfg.id_cuenta_contable) AND ca.id_empresa=@id_empresa LEFT JOIN dbo.ESTADO ec ON ec.id_estado=ca.id_estado WHERE d.id_orden_compra=@id_compra AND (ca.id_cuenta_contable IS NULL OR ca.permite_movimientos=0 OR ec.nombre_estado<>''Activo'')) THEN N''Configure una cuenta de adquisición válida para cada producto o una cuenta de gasto por defecto.''
      WHEN NOT EXISTS(SELECT 1 FROM dbo.PERIODO_CONTABLE pc JOIN dbo.ESTADO ep ON ep.id_estado=pc.id_estado WHERE pc.id_empresa=@id_empresa AND ep.nombre_estado=''Abierto'') THEN N''Abra un período contable antes de facturar. La fecha elegida se validará al guardar.''
      ELSE NULL END FROM #cabecera c;
    UPDATE #cabecera SET PuedeFacturar=CASE WHEN MotivoFacturacion IS NULL THEN 1 ELSE 0 END;
    SELECT * FROM #cabecera;
    SELECT * FROM #detalle ORDER BY IdProducto;
    SELECT TOP (50) b.fecha_accion Fecha,b.accion Accion,u.nombre_usuario Actor
    FROM dbo.BITACORA b JOIN dbo.USUARIO u ON u.id_usuario=b.id_usuario
    WHERE b.id_empresa=@id_empresa AND b.tabla_afectada=''ORDEN_COMPRA''
      AND b.registro_id=CONVERT(VARCHAR(100),@id_compra) AND EXISTS(SELECT 1 FROM #cabecera)
    ORDER BY b.fecha_accion DESC,b.id_bitacora DESC;
    SELECT (SELECT f.id_factura_proveedor IdFacturaProveedor,f.numero_factura Numero,f.fecha_factura Fecha,f.fecha_vencimiento Vencimiento,
      f.dias_credito DiasCredito,f.termino_pago TerminoPago,f.moneda Moneda,f.subtotal Subtotal,f.descuento Descuento,f.impuesto IVA,f.total Total,
      f.id_cuenta_pagar IdCuentaPagar,cp.saldo_pendiente SaldoPendiente,ec.nombre_estado EstadoObligacion,
      COALESCE(av.id_asiento,a.id_asiento) IdAsiento,COALESCE(av.numero_asiento,a.numero_asiento) NumeroAsiento,
      CASE WHEN av.id_asiento IS NULL AND a.es_vigente=0 THEN ''Conciliación pendiente'' ELSE COALESCE(ev.nombre_estado,ea.nombre_estado) END EstadoAsiento,
      JSON_QUERY((SELECT d.id_producto IdProducto,d.codigo Codigo,d.nombre Producto,d.cantidad Cantidad,d.costo_unitario PrecioUnitario,
       d.subtotal Subtotal,d.porcentaje_iva PorcentajeIVA,d.descuento MontoDescuento,d.impuesto IVA,d.total Total FROM dbo.DETALLE_FACTURA_PROVEEDOR d WHERE d.id_factura_proveedor=f.id_factura_proveedor FOR JSON PATH)) Productos
     FROM dbo.FACTURA_PROVEEDOR f JOIN dbo.CUENTA_POR_PAGAR cp ON cp.id_cuenta_pagar=f.id_cuenta_pagar JOIN dbo.ESTADO ec ON ec.id_estado=cp.id_estado
     JOIN dbo.ASIENTO_CONTABLE a ON a.id_asiento=f.id_asiento AND a.id_empresa=f.id_empresa JOIN dbo.ESTADO ea ON ea.id_estado=a.id_estado
     LEFT JOIN dbo.ASIENTO_CONTABLE av ON av.id_empresa=f.id_empresa AND av.tipo_origen=''Compra'' AND av.origen_id=f.id_orden_compra AND av.es_vigente=1
     LEFT JOIN dbo.ESTADO ev ON ev.id_estado=av.id_estado
     WHERE f.id_orden_compra=@id_compra AND f.id_empresa=@id_empresa AND EXISTS(SELECT 1 FROM #cabecera) FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) FacturaJson;
END;
';
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.RegistrarFacturaCompraManual
 @id_orden_compra INT,@id_empresa INT,@id_proveedor INT,@id_usuario INT,@fecha_factura DATETIME2,
 @id_termino_pago INT,@numero_factura_proveedor VARCHAR(50)=NULL AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 IF @fecha_factura IS NULL OR NULLIF(TRIM(@numero_factura_proveedor),'''') IS NULL
 THROW 51221,''Indique el número y la fecha de la factura del proveedor.'',1;
 SET @numero_factura_proveedor=TRIM(@numero_factura_proveedor);
 DECLARE @total DECIMAL(18,2),@proveedor INT,@termino INT,@dias INT,@estado VARCHAR(100),@fecha_vencimiento DATETIME2,
 @pendiente INT,@facturada INT,@cxp INT,@asiento INT,@numero VARCHAR(50),@factura INT;
 BEGIN TRY
 BEGIN TRANSACTION;
 EXEC dbo.ValidarActorCompra @id_empresa,@id_usuario;
 SELECT @total=o.total,@proveedor=o.id_proveedor,@termino=o.id_termino_pago,@dias=o.dias_credito,@estado=e.nombre_estado
 FROM dbo.ORDEN_COMPRA o WITH(UPDLOCK,HOLDLOCK) JOIN dbo.ESTADO e ON e.id_estado=o.id_estado
 WHERE o.id_orden_compra=@id_orden_compra AND o.id_empresa=@id_empresa;
 IF @proveedor IS NULL THROW 51209,''La compra no existe en su empresa.'',1;
 IF @proveedor<>@id_proveedor OR ISNULL(@id_termino_pago,0)<>ISNULL(@termino,0) THROW 51222,''Los datos de proveedor o crédito no coinciden con la orden.'',1;
 SELECT @factura=id_factura_proveedor,@cxp=id_cuenta_pagar,@asiento=id_asiento FROM dbo.FACTURA_PROVEEDOR WITH(UPDLOCK,HOLDLOCK)
 WHERE id_orden_compra=@id_orden_compra AND id_empresa=@id_empresa;
 IF @factura IS NOT NULL BEGIN
 IF NOT EXISTS(SELECT 1 FROM dbo.FACTURA_PROVEEDOR WHERE id_factura_proveedor=@factura AND numero_factura=@numero_factura_proveedor AND fecha_factura=@fecha_factura)
 THROW 51223,''La orden ya tiene otra factura del proveedor.'',1;
 END ELSE BEGIN
 IF @dias IS NULL OR @dias<=0 THROW 51224,''Las compras de contado permanecen bloqueadas hasta integrar su liquidación financiera.'',1;
 IF @estado COLLATE Latin1_General_CI_AI<>''Orden de compra'' THROW 51210,''La orden no admite facturación en su estado actual.'',1;
 IF @total IS NULL OR @total<=0 THROW 51222,''El importe histórico de la orden no es válido.'',1;
 IF dbo.CompraRecepcionCompleta(@id_empresa,@id_orden_compra)<>1 THROW 51225,''Complete la recepción verificable de todos los productos antes de facturar.'',1;
 IF EXISTS(SELECT 1 FROM dbo.CUENTA_POR_PAGAR WITH(UPDLOCK,HOLDLOCK) WHERE id_orden_compra=@id_orden_compra)
 THROW 51223,''La orden ya tiene una obligación financiera. No se creará otra.'',1;
 IF EXISTS(SELECT 1 FROM dbo.FACTURA_PROVEEDOR WITH(UPDLOCK,HOLDLOCK) WHERE id_empresa=@id_empresa AND id_proveedor=@proveedor AND numero_factura=@numero_factura_proveedor)
 THROW 51223,''Ese número de factura ya está registrado para el proveedor.'',1;
 IF (SELECT COUNT(*) FROM dbo.ESTADO WHERE nombre_estado=''Pendiente'')<>1 OR (SELECT COUNT(*) FROM dbo.ESTADO WHERE nombre_estado=''Facturada'')<>1
 THROW 51508,''Configure los estados Pendiente y Facturada sin duplicados.'',1;
 SELECT @pendiente=id_estado FROM dbo.ESTADO WHERE nombre_estado=''Pendiente'';
 SELECT @facturada=id_estado FROM dbo.ESTADO WHERE nombre_estado=''Facturada'';
 IF @dias>DATEDIFF(DAY,@fecha_factura,CONVERT(DATETIME2,''9999-12-31'')) THROW 51222,''La fecha y el plazo exceden el rango permitido.'',1;
 SET @fecha_vencimiento=DATEADD(DAY,@dias,@fecha_factura);
 EXEC dbo.ValidarPeriodoContable @id_empresa,@fecha_factura;
 INSERT dbo.CUENTA_POR_PAGAR(id_orden_compra,id_proveedor,fecha_emision,fecha_vencimiento,monto_original,saldo_pendiente,id_estado)
 VALUES(@id_orden_compra,@proveedor,@fecha_factura,@fecha_vencimiento,@total,@total,@pendiente);
 SET @cxp=CONVERT(INT,SCOPE_IDENTITY());
 UPDATE dbo.ORDEN_COMPRA SET id_estado=@facturada,confirmacion_llegada=1,fecha_modificacion=SYSDATETIME()
 WHERE id_orden_compra=@id_orden_compra AND id_empresa=@id_empresa;
 EXEC dbo.GenerarAsientoOperacion @empresa=@id_empresa,@actor=@id_usuario,@tipo=''Compra'',@origen=@id_orden_compra,@asiento=@asiento OUTPUT;
 INSERT dbo.FACTURA_PROVEEDOR(id_empresa,id_orden_compra,id_proveedor,id_usuario,numero_factura,fecha_factura,fecha_vencimiento,
 moneda,dias_credito,termino_pago,subtotal,descuento,impuesto,total,id_cuenta_pagar,id_asiento)
 SELECT @id_empresa,@id_orden_compra,@proveedor,@id_usuario,@numero_factura_proveedor,@fecha_factura,@fecha_vencimiento,
 em.moneda_base,o.dias_credito,o.termino_pago_nombre,o.subtotal,COALESCE(o.monto_descuento,0),o.impuesto,o.total,@cxp,@asiento
 FROM dbo.ORDEN_COMPRA o JOIN dbo.EMPRESA em ON em.id_empresa=o.id_empresa WHERE o.id_orden_compra=@id_orden_compra AND o.id_empresa=@id_empresa;
 SET @factura=CONVERT(INT,SCOPE_IDENTITY());
 INSERT dbo.DETALLE_FACTURA_PROVEEDOR(id_factura_proveedor,id_producto,codigo,nombre,cantidad,costo_unitario,subtotal,porcentaje_iva,descuento,impuesto,total)
 SELECT @factura,d.id_producto,p.codigo,p.nombre,d.cantidad,d.precio_unitario,d.subtotal,d.porcentaje_iva,d.monto_descuento,d.impuesto,d.total
 FROM dbo.DETALLE_ORDEN_COMPRA d JOIN dbo.PRODUCTO p ON p.id_producto=d.id_producto AND p.id_empresa=@id_empresa WHERE d.id_orden_compra=@id_orden_compra;
 -- Conservar el evento financiero utilizado por los consumidores de auditoría existentes.
 INSERT dbo.BITACORA(id_usuario,id_empresa,tabla_afectada,registro_id,accion,valor_nuevo)
 VALUES(@id_usuario,@id_empresa,''CUENTA_POR_PAGAR'',CONVERT(VARCHAR(100),@cxp),''CREAR_FACTURA_COMPRA_MANUAL'',
 (SELECT @id_orden_compra id_orden_compra,@proveedor id_proveedor,@cxp id_cuenta_pagar,@total monto_total,
 @fecha_factura fecha_factura,@fecha_vencimiento fecha_vencimiento,@termino id_termino_pago,@numero_factura_proveedor numero_factura_proveedor,@asiento id_asiento,@factura id_factura_proveedor FOR JSON PATH,WITHOUT_ARRAY_WRAPPER));
 INSERT dbo.BITACORA(id_usuario,id_empresa,tabla_afectada,registro_id,accion,valor_nuevo)
 VALUES(@id_usuario,@id_empresa,''ORDEN_COMPRA'',CONVERT(VARCHAR(100),@id_orden_compra),''FACTURAR_COMPRA_CREDITO'',
 (SELECT @factura facturaProveedor,@cxp cuentaPagar,@asiento asiento,@numero_factura_proveedor numeroProveedor FOR JSON PATH,WITHOUT_ARRAY_WRAPPER));
 END;
 COMMIT;
 SELECT f.id_factura_proveedor IdFacturaProveedor,f.id_cuenta_pagar IdCuentaPagar,f.id_orden_compra IdOrdenCompra,f.id_proveedor IdProveedor,
 f.total MontoOriginal,cp.saldo_pendiente SaldoPendiente,f.fecha_vencimiento FechaVencimiento,cp.id_estado IdEstado,e.nombre_estado NombreEstado,
 COALESCE(av.numero_asiento,a.numero_asiento) NumeroAsiento,COALESCE(av.id_asiento,f.id_asiento) IdAsiento
 FROM dbo.FACTURA_PROVEEDOR f JOIN dbo.CUENTA_POR_PAGAR cp ON cp.id_cuenta_pagar=f.id_cuenta_pagar JOIN dbo.ESTADO e ON e.id_estado=cp.id_estado
 JOIN dbo.ASIENTO_CONTABLE a ON a.id_asiento=f.id_asiento AND a.id_empresa=f.id_empresa
 LEFT JOIN dbo.ASIENTO_CONTABLE av ON av.id_empresa=f.id_empresa AND av.tipo_origen=''Compra'' AND av.origen_id=f.id_orden_compra AND av.es_vigente=1
 WHERE f.id_factura_proveedor=@factura AND f.id_empresa=@id_empresa;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH
END;
';
 COMMIT TRANSACTION;
 -- Revisar orígenes históricos sin una versión vigente; no se reconstruyen automáticamente.
 SELECT a.id_empresa,a.tipo_origen,a.origen_id FROM dbo.ASIENTO_CONTABLE a
 WHERE a.tipo_origen IN('Compra','CobroVenta') GROUP BY a.id_empresa,a.tipo_origen,a.origen_id
 HAVING SUM(CASE WHEN a.es_vigente=1 THEN 1 ELSE 0 END)=0;
END TRY
BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
