CREATE PROCEDURE dbo.RegistrarFacturaCompraManual
 @id_orden_compra INT,@id_empresa INT,@id_proveedor INT,@id_usuario INT,@fecha_factura DATETIME2,
 @id_termino_pago INT,@numero_factura_proveedor VARCHAR(50)=NULL AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 IF @fecha_factura IS NULL OR NULLIF(TRIM(@numero_factura_proveedor),'') IS NULL
 THROW 51221,'Indique el número y la fecha de la factura del proveedor.',1;
 SET @numero_factura_proveedor=TRIM(@numero_factura_proveedor);
 DECLARE @total DECIMAL(18,2),@proveedor INT,@termino INT,@dias INT,@estado VARCHAR(100),@fecha_vencimiento DATETIME2,
 @pendiente INT,@facturada INT,@cxp INT,@asiento INT,@numero VARCHAR(50),@factura INT;
 BEGIN TRY
 BEGIN TRANSACTION;
 EXEC dbo.ValidarActorCompra @id_empresa,@id_usuario;
 SELECT @total=o.total,@proveedor=o.id_proveedor,@termino=o.id_termino_pago,@dias=o.dias_credito,@estado=e.nombre_estado
 FROM dbo.ORDEN_COMPRA o WITH(UPDLOCK,HOLDLOCK) JOIN dbo.ESTADO e ON e.id_estado=o.id_estado
 WHERE o.id_orden_compra=@id_orden_compra AND o.id_empresa=@id_empresa;
 IF @proveedor IS NULL THROW 51209,'La compra no existe en su empresa.',1;
 IF @proveedor<>@id_proveedor OR ISNULL(@id_termino_pago,0)<>ISNULL(@termino,0) THROW 51222,'Los datos de proveedor o crédito no coinciden con la orden.',1;
 SELECT @factura=id_factura_proveedor,@cxp=id_cuenta_pagar,@asiento=id_asiento FROM dbo.FACTURA_PROVEEDOR WITH(UPDLOCK,HOLDLOCK)
 WHERE id_orden_compra=@id_orden_compra AND id_empresa=@id_empresa;
 IF @factura IS NOT NULL BEGIN
 IF NOT EXISTS(SELECT 1 FROM dbo.FACTURA_PROVEEDOR WHERE id_factura_proveedor=@factura AND numero_factura=@numero_factura_proveedor AND fecha_factura=@fecha_factura)
 THROW 51223,'La orden ya tiene otra factura del proveedor.',1;
 END ELSE BEGIN
 IF @dias IS NULL OR @dias<=0 THROW 51224,'Las compras de contado permanecen bloqueadas hasta integrar su liquidación financiera.',1;
 IF @estado COLLATE Latin1_General_CI_AI<>'Orden de compra' THROW 51210,'La orden no admite facturación en su estado actual.',1;
 IF @total IS NULL OR @total<=0 THROW 51222,'El importe histórico de la orden no es válido.',1;
 IF dbo.CompraRecepcionCompleta(@id_empresa,@id_orden_compra)<>1 THROW 51225,'Complete la recepción verificable de todos los productos antes de facturar.',1;
 IF EXISTS(SELECT 1 FROM dbo.CUENTA_POR_PAGAR WITH(UPDLOCK,HOLDLOCK) WHERE id_orden_compra=@id_orden_compra)
 THROW 51223,'La orden ya tiene una obligación financiera. No se creará otra.',1;
 IF EXISTS(SELECT 1 FROM dbo.FACTURA_PROVEEDOR WITH(UPDLOCK,HOLDLOCK) WHERE id_empresa=@id_empresa AND id_proveedor=@proveedor AND numero_factura=@numero_factura_proveedor)
 THROW 51223,'Ese número de factura ya está registrado para el proveedor.',1;
 IF (SELECT COUNT(*) FROM dbo.ESTADO WHERE nombre_estado='Pendiente')<>1 OR (SELECT COUNT(*) FROM dbo.ESTADO WHERE nombre_estado='Facturada')<>1
 THROW 51508,'Configure los estados Pendiente y Facturada sin duplicados.',1;
 SELECT @pendiente=id_estado FROM dbo.ESTADO WHERE nombre_estado='Pendiente';
 SELECT @facturada=id_estado FROM dbo.ESTADO WHERE nombre_estado='Facturada';
 IF @dias>DATEDIFF(DAY,@fecha_factura,CONVERT(DATETIME2,'9999-12-31')) THROW 51222,'La fecha y el plazo exceden el rango permitido.',1;
 SET @fecha_vencimiento=DATEADD(DAY,@dias,@fecha_factura);
 EXEC dbo.ValidarPeriodoContable @id_empresa,@fecha_factura;
 INSERT dbo.CUENTA_POR_PAGAR(id_orden_compra,id_proveedor,fecha_emision,fecha_vencimiento,monto_original,saldo_pendiente,id_estado)
 VALUES(@id_orden_compra,@proveedor,@fecha_factura,@fecha_vencimiento,@total,@total,@pendiente);
 SET @cxp=CONVERT(INT,SCOPE_IDENTITY());
 UPDATE dbo.ORDEN_COMPRA SET id_estado=@facturada,confirmacion_llegada=1,fecha_modificacion=SYSDATETIME()
 WHERE id_orden_compra=@id_orden_compra AND id_empresa=@id_empresa;
 EXEC dbo.GenerarAsientoOperacion @empresa=@id_empresa,@actor=@id_usuario,@tipo='Compra',@origen=@id_orden_compra,@asiento=@asiento OUTPUT;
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
 VALUES(@id_usuario,@id_empresa,'CUENTA_POR_PAGAR',CONVERT(VARCHAR(100),@cxp),'CREAR_FACTURA_COMPRA_MANUAL',
 (SELECT @id_orden_compra id_orden_compra,@proveedor id_proveedor,@cxp id_cuenta_pagar,@total monto_total,
 @fecha_factura fecha_factura,@fecha_vencimiento fecha_vencimiento,@termino id_termino_pago,@numero_factura_proveedor numero_factura_proveedor,@asiento id_asiento,@factura id_factura_proveedor FOR JSON PATH,WITHOUT_ARRAY_WRAPPER));
 INSERT dbo.BITACORA(id_usuario,id_empresa,tabla_afectada,registro_id,accion,valor_nuevo)
 VALUES(@id_usuario,@id_empresa,'ORDEN_COMPRA',CONVERT(VARCHAR(100),@id_orden_compra),'FACTURAR_COMPRA_CREDITO',
 (SELECT @factura facturaProveedor,@cxp cuentaPagar,@asiento asiento,@numero_factura_proveedor numeroProveedor FOR JSON PATH,WITHOUT_ARRAY_WRAPPER));
 END;
 COMMIT;
 SELECT f.id_factura_proveedor IdFacturaProveedor,f.id_cuenta_pagar IdCuentaPagar,f.id_orden_compra IdOrdenCompra,f.id_proveedor IdProveedor,
 f.total MontoOriginal,cp.saldo_pendiente SaldoPendiente,f.fecha_vencimiento FechaVencimiento,cp.id_estado IdEstado,e.nombre_estado NombreEstado,
 COALESCE(av.numero_asiento,a.numero_asiento) NumeroAsiento,COALESCE(av.id_asiento,f.id_asiento) IdAsiento
 FROM dbo.FACTURA_PROVEEDOR f JOIN dbo.CUENTA_POR_PAGAR cp ON cp.id_cuenta_pagar=f.id_cuenta_pagar JOIN dbo.ESTADO e ON e.id_estado=cp.id_estado
 JOIN dbo.ASIENTO_CONTABLE a ON a.id_asiento=f.id_asiento AND a.id_empresa=f.id_empresa
 LEFT JOIN dbo.ASIENTO_CONTABLE av ON av.id_empresa=f.id_empresa AND av.tipo_origen='Compra' AND av.origen_id=f.id_orden_compra AND av.es_vigente=1
 WHERE f.id_factura_proveedor=@factura AND f.id_empresa=@id_empresa;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH
END;
