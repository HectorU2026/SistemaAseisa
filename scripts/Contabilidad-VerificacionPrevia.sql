/* SOLO LECTURA. Ejecutar únicamente tras seleccionar y verificar el destino autorizado.
   No corrige datos. Cualquier fila de discrepancia debe resolverse mediante un plan aprobado. */
SELECT @@SERVERNAME Instancia,DB_NAME() BaseSeleccionada,DB_ID() Identificador;
SELECT id_empresa,anio,mes,COUNT_BIG(*) Duplicados FROM dbo.PERIODO_CONTABLE GROUP BY id_empresa,anio,mes HAVING COUNT_BIG(*)>1;
SELECT id_periodo,id_empresa FROM dbo.PERIODO_CONTABLE WHERE mes NOT BETWEEN 1 AND 12 OR anio NOT BETWEEN 1 AND 9999 OR fecha_inicio>fecha_fin;
SELECT a.id_periodo,b.id_periodo FROM dbo.PERIODO_CONTABLE a JOIN dbo.PERIODO_CONTABLE b ON a.id_empresa=b.id_empresa AND a.id_periodo<b.id_periodo AND a.fecha_inicio<=b.fecha_fin AND b.fecha_inicio<=a.fecha_fin;
SELECT nombre_estado,COUNT_BIG(*) Duplicados FROM dbo.ESTADO GROUP BY nombre_estado HAVING COUNT_BIG(*)>1;
SELECT a.id_asiento FROM dbo.ASIENTO_CONTABLE a LEFT JOIN dbo.DETALLE_ASIENTO d ON d.id_asiento=a.id_asiento GROUP BY a.id_asiento,a.total_debe,a.total_haber HAVING SUM(d.debe)<>SUM(d.haber) OR SUM(d.debe)<>a.total_debe OR SUM(d.haber)<>a.total_haber OR COUNT(d.id_cuenta_contable)=0;
SELECT a.id_asiento FROM dbo.ASIENTO_CONTABLE a JOIN dbo.DETALLE_ASIENTO d ON d.id_asiento=a.id_asiento JOIN dbo.CUENTA_CONTABLE c ON c.id_cuenta_contable=d.id_cuenta_contable LEFT JOIN dbo.DISTRIBUCION_ANALITICA da ON da.id_distribucion_analitica=d.id_distribucion_analitica WHERE c.id_empresa<>a.id_empresa OR (da.id_empresa<>a.id_empresa);
SELECT cc.id_configuracion FROM dbo.CONFIGURACION_CONTABLE cc JOIN dbo.CUENTA_CONTABLE c ON c.id_cuenta_contable=cc.id_cuenta_contable WHERE cc.id_empresa<>c.id_empresa;
SELECT id_empresa,numero_asiento,COUNT_BIG(*) Duplicados FROM dbo.ASIENTO_CONTABLE GROUP BY id_empresa,numero_asiento HAVING COUNT_BIG(*)>1;
/* Antes de publicar revisar Script y DeployReport: DETALLE_ASIENTO cambia su PK y recibe
   identidad de línea; puede necesitar reconstrucción de tabla conservando todas las filas.
   Conservar un respaldo restaurable. No aceptar pérdidas ni modificaciones de otras bases. */
SELECT id_periodo,id_empresa FROM dbo.PERIODO_CONTABLE
WHERE fecha_inicio<>CASE WHEN anio BETWEEN 1 AND 9999 AND mes BETWEEN 1 AND 12 THEN DATEFROMPARTS(anio,mes,1) END OR fecha_fin<>EOMONTH(fecha_inicio);