-- Diagnóstico exclusivamente de lectura; ejecutar manualmente si se requiere.
-- No ejecutado por Codex. No llama procedimientos ni modifica catálogos.
SELECT SERVERPROPERTY('ServerName') AS Servidor, DB_NAME() AS BaseDatos;
SELECT modulo,vista,columna,nombre_amigable,tipo_dato,llave
FROM dbo.DICCIONARIO_DATOS
WHERE vista IN (N'VW_AdHoc_Facturas',N'VW_AdHoc_DetalleFacturas',N'VW_AdHoc_Ventas')
ORDER BY vista,columna;
SELECT v.name AS Vista,c.name AS Columna,t.name AS Tipo
FROM sys.views v JOIN sys.columns c ON c.object_id=v.object_id
JOIN sys.types t ON t.user_type_id=c.user_type_id
WHERE SCHEMA_NAME(v.schema_id)=N'dbo'
AND v.name IN (N'VW_AdHoc_Facturas',N'VW_AdHoc_DetalleFacturas',N'VW_AdHoc_Ventas')
ORDER BY v.name,c.column_id;
SELECT fk.name AS Restriccion,OBJECT_NAME(fkc.parent_object_id) AS TablaOrigen,
       COL_NAME(fkc.parent_object_id,fkc.parent_column_id) AS ColumnaOrigen,
       OBJECT_NAME(fkc.referenced_object_id) AS TablaDestino,
       COL_NAME(fkc.referenced_object_id,fkc.referenced_column_id) AS ColumnaDestino,
       fk.is_disabled,fk.is_not_trusted
FROM sys.foreign_key_columns fkc
JOIN sys.foreign_keys fk ON fk.object_id=fkc.constraint_object_id
WHERE fkc.parent_object_id IN(OBJECT_ID(N'dbo.FACTURA'),OBJECT_ID(N'dbo.DETALLE_FACTURA'),OBJECT_ID(N'dbo.VENTAS'))
ORDER BY TablaOrigen,Restriccion,fkc.constraint_column_id;
SELECT OBJECT_DEFINITION(OBJECT_ID(N'dbo.ObtenerReporteAdHoc')) AS ProcedimientoInstalado;
