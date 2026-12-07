CREATE VIEW dbo.VW_BitacoraEmpresarialSegura AS
-- Proyección pública controlada. Nunca se leen valores anterior/nuevo ni descripciones libres.
SELECT b.id_bitacora Id,b.id_empresa IdEmpresa,u.id_usuario IdUsuario,u.nombre_usuario Usuario,b.fecha_accion Fecha,
 CASE WHEN b.tabla_afectada='ORDEN_COMPRA' AND b.accion='RECIBIR_PRODUCTO' THEN N'Inventario' ELSE m.Modulo END Modulo,CONVERT(BIT,m.Financiera) EsFinanciera,
 CONVERT(BIT,CASE WHEN m.Modulo=N'Inventario' OR(b.tabla_afectada='ORDEN_COMPRA' AND b.accion='RECIBIR_PRODUCTO') THEN 1 ELSE 0 END) EsInventario,
 a.Operacion,a.Operacion+N' en '+(CASE WHEN b.tabla_afectada='ORDEN_COMPRA' AND b.accion='RECIBIR_PRODUCTO' THEN N'Inventario' ELSE m.Modulo END) Descripcion,
 CASE WHEN b.tabla_afectada='FACTURA' THEN f.numero_factura
 WHEN b.tabla_afectada='ORDEN_COMPRA' THEN o.numero_orden
 WHEN b.tabla_afectada='FACTURA_PROVEEDOR' THEN fp.numero_factura
 WHEN b.tabla_afectada='COTIZACION' THEN c.numero_cotizacion
 WHEN b.tabla_afectada='VENTAS' THEN v.numero_comprobante WHEN b.tabla_afectada='ASIENTO_CONTABLE' THEN ac.numero_asiento WHEN b.tabla_afectada='CUENTA_POR_PAGAR' THEN op.numero_orden END Referencia
FROM dbo.BITACORA b
JOIN dbo.USUARIO u ON u.id_usuario=b.id_usuario AND u.id_empresa=b.id_empresa AND u.es_plataforma=0
JOIN (VALUES
 ('FACTURA',N'Facturación',1),('VENTAS',N'Ventas',0),('COTIZACION',N'Ventas',0),
 ('ORDEN_COMPRA',N'Compras',0),('FACTURA_PROVEEDOR',N'Compras',1),
 ('CUENTA_POR_PAGAR',N'Cuentas por pagar',1),('CUENTA_POR_COBRAR',N'Cuentas por cobrar',1),('PAGO_CLIENTE',N'Bancos',1),('PAGO_PROVEEDOR',N'Bancos',1),('MOVIMIENTO_BANCARIO',N'Bancos',1),('CUENTA_BANCARIA',N'Bancos',1),
 ('ASIENTO_CONTABLE',N'Contabilidad',1),('DIARIO_CONTABLE',N'Contabilidad',1),('PERIODO_CONTABLE',N'Contabilidad',1),('IMPUESTO',N'Contabilidad',1),('CONFIGURACION_CONTABLE',N'Contabilidad',1),('CUENTA_CONTABLE',N'Contabilidad',1),('DISTRIBUCION_ANALITICA',N'Contabilidad',1),
 ('INGRESO_PRODUCTO',N'Inventario',0),('INVENTARIO_FISICO',N'Inventario',0),('PRODUCTO',N'Inventario',0),
 ('USUARIO',N'Usuarios',0),('ROL_USUARIO',N'Usuarios',0),('TERMINO_PAGO',N'Configuración',0),('METODO_PAGO',N'Configuración',0)
) m(Tabla,Modulo,Financiera) ON m.Tabla=b.tabla_afectada
JOIN (VALUES
 ('REGISTRAR_USUARIO',N'Registro de usuario'),('EDITAR_USUARIO',N'Edición de usuario'),('REGISTRAR_PAGO_FACTURA',N'Cobro de factura'),('CREAR_FACTURA_COMPRA_MANUAL',N'Registro de obligación'),('FACTURAR_COMPRA_CREDITO',N'Facturación a crédito'),('GENERAR_ANIO',N'Apertura de períodos'),('CERRAR',N'Cierre de período'),('REABRIR',N'Reapertura de período'),('HABILITAR',N'Habilitación'),('INHABILITAR',N'Inhabilitación'),('CONTABILIZAR_REVERSION',N'Contabilización de reversión'),('CONTABILIZAR_CORRECCION',N'Corrección contable'),('CORREGIR',N'Corrección contable'),('CANCELAR_BORRADOR',N'Anulación de borrador'),
 ('REGISTRAR',N'Registro'),('CREAR',N'Registro'),('GUARDAR',N'Actualización'),('EDITAR',N'Actualización'),('ACTUALIZAR',N'Actualización'),
 ('CONFIRMAR',N'Confirmación'),('CONFIRMAR_FACTURA',N'Confirmación'),('EMITIR',N'Emisión'),('REGISTRAR_PAGO',N'Pago o cobro'),('PAGAR',N'Pago o cobro'),
 ('RECIBIR_PRODUCTO',N'Recepción'),('ANULAR',N'Anulación'),('CANCELAR',N'Anulación'),('CONTABILIZAR',N'Contabilización'),('GENERAR_BORRADOR',N'Generación de borrador'),
 ('REVERTIR',N'Reversión'),('REVERSAR',N'Reversión'),('AJUSTAR',N'Ajuste'),('CAMBIAR_ESTADO',N'Cambio de estado'),('FACTURAR',N'Facturación'),('FACTURAR_MANUAL',N'Facturación'),
 ('ACTIVAR',N'Activación'),('DESACTIVAR',N'Desactivación'),('APROBAR',N'Aprobación'),('RECHAZAR',N'Rechazo'),('AGREGAR_ROL',N'Asignación de rol'),('RETIRAR_ROL',N'Retiro de rol')
) a(Accion,Operacion) ON a.Accion=b.accion
LEFT JOIN dbo.FACTURA f ON b.tabla_afectada='FACTURA' AND f.id_factura=TRY_CONVERT(INT,b.registro_id) AND f.id_empresa=b.id_empresa
LEFT JOIN dbo.ORDEN_COMPRA o ON b.tabla_afectada='ORDEN_COMPRA' AND o.id_orden_compra=TRY_CONVERT(INT,b.registro_id) AND o.id_empresa=b.id_empresa
LEFT JOIN dbo.FACTURA_PROVEEDOR fp ON b.tabla_afectada='FACTURA_PROVEEDOR' AND fp.id_factura_proveedor=TRY_CONVERT(INT,b.registro_id) AND fp.id_empresa=b.id_empresa
LEFT JOIN dbo.COTIZACION c ON b.tabla_afectada='COTIZACION' AND c.id_cotizacion=TRY_CONVERT(INT,b.registro_id) AND c.id_empresa=b.id_empresa
LEFT JOIN dbo.VENTAS v ON b.tabla_afectada='VENTAS' AND v.id_venta=TRY_CONVERT(INT,b.registro_id) AND v.id_empresa=b.id_empresa
LEFT JOIN dbo.ASIENTO_CONTABLE ac ON b.tabla_afectada='ASIENTO_CONTABLE' AND ac.id_asiento=TRY_CONVERT(INT,b.registro_id) AND ac.id_empresa=b.id_empresa
LEFT JOIN dbo.CUENTA_POR_PAGAR cp ON b.tabla_afectada='CUENTA_POR_PAGAR' AND cp.id_cuenta_pagar=TRY_CONVERT(INT,b.registro_id)
LEFT JOIN dbo.ORDEN_COMPRA op ON op.id_orden_compra=cp.id_orden_compra AND op.id_empresa=b.id_empresa AND op.id_proveedor=cp.id_proveedor
WHERE b.id_empresa IS NOT NULL AND b.id_empresa_objetivo IS NULL;
