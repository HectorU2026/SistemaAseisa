CREATE PROCEDURE dbo.ObtenerAnalisisVentas
 @id_empresa INT, @desde DATE, @hasta DATE,
 @estados NVARCHAR(MAX)=N'[]', @busqueda NVARCHAR(150)=NULL,
 @orden VARCHAR(20)='fecha', @descendente BIT=1,
 @pagina INT=1, @tamano_pagina INT=20, @exportar BIT=0, @solo_catalogos BIT=0
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.EMPRESA WHERE id_empresa=@id_empresa)
  THROW 51600,N'No se cuenta con una empresa autorizada.',1;
 CREATE TABLE #catalogo(Clave VARCHAR(30) NOT NULL PRIMARY KEY,Nombre NVARCHAR(100) NOT NULL,Catalogo NVARCHAR(30) NOT NULL);
 INSERT #catalogo SELECT CONCAT('C:',id_estado_cotizacion),nombre_estado,N'Cotización / orden' FROM dbo.ESTADO_COTIZACION;
 INSERT #catalogo SELECT CONCAT('F:',id_estado_factura),nombre_estado,N'Factura' FROM dbo.ESTADO_FACTURA WHERE LTRIM(RTRIM(nombre_estado)) IN(N'Emitida',N'Pagada');
 INSERT #catalogo SELECT CONCAT('V:',id_estado),nombre_estado,N'Venta sin cotización' FROM dbo.ESTADO e WHERE EXISTS(SELECT 1 FROM dbo.VENTAS v WHERE v.id_empresa=@id_empresa AND v.id_cotizacion IS NULL AND v.id_estado=e.id_estado);
 IF @solo_catalogos=1 BEGIN SELECT Clave,Nombre,Catalogo FROM #catalogo ORDER BY Catalogo,Nombre; RETURN; END;
 IF @desde IS NULL OR @hasta IS NULL OR @desde>@hasta OR @hasta='99991231'
  THROW 51601,N'Indique un rango de fechas válido.',1;
 IF @pagina IS NULL OR @pagina<1 OR @tamano_pagina IS NULL OR @tamano_pagina NOT BETWEEN 1 AND 100
  THROW 51601,N'Indique una página y un tamaño válidos.',1;
 IF @orden IS NULL OR @orden NOT IN('fecha','numero','cliente','etapa','estado','moneda','total')
  THROW 51601,N'Seleccione un ordenamiento válido.',1;
 IF ISJSON(@estados,ARRAY)<>1 OR @estados IS NULL THROW 51601,N'Seleccione estados válidos.',1;
 IF (SELECT COUNT(*) FROM OPENJSON(@estados))>100 OR EXISTS(SELECT 1 FROM OPENJSON(@estados) j WHERE j.type<>1 OR NOT EXISTS(SELECT 1 FROM #catalogo c WHERE c.Clave=j.value))
  THROW 51601,N'Seleccione estados válidos del catálogo.',1;
 SET @busqueda=NULLIF(LTRIM(RTRIM(@busqueda)),N'');
 -- Una fila por factura vigente, o una fila de origen cuando no tiene facturas vigentes.
 -- No se unen detalles, pagos ni roles: ninguna relación multiplica los importes.
 SELECT f.*,v.id_cotizacion INTO #facturas
  FROM dbo.FACTURA f
  INNER JOIN dbo.VENTAS v ON v.id_venta=f.id_venta AND v.id_empresa=f.id_empresa AND v.id_cliente IN(SELECT id_cliente FROM dbo.CLIENTE WHERE id_empresa=@id_empresa)
  INNER JOIN dbo.ESTADO_FACTURA ef ON ef.id_estado_factura=f.id_estado_factura
  WHERE f.id_empresa=@id_empresa AND LTRIM(RTRIM(ef.nombre_estado)) IN(N'Emitida',N'Pagada')
;WITH operaciones AS (
  SELECT CONCAT('F:',f.id_factura) Clave,
   CASE WHEN f.id_cotizacion IS NOT NULL THEN CONCAT('C:',f.id_cotizacion) ELSE CONCAT('V:',f.id_venta) END Operacion,
   f.numero_factura Numero,COALESCE(c.numero_cotizacion,v.numero_comprobante) Referencia,cl.id_cliente IdCliente,cl.nombre_razon_social Cliente,
   f.fecha_emision Fecha,CAST(N'Facturada' AS NVARCHAR(30)) Etapa,ef.nombre_estado Estado,
   COALESCE(NULLIF(UPPER(LTRIM(RTRIM(f.moneda))),''),'SIN DOCUMENTAR') Moneda,f.tipo_cambio TipoCambio,
   f.subtotal Subtotal,f.descuento Descuento,f.impuesto Impuesto,f.total Total,
   CAST(1 AS BIT) EsOrden,CAST(1 AS BIT) EsFacturada,
   CONCAT('F:',f.id_estado_factura) EstadoClave,CONCAT('C:',c.id_estado_cotizacion) EstadoOrigen
  FROM #facturas f
  INNER JOIN dbo.VENTAS v ON v.id_venta=f.id_venta AND v.id_empresa=@id_empresa
  INNER JOIN dbo.CLIENTE cl ON cl.id_cliente=v.id_cliente AND cl.id_empresa=@id_empresa
  INNER JOIN dbo.ESTADO_FACTURA ef ON ef.id_estado_factura=f.id_estado_factura
  LEFT JOIN dbo.COTIZACION c ON c.id_cotizacion=f.id_cotizacion AND c.id_empresa=@id_empresa
  WHERE f.id_cotizacion IS NULL OR c.id_cotizacion IS NOT NULL
  UNION ALL
  SELECT CONCAT('C:',c.id_cotizacion),CONCAT('C:',c.id_cotizacion),c.numero_cotizacion,NULL,cl.id_cliente,cl.nombre_razon_social,
   c.fecha_emision,CASE WHEN ec.nombre_estado IN(N'Orden de Venta',N'Facturado') THEN N'Orden de venta' ELSE N'Cotización' END,
   ec.nombre_estado,COALESCE(NULLIF(UPPER(LTRIM(RTRIM(c.moneda))),''),'SIN DOCUMENTAR'),c.tipo_cambio,
   c.subtotal,c.descuento,c.impuesto,c.total,
   CAST(CASE WHEN ec.nombre_estado IN(N'Orden de Venta',N'Facturado') THEN 1 ELSE 0 END AS BIT),CAST(0 AS BIT),CONCAT('C:',c.id_estado_cotizacion),NULL
  FROM dbo.COTIZACION c
  INNER JOIN dbo.CLIENTE cl ON cl.id_cliente=c.id_cliente AND cl.id_empresa=@id_empresa
  INNER JOIN dbo.ESTADO_COTIZACION ec ON ec.id_estado_cotizacion=c.id_estado_cotizacion
  WHERE c.id_empresa=@id_empresa AND NOT EXISTS(SELECT 1 FROM #facturas f WHERE f.id_cotizacion=c.id_cotizacion)
  UNION ALL
  SELECT CONCAT('V:',v.id_venta),CONCAT('V:',v.id_venta),COALESCE(v.numero_comprobante,CONCAT('Venta ',v.id_venta)),NULL,cl.id_cliente,cl.nombre_razon_social,
   v.fecha_emision,N'Orden de venta',e.nombre_estado,COALESCE(NULLIF(UPPER(LTRIM(RTRIM(v.moneda))),''),'SIN DOCUMENTAR'),v.tipo_cambio,
   v.subtotal,v.descuento,v.impuesto,v.total,CAST(1 AS BIT),CAST(0 AS BIT),CONCAT('V:',v.id_estado),NULL
  FROM dbo.VENTAS v
  INNER JOIN dbo.CLIENTE cl ON cl.id_cliente=v.id_cliente AND cl.id_empresa=@id_empresa
  INNER JOIN dbo.ESTADO e ON e.id_estado=v.id_estado
  WHERE v.id_empresa=@id_empresa AND v.id_cotizacion IS NULL AND NOT EXISTS(SELECT 1 FROM #facturas f WHERE f.id_venta=v.id_venta)
 )
 SELECT * INTO #filtradas FROM operaciones o
 WHERE o.Fecha>=@desde AND o.Fecha<DATEADD(DAY,1,@hasta)
 AND (@busqueda IS NULL OR CHARINDEX(@busqueda,o.Numero)>0 OR CHARINDEX(@busqueda,o.Cliente)>0 OR CHARINDEX(@busqueda,COALESCE(o.Referencia,''))>0)
 AND (NOT EXISTS(SELECT 1 FROM OPENJSON(@estados)) OR EXISTS(SELECT 1 FROM OPENJSON(@estados) j WHERE j.value=o.EstadoClave OR j.value=o.EstadoOrigen));
 SELECT Clave,Nombre,Catalogo FROM #catalogo ORDER BY Catalogo,Nombre;
 SELECT COALESCE(NULLIF(razon_social,''),nombre_comercial) Empresa FROM dbo.EMPRESA WHERE id_empresa=@id_empresa;
 SELECT *,ROW_NUMBER() OVER(ORDER BY
 CASE WHEN @orden='fecha' AND @descendente=0 THEN Fecha END ASC,
 CASE WHEN @orden='fecha' AND @descendente=1 THEN Fecha END DESC,
 CASE WHEN @orden='numero' AND @descendente=0 THEN Numero END ASC,
 CASE WHEN @orden='numero' AND @descendente=1 THEN Numero END DESC,
 CASE WHEN @orden='cliente' AND @descendente=0 THEN Cliente END ASC,
 CASE WHEN @orden='cliente' AND @descendente=1 THEN Cliente END DESC,
 CASE WHEN @orden='etapa' AND @descendente=0 THEN Etapa END ASC,
 CASE WHEN @orden='etapa' AND @descendente=1 THEN Etapa END DESC,
 CASE WHEN @orden='estado' AND @descendente=0 THEN Estado END ASC,
 CASE WHEN @orden='estado' AND @descendente=1 THEN Estado END DESC,
 CASE WHEN @orden='moneda' AND @descendente=0 THEN Moneda END ASC,
 CASE WHEN @orden='moneda' AND @descendente=1 THEN Moneda END DESC,
 CASE WHEN @orden='total' AND @descendente=0 THEN Total END ASC,
 CASE WHEN @orden='total' AND @descendente=1 THEN Total END DESC,
 Clave ASC) AS Fila INTO #ordenadas FROM #filtradas;
 DECLARE @inicio BIGINT=(CONVERT(BIGINT,@pagina)-1)*@tamano_pagina;
 SELECT Clave,Operacion,Numero,Referencia,IdCliente,Cliente,Fecha,Etapa,Estado,Moneda,TipoCambio,Subtotal,Descuento,Impuesto,Total,EsOrden,EsFacturada
 FROM #ordenadas WHERE @exportar=1 OR Fila BETWEEN @inicio+1 AND @inicio+@tamano_pagina ORDER BY Fila;
 SELECT Moneda,COUNT(DISTINCT CASE WHEN EsOrden=1 THEN Operacion END) Ordenes,
  SUM(CASE WHEN EsFacturada=1 THEN 1 ELSE 0 END) Facturas,
  CASE WHEN Moneda='SIN DOCUMENTAR' THEN NULL ELSE SUM(CASE WHEN EsFacturada=1 THEN Total ELSE CONVERT(DECIMAL(18,2),0) END) END TotalVendido,
  CASE WHEN Moneda='SIN DOCUMENTAR' THEN NULL ELSE SUM(CASE WHEN EsFacturada=1 THEN Impuesto ELSE CONVERT(DECIMAL(18,2),0) END) END ImpuestoVendido
 FROM #filtradas GROUP BY Moneda ORDER BY Moneda;
 SELECT COUNT(*) TotalRegistros,COUNT(DISTINCT CASE WHEN EsOrden=1 THEN Operacion END) TotalOrdenes FROM #filtradas;
END;
