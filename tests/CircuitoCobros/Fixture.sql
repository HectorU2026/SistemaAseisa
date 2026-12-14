IF ISNULL(CONVERT(int,SERVERPROPERTY('IsLocalDB')),0)<>1 OR DB_NAME() NOT LIKE N'ASEISA[_]Cobros[_]Pruebas[_]%' THROW 51000,'Sólo LocalDB sintética autorizada.',1;
SET XACT_ABORT ON; BEGIN TRANSACTION;
-- Exclusivamente fixture nueva y vacía de LocalDB, comprobada por el ejecutor antes de llegar aquí.
INSERT dbo.ESTADO(nombre_estado) VALUES('Activo'),('Inactivo'),('Borrador'),('Emitida'),('Contabilizado'),('Abierto'),('Cerrado'),('Pendiente'),('Facturada'),('Listo');
INSERT dbo.ESTADO_FACTURA(nombre_estado) VALUES('Borrador'),('Emitida'),('Inactiva'),('Pagada');
INSERT dbo.ESTADO_COTIZACION(nombre_estado) VALUES('Cotización'),('Cotización Enviada'),('Orden de Venta'),('Facturado');
DECLARE @a INT=(SELECT id_estado FROM dbo.ESTADO WHERE nombre_estado='Activo');
INSERT dbo.EMPRESA(razon_social,cedula_juridica,moneda_base,id_estado) VALUES('Empresa sintética de cobros','3101000001','CRC',@a),('Otra empresa sintética','3101000002','CRC',@a);
INSERT dbo.ROL(nombre,id_estado) VALUES('Administrador',@a),('Contador',@a),('Auxiliar',@a),('Vendedor',@a);
INSERT dbo.USUARIO(id_empresa,nombre,primer_apellido,correo,nombre_usuario,contrasena_hash,id_estado)
VALUES(1,'Actor','Sintético','actor@example.invalid','actor-sintetico','NO-UTILIZABLE-PARA-LOGIN',@a),(2,'Otro','Sintético','otro@example.invalid','otro-sintetico','NO-UTILIZABLE-PARA-LOGIN',@a),(1,'Auxiliar','Sintético','aux@example.invalid','aux-sintetico','NO-UTILIZABLE-PARA-LOGIN',@a);
INSERT dbo.ROL_USUARIO(id_usuario,id_rol,id_estado) SELECT 1,id_rol,@a FROM dbo.ROL WHERE nombre='Administrador';
INSERT dbo.ROL_USUARIO(id_usuario,id_rol,id_estado) SELECT 2,id_rol,@a FROM dbo.ROL WHERE nombre='Administrador';
INSERT dbo.ROL_USUARIO(id_usuario,id_rol,id_estado) SELECT 3,id_rol,@a FROM dbo.ROL WHERE nombre='Auxiliar';
INSERT dbo.CUENTA_CONTABLE(id_empresa,codigo,nombre,tipo_cuenta,naturaleza,permite_movimientos,nivel,id_estado)
VALUES(1,'1.01','Caja','Activo','Deudora',1,1,@a),(1,'1.02','Bancos','Activo','Deudora',1,1,@a),(1,'1.03','CxC','Activo','Deudora',1,1,@a),(1,'4.01','Ingresos','Ingreso','Acreedora',1,1,@a),(1,'2.01','IVA','Pasivo','Acreedora',1,1,@a),(1,'2.02','CxP','Pasivo','Acreedora',1,1,@a),(1,'5.01','Compras','Gasto','Deudora',1,1,@a),(2,'1.01','Otra cuenta','Activo','Deudora',1,1,@a);
INSERT dbo.PROVEEDOR(id_empresa,nombre_razon_social,identificacion,id_estado) VALUES(1,'Proveedor sintético','3101999999',@a);
INSERT dbo.CLIENTE(id_empresa,tipo_cliente,nombre_razon_social,identificacion,id_estado) VALUES(1,'Persona física','Cliente sintético','123456789',@a),(2,'Persona física','Otro cliente','123456788',@a);
INSERT dbo.PRODUCTO(id_empresa,codigo,nombre,tipo_producto,precio_venta,inventariable,id_estado,politica_facturacion,porcentaje_impuesto_venta,porcentaje_impuesto_compra,tiempo_entrega,id_cuenta_ingreso,id_cuenta_gasto)
VALUES(1,'PR-SINT','Producto sintético','servicios',95000,0,@a,'cantidad ordenada',13,13,0,4,7);
INSERT dbo.DISTRIBUCION_ANALITICA(id_empresa,id_proveedor,id_producto,descripcion,fecha,importe,id_estado) VALUES(1,1,1,'Distribución sintética','20261208',1,@a);
INSERT dbo.DIARIO_CONTABLE(id_empresa,tipo,nombre,prefijo,id_cuenta_efectivo,id_cuenta_ganancia,id_cuenta_perdida)
VALUES(1,'Ventas','Ventas','VTA',1,4,7),(1,'Bancos','Bancos','BAN',1,4,7),(1,'Compras','Compras','COM',1,4,7),(2,'Bancos','Otro banco','OTR',8,8,8);
INSERT dbo.CONFIGURACION_CONTABLE(id_empresa,clave,id_cuenta_contable,id_diario,id_distribucion_analitica)
VALUES(1,'CUENTA_CXC',3,1,1),(1,'CUENTA_EFECTIVO_COBRO',1,1,1),(1,'CUENTA_IVA_VENTAS',5,1,1),(1,'CUENTA_INGRESO_DEFECTO',4,1,1),(1,'CUENTA_CXP',6,3,1),(1,'CUENTA_IVA_COMPRAS',5,3,1),(1,'CUENTA_GASTO_COMPRAS',7,3,1);
INSERT dbo.TIPO_CUENTA(nombre,id_estado) VALUES('Corriente sintética',@a);
INSERT dbo.CUENTA_BANCARIA(id_empresa,numero_cuenta,moneda,saldo_actual,id_cuenta_contable,id_estado,id_tipo_cuenta)
VALUES(1,'000-000001-0','CRC',0,2,@a,1),(1,'USD-SINT','USD',0,2,@a,1),(2,'OTRA-SINT','CRC',0,8,@a,1);
INSERT dbo.PERIODO_CONTABLE(id_empresa,anio,mes,fecha_inicio,fecha_fin,id_estado) SELECT 1,2026,12,'20261201','20261231',id_estado FROM dbo.ESTADO WHERE nombre_estado='Abierto';
INSERT dbo.VENTAS(id_empresa,id_cliente,id_usuario,numero_comprobante,fecha_emision,condicion_venta,moneda,tipo_cambio,subtotal,impuesto,descuento,total,id_estado)
SELECT 1,1,1,'VTA-SINT','20261208','Crédito','CRC',1,95000,12350,0,107350,@a;
INSERT dbo.FACTURA(id_venta,id_empresa,id_usuario,id_estado_factura,numero_factura,fecha_emision,moneda,tipo_cambio,subtotal,impuesto,descuento,total,saldo_pendiente,fecha_vencimiento)
SELECT 1,1,1,id_estado_factura,'FAC-000001','20261208','CRC',1,95000,12350,0,107350,107350,'20270107' FROM dbo.ESTADO_FACTURA WHERE nombre_estado='Emitida';
INSERT dbo.CUENTA_POR_COBRAR(id_venta,id_cliente,fecha_emision,fecha_vencimiento,monto_original,saldo_pendiente,id_estado)
VALUES(1,1,'20261208','20270107',107350,107350,@a);
INSERT dbo.ASIENTO_CONTABLE(id_empresa,numero_asiento,fecha_asiento,tipo_origen,total_debe,total_haber,id_estado,id_usuario)
SELECT 1,'AST-FAC-1','20261208','Factura',107350,107350,id_estado,1 FROM dbo.ESTADO WHERE nombre_estado='Emitida';
INSERT dbo.DETALLE_ASIENTO(id_asiento,id_cuenta_contable,debe,haber) VALUES(1,3,107350,0),(1,4,0,95000),(1,5,0,12350);

COMMIT;