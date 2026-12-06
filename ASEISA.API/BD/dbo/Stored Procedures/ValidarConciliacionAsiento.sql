CREATE PROCEDURE dbo.ValidarConciliacionAsiento
 @empresa INT,@tipo VARCHAR(50),@origen INT,@lineas NVARCHAR(MAX),@snapshot NVARCHAR(MAX)=NULL OUTPUT
AS
BEGIN
 SET NOCOUNT ON;
 IF @@TRANCOUNT=0 THROW 51500,'La conciliación requiere una transacción.',1;
 IF @tipo IS NULL OR @tipo NOT IN('Compra','CobroVenta') RETURN;
 DECLARE @total DECIMAL(18,2),@impuesto DECIMAL(18,2)=0,@control INT,@iva INT,@banco INT,@historico BIT=CASE WHEN @snapshot IS NULL THEN 0 ELSE 1 END;
 IF @tipo='Compra'
 BEGIN
  IF (SELECT COUNT(*) FROM dbo.CUENTA_POR_PAGAR WHERE id_orden_compra=@origen)<>1
   THROW 51507,'La compra debe tener una única obligación.',1;
  IF dbo.CompraRecepcionCompleta(@empresa,@origen)<>1 THROW 51507,'La compra requiere recepción completa.',1;
  SELECT @total=oc.total FROM dbo.ORDEN_COMPRA oc WITH(HOLDLOCK)
   JOIN dbo.ESTADO e ON e.id_estado=oc.id_estado
   JOIN dbo.CUENTA_POR_PAGAR cp WITH(HOLDLOCK) ON cp.id_orden_compra=oc.id_orden_compra
   JOIN dbo.PROVEEDOR pr ON pr.id_proveedor=cp.id_proveedor AND pr.id_empresa=oc.id_empresa
   WHERE oc.id_empresa=@empresa AND oc.id_orden_compra=@origen AND e.nombre_estado='Facturada'
    AND cp.monto_original=oc.total;
  SELECT @impuesto=COALESCE(SUM(impuesto),0) FROM dbo.DETALLE_ORDEN_COMPRA WHERE id_orden_compra=@origen;
  IF EXISTS(SELECT 1 FROM dbo.FACTURA_PROVEEDOR WHERE id_empresa=@empresa AND id_orden_compra=@origen)
   SELECT @impuesto=impuesto,@total=CASE WHEN total=@total THEN total END FROM dbo.FACTURA_PROVEEDOR WITH(HOLDLOCK) WHERE id_empresa=@empresa AND id_orden_compra=@origen;
  SELECT @control=id_cuenta_contable FROM dbo.CONFIGURACION_CONTABLE WITH(HOLDLOCK) WHERE id_empresa=@empresa AND clave='CUENTA_CXP';
  SELECT @iva=id_cuenta_contable FROM dbo.CONFIGURACION_CONTABLE WITH(HOLDLOCK) WHERE id_empresa=@empresa AND clave='CUENTA_IVA_COMPRAS';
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
   WHERE p.id_pago_cliente=@origen AND v.id_empresa=@empresa AND ef.nombre_estado IN('Emitida','Pagada') AND ep.nombre_estado='Activo';
  SELECT @control=id_cuenta_contable FROM dbo.CONFIGURACION_CONTABLE WITH(HOLDLOCK) WHERE id_empresa=@empresa AND clave='CUENTA_CXC';
  IF @banco IS NULL AND EXISTS(SELECT 1 FROM dbo.PAGO_CLIENTE WHERE id_pago_cliente=@origen AND id_cuenta_bancaria IS NULL)
   SELECT @banco=id_cuenta_contable FROM dbo.CONFIGURACION_CONTABLE WITH(HOLDLOCK) WHERE id_empresa=@empresa AND clave='CUENTA_EFECTIVO_COBRO';
 END;
 IF @total IS NULL OR @total<=0 OR @impuesto<0 OR @impuesto>@total THROW 51507,'La operación comercial no permite conciliación.',1;
 IF @historico=1
 BEGIN
  IF ISJSON(@snapshot)<>1 OR ISNULL(JSON_VALUE(@snapshot,'$.origen'),'')<>@tipo
   OR ISNULL(TRY_CONVERT(INT,JSON_VALUE(@snapshot,'$.origenId')),-1)<>@origen
   OR ISNULL(TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(@snapshot,'$.total')),-1)<>@total
   OR ISNULL(TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(@snapshot,'$.impuesto')),-1)<>@impuesto
   THROW 51507,'El origen cambió respecto a su conciliación histórica.',1;
  SELECT @control=TRY_CONVERT(INT,JSON_VALUE(@snapshot,'$.cuentaControl')),
   @iva=TRY_CONVERT(INT,JSON_VALUE(@snapshot,'$.cuentaImpuesto'));
  -- La cuenta bancaria del pago es parte de su origen, no una cuenta editable.
  IF @tipo='CobroVenta' AND ISNULL(@banco,0)<>ISNULL(TRY_CONVERT(INT,JSON_VALUE(@snapshot,'$.cuentaBanco')),0)
   THROW 51507,'La cuenta bancaria del pago cambió.',1;
 END;
 IF @control IS NULL OR (@tipo='CobroVenta' AND @banco IS NULL) THROW 51508,'Configure las cuentas de control del origen.',1;
 IF @control=@iva OR @control=@banco THROW 51502,'Las cuentas de control deben ser diferentes.',1;
 IF ISJSON(@lineas)<>1 THROW 51502,'Indique líneas contables válidas.',1;
 DECLARE @l TABLE(cuenta INT,debe DECIMAL(18,2),haber DECIMAL(18,2));
 INSERT @l SELECT cuenta,debe,haber FROM OPENJSON(@lineas) WITH(cuenta INT,debe DECIMAL(18,2),haber DECIMAL(18,2));
 IF EXISTS(SELECT 1 FROM @l WHERE cuenta IS NULL OR debe IS NULL OR haber IS NULL OR debe<0 OR haber<0 OR (debe=0 AND haber=0) OR (debe>0 AND haber>0))
  THROW 51502,'Las líneas contables no son válidas.',1;
 IF (SELECT COALESCE(SUM(debe),0) FROM @l)<>@total OR (SELECT COALESCE(SUM(haber),0) FROM @l)<>@total
  THROW 51502,'Los importes deben coincidir con la operación comercial.',1;
 IF (SELECT COALESCE(SUM(haber),0) FROM @l WHERE cuenta=@control)<>@total
  OR (SELECT COALESCE(SUM(debe),0) FROM @l WHERE cuenta=@control)<>0
  THROW 51502,'La obligación o cuenta por cobrar debe conservar su cuenta e importe.',1;
 IF @tipo='Compra' AND @iva IS NOT NULL AND
  ((SELECT COALESCE(SUM(debe),0) FROM @l WHERE cuenta=@iva)<>@impuesto OR (SELECT COALESCE(SUM(haber),0) FROM @l WHERE cuenta=@iva)<>0)
  THROW 51502,'El IVA debe conservar su cuenta e importe de origen.',1;
 IF @tipo='CobroVenta' AND
  ((SELECT COALESCE(SUM(debe),0) FROM @l WHERE cuenta=@banco)<>@total OR (SELECT COALESCE(SUM(haber),0) FROM @l WHERE cuenta=@banco)<>0)
  THROW 51502,'El cobro debe conservar la cuenta bancaria o de efectivo y su importe.',1;
 IF @historico=0
  SET @snapshot=(SELECT @tipo origen,@origen origenId,@total total,@impuesto impuesto,@control cuentaControl,@iva cuentaImpuesto,@banco cuentaBanco FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES);
END;
