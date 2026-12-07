-- PREPARADO, NO EJECUTADO. Sólo instala REP-003; no modifica tablas ni datos.
-- Revise el destino y disponga de respaldo antes de habilitar @aprobar.
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @aprobar BIT=0;
IF CONVERT(NVARCHAR(128),SERVERPROPERTY('ServerName'))<>N'JACP-DESKTOP130'
 OR DB_NAME()<>N'ASEISA_BD' OR DB_ID()<>5
 THROW 51702,N'Instancia o base inesperada. No continúe.',1;
IF @aprobar<>1 THROW 51702,N'Revise el script, el destino y el respaldo antes de aprobar su ejecución.',1;
IF @@TRANCOUNT<>0 THROW 51702,N'Cierre otras transacciones antes de continuar.',1;
BEGIN TRY
 BEGIN TRANSACTION;
 -- Fuente autoritativa: ASEISA.API/BD/dbo/Stored Procedures/ObtenerVentasPorCliente.sql
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.ObtenerVentasPorCliente
 @empresa INT,@desde DATE,@hasta DATE,@id_cliente INT=NULL,@incluir_inactivos BIT=1,
 @busqueda NVARCHAR(150)=NULL,@orden VARCHAR(20)=''monto'',@descendente BIT=1,
 @pagina INT=1,@tamano_pagina INT=20,@exportar BIT=0,@solo_catalogo BIT=0
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.EMPRESA WHERE id_empresa=@empresa) THROW 51701,N''Empresa no autorizada.'',1;
 -- Catálogo empresarial completo: incluye clientes sin ventas; vigencia actual, no histórica.
 SELECT c.id_cliente IdCliente,c.nombre_razon_social Nombre,
 CONVERT(BIT,CASE WHEN e.nombre_estado=N''Activo'' THEN 1 ELSE 0 END) Activo INTO #clientes
 FROM dbo.CLIENTE c JOIN dbo.ESTADO e ON e.id_estado=c.id_estado WHERE c.id_empresa=@empresa;
 IF @solo_catalogo=1 BEGIN SELECT * FROM #clientes WHERE @incluir_inactivos=1 OR Activo=1 ORDER BY Nombre,IdCliente; RETURN; END;
 IF @desde IS NULL OR @hasta IS NULL OR @desde>@hasta OR @hasta=''99991231'' OR @pagina<1 OR @pagina IS NULL OR @tamano_pagina NOT BETWEEN 1 AND 100 OR @tamano_pagina IS NULL
 OR @orden NOT IN(''monto'',''operaciones'',''nombre'') OR @orden IS NULL
 THROW 51702,N''Revise las fechas y los filtros del reporte.'',1;
 IF @id_cliente IS NOT NULL AND NOT EXISTS(SELECT 1 FROM #clientes WHERE IdCliente=@id_cliente)
 THROW 51702,N''Seleccione un cliente de su empresa.'',1;
 SET @busqueda=NULLIF(LTRIM(RTRIM(@busqueda)),N'''');
 -- Una fila por factura vigente, agrupada por la relación de cliente de la venta.
 SELECT f.id_factura,v.id_cliente IdCliente,
 u.Nombre Cliente,u.Activo,
 COALESCE(NULLIF(UPPER(LTRIM(RTRIM(f.moneda))),''''),''SIN DOCUMENTAR'') Moneda,
 f.subtotal,f.descuento,f.impuesto,f.total INTO #base
 FROM dbo.FACTURA f JOIN dbo.VENTAS v ON v.id_venta=f.id_venta AND v.id_empresa=f.id_empresa
 JOIN dbo.ESTADO_FACTURA e ON e.id_estado_factura=f.id_estado_factura
 JOIN dbo.CLIENTE c ON c.id_cliente=v.id_cliente AND c.id_empresa=@empresa
 JOIN #clientes u ON u.IdCliente=v.id_cliente
 WHERE f.id_empresa=@empresa AND e.nombre_estado IN(N''Emitida'',N''Pagada'')
 AND (@id_cliente IS NULL OR v.id_cliente=@id_cliente)
 AND (@incluir_inactivos=1 OR u.Activo=1)
 AND f.fecha_emision>=@desde AND f.fecha_emision<DATEADD(DAY,1,@hasta)
 AND (@busqueda IS NULL OR CHARINDEX(@busqueda,u.Nombre)>0);
 SELECT IdCliente,Cliente,Activo,Moneda,COUNT(*) Operaciones,
 CASE WHEN Moneda=''SIN DOCUMENTAR'' THEN NULL ELSE SUM(subtotal) END Subtotal,
 CASE WHEN Moneda=''SIN DOCUMENTAR'' THEN NULL ELSE SUM(descuento) END Descuento,
 CASE WHEN Moneda=''SIN DOCUMENTAR'' THEN NULL ELSE SUM(impuesto) END Impuesto,
 CASE WHEN Moneda=''SIN DOCUMENTAR'' THEN NULL ELSE SUM(total) END TotalVendido INTO #grupos
 FROM #base GROUP BY IdCliente,Cliente,Activo,Moneda;
 SELECT * FROM #clientes WHERE @incluir_inactivos=1 OR Activo=1 ORDER BY Nombre,IdCliente;
 SELECT COALESCE(NULLIF(razon_social,''''),nombre_comercial) FROM dbo.EMPRESA WHERE id_empresa=@empresa;
 SELECT *,ROW_NUMBER() OVER(ORDER BY Moneda ASC,
CASE WHEN @orden=''monto'' AND @descendente=0 THEN TotalVendido END ASC,CASE WHEN @orden=''monto'' AND @descendente=1 THEN TotalVendido END DESC,
CASE WHEN @orden=''operaciones'' AND @descendente=0 THEN Operaciones END ASC,CASE WHEN @orden=''operaciones'' AND @descendente=1 THEN Operaciones END DESC,
CASE WHEN @orden=''nombre'' AND @descendente=0 THEN Cliente END ASC,CASE WHEN @orden=''nombre'' AND @descendente=1 THEN Cliente END DESC,
Cliente ASC,IdCliente ASC) Fila INTO #ordenadas FROM #grupos;
 DECLARE @inicio BIGINT=(CONVERT(BIGINT,@pagina)-1)*@tamano_pagina;
 SELECT IdCliente,Cliente,Activo,Moneda,Operaciones,Subtotal,Descuento,Impuesto,TotalVendido FROM #ordenadas
 WHERE @exportar=1 OR Fila BETWEEN @inicio+1 AND @inicio+@tamano_pagina ORDER BY Fila;
 SELECT Moneda,COUNT(*) Operaciones,COUNT(DISTINCT IdCliente) Clientes,
 CASE WHEN Moneda=''SIN DOCUMENTAR'' THEN NULL ELSE SUM(total) END TotalVendido,
 CASE WHEN Moneda=''SIN DOCUMENTAR'' THEN NULL ELSE SUM(impuesto) END Impuesto FROM #base GROUP BY Moneda ORDER BY Moneda;
 SELECT (SELECT COUNT(*) FROM #grupos) TotalGrupos,COUNT(DISTINCT IdCliente) TotalClientes,COUNT(*) TotalOperaciones FROM #base;
END;
';
 COMMIT;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK;
 THROW;
END CATCH;
