-- PREPARADO. NO EJECUTADO. Sólo instala el procedimiento de consulta de REP-005.
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @aprobar BIT=0;
IF CONVERT(NVARCHAR(128),SERVERPROPERTY('ServerName'))<>N'JACP-DESKTOP130' OR DB_NAME()<>N'ASEISA_BD' OR DB_ID()<>5
 THROW 51901,N'Instancia o base inesperada. No continúe.',1;
IF @aprobar<>1 THROW 51901,N'Revise destino, script y respaldo antes de aprobar su ejecución.',1;
IF @@TRANCOUNT<>0 THROW 51901,N'Cierre otras transacciones antes de continuar.',1;
BEGIN TRY
 BEGIN TRANSACTION;
 -- Fuente autoritativa: ASEISA.API/BD/dbo/Stored Procedures/ObtenerReporteExistencias.sql
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.ObtenerReporteExistencias
 @id_empresa INT,@id_producto INT=NULL,@id_bodega INT=NULL,@tipo VARCHAR(50)=NULL,@sin_existencias BIT=0,
 @busqueda NVARCHAR(150)=NULL,@orden VARCHAR(20)=''codigo'',@descendente BIT=0,
 @pagina INT=1,@tamano_pagina INT=20,@exportar BIT=0,@solo_catalogos BIT=0
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.EMPRESA WHERE id_empresa=@id_empresa) THROW 51901,N''Empresa no válida.'',1;
 SELECT id_producto IdProducto,codigo Codigo,nombre Nombre INTO #productos FROM dbo.PRODUCTO WHERE id_empresa=@id_empresa;
 SELECT id_bodega IdBodega,nombre Nombre INTO #bodegas FROM dbo.BODEGA WHERE id_empresa=@id_empresa;
 IF @solo_catalogos=1 BEGIN
  SELECT * FROM #productos ORDER BY Codigo,IdProducto;SELECT * FROM #bodegas ORDER BY Nombre,IdBodega;
  SELECT Tipo FROM(VALUES(''bienes''),(''servicios''),(''combo'')) t(Tipo);RETURN;
 END;
 SET @tipo=NULLIF(LTRIM(RTRIM(@tipo)),'''');SET @busqueda=NULLIF(LTRIM(RTRIM(@busqueda)),N'''');
 IF @pagina IS NULL OR @pagina<1 OR @tamano_pagina IS NULL OR @tamano_pagina NOT BETWEEN 1 AND 100
 OR @orden IS NULL OR @orden NOT IN(''codigo'',''nombre'',''tipo'',''bodega'',''disponible'')
 OR (@tipo IS NOT NULL AND @tipo NOT IN(''bienes'',''servicios'',''combo'')) THROW 51901,N''Revise los filtros del reporte.'',1;
 IF @id_producto IS NOT NULL AND NOT EXISTS(SELECT 1 FROM #productos WHERE IdProducto=@id_producto) THROW 51901,N''Seleccione un producto de su empresa.'',1;
 IF @id_bodega IS NOT NULL AND NOT EXISTS(SELECT 1 FROM #bodegas WHERE IdBodega=@id_bodega) THROW 51901,N''Seleccione una bodega de su empresa.'',1;
 -- EXISTENCIA ya registra disponibilidad; no restar reservas, pedidos ni entregas otra vez.
 SELECT p.id_producto IdProducto,p.codigo Codigo,p.nombre Nombre,p.tipo_producto Tipo,p.unidad_medida UnidadMedida,p.inventariable Inventariable,
 CASE WHEN p.inventariable=1 THEN COALESCE(e.id_bodega,@id_bodega) END IdBodega,
 CASE WHEN p.inventariable=0 THEN N''No aplica'' ELSE COALESCE(b.Nombre,N''Sin registro de bodega'') END Bodega,
 CONVERT(BIT,CASE WHEN e.id_existencia IS NULL THEN 0 ELSE 1 END) TieneRegistro,
 CASE WHEN p.inventariable=1 THEN COALESCE(e.cantidad_disponible,CONVERT(DECIMAL(18,4),0)) END Disponible,
 CASE WHEN p.inventariable=1 THEN COALESCE(e.cantidad_reservada,CONVERT(DECIMAL(18,4),0)) END Reservada,
 CASE WHEN e.id_existencia IS NOT NULL THEN e.costo_promedio ELSE p.costo_promedio END Costo,
 CASE WHEN e.id_existencia IS NOT NULL THEN N''Bodega'' ELSE N''Catálogo'' END OrigenCosto,e.fecha_actualizacion Actualizacion
 INTO #base
 FROM dbo.PRODUCTO p
 LEFT JOIN dbo.EXISTENCIA e ON e.id_producto=p.id_producto AND p.inventariable=1 AND (@id_bodega IS NULL OR e.id_bodega=@id_bodega)
 AND EXISTS(SELECT 1 FROM #bodegas bx WHERE bx.IdBodega=e.id_bodega)
 LEFT JOIN #bodegas b ON b.IdBodega=CASE WHEN p.inventariable=1 THEN COALESCE(e.id_bodega,@id_bodega) END
 WHERE p.id_empresa=@id_empresa AND (@id_producto IS NULL OR p.id_producto=@id_producto)
 AND (@tipo IS NULL OR p.tipo_producto=@tipo) AND (@id_bodega IS NULL OR p.inventariable=1)
 AND (@busqueda IS NULL OR CHARINDEX(@busqueda,p.codigo)>0 OR CHARINDEX(@busqueda,p.nombre)>0);
 -- Sin existencias: ningún saldo disponible positivo del producto en las bodegas del alcance.
 SELECT * INTO #filtradas FROM #base f WHERE @sin_existencias=0 OR(f.Inventariable=1 AND NOT EXISTS(SELECT 1 FROM #base x WHERE x.IdProducto=f.IdProducto AND x.Disponible>0));
 SELECT * FROM #productos ORDER BY Codigo,IdProducto;SELECT * FROM #bodegas ORDER BY Nombre,IdBodega;
 SELECT Tipo FROM(VALUES(''bienes''),(''servicios''),(''combo'')) t(Tipo);
 SELECT COALESCE(NULLIF(razon_social,''''),nombre_comercial) Empresa FROM dbo.EMPRESA WHERE id_empresa=@id_empresa;
 SELECT *,ROW_NUMBER() OVER(ORDER BY
 CASE WHEN @orden=''codigo'' AND @descendente=0 THEN Codigo END ASC,CASE WHEN @orden=''codigo'' AND @descendente=1 THEN Codigo END DESC,
 CASE WHEN @orden=''nombre'' AND @descendente=0 THEN Nombre END ASC,CASE WHEN @orden=''nombre'' AND @descendente=1 THEN Nombre END DESC,
 CASE WHEN @orden=''tipo'' AND @descendente=0 THEN Tipo END ASC,CASE WHEN @orden=''tipo'' AND @descendente=1 THEN Tipo END DESC,
 CASE WHEN @orden=''bodega'' AND @descendente=0 THEN Bodega END ASC,CASE WHEN @orden=''bodega'' AND @descendente=1 THEN Bodega END DESC,
 CASE WHEN @orden=''disponible'' AND @descendente=0 THEN Disponible END ASC,CASE WHEN @orden=''disponible'' AND @descendente=1 THEN Disponible END DESC,
 IdProducto ASC,IdBodega ASC) Fila INTO #ordenadas FROM #filtradas;
 DECLARE @inicio BIGINT=(CONVERT(BIGINT,@pagina)-1)*@tamano_pagina;
 SELECT IdProducto,Codigo,Nombre,Tipo,UnidadMedida,Inventariable,IdBodega,Bodega,TieneRegistro,Disponible,Reservada,Costo,OrigenCosto,Actualizacion
 FROM #ordenadas WHERE @exportar=1 OR Fila BETWEEN @inicio+1 AND @inicio+@tamano_pagina ORDER BY Fila;
 SELECT IdProducto,MAX(CONVERT(INT,Inventariable)) Inventariable,MAX(CASE WHEN Disponible>0 THEN 1 ELSE 0 END) TieneDisponible INTO #unicos FROM #filtradas GROUP BY IdProducto;
 SELECT COUNT(*) TotalProductos,COALESCE(SUM(CASE WHEN Inventariable=1 AND TieneDisponible=1 THEN 1 ELSE 0 END),0) ConExistencias,
 COALESCE(SUM(CASE WHEN Inventariable=1 AND TieneDisponible=0 THEN 1 ELSE 0 END),0) SinExistencias,
 COALESCE(SUM(CASE WHEN Inventariable=0 THEN 1 ELSE 0 END),0) NoAplica,(SELECT COUNT(*) FROM #filtradas) TotalFilas FROM #unicos;
END;
';
 COMMIT;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK;
 THROW;
END CATCH;
