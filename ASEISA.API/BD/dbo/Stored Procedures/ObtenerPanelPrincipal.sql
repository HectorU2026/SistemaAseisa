CREATE PROCEDURE dbo.ObtenerPanelPrincipal
 @id_empresa INT,@hoy DATE,@finanzas BIT=0,@productos BIT=0,@inventario BIT=0,@estado_inventario BIT=0,@administrador BIT=0
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.EMPRESA WHERE id_empresa=@id_empresa) OR @hoy IS NULL OR @hoy<'00010601' OR @hoy>='99991201'
 THROW 52001,N'Contexto del panel no válido.',1;
 DECLARE @mes DATE=DATEFROMPARTS(YEAR(@hoy),MONTH(@hoy),1),@inicio DATE,@fin DATE,@pendientes INT=NULL,@activos INT=NULL;
 SET @inicio=DATEADD(MONTH,-5,@mes);SET @fin=DATEADD(MONTH,1,@mes);
 CREATE TABLE #ventas(Moneda NVARCHAR(20) COLLATE DATABASE_DEFAULT,Fecha DATETIME2,Total DECIMAL(18,2));
 CREATE TABLE #compras(Moneda NVARCHAR(20) COLLATE DATABASE_DEFAULT,Fecha DATETIME2,Total DECIMAL(18,2));
 IF @finanzas=1
 BEGIN
  -- Mismo grano y estados de REP-001/002/003: una fila por factura, nunca por pago o detalle.
  INSERT #ventas SELECT COALESCE(NULLIF(UPPER(LTRIM(RTRIM(f.moneda))),''),'SIN DOCUMENTAR'),f.fecha_emision,f.total
  FROM dbo.FACTURA f JOIN dbo.VENTAS v ON v.id_venta=f.id_venta AND v.id_empresa=f.id_empresa
  JOIN dbo.CLIENTE c ON c.id_cliente=v.id_cliente AND c.id_empresa=@id_empresa
  JOIN dbo.ESTADO_FACTURA e ON e.id_estado_factura=f.id_estado_factura
  WHERE f.id_empresa=@id_empresa AND e.nombre_estado IN(N'Emitida',N'Pagada') AND f.fecha_emision>=@inicio AND f.fecha_emision<@fin;
  -- REP-004 filtra por fecha de emisión de la orden, no por fecha de pago o recepción.
  INSERT #compras SELECT COALESCE(NULLIF(UPPER(LTRIM(RTRIM(fp.moneda))),''),'SIN DOCUMENTAR'),o.fecha_emision,fp.total
  FROM dbo.FACTURA_PROVEEDOR fp JOIN dbo.ORDEN_COMPRA o ON o.id_orden_compra=fp.id_orden_compra AND o.id_empresa=fp.id_empresa AND o.id_proveedor=fp.id_proveedor
  JOIN dbo.PROVEEDOR pr ON pr.id_proveedor=o.id_proveedor AND pr.id_empresa=@id_empresa JOIN dbo.ESTADO e ON e.id_estado=o.id_estado
  WHERE fp.id_empresa=@id_empresa AND e.nombre_estado COLLATE Latin1_General_CI_AI<>N'Cancelada' AND o.fecha_emision>=@inicio AND o.fecha_emision<@fin;
  -- Incluye saldos pendientes antiguos, sin limitar la antigüedad a los seis meses del gráfico.
  SELECT @pendientes=COUNT(*) FROM dbo.FACTURA f JOIN dbo.VENTAS v ON v.id_venta=f.id_venta AND v.id_empresa=f.id_empresa
  JOIN dbo.CLIENTE c ON c.id_cliente=v.id_cliente AND c.id_empresa=@id_empresa JOIN dbo.ESTADO_FACTURA e ON e.id_estado_factura=f.id_estado_factura
  WHERE f.id_empresa=@id_empresa AND e.nombre_estado IN(N'Emitida',N'Pagada') AND f.saldo_pendiente>0;
 END;
 IF @productos=1 SELECT @activos=COUNT(*) FROM dbo.PRODUCTO p JOIN dbo.ESTADO e ON e.id_estado=p.id_estado WHERE p.id_empresa=@id_empresa AND e.nombre_estado=N'Activo';
 SELECT COALESCE(NULLIF(razon_social,''),nombre_comercial) Empresa,@mes MesActual,@pendientes FacturasPendientes,@activos ProductosActivos FROM dbo.EMPRESA WHERE id_empresa=@id_empresa;
 SELECT Moneda,CASE WHEN Moneda='SIN DOCUMENTAR' THEN NULL ELSE SUM(Total) END Total,COUNT(*) Documentos FROM #ventas WHERE Fecha>=@mes GROUP BY Moneda ORDER BY Moneda;
 SELECT Moneda,CASE WHEN Moneda='SIN DOCUMENTAR' THEN NULL ELSE SUM(Total) END Total,COUNT(*) Documentos FROM #compras WHERE Fecha>=@mes GROUP BY Moneda ORDER BY Moneda;
 ;WITH meses AS(SELECT DATEADD(MONTH,n,@inicio) Mes FROM(VALUES(0),(1),(2),(3),(4),(5)) v(n)),monedas AS(SELECT DISTINCT Moneda FROM #ventas)
 SELECT m.Mes,c.Moneda,CASE WHEN c.Moneda='SIN DOCUMENTAR' THEN NULL ELSE COALESCE(SUM(v.Total),0) END Total,COUNT(v.Fecha) Documentos
 FROM meses m CROSS JOIN monedas c LEFT JOIN #ventas v ON v.Moneda=c.Moneda AND v.Fecha>=m.Mes AND v.Fecha<DATEADD(MONTH,1,m.Mes)
 GROUP BY m.Mes,c.Moneda ORDER BY c.Moneda,m.Mes;
 SELECT TOP(5) Modulo,Operacion Accion,Referencia,Fecha FROM dbo.VW_BitacoraEmpresarialSegura
 WHERE IdEmpresa=@id_empresa AND(@administrador=1 OR(@finanzas=1 AND EsFinanciera=1) OR(@finanzas=0 AND @inventario=1 AND EsInventario=1))
 ORDER BY Fecha DESC,Id DESC;
 ;WITH meses AS(SELECT DATEADD(MONTH,n,@inicio) Mes FROM(VALUES(0),(1),(2),(3),(4),(5)) v(n)),monedas AS(SELECT DISTINCT Moneda FROM #compras)
 SELECT m.Mes,c.Moneda,CASE WHEN c.Moneda='SIN DOCUMENTAR' THEN NULL ELSE COALESCE(SUM(v.Total),0) END Total,COUNT(v.Fecha) Documentos
 FROM meses m CROSS JOIN monedas c LEFT JOIN #compras v ON v.Moneda=c.Moneda AND v.Fecha>=m.Mes AND v.Fecha<DATEADD(MONTH,1,m.Mes)
 GROUP BY m.Mes,c.Moneda ORDER BY c.Moneda,m.Mes;
 -- Categorías excluyentes por saldo; sólo facturas vigentes emitidas este mes.
 SELECT COALESCE(SUM(CASE WHEN f.saldo_pendiente=0 THEN 1 ELSE 0 END),0) Pagadas,
 COALESCE(SUM(CASE WHEN f.saldo_pendiente>0 THEN 1 ELSE 0 END),0) Pendientes,
 COALESCE(SUM(CASE WHEN f.saldo_pendiente<0 THEN 1 ELSE 0 END),0) PorRevisar
 FROM dbo.FACTURA f JOIN dbo.VENTAS v ON v.id_venta=f.id_venta AND v.id_empresa=f.id_empresa
 JOIN dbo.CLIENTE c ON c.id_cliente=v.id_cliente AND c.id_empresa=@id_empresa JOIN dbo.ESTADO_FACTURA e ON e.id_estado_factura=f.id_estado_factura
 WHERE @finanzas=1 AND f.id_empresa=@id_empresa AND e.nombre_estado IN(N'Emitida',N'Pagada') AND f.fecha_emision>=@mes AND f.fecha_emision<@fin;
 -- REP-005: un producto, no una fila por bodega; no se descuentan reservas otra vez.
 ;WITH productos AS(SELECT p.id_producto,p.inventariable,
 CASE WHEN EXISTS(SELECT 1 FROM dbo.EXISTENCIA x JOIN dbo.BODEGA b ON b.id_bodega=x.id_bodega AND b.id_empresa=@id_empresa WHERE x.id_producto=p.id_producto AND x.cantidad_disponible>0) THEN 1 ELSE 0 END TieneDisponible
 FROM dbo.PRODUCTO p WHERE @estado_inventario=1 AND p.id_empresa=@id_empresa)
 SELECT COALESCE(SUM(CASE WHEN inventariable=1 AND TieneDisponible=1 THEN 1 ELSE 0 END),0) ConExistencias,
 COALESCE(SUM(CASE WHEN inventariable=1 AND TieneDisponible=0 THEN 1 ELSE 0 END),0) SinExistencias,
 COALESCE(SUM(CASE WHEN inventariable=0 THEN 1 ELSE 0 END),0) NoInventariables FROM productos;

END;
