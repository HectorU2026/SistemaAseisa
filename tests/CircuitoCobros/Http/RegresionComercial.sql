IF ISNULL(CONVERT(int,SERVERPROPERTY('IsLocalDB')),0)<>1 OR DB_NAME() NOT LIKE N'ASEISA[_]Cobros[_]Pruebas[_]%' THROW 51000,'Sólo LocalDB sintética autorizada.',1;
DECLARE @activo INT=(SELECT id_estado FROM dbo.ESTADO WHERE nombre_estado='Activo');
SET XACT_ABORT ON;
IF NOT EXISTS(SELECT 1 FROM dbo.COTIZACION WHERE numero_cotizacion='COT-REGRESION' AND id_empresa=1)
BEGIN
BEGIN TRANSACTION;

INSERT dbo.COTIZACION(id_empresa,id_cliente,numero_cotizacion,fecha_emision,moneda,tipo_cambio,subtotal,impuesto,descuento,total,id_estado_cotizacion)
SELECT 1,1,'COT-REGRESION','20261208','CRC',1,95000,12350,0,107350,id_estado_cotizacion FROM dbo.ESTADO_COTIZACION WHERE nombre_estado='Orden de Venta';
DECLARE @cot INT=SCOPE_IDENTITY();
INSERT dbo.DETALLE_COTIZACION(id_cotizacion,id_producto,cantidad,precio_unitario,porcentaje_descuento,porcentaje_impuesto,subtotal) VALUES(@cot,1,1,95000,0,13,95000);
COMMIT;
EXEC dbo.FacturarOrdenDeVenta @id_cotizacion=@cot,@id_empresa=1,@id_cliente=1,@id_usuario=1,@numero_venta='VENTA-REGRESION',@numero_factura='IGNORADO',@tipo_factura='Crédito',@condicion_venta='Crédito',@moneda='CRC',@tipo_cambio=1,@subtotal=95000,@impuesto=12350,@descuento=0,@total=107350,@fecha_factura='20261208';

END;
IF NOT EXISTS(SELECT 1 FROM dbo.ORDEN_COMPRA WHERE numero_orden='OC-REGRESION' AND id_empresa=1)
BEGIN
BEGIN TRANSACTION;
INSERT dbo.BODEGA(id_empresa,codigo,nombre,id_estado) VALUES(1,'B-SINT','Bodega sintética',@activo);
DECLARE @bodega INT=SCOPE_IDENTITY();
INSERT dbo.CONTACTO(id_empresa,cedula,nombre,correo,telefono,pais,provincia,canton,distrito,detalle_direccion,rol_contacto,id_estado) VALUES(1,'3101000001','Proveedor de prueba','prov@example.invalid','12345678','Costa Rica','Provincia sintética','Cantón sintético','Distrito sintético','Dirección sintética','Proveedor',@activo);
DECLARE @contacto INT=SCOPE_IDENTITY();
INSERT dbo.ORDEN_COMPRA(id_empresa,id_proveedor,id_usuario_solicitante,numero_orden,fecha_emision,subtotal,impuesto,total,id_estado,dias_credito,confirmacion_llegada,fecha_modificacion)
SELECT 1,1,1,'OC-REGRESION','20261208',100000,13000,113000,id_estado,30,1,'20261208' FROM dbo.ESTADO WHERE nombre_estado='Facturada';
DECLARE @orden INT=SCOPE_IDENTITY();
INSERT dbo.DETALLE_ORDEN_COMPRA(id_orden_compra,id_producto,cantidad,precio_unitario,subtotal,porcentaje_iva,impuesto,total) VALUES(@orden,1,1,100000,100000,13,13000,113000);
INSERT dbo.INGRESO_PRODUCTO(id_empresa,id_producto,id_bodega,id_usuario,id_contacto,fecha_entrega,tipo_operacion,cantidad,id_orden_compra,clave_operacion,id_estado)
SELECT 1,1,@bodega,1,@contacto,'20261208','recepcion',1,@orden,NEWID(),id_estado FROM dbo.ESTADO WHERE nombre_estado='Listo';
INSERT dbo.CUENTA_POR_PAGAR(id_orden_compra,id_proveedor,fecha_emision,fecha_vencimiento,monto_original,saldo_pendiente,id_estado) VALUES(@orden,1,'20261208','20270107',113000,113000,@activo);
DECLARE @asiento INT;
EXEC dbo.GenerarAsientoOperacion @empresa=1,@actor=1,@tipo='Compra',@origen=@orden,@asiento=@asiento OUTPUT;
COMMIT;

END;