CREATE PROCEDURE dbo.GenerarAsientoOperacion @empresa INT,@actor INT,@tipo VARCHAR(50),@origen INT,@asiento INT=NULL OUTPUT AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 IF @@TRANCOUNT=0 THROW 51500,'La generación requiere la transacción de la operación comercial.',1;
 IF @tipo='Compra' EXEC dbo.ValidarActorCompra @empresa,@actor; ELSE EXEC dbo.ValidarActorContable @empresa,@actor;
 DECLARE @fecha DATE,@referencia NVARCHAR(150),@contacto NVARCHAR(200),@diario INT,@distribucion INT,@cuenta INT,@iva INT,@gasto INT,@moneda VARCHAR(10),@base VARCHAR(10),@total DECIMAL(18,2),@lineas NVARCHAR(MAX);
 SELECT @base=moneda_base FROM dbo.EMPRESA WHERE id_empresa=@empresa;
 DECLARE @l TABLE(cuenta INT,distribucion INT,descripcion VARCHAR(500),debe DECIMAL(18,2),haber DECIMAL(18,2));
 IF @tipo='Compra' BEGIN
 IF dbo.CompraRecepcionCompleta(@empresa,@origen)<>1 OR NOT EXISTS(SELECT 1 FROM dbo.ORDEN_COMPRA o JOIN dbo.ESTADO e ON e.id_estado=o.id_estado JOIN dbo.CUENTA_POR_PAGAR cp ON cp.id_orden_compra=o.id_orden_compra WHERE o.id_orden_compra=@origen AND o.id_empresa=@empresa AND o.dias_credito>0 AND e.nombre_estado='Facturada') THROW 51225,'La compra requiere recepción completa y reconocimiento a crédito.',1;
 SELECT @fecha=CONVERT(DATE,oc.fecha_modificacion),@referencia=oc.numero_orden,@contacto=p.nombre_razon_social,@total=oc.total FROM dbo.ORDEN_COMPRA oc WITH(UPDLOCK,HOLDLOCK) JOIN dbo.PROVEEDOR p ON p.id_proveedor=oc.id_proveedor AND p.id_empresa=oc.id_empresa WHERE oc.id_empresa=@empresa AND oc.id_orden_compra=@origen;
 -- Fecha real de la obligación, no la fecha de la cotización o la orden.
 SELECT @fecha=CONVERT(DATE,cp.fecha_emision) FROM dbo.CUENTA_POR_PAGAR cp WHERE cp.id_orden_compra=@origen;
 SELECT @cuenta=id_cuenta_contable,@diario=id_diario,@distribucion=id_distribucion_analitica FROM dbo.CONFIGURACION_CONTABLE WITH(HOLDLOCK) WHERE id_empresa=@empresa AND clave='CUENTA_CXP';
 SELECT @iva=id_cuenta_contable FROM dbo.CONFIGURACION_CONTABLE WITH(HOLDLOCK) WHERE id_empresa=@empresa AND clave='CUENTA_IVA_COMPRAS';
 SELECT @gasto=id_cuenta_contable FROM dbo.CONFIGURACION_CONTABLE WITH(HOLDLOCK) WHERE id_empresa=@empresa AND clave='CUENTA_GASTO_COMPRAS';
 SET @moneda=@base;
 IF @cuenta IS NULL OR @diario IS NULL OR @distribucion IS NULL THROW 51508,'Configure CUENTA_CXP, diario y distribución para compras.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.DIARIO_CONTABLE WHERE id_diario=@diario AND id_empresa=@empresa AND tipo='Compras' AND activo=1)THROW 51508,'Configure un diario activo de Compras.',1;
 INSERT @l SELECT COALESCE(p.id_cuenta_gasto,@gasto),@distribucion,'Adquisición de compra',SUM(COALESCE(d.total,d.subtotal))-CASE WHEN @iva IS NOT NULL THEN SUM(COALESCE(d.impuesto,0)) ELSE 0 END,0 FROM dbo.DETALLE_ORDEN_COMPRA d JOIN dbo.PRODUCTO p ON p.id_producto=d.id_producto AND p.id_empresa=@empresa WHERE d.id_orden_compra=@origen GROUP BY COALESCE(p.id_cuenta_gasto,@gasto) HAVING SUM(COALESCE(d.total,d.subtotal))-CASE WHEN @iva IS NOT NULL THEN SUM(COALESCE(d.impuesto,0)) ELSE 0 END>0;
 IF @iva IS NOT NULL AND EXISTS(SELECT 1 FROM dbo.DETALLE_ORDEN_COMPRA WHERE id_orden_compra=@origen AND impuesto>0)INSERT @l SELECT @iva,@distribucion,'IVA de compra',SUM(impuesto),0 FROM dbo.DETALLE_ORDEN_COMPRA WHERE id_orden_compra=@origen;
 INSERT @l VALUES(@cuenta,@distribucion,'Obligación por factura de compra',0,@total);
 END ELSE IF @tipo='CobroVenta' BEGIN
 DECLARE @banco INT,@cxc INT;
 SELECT @fecha=CONVERT(DATE,p.fecha_pago),@total=p.monto,@banco=p.id_cuenta_bancaria,@referencia=COALESCE(p.referencia,CONVERT(VARCHAR(30),p.id_pago_cliente)),@contacto=cl.nombre_razon_social,@moneda=v.moneda FROM dbo.PAGO_CLIENTE p WITH(UPDLOCK,HOLDLOCK) JOIN dbo.CUENTA_POR_COBRAR c ON c.id_cuenta_cobrar=p.id_cuenta_cobrar JOIN dbo.VENTAS v ON v.id_venta=c.id_venta JOIN dbo.CLIENTE cl ON cl.id_cliente=v.id_cliente AND cl.id_empresa=v.id_empresa WHERE p.id_pago_cliente=@origen AND v.id_empresa=@empresa;
 -- La cuenta de control no determina el diario de la operación financiera.
 SELECT @cxc=id_cuenta_contable FROM dbo.CONFIGURACION_CONTABLE WITH(HOLDLOCK) WHERE id_empresa=@empresa AND clave='CUENTA_CXC';
 IF @cxc IS NULL OR NOT EXISTS(SELECT 1 FROM dbo.CUENTA_CONTABLE c WITH(HOLDLOCK) JOIN dbo.ESTADO e ON e.id_estado=c.id_estado WHERE c.id_cuenta_contable=@cxc AND c.id_empresa=@empresa AND c.permite_movimientos=1 AND e.nombre_estado='Activo') THROW 51525,'Configure la cuenta de control CxC.',1;
 SELECT @diario=id_diario,@distribucion=id_distribucion_analitica FROM dbo.CONFIGURACION_CONTABLE WITH(HOLDLOCK) WHERE id_empresa=@empresa AND clave='CIRCUITO_COBROS';
 IF @diario IS NULL OR @distribucion IS NULL THROW 51520,'Configure el circuito de cobros, diario y distribución.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.DIARIO_CONTABLE WITH(HOLDLOCK) WHERE id_diario=@diario AND id_empresa=@empresa AND tipo='Bancos' AND activo=1)THROW 51521,'El circuito de cobros requiere un diario activo de Bancos.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.DISTRIBUCION_ANALITICA d WITH(HOLDLOCK) JOIN dbo.ESTADO e ON e.id_estado=d.id_estado WHERE d.id_empresa=@empresa AND d.id_distribucion_analitica=@distribucion AND e.nombre_estado='Activo')THROW 51527,'La distribución del circuito de cobros no está disponible.',1;
 IF @banco IS NOT NULL SELECT @cuenta=b.id_cuenta_contable FROM dbo.CUENTA_BANCARIA b JOIN dbo.ESTADO e ON e.id_estado=b.id_estado WHERE b.id_empresa=@empresa AND b.id_cuenta_bancaria=@banco AND e.nombre_estado='Activo';
 ELSE SELECT @cuenta=id_cuenta_contable FROM dbo.CONFIGURACION_CONTABLE WHERE id_empresa=@empresa AND clave='CUENTA_EFECTIVO_COBRO';
 IF @cuenta IS NULL OR NOT EXISTS(SELECT 1 FROM dbo.CUENTA_CONTABLE c WITH(HOLDLOCK) JOIN dbo.ESTADO e ON e.id_estado=c.id_estado WHERE c.id_cuenta_contable=@cuenta AND c.id_empresa=@empresa AND c.permite_movimientos=1 AND e.nombre_estado='Activo') THROW 51522,'Configure una cuenta bancaria válida o la cuenta de efectivo del cobro.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.PAGO_CLIENTE pc JOIN dbo.CUENTA_POR_COBRAR cc ON cc.id_cuenta_cobrar=pc.id_cuenta_cobrar JOIN dbo.FACTURA f ON f.id_venta=cc.id_venta JOIN dbo.ASIENTO_CONTABLE a ON a.id_empresa=f.id_empresa AND a.tipo_origen='Factura' AND a.numero_asiento=CONCAT('AST-FAC-',f.id_factura) JOIN dbo.ESTADO e ON e.id_estado=a.id_estado WHERE pc.id_pago_cliente=@origen AND f.id_empresa=@empresa AND e.nombre_estado IN('Contabilizado','Activo','Emitida'))THROW 51523,'El cobro requiere una factura reconocida contablemente.',1;
 -- No se dispone de una convención persistida de moneda de banco/base histórica para convertir con seguridad.
 IF NULLIF(@moneda,'') IS NULL OR @moneda<>@base THROW 51524,'El cobro necesita conversión histórica de moneda antes de contabilizarse.',1;
 INSERT @l VALUES(@cuenta,@distribucion,'Cobro de venta',@total,0),(@cxc,@distribucion,'Cancelación de cuenta por cobrar',0,@total);
 END ELSE THROW 51502,'El evento contable no está admitido.',1;
 IF @fecha IS NULL OR @total IS NULL OR @total<=0 THROW 51502,'La operación contable de origen no es válida.',1;
 EXEC dbo.ValidarPeriodoContable @empresa,@fecha;
 SELECT @asiento=id_asiento FROM dbo.ASIENTO_CONTABLE WITH(UPDLOCK,HOLDLOCK) WHERE id_empresa=@empresa AND tipo_origen=@tipo AND origen_id=@origen AND es_vigente=1;
 IF @asiento IS NOT NULL BEGIN
 IF EXISTS(SELECT 1 FROM dbo.ASIENTO_CONTABLE WHERE id_asiento_revertido=@asiento) THROW 51507,'El origen requiere resolver su corrección contable.',1;
 RETURN;END;
 -- Una OC antigua ya contabilizada por el generador anterior no se vuelve a reconocer.
 IF @tipo='Compra' AND EXISTS(SELECT 1 FROM dbo.ASIENTO_CONTABLE WHERE id_empresa=@empresa AND tipo_origen='Compra' AND numero_asiento=CONCAT('AST-CXP-',@origen))THROW 51506,'La compra ya tiene un asiento histórico.',1;
 SET @lineas=(SELECT * FROM @l FOR JSON PATH);
 DECLARE @comercial BIT=CASE WHEN @tipo='Compra' THEN 1 ELSE 0 END;
 EXEC dbo.GuardarAsientoContable @generacion_compra=@comercial,@empresa=@empresa,@actor=@actor,@diario=@diario,@fecha=@fecha,@referencia=@referencia,@contacto=@contacto,@lineas=@lineas,@origen=@tipo,@origen_id=@origen,@id_resultado=@asiento OUTPUT,@devolver=0;
 UPDATE dbo.ASIENTO_CONTABLE SET moneda_documento=@moneda,tipo_cambio_historico=1 WHERE id_asiento=@asiento AND id_empresa=@empresa;
END;