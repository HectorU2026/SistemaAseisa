CREATE   PROCEDURE dbo.ObtenerCompra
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
          AND LTRIM(RTRIM(e.nombre_estado)) = 'Activo')
        THROW 51201, 'El usuario no esta activo o no pertenece a la empresa.', 1;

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
        VALUES (@id_usuario,@id_empresa,'ORDEN_COMPRA',CONVERT(VARCHAR(100),@id_compra),'CONSULTAR');
    ALTER TABLE #cabecera ADD MotivoFacturacion NVARCHAR(300) NULL,PuedeFacturar BIT NULL;
    UPDATE c SET MotivoFacturacion=CASE
      WHEN EXISTS(SELECT 1 FROM dbo.FACTURA_PROVEEDOR WHERE id_orden_compra=@id_compra AND id_empresa=@id_empresa) THEN N'La compra ya está facturada.'
      WHEN EXISTS(SELECT 1 FROM dbo.CUENTA_POR_PAGAR WHERE id_orden_compra=@id_compra) THEN N'Existe una obligación anterior; requiere revisión financiera.'
      WHEN c.Estado COLLATE Latin1_General_CI_AI<>'Orden de compra' THEN N'Confirme la orden antes de recibir y facturar.'
      WHEN ISNULL(c.DiasCredito,0)<=0 THEN N'La facturación de contado está bloqueada hasta integrar su liquidación financiera.'
      WHEN c.ConfirmacionLlegada=1 AND c.TieneRecepciones=0 THEN N'La recepción histórica no tiene vínculo verificable. Concilie Inventario antes de registrar nuevas recepciones.'
      WHEN c.RecepcionCompleta=0 THEN N'Complete las recepciones de todos los productos en Inventario.'
      WHEN NOT EXISTS(SELECT 1 FROM dbo.ESTADO WHERE nombre_estado='Facturada') OR NOT EXISTS(SELECT 1 FROM dbo.ESTADO WHERE nombre_estado='Pendiente') OR NOT EXISTS(SELECT 1 FROM dbo.ESTADO WHERE nombre_estado='Borrador') THEN N'Complete los catálogos de estados antes de facturar.'
      WHEN NOT EXISTS(SELECT 1 FROM dbo.CONFIGURACION_CONTABLE cfg JOIN dbo.DIARIO_CONTABLE di ON di.id_diario=cfg.id_diario AND di.id_empresa=cfg.id_empresa JOIN dbo.DISTRIBUCION_ANALITICA da ON da.id_distribucion_analitica=cfg.id_distribucion_analitica AND da.id_empresa=cfg.id_empresa JOIN dbo.ESTADO ed ON ed.id_estado=da.id_estado WHERE cfg.id_empresa=@id_empresa AND cfg.clave='CUENTA_CXP' AND di.activo=1 AND di.tipo='Compras' AND ed.nombre_estado='Activo') THEN N'Complete CUENTA_CXP, el diario de Compras y la distribución contable.'
      WHEN EXISTS(SELECT 1 FROM dbo.CONFIGURACION_CONTABLE cfg LEFT JOIN dbo.CUENTA_CONTABLE ca ON ca.id_cuenta_contable=cfg.id_cuenta_contable AND ca.id_empresa=cfg.id_empresa LEFT JOIN dbo.ESTADO ec ON ec.id_estado=ca.id_estado WHERE cfg.id_empresa=@id_empresa AND cfg.clave IN('CUENTA_CXP','CUENTA_IVA_COMPRAS','CUENTA_GASTO_COMPRAS') AND (ca.id_cuenta_contable IS NULL OR ca.permite_movimientos=0 OR ec.nombre_estado<>'Activo')) THEN N'Revise las cuentas activas y de movimientos de la configuración de compras.'
      WHEN EXISTS(SELECT 1 FROM dbo.DETALLE_ORDEN_COMPRA d JOIN dbo.PRODUCTO p ON p.id_producto=d.id_producto AND p.id_empresa=@id_empresa LEFT JOIN dbo.CONFIGURACION_CONTABLE cfg ON cfg.id_empresa=@id_empresa AND cfg.clave='CUENTA_GASTO_COMPRAS' LEFT JOIN dbo.CUENTA_CONTABLE ca ON ca.id_cuenta_contable=COALESCE(p.id_cuenta_gasto,cfg.id_cuenta_contable) AND ca.id_empresa=@id_empresa LEFT JOIN dbo.ESTADO ec ON ec.id_estado=ca.id_estado WHERE d.id_orden_compra=@id_compra AND (ca.id_cuenta_contable IS NULL OR ca.permite_movimientos=0 OR ec.nombre_estado<>'Activo')) THEN N'Configure una cuenta de adquisición válida para cada producto o una cuenta de gasto por defecto.'
      WHEN NOT EXISTS(SELECT 1 FROM dbo.PERIODO_CONTABLE pc JOIN dbo.ESTADO ep ON ep.id_estado=pc.id_estado WHERE pc.id_empresa=@id_empresa AND ep.nombre_estado='Abierto') THEN N'Abra un período contable antes de facturar. La fecha elegida se validará al guardar.'
      ELSE NULL END FROM #cabecera c;
    UPDATE #cabecera SET PuedeFacturar=CASE WHEN MotivoFacturacion IS NULL THEN 1 ELSE 0 END;
    SELECT * FROM #cabecera;
    SELECT * FROM #detalle ORDER BY IdProducto;
    SELECT TOP (50) b.fecha_accion Fecha,b.accion Accion,u.nombre_usuario Actor
    FROM dbo.BITACORA b JOIN dbo.USUARIO u ON u.id_usuario=b.id_usuario
    WHERE b.id_empresa=@id_empresa AND b.tabla_afectada='ORDEN_COMPRA'
      AND b.registro_id=CONVERT(VARCHAR(100),@id_compra) AND EXISTS(SELECT 1 FROM #cabecera)
    ORDER BY b.fecha_accion DESC,b.id_bitacora DESC;
    SELECT (SELECT f.id_factura_proveedor IdFacturaProveedor,f.numero_factura Numero,f.fecha_factura Fecha,f.fecha_vencimiento Vencimiento,
      f.dias_credito DiasCredito,f.termino_pago TerminoPago,f.moneda Moneda,f.subtotal Subtotal,f.descuento Descuento,f.impuesto IVA,f.total Total,
      f.id_cuenta_pagar IdCuentaPagar,cp.saldo_pendiente SaldoPendiente,ec.nombre_estado EstadoObligacion,
      COALESCE(av.id_asiento,a.id_asiento) IdAsiento,COALESCE(av.numero_asiento,a.numero_asiento) NumeroAsiento,
      CASE WHEN av.id_asiento IS NULL AND a.es_vigente=0 THEN 'Conciliación pendiente' ELSE COALESCE(ev.nombre_estado,ea.nombre_estado) END EstadoAsiento,
      JSON_QUERY((SELECT d.id_producto IdProducto,d.codigo Codigo,d.nombre Producto,d.cantidad Cantidad,d.costo_unitario PrecioUnitario,
       d.subtotal Subtotal,d.porcentaje_iva PorcentajeIVA,d.descuento MontoDescuento,d.impuesto IVA,d.total Total FROM dbo.DETALLE_FACTURA_PROVEEDOR d WHERE d.id_factura_proveedor=f.id_factura_proveedor FOR JSON PATH)) Productos
     FROM dbo.FACTURA_PROVEEDOR f JOIN dbo.CUENTA_POR_PAGAR cp ON cp.id_cuenta_pagar=f.id_cuenta_pagar JOIN dbo.ESTADO ec ON ec.id_estado=cp.id_estado
     JOIN dbo.ASIENTO_CONTABLE a ON a.id_asiento=f.id_asiento AND a.id_empresa=f.id_empresa JOIN dbo.ESTADO ea ON ea.id_estado=a.id_estado
     LEFT JOIN dbo.ASIENTO_CONTABLE av ON av.id_empresa=f.id_empresa AND av.tipo_origen='Compra' AND av.origen_id=f.id_orden_compra AND av.es_vigente=1
     LEFT JOIN dbo.ESTADO ev ON ev.id_estado=av.id_estado
     WHERE f.id_orden_compra=@id_compra AND f.id_empresa=@id_empresa AND EXISTS(SELECT 1 FROM #cabecera) FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) FacturaJson;
END;
