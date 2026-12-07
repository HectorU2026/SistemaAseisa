-- PREPARADO, NO EJECUTADO. Sólo instala REP-004, sin cambios en tablas ni datos.
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @aprobar BIT=0;
IF CONVERT(NVARCHAR(128),SERVERPROPERTY('ServerName'))<>N'JACP-DESKTOP130' OR DB_NAME()<>N'ASEISA_BD' OR DB_ID()<>5
 THROW 51801,N'Instancia o base inesperada. No continúe.',1;
IF @aprobar<>1 THROW 51801,N'Revise el script, destino y respaldo antes de aprobar su ejecución.',1;
IF @@TRANCOUNT<>0 THROW 51801,N'Cierre otras transacciones antes de continuar.',1;
BEGIN TRY
 BEGIN TRANSACTION;
 -- Fuente autoritativa: ASEISA.API/BD/dbo/Stored Procedures/ObtenerAnalisisCompras.sql
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.ObtenerAnalisisCompras
 @id_empresa INT,@desde DATE,@hasta DATE,@id_proveedor INT=NULL,@estados NVARCHAR(MAX)=N''[]'',
 @busqueda NVARCHAR(150)=NULL,@orden VARCHAR(20)=''fecha'',@descendente BIT=1,
 @pagina INT=1,@tamano_pagina INT=20,@exportar BIT=0,@solo_catalogos BIT=0
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.EMPRESA WHERE id_empresa=@id_empresa) THROW 51801,N''Empresa no válida.'',1;
 -- Estados del flujo, incluso sin registros; también estados históricos efectivamente usados en esta empresa.
 SELECT e.id_estado IdEstado,e.nombre_estado Nombre INTO #estados
 FROM dbo.ESTADO e
 WHERE e.nombre_estado COLLATE Latin1_General_CI_AI IN(N''Solicitud de cotizacion'',N''Solicitud enviada'',N''Orden de compra'',N''Cancelada'',N''Facturada'')
 OR EXISTS(SELECT 1 FROM dbo.ORDEN_COMPRA o WHERE o.id_empresa=@id_empresa AND o.id_estado=e.id_estado);
 SELECT id_proveedor IdProveedor,nombre_razon_social Nombre INTO #proveedores FROM dbo.PROVEEDOR WHERE id_empresa=@id_empresa;
 IF @solo_catalogos=1 BEGIN SELECT * FROM #estados ORDER BY Nombre,IdEstado;SELECT * FROM #proveedores ORDER BY Nombre,IdProveedor;RETURN;END;
 IF @desde IS NULL OR @hasta IS NULL OR @desde>@hasta OR @hasta=''99991231'' OR @pagina IS NULL OR @pagina<1 OR @tamano_pagina IS NULL OR @tamano_pagina NOT BETWEEN 1 AND 100
 OR @orden IS NULL OR @orden NOT IN(''fecha'',''numero'',''proveedor'',''estado'',''moneda'',''total'') OR @estados IS NULL OR ISJSON(@estados)<>1
 THROW 51801,N''Revise las fechas, la página y los filtros seleccionados.'',1;
 IF LEFT(LTRIM(@estados),1)<>''['' OR (SELECT COUNT(*) FROM OPENJSON(@estados))>100
 THROW 51801,N''Seleccione estados válidos.'',1;
 IF EXISTS(SELECT 1 FROM OPENJSON(@estados) j WHERE j.type<>2 OR TRY_CONVERT(INT,j.value) IS NULL OR NOT EXISTS(SELECT 1 FROM #estados e WHERE e.IdEstado=TRY_CONVERT(INT,j.value)))
 THROW 51801,N''Seleccione estados válidos del reporte.'',1;
 IF @id_proveedor IS NOT NULL AND NOT EXISTS(SELECT 1 FROM #proveedores WHERE IdProveedor=@id_proveedor)
 THROW 51801,N''Seleccione un proveedor de su empresa.'',1;
 SET @busqueda=NULLIF(LTRIM(RTRIM(@busqueda)),N'''');
 -- UQ_FACTURA_PROVEEDOR_ORDEN garantiza como máximo una factura por orden. No se unen detalles ni recepciones.
 SELECT o.id_orden_compra IdOrden,o.numero_orden Numero,o.id_proveedor IdProveedor,p.Nombre Proveedor,o.fecha_emision Fecha,
 e.Nombre Estado,e.IdEstado,fp.numero_factura Factura,
 COALESCE(NULLIF(UPPER(LTRIM(RTRIM(fp.moneda))),''''),''SIN DOCUMENTAR'') Moneda,
 COALESCE(fp.subtotal,o.subtotal) Subtotal,COALESCE(fp.descuento,o.monto_descuento,CONVERT(DECIMAL(18,2),0)) Descuento,
 COALESCE(fp.impuesto,o.impuesto) Impuesto,COALESCE(fp.total,o.total) Total,
 CONVERT(BIT,CASE WHEN e.Nombre COLLATE Latin1_General_CI_AI IN(N''Orden de compra'',N''Facturada'') THEN 1 ELSE 0 END) EsOrden,
 CONVERT(BIT,CASE WHEN fp.id_factura_proveedor IS NOT NULL AND e.Nombre COLLATE Latin1_General_CI_AI<>N''Cancelada'' THEN 1 ELSE 0 END) EsFacturada
 INTO #base
 FROM dbo.ORDEN_COMPRA o JOIN #proveedores p ON p.IdProveedor=o.id_proveedor JOIN #estados e ON e.IdEstado=o.id_estado
 LEFT JOIN dbo.FACTURA_PROVEEDOR fp ON fp.id_orden_compra=o.id_orden_compra AND fp.id_empresa=o.id_empresa AND fp.id_proveedor=o.id_proveedor
 WHERE o.id_empresa=@id_empresa AND o.fecha_emision>=@desde AND o.fecha_emision<DATEADD(DAY,1,@hasta)
 AND (@id_proveedor IS NULL OR o.id_proveedor=@id_proveedor)
 AND (NOT EXISTS(SELECT 1 FROM OPENJSON(@estados)) OR EXISTS(SELECT 1 FROM OPENJSON(@estados) j WHERE TRY_CONVERT(INT,j.value)=o.id_estado))
 AND (@busqueda IS NULL OR CHARINDEX(@busqueda,o.numero_orden)>0 OR CHARINDEX(@busqueda,p.Nombre)>0 OR CHARINDEX(@busqueda,COALESCE(fp.numero_factura,''''))>0);
 SELECT * FROM #estados ORDER BY Nombre,IdEstado;SELECT * FROM #proveedores ORDER BY Nombre,IdProveedor;
 SELECT COALESCE(NULLIF(razon_social,''''),nombre_comercial) Empresa FROM dbo.EMPRESA WHERE id_empresa=@id_empresa;
 SELECT *,ROW_NUMBER() OVER(ORDER BY
 CASE WHEN @orden=''total'' THEN Moneda END ASC,
 CASE WHEN @orden=''fecha'' AND @descendente=0 THEN Fecha END ASC,CASE WHEN @orden=''fecha'' AND @descendente=1 THEN Fecha END DESC,
 CASE WHEN @orden=''numero'' AND @descendente=0 THEN Numero END ASC,CASE WHEN @orden=''numero'' AND @descendente=1 THEN Numero END DESC,
 CASE WHEN @orden=''proveedor'' AND @descendente=0 THEN Proveedor END ASC,CASE WHEN @orden=''proveedor'' AND @descendente=1 THEN Proveedor END DESC,
 CASE WHEN @orden=''estado'' AND @descendente=0 THEN Estado END ASC,CASE WHEN @orden=''estado'' AND @descendente=1 THEN Estado END DESC,
 CASE WHEN @orden=''moneda'' AND @descendente=0 THEN Moneda END ASC,CASE WHEN @orden=''moneda'' AND @descendente=1 THEN Moneda END DESC,
 CASE WHEN @orden=''total'' AND @descendente=0 THEN Total END ASC,CASE WHEN @orden=''total'' AND @descendente=1 THEN Total END DESC,IdOrden ASC) Fila INTO #ordenadas FROM #base;
 DECLARE @inicio BIGINT=(CONVERT(BIGINT,@pagina)-1)*@tamano_pagina;
 SELECT IdOrden,Numero,IdProveedor,Proveedor,Fecha,Estado,IdEstado,Factura,Moneda,Subtotal,Descuento,Impuesto,Total,EsOrden,EsFacturada
 FROM #ordenadas WHERE @exportar=1 OR Fila BETWEEN @inicio+1 AND @inicio+@tamano_pagina ORDER BY Fila;
 SELECT Moneda,SUM(CONVERT(INT,EsOrden)) Ordenes,SUM(CONVERT(INT,EsFacturada)) Facturas,
 CASE WHEN Moneda=''SIN DOCUMENTAR'' THEN NULL ELSE SUM(CASE WHEN EsFacturada=1 THEN Total ELSE CONVERT(DECIMAL(18,2),0) END) END TotalComprado,
 CASE WHEN Moneda=''SIN DOCUMENTAR'' THEN NULL ELSE SUM(CASE WHEN EsFacturada=1 THEN Impuesto ELSE CONVERT(DECIMAL(18,2),0) END) END ImpuestoComprado
 FROM #base GROUP BY Moneda ORDER BY Moneda;
 SELECT COUNT(*) TotalRegistros,COALESCE(SUM(CONVERT(INT,EsOrden)),0) TotalOrdenes,
 COALESCE(SUM(CASE WHEN Moneda=''SIN DOCUMENTAR'' THEN 1 ELSE 0 END),0) SinMoneda FROM #base;
END;
';
 COMMIT;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK;
 THROW;
END CATCH;
