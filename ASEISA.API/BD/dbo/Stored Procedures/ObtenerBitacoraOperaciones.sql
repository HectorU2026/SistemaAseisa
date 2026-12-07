CREATE PROCEDURE dbo.ObtenerBitacoraOperaciones
 @id_empresa INT,@solo_finanzas BIT,@desde DATE,@hasta DATE,@id_usuario INT=NULL,@modulo NVARCHAR(60)=NULL,@operacion NVARCHAR(60)=NULL,@busqueda NVARCHAR(150)=NULL,
 @orden VARCHAR(20)='fecha',@descendente BIT=1,@pagina INT=1,@tamano_pagina INT=20
AS
BEGIN
 SET NOCOUNT ON;
 IF @id_empresa IS NULL OR NOT EXISTS(SELECT 1 FROM dbo.EMPRESA WHERE id_empresa=@id_empresa) OR @solo_finanzas IS NULL
 OR @desde IS NULL OR @hasta IS NULL OR @desde<'19000101' OR @hasta>='99991231' OR @desde>@hasta
 OR @pagina IS NULL OR @pagina<1 OR @tamano_pagina IS NULL OR @tamano_pagina NOT BETWEEN 1 AND 100
 OR @orden IS NULL OR @orden NOT IN('fecha','usuario','modulo','operacion','referencia')
 THROW 52011,N'Revise el período y los filtros de la bitácora.',1;
 SET @modulo=NULLIF(LTRIM(RTRIM(@modulo)),N'');SET @operacion=NULLIF(LTRIM(RTRIM(@operacion)),N'');SET @busqueda=NULLIF(LTRIM(RTRIM(@busqueda)),N'');
 -- Los catálogos provienen únicamente del alcance autorizado, incluso cuando el período no tiene filas.
 SELECT DISTINCT IdUsuario,Usuario Nombre INTO #usuarios FROM dbo.VW_BitacoraEmpresarialSegura WHERE IdEmpresa=@id_empresa AND(@solo_finanzas=0 OR EsFinanciera=1);
 SELECT DISTINCT Modulo INTO #modulos FROM dbo.VW_BitacoraEmpresarialSegura WHERE IdEmpresa=@id_empresa AND(@solo_finanzas=0 OR EsFinanciera=1);
 SELECT DISTINCT Operacion INTO #operaciones FROM dbo.VW_BitacoraEmpresarialSegura WHERE IdEmpresa=@id_empresa AND(@solo_finanzas=0 OR EsFinanciera=1);
 IF(@id_usuario IS NOT NULL AND NOT EXISTS(SELECT 1 FROM #usuarios WHERE IdUsuario=@id_usuario))
 OR(@modulo IS NOT NULL AND NOT EXISTS(SELECT 1 FROM #modulos WHERE Modulo=@modulo))
 OR(@operacion IS NOT NULL AND NOT EXISTS(SELECT 1 FROM #operaciones WHERE Operacion=@operacion))
 THROW 52011,N'Seleccione filtros disponibles para su ámbito autorizado.',1;
 SELECT COALESCE(NULLIF(razon_social,''),nombre_comercial) Empresa FROM dbo.EMPRESA WHERE id_empresa=@id_empresa;
 SELECT * FROM #usuarios ORDER BY Nombre,IdUsuario;SELECT Modulo FROM #modulos ORDER BY Modulo;SELECT Operacion FROM #operaciones ORDER BY Operacion;
 SELECT Id,Fecha,Usuario,Modulo,Operacion,Descripcion,Referencia,
 ROW_NUMBER() OVER(ORDER BY
 CASE WHEN @orden='fecha' AND @descendente=0 THEN Fecha END ASC,CASE WHEN @orden='fecha' AND @descendente=1 THEN Fecha END DESC,
 CASE WHEN @orden='usuario' AND @descendente=0 THEN Usuario END ASC,CASE WHEN @orden='usuario' AND @descendente=1 THEN Usuario END DESC,
 CASE WHEN @orden='modulo' AND @descendente=0 THEN Modulo END ASC,CASE WHEN @orden='modulo' AND @descendente=1 THEN Modulo END DESC,
 CASE WHEN @orden='operacion' AND @descendente=0 THEN Operacion END ASC,CASE WHEN @orden='operacion' AND @descendente=1 THEN Operacion END DESC,
 CASE WHEN @orden='referencia' AND @descendente=0 THEN Referencia END ASC,CASE WHEN @orden='referencia' AND @descendente=1 THEN Referencia END DESC,Id DESC) Fila
 INTO #filtradas FROM dbo.VW_BitacoraEmpresarialSegura
 WHERE IdEmpresa=@id_empresa AND(@solo_finanzas=0 OR EsFinanciera=1)
 AND Fecha>=@desde AND Fecha<DATEADD(DAY,1,@hasta)
 AND(@id_usuario IS NULL OR IdUsuario=@id_usuario) AND(@modulo IS NULL OR Modulo=@modulo) AND(@operacion IS NULL OR Operacion=@operacion)
 AND(@busqueda IS NULL OR CHARINDEX(@busqueda,Usuario)>0 OR CHARINDEX(@busqueda,Modulo)>0 OR CHARINDEX(@busqueda,Operacion)>0 OR CHARINDEX(@busqueda,Descripcion)>0 OR CHARINDEX(@busqueda,COALESCE(Referencia,N''))>0);
 DECLARE @inicio BIGINT=(CONVERT(BIGINT,@pagina)-1)*@tamano_pagina;
 SELECT Fecha,Usuario,Modulo,Operacion,Descripcion,Referencia FROM #filtradas WHERE Fila BETWEEN @inicio+1 AND @inicio+@tamano_pagina ORDER BY Fila;
 SELECT COUNT(*) FROM #filtradas;
END;
