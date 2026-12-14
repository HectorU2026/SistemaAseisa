CREATE VIEW dbo.VW_AsientosReconocidos AS
SELECT a.*,
 COALESCE(NULLIF(TRIM(a.moneda_documento),''),CASE WHEN a.tipo_origen='Factura' THEN NULLIF(TRIM(f.moneda),'') END) AS moneda_reporte,
 COALESCE(a.tipo_cambio_historico,CASE WHEN a.tipo_origen='Factura' THEN f.tipo_cambio END) AS cambio_reporte
FROM dbo.ASIENTO_CONTABLE a
JOIN dbo.ESTADO e ON e.id_estado=a.id_estado
LEFT JOIN dbo.FACTURA f ON a.tipo_origen='Factura' AND f.id_empresa=a.id_empresa AND a.numero_asiento=CONCAT('AST-FAC-',f.id_factura)
WHERE (e.nombre_estado IN ('Contabilizado','Activo') OR (e.nombre_estado='Emitida' AND a.tipo_origen='Factura'))
 AND (a.es_vigente=1 OR EXISTS(
 SELECT 1 FROM dbo.ASIENTO_CONTABLE r JOIN dbo.ESTADO er ON er.id_estado=r.id_estado
 WHERE r.id_empresa=a.id_empresa AND r.id_asiento_revertido=a.id_asiento AND er.nombre_estado IN ('Contabilizado','Activo')));
