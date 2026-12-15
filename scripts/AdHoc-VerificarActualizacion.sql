-- Sólo lectura: ejecutar manualmente DESPUÉS del incremental. No llama procedimientos.
DECLARE @empresa int=NULL,@factura varchar(50)='FAC-000001';
IF DB_NAME()<>N'ASEISA_BD' OR CONVERT(int,SERVERPROPERTY('EngineEdition'))<>5
 OR LOWER(CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))) NOT IN(N'aseisa-sql-server',N'aseisa-sql-server.database.windows.net')
 THROW 51920,'Destino inesperado.',1;
SELECT N'01 Contexto' Seccion,SERVERPROPERTY('ServerName') Servidor,DB_NAME() BaseDatos,SYSUTCDATETIME() LecturaUTC;
SELECT N'02 Objetos requeridos' Seccion,e.nombre,o.type_desc,CASE WHEN o.object_id IS NULL THEN 'FALTA' ELSE 'INSTALADO' END Resultado
FROM (VALUES('VW_AdHoc_Asientos'),('VW_AdHoc_Compras'),('VW_AdHoc_CuentasPorCobrar'),('VW_AdHoc_CuentasPorPagar'),('VW_AdHoc_DetalleFacturas'),('VW_AdHoc_Facturas'),('VW_AdHoc_Inventario'),('VW_AdHoc_MovimientosInventario'),('VW_AdHoc_Ventas'),('ObtenerReporteAdHoc'),('ObtenerDiccionarioDatos')) e(nombre)
LEFT JOIN sys.objects o ON o.name=e.nombre AND o.schema_id=SCHEMA_ID('dbo');
SELECT N'03 Claves ocultas de orden' Seccion,v.name Vista,
 COUNT(CASE WHEN c.name IN('AdHocId1','AdHocId2') THEN 1 END) ClavesOrden_DebeSer2
FROM sys.views v LEFT JOIN sys.columns c ON c.object_id=v.object_id
WHERE SCHEMA_NAME(v.schema_id)='dbo' AND v.name IN('VW_AdHoc_Asientos','VW_AdHoc_Compras','VW_AdHoc_CuentasPorCobrar','VW_AdHoc_CuentasPorPagar','VW_AdHoc_DetalleFacturas','VW_AdHoc_Facturas','VW_AdHoc_Inventario','VW_AdHoc_MovimientosInventario','VW_AdHoc_Ventas') GROUP BY v.name;
SELECT N'04 Claves de relación' Seccion,OBJECT_NAME(c.object_id) Vista,c.name Columna
FROM sys.columns c WHERE c.object_id IN(OBJECT_ID('dbo.VW_AdHoc_Facturas'),OBJECT_ID('dbo.VW_AdHoc_DetalleFacturas'),OBJECT_ID('dbo.VW_AdHoc_Ventas')) AND c.name IN('AdHocFacturaId','AdHocVentaId');
SELECT N'05 Diccionario público' Seccion,vista,COUNT(*) ColumnasPublicas FROM dbo.DICCIONARIO_DATOS WHERE columna NOT LIKE 'AdHoc%' GROUP BY vista;
SELECT N'06 Catálogo sin duplicación ni claves técnicas' Seccion,
 (SELECT COUNT(*) FROM dbo.DICCIONARIO_DATOS WHERE columna NOT LIKE 'AdHoc%') Publicas_EscenarioActual106,
 (SELECT COUNT(*) FROM dbo.DICCIONARIO_DATOS WHERE columna LIKE 'AdHoc%') TecnicasCatalogadas_DebeSer0;
SELECT N'07 Duplicados indebidos' Seccion,vista,columna,COUNT(*) Cantidad FROM dbo.DICCIONARIO_DATOS GROUP BY vista,columna HAVING COUNT(*)>1;
IF @empresa IS NULL SELECT @empresa=MIN(id_empresa) FROM dbo.FACTURA WHERE numero_factura=@factura HAVING COUNT(DISTINCT id_empresa)=1;
IF @empresa IS NULL THROW 51920,'Seleccione una empresa explícita: factura ausente o ambigua.',1;
SELECT N'08 Conteos de las nueve fuentes' Seccion,'Compras' Fuente,COUNT(*) Filas FROM dbo.VW_AdHoc_Compras WHERE IdEmpresa=@empresa
UNION ALL SELECT N'08','Contabilidad',COUNT(*) FROM dbo.VW_AdHoc_Asientos WHERE IdEmpresa=@empresa
UNION ALL SELECT N'08','CxC',COUNT(*) FROM dbo.VW_AdHoc_CuentasPorCobrar WHERE IdEmpresa=@empresa
UNION ALL SELECT N'08','CxP',COUNT(*) FROM dbo.VW_AdHoc_CuentasPorPagar WHERE IdEmpresa=@empresa
UNION ALL SELECT N'08','Detalle',COUNT(*) FROM dbo.VW_AdHoc_DetalleFacturas WHERE IdEmpresa=@empresa
UNION ALL SELECT N'08','Facturas',COUNT(*) FROM dbo.VW_AdHoc_Facturas WHERE IdEmpresa=@empresa
UNION ALL SELECT N'08','Inventario',COUNT(*) FROM dbo.VW_AdHoc_Inventario WHERE IdEmpresa=@empresa
UNION ALL SELECT N'08','Movimientos',COUNT(*) FROM dbo.VW_AdHoc_MovimientosInventario WHERE IdEmpresa=@empresa
UNION ALL SELECT N'08','Ventas',COUNT(*) FROM dbo.VW_AdHoc_Ventas WHERE id_empresa=@empresa;
SELECT N'09 Caso A: una fila por detalle' Seccion,f.NumeroFactura,f.Cliente,f.Total TotalEncabezado_NoSumarPorLinea,d.Producto,d.Cantidad,d.PrecioUnitario
FROM dbo.VW_AdHoc_DetalleFacturas d LEFT JOIN dbo.VW_AdHoc_Facturas f ON f.AdHocFacturaId=d.AdHocFacturaId AND f.IdEmpresa=@empresa
WHERE d.IdEmpresa=@empresa AND f.NumeroFactura=@factura ORDER BY d.AdHocId1,d.AdHocId2;
SELECT N'10 Caso B: una fila por factura' Seccion,f.NumeroFactura,f.SaldoPendiente,f.Estado EstadoFactura,v.Vendedor UsuarioRegistradoVenta,v.Subtotal,v.Total TotalVenta_NoSumarEntreFacturas
FROM dbo.VW_AdHoc_Facturas f LEFT JOIN dbo.VW_AdHoc_Ventas v ON v.AdHocVentaId=f.AdHocVentaId AND v.id_empresa=@empresa
WHERE f.IdEmpresa=@empresa AND f.NumeroFactura=@factura ORDER BY f.AdHocId1,f.AdHocId2;
SELECT N'11 Totales del escenario (no certifican integridad económica del inventario)' Seccion,SUM(Debe) Debe,SUM(Haber) Haber FROM dbo.VW_AdHoc_Asientos WHERE IdEmpresa=@empresa;
SELECT N'12 Definiciones para contraste' Seccion,o.name,m.uses_ansi_nulls,m.uses_quoted_identifier,m.definition
FROM sys.objects o JOIN sys.sql_modules m ON m.object_id=o.object_id WHERE o.schema_id=SCHEMA_ID('dbo')
AND o.name IN('ObtenerReporteAdHoc','ObtenerDiccionarioDatos','VW_AdHoc_Facturas','VW_AdHoc_DetalleFacturas','VW_AdHoc_Ventas');
-- Si un objeto no coincide o faltan claves, no continuar con la publicación.
-- La coincidencia de cifras no prueba ausencia de pérdidas: contrastar también filas/definiciones previas y pruebas Web.
