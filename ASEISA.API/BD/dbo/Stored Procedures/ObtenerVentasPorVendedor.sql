CREATE PROCEDURE dbo.ObtenerVentasPorVendedor
 @empresa INT,@desde DATE,@hasta DATE,@id_vendedor INT=NULL,@sin_vendedor BIT=0,@incluir_inactivos BIT=0,
 @busqueda NVARCHAR(150)=NULL,@orden VARCHAR(20)='monto',@descendente BIT=1,
 @pagina INT=1,@tamano_pagina INT=20,@exportar BIT=0,@solo_catalogo BIT=0
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.EMPRESA WHERE id_empresa=@empresa) THROW 51701,N'Empresa no autorizada.',1;
 SELECT u.id_usuario IdUsuario,CONCAT(u.nombre,' ',u.primer_apellido,' ',u.segundo_apellido) Nombre,
 dbo.EsResponsableComercialVigente(u.id_usuario) Activo INTO #vendedores
 FROM dbo.USUARIO u WHERE u.id_empresa=@empresa AND u.es_plataforma=0
 AND (dbo.EsResponsableComercialVigente(u.id_usuario)=1 OR EXISTS(SELECT 1 FROM dbo.VENTAS v WHERE v.id_empresa=@empresa AND v.id_vendedor_responsable=u.id_usuario));
 IF @solo_catalogo=1 BEGIN SELECT * FROM #vendedores WHERE @incluir_inactivos=1 OR Activo=1 ORDER BY Nombre,IdUsuario; RETURN; END;
 IF @desde IS NULL OR @hasta IS NULL OR @desde>@hasta OR @hasta='99991231' OR @pagina<1 OR @pagina IS NULL OR @tamano_pagina NOT BETWEEN 1 AND 100 OR @tamano_pagina IS NULL
 OR @orden NOT IN('monto','operaciones','nombre') OR @orden IS NULL OR (@sin_vendedor=1 AND @id_vendedor IS NOT NULL)
 THROW 51702,N'Revise las fechas y los filtros del reporte.',1;
 IF @id_vendedor IS NOT NULL AND NOT EXISTS(SELECT 1 FROM #vendedores WHERE IdUsuario=@id_vendedor)
 THROW 51702,N'Seleccione un responsable de su empresa.',1;
 SET @busqueda=NULLIF(LTRIM(RTRIM(@busqueda)),N'');
 -- Una fila por factura vigente. El vendedor procede de la venta, jamás del facturador o del contacto actual.
 SELECT f.id_factura,v.id_vendedor_responsable IdVendedor,
 COALESCE(u.Nombre,N'Sin vendedor identificado') Vendedor,ISNULL(u.Activo,0) Activo,
 COALESCE(NULLIF(UPPER(LTRIM(RTRIM(f.moneda))),''),'SIN DOCUMENTAR') Moneda,
 f.subtotal,f.descuento,f.impuesto,f.total INTO #base
 FROM dbo.FACTURA f JOIN dbo.VENTAS v ON v.id_venta=f.id_venta AND v.id_empresa=f.id_empresa
 JOIN dbo.ESTADO_FACTURA e ON e.id_estado_factura=f.id_estado_factura
 JOIN dbo.CLIENTE c ON c.id_cliente=v.id_cliente AND c.id_empresa=@empresa
 LEFT JOIN #vendedores u ON u.IdUsuario=v.id_vendedor_responsable
 WHERE f.id_empresa=@empresa AND e.nombre_estado IN(N'Emitida',N'Pagada')
 AND (@id_vendedor IS NULL OR v.id_vendedor_responsable=@id_vendedor)
 AND (@sin_vendedor=0 OR v.id_vendedor_responsable IS NULL)
 AND (@incluir_inactivos=1 OR u.Activo=1 OR v.id_vendedor_responsable IS NULL)
 AND f.fecha_emision>=@desde AND f.fecha_emision<DATEADD(DAY,1,@hasta)
 AND (@busqueda IS NULL OR CHARINDEX(@busqueda,COALESCE(u.Nombre,N'Sin vendedor identificado'))>0);
 SELECT IdVendedor,Vendedor,Activo,Moneda,COUNT(*) Operaciones,
 CASE WHEN Moneda='SIN DOCUMENTAR' THEN NULL ELSE SUM(subtotal) END Subtotal,
 CASE WHEN Moneda='SIN DOCUMENTAR' THEN NULL ELSE SUM(descuento) END Descuento,
 CASE WHEN Moneda='SIN DOCUMENTAR' THEN NULL ELSE SUM(impuesto) END Impuesto,
 CASE WHEN Moneda='SIN DOCUMENTAR' THEN NULL ELSE SUM(total) END TotalVendido INTO #grupos
 FROM #base GROUP BY IdVendedor,Vendedor,Activo,Moneda;
 SELECT * FROM #vendedores WHERE @incluir_inactivos=1 OR Activo=1 ORDER BY Nombre,IdUsuario;
 SELECT COALESCE(NULLIF(razon_social,''),nombre_comercial) FROM dbo.EMPRESA WHERE id_empresa=@empresa;
 SELECT *,ROW_NUMBER() OVER(ORDER BY Moneda ASC,
CASE WHEN @orden='monto' AND @descendente=0 THEN TotalVendido END ASC,CASE WHEN @orden='monto' AND @descendente=1 THEN TotalVendido END DESC,
CASE WHEN @orden='operaciones' AND @descendente=0 THEN Operaciones END ASC,CASE WHEN @orden='operaciones' AND @descendente=1 THEN Operaciones END DESC,
CASE WHEN @orden='nombre' AND @descendente=0 THEN Vendedor END ASC,CASE WHEN @orden='nombre' AND @descendente=1 THEN Vendedor END DESC,
Vendedor ASC,IdVendedor ASC) Fila INTO #ordenadas FROM #grupos;
 DECLARE @inicio BIGINT=(CONVERT(BIGINT,@pagina)-1)*@tamano_pagina;
 SELECT IdVendedor,Vendedor,Activo,Moneda,Operaciones,Subtotal,Descuento,Impuesto,TotalVendido FROM #ordenadas
 WHERE @exportar=1 OR Fila BETWEEN @inicio+1 AND @inicio+@tamano_pagina ORDER BY Fila;
 SELECT Moneda,COUNT(*) Operaciones,COUNT(DISTINCT IdVendedor) Vendedores,
 CASE WHEN Moneda='SIN DOCUMENTAR' THEN NULL ELSE SUM(total) END TotalVendido,
 CASE WHEN Moneda='SIN DOCUMENTAR' THEN NULL ELSE SUM(impuesto) END Impuesto FROM #base GROUP BY Moneda ORDER BY Moneda;
 SELECT (SELECT COUNT(*) FROM #grupos) TotalGrupos,COUNT(DISTINCT IdVendedor) TotalVendedores,COUNT(*) TotalOperaciones,
 COALESCE(SUM(CASE WHEN IdVendedor IS NULL THEN 1 ELSE 0 END),0) SinVendedor FROM #base;
END;
