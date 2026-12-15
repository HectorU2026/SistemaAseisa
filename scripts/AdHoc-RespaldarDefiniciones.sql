-- Sólo lectura. Ejecutar ANTES de la actualización en SSMS; guardar resultados completos fuera de Git.
IF DB_NAME()<>N'ASEISA_BD' OR CONVERT(int,SERVERPROPERTY('EngineEdition'))<>5
 OR LOWER(CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))) NOT IN(N'aseisa-sql-server',N'aseisa-sql-server.database.windows.net')
 THROW 51920,'Destino inesperado.',1;
SELECT SERVERPROPERTY('ServerName') Servidor,DB_NAME() BaseDatos,SYSUTCDATETIME() LecturaUTC;
SELECT e.nombre,o.type_desc,m.uses_ansi_nulls,m.uses_quoted_identifier,m.execute_as_principal_id,DATALENGTH(m.definition) BytesDefinicion,m.definition
FROM (VALUES('VW_AdHoc_Asientos'),('VW_AdHoc_Compras'),('VW_AdHoc_CuentasPorCobrar'),('VW_AdHoc_CuentasPorPagar'),('VW_AdHoc_DetalleFacturas'),('VW_AdHoc_Facturas'),('VW_AdHoc_Inventario'),('VW_AdHoc_MovimientosInventario'),('VW_AdHoc_Ventas'),('ObtenerReporteAdHoc'),('ObtenerDiccionarioDatos')) e(nombre)
LEFT JOIN sys.objects o ON o.name=e.nombre AND o.schema_id=SCHEMA_ID('dbo') LEFT JOIN sys.sql_modules m ON m.object_id=o.object_id;
-- Deben existir 11 definiciones completas y legibles. NULL requiere revisar VIEW DEFINITION; no asumir que el objeto falta.
-- Para respaldo EJECUTABLE sin truncamiento: SSMS, cada objeto, Script as ALTER, New Query; guardar sus 11 scripts/opciones.
-- También registrar conteos comerciales antes y después (SELECT COUNT en las tablas afectadas, sin ejecutar procedimientos).
SELECT 'FACTURA' Tabla,COUNT_BIG(*) Filas FROM dbo.FACTURA
UNION ALL SELECT 'DETALLE_FACTURA',COUNT_BIG(*) FROM dbo.DETALLE_FACTURA
UNION ALL SELECT 'VENTAS',COUNT_BIG(*) FROM dbo.VENTAS
UNION ALL SELECT 'EXISTENCIA',COUNT_BIG(*) FROM dbo.EXISTENCIA
UNION ALL SELECT 'MOVIMIENTO_INVENTARIO',COUNT_BIG(*) FROM dbo.MOVIMIENTO_INVENTARIO
UNION ALL SELECT 'ASIENTO_CONTABLE',COUNT_BIG(*) FROM dbo.ASIENTO_CONTABLE
UNION ALL SELECT 'DETALLE_ASIENTO',COUNT_BIG(*) FROM dbo.DETALLE_ASIENTO
UNION ALL SELECT 'DICCIONARIO_DATOS',COUNT_BIG(*) FROM dbo.DICCIONARIO_DATOS;
