/* ASEISA: diagnóstico de cobro SQL 51508. PREPARADO; NO EJECUTADO.
   Ejecutar completo en SSMS, conectado a aseisa-sql-server.database.windows.net / ASEISA_BD.
   No requiere modo SQLCMD. Todo el archivo contiene exclusivamente SELECT y CTE.
   No ejecuta procedimientos ni SQL dinámico; no hay DML, DDL, tablas temporales o transacciones.
   Busca factura FAC-000001 y banco 000-000001-0 EN LA MISMA EMPRESA.
   Si la pareja no es única, los resultados dependientes quedan vacíos: revisar sección 01.
   No hay TOP(1), IDs empresariales fijos ni búsqueda por un nombre de empresa supuesto.
   Sin NOLOCK. Consultar sin operaciones concurrentes; distintos SELECT no son una instantánea única.
   No incluye credenciales, usuarios, tokens, claves de operación ni cuerpos de bitácora.
   El orden 51508 representa el repositorio, no prueba el estado histórico del POST.
   Actor, monto, fecha, método y GUID del POST no están disponibles: NO se simula un pago.
*/
SELECT N'00_DESTINO' Seccion,SYSUTCDATETIME() MomentoUtc,
 CONVERT(nvarchar(128),SERVERPROPERTY('ServerName')) Servidor,DB_NAME() BaseDatos,
 CONVERT(int,SERVERPROPERTY('EngineEdition')) EngineEdition,
 CASE WHEN DB_NAME()=N'ASEISA_BD' AND CONVERT(int,SERVERPROPERTY('EngineEdition'))=5
 THEN N'AZURE / ASEISA_BD: confirmar además el servidor en SSMS'
 ELSE N'DESTINO NO ESPERADO: no interpretar como evidencia de Azure' END Evaluacion;

-- 01: selección automática; no se elige una empresa si hay ambigüedad
;WITH Candidatos AS (
 SELECT f.id_factura,f.id_venta,f.id_empresa,b.id_cuenta_bancaria
 FROM dbo.FACTURA f JOIN dbo.CUENTA_BANCARIA b ON b.id_empresa=f.id_empresa
 WHERE f.numero_factura=N'FAC-000001' AND b.numero_cuenta=N'000-000001-0'
), T AS (SELECT * FROM Candidatos WHERE (SELECT COUNT_BIG(*) FROM Candidatos)=1)

SELECT N'01_IDENTIFICACION' Seccion,(SELECT COUNT_BIG(*) FROM Candidatos) ParejasEncontradas,
 (SELECT COUNT_BIG(*) FROM T) ContextosSeleccionados,
 (SELECT COUNT_BIG(*) FROM dbo.FACTURA WHERE numero_factura=N'FAC-000001') FacturasConEseNumero,
 (SELECT COUNT_BIG(*) FROM dbo.CUENTA_BANCARIA WHERE numero_cuenta=N'000-000001-0') BancosConEseNumero,
 CASE WHEN (SELECT COUNT_BIG(*) FROM Candidatos)=1 THEN N'ÚNICA: continuar'
 ELSE N'NO SELECCIONADA: revisar candidatos; no asumir empresa' END Resultado;


-- 01b: candidatos; valores de referencia de la prueba, no filtros excluyentes
;WITH Candidatos AS (
 SELECT f.id_factura,f.id_venta,f.id_empresa,b.id_cuenta_bancaria
 FROM dbo.FACTURA f JOIN dbo.CUENTA_BANCARIA b ON b.id_empresa=f.id_empresa
 WHERE f.numero_factura=N'FAC-000001' AND b.numero_cuenta=N'000-000001-0'
), T AS (SELECT * FROM Candidatos WHERE (SELECT COUNT_BIG(*) FROM Candidatos)=1)

SELECT N'01B_CANDIDATOS' Seccion,c.*,e.razon_social Empresa,e.moneda_base,f.total,
 CASE WHEN (SELECT COUNT_BIG(*) FROM T)=1 THEN N'SELECCIONADO' ELSE N'AMBIGUO' END Seleccion,
 N'Prueba reportada: total 107350.00 CRC; si no corresponde, detener la interpretación.' Advertencia
FROM Candidatos c JOIN dbo.EMPRESA e ON e.id_empresa=c.id_empresa
JOIN dbo.FACTURA f ON f.id_factura=c.id_factura ORDER BY c.id_empresa,c.id_factura,c.id_cuenta_bancaria;


-- 02: condiciones 51508 en orden, con primera incumplida
;WITH Candidatos AS (
 SELECT f.id_factura,f.id_venta,f.id_empresa,b.id_cuenta_bancaria
 FROM dbo.FACTURA f JOIN dbo.CUENTA_BANCARIA b ON b.id_empresa=f.id_empresa
 WHERE f.numero_factura=N'FAC-000001' AND b.numero_cuenta=N'000-000001-0'
), T AS (SELECT * FROM Candidatos WHERE (SELECT COUNT_BIG(*) FROM Candidatos)=1)
, D AS (
 SELECT t.*,f.saldo_pendiente,f.moneda moneda_factura,ef.nombre_estado estado_factura,
 v.moneda moneda_venta,e.moneda_base,b.moneda moneda_banco,b.id_cuenta_contable cuenta_banco,
 eb.nombre_estado estado_banco,c.id_cuenta_contable cuenta_cxc,c.id_diario,c.id_distribucion_analitica,
 d.tipo,d.activo,d.id_empresa empresa_diario,
 (SELECT COUNT(*) FROM dbo.ESTADO WHERE nombre_estado='Activo') activos,
 (SELECT COUNT(*) FROM dbo.ESTADO_FACTURA WHERE nombre_estado='Emitida') emitidas,
 (SELECT COUNT(*) FROM dbo.ESTADO_FACTURA WHERE nombre_estado='Pagada') pagadas,
 (SELECT COUNT(*) FROM dbo.ESTADO WHERE nombre_estado='Borrador') borradores,
 (SELECT COUNT(*) FROM dbo.CONFIGURACION_CONTABLE WHERE id_empresa=t.id_empresa AND clave='CUENTA_CXC') configuraciones,
 (SELECT COUNT(*) FROM dbo.ASIENTO_CONTABLE a JOIN dbo.ESTADO s ON s.id_estado=a.id_estado
  WHERE a.id_empresa=t.id_empresa AND a.tipo_origen='Factura' AND a.numero_asiento=CONCAT('AST-FAC-',t.id_factura)
  AND s.nombre_estado IN('Contabilizado','Activo','Emitida')) reconocimientos
 FROM T t JOIN dbo.FACTURA f ON f.id_factura=t.id_factura
 JOIN dbo.EMPRESA e ON e.id_empresa=t.id_empresa
 LEFT JOIN dbo.VENTAS v ON v.id_venta=t.id_venta AND v.id_empresa=t.id_empresa
 LEFT JOIN dbo.ESTADO_FACTURA ef ON ef.id_estado_factura=f.id_estado_factura
 JOIN dbo.CUENTA_BANCARIA b ON b.id_cuenta_bancaria=t.id_cuenta_bancaria
 LEFT JOIN dbo.ESTADO eb ON eb.id_estado=b.id_estado
 LEFT JOIN dbo.CONFIGURACION_CONTABLE c ON c.id_empresa=t.id_empresa AND c.clave='CUENTA_CXC'
 LEFT JOIN dbo.DIARIO_CONTABLE d ON d.id_diario=c.id_diario
), Pruebas AS (
 SELECT D.id_empresa,D.id_factura,x.* FROM D CROSS APPLY (VALUES
 (10,N'RegistrarPagoCliente:19',N'Existe estado Activo',CASE WHEN activos=1 THEN 1 ELSE 0 END,N'La ausencia produce 51508 antes de escribir; duplicados causarían otro error SQL.'),
 (20,N'RegistrarPagoCliente:50',N'Emitida y Pagada únicos en ESTADO_FACTURA',CASE WHEN emitidas=1 AND pagadas=1 THEN 1 ELSE 0 END,N'Esta validación ocurre después de comprobar factura Emitida con saldo.'),
 (30,N'GenerarAsientoOperacion:27',N'CUENTA_CXC: cuenta, diario y distribución',CASE WHEN configuraciones=1 AND cuenta_cxc IS NOT NULL AND id_diario IS NOT NULL AND id_distribucion_analitica IS NOT NULL THEN 1 ELSE 0 END,N'Duplicados de configuración son además una anomalía de esquema.'),
 (40,N'GenerarAsientoOperacion:28',N'Diario activo de Bancos de la empresa',CASE WHEN empresa_diario=id_empresa AND tipo='Bancos' AND activo=1 THEN 1 ELSE 0 END,N'Un diario de Ventas no satisface el cobro.'),
 (50,N'GenerarAsientoOperacion:31',N'Cuenta contable del banco activo',CASE WHEN estado_banco='Activo' AND cuenta_banco IS NOT NULL THEN 1 ELSE 0 END,N'Banco inactivo se rechaza antes por otra validación, 51502.'),
 (60,N'GenerarAsientoOperacion:32',N'Factura reconocida: AST-FAC-<id>, origen Factura y estado admitido',CASE WHEN reconocimientos>0 THEN 1 ELSE 0 END,N'Contabilizado, Activo o Emitida; Borrador no satisface esta búsqueda.'),
 (70,N'GenerarAsientoOperacion:34',N'Moneda de VENTAS documentada e igual a moneda base',CASE WHEN NULLIF(moneda_venta,'') IS NOT NULL AND moneda_venta=moneda_base THEN 1 ELSE 0 END,N'Consulta VENTAS.moneda, no sólo FACTURA.moneda; no convierte importes.'),
 (80,N'GuardarAsientoContable:23',N'Existe estado Borrador',CASE WHEN borradores=1 THEN 1 ELSE 0 END,N'Posterior a período abierto; duplicados causarían otro error SQL.'),
 (90,N'GuardarAsientoContable:34',N'Diario sigue activo y pertenece a la empresa',CASE WHEN empresa_diario=id_empresa AND activo=1 THEN 1 ELSE 0 END,N'Revalidación posterior; no tiene el mismo mapeo explícito HTTP que los primeros dos procedimientos.'),
 (100,N'ValidarConciliacionAsiento:55',N'Cuentas de control CxC y banco documentadas',CASE WHEN cuenta_cxc IS NOT NULL AND cuenta_banco IS NOT NULL THEN 1 ELSE 0 END,N'Comprobación anidada posterior, sin mapeo HTTP explícito 503. Reutiliza las cuentas actuales al generar un asiento nuevo.')
 ) x(Orden,ProcedimientoYLinea,Condicion,Cumple,Observacion)
)
SELECT N'02_VALIDACIONES_51508' Seccion,p.*,
 CASE WHEN Cumple=1 THEN N'CUMPLE'
 WHEN Orden=(SELECT MIN(Orden) FROM Pruebas WHERE Cumple=0) THEN N'PRIMERA INCUMPLIDA'
 ELSE N'INCUMPLIDA POSTERIOR' END Resultado
FROM Pruebas p ORDER BY Orden;


-- 02b: resumen; no confundir evaluación actual con prueba del intento histórico
;WITH Candidatos AS (
 SELECT f.id_factura,f.id_venta,f.id_empresa,b.id_cuenta_bancaria
 FROM dbo.FACTURA f JOIN dbo.CUENTA_BANCARIA b ON b.id_empresa=f.id_empresa
 WHERE f.numero_factura=N'FAC-000001' AND b.numero_cuenta=N'000-000001-0'
), T AS (SELECT * FROM Candidatos WHERE (SELECT COUNT_BIG(*) FROM Candidatos)=1)
, D AS (
 SELECT t.*,f.saldo_pendiente,f.moneda moneda_factura,ef.nombre_estado estado_factura,
 v.moneda moneda_venta,e.moneda_base,b.moneda moneda_banco,b.id_cuenta_contable cuenta_banco,
 eb.nombre_estado estado_banco,c.id_cuenta_contable cuenta_cxc,c.id_diario,c.id_distribucion_analitica,
 d.tipo,d.activo,d.id_empresa empresa_diario,
 (SELECT COUNT(*) FROM dbo.ESTADO WHERE nombre_estado='Activo') activos,
 (SELECT COUNT(*) FROM dbo.ESTADO_FACTURA WHERE nombre_estado='Emitida') emitidas,
 (SELECT COUNT(*) FROM dbo.ESTADO_FACTURA WHERE nombre_estado='Pagada') pagadas,
 (SELECT COUNT(*) FROM dbo.ESTADO WHERE nombre_estado='Borrador') borradores,
 (SELECT COUNT(*) FROM dbo.CONFIGURACION_CONTABLE WHERE id_empresa=t.id_empresa AND clave='CUENTA_CXC') configuraciones,
 (SELECT COUNT(*) FROM dbo.ASIENTO_CONTABLE a JOIN dbo.ESTADO s ON s.id_estado=a.id_estado
  WHERE a.id_empresa=t.id_empresa AND a.tipo_origen='Factura' AND a.numero_asiento=CONCAT('AST-FAC-',t.id_factura)
  AND s.nombre_estado IN('Contabilizado','Activo','Emitida')) reconocimientos
 FROM T t JOIN dbo.FACTURA f ON f.id_factura=t.id_factura
 JOIN dbo.EMPRESA e ON e.id_empresa=t.id_empresa
 LEFT JOIN dbo.VENTAS v ON v.id_venta=t.id_venta AND v.id_empresa=t.id_empresa
 LEFT JOIN dbo.ESTADO_FACTURA ef ON ef.id_estado_factura=f.id_estado_factura
 JOIN dbo.CUENTA_BANCARIA b ON b.id_cuenta_bancaria=t.id_cuenta_bancaria
 LEFT JOIN dbo.ESTADO eb ON eb.id_estado=b.id_estado
 LEFT JOIN dbo.CONFIGURACION_CONTABLE c ON c.id_empresa=t.id_empresa AND c.clave='CUENTA_CXC'
 LEFT JOIN dbo.DIARIO_CONTABLE d ON d.id_diario=c.id_diario
), Pruebas AS (
 SELECT D.id_empresa,D.id_factura,x.* FROM D CROSS APPLY (VALUES
 (10,N'RegistrarPagoCliente:19',N'Existe estado Activo',CASE WHEN activos=1 THEN 1 ELSE 0 END,N'La ausencia produce 51508 antes de escribir; duplicados causarían otro error SQL.'),
 (20,N'RegistrarPagoCliente:50',N'Emitida y Pagada únicos en ESTADO_FACTURA',CASE WHEN emitidas=1 AND pagadas=1 THEN 1 ELSE 0 END,N'Esta validación ocurre después de comprobar factura Emitida con saldo.'),
 (30,N'GenerarAsientoOperacion:27',N'CUENTA_CXC: cuenta, diario y distribución',CASE WHEN configuraciones=1 AND cuenta_cxc IS NOT NULL AND id_diario IS NOT NULL AND id_distribucion_analitica IS NOT NULL THEN 1 ELSE 0 END,N'Duplicados de configuración son además una anomalía de esquema.'),
 (40,N'GenerarAsientoOperacion:28',N'Diario activo de Bancos de la empresa',CASE WHEN empresa_diario=id_empresa AND tipo='Bancos' AND activo=1 THEN 1 ELSE 0 END,N'Un diario de Ventas no satisface el cobro.'),
 (50,N'GenerarAsientoOperacion:31',N'Cuenta contable del banco activo',CASE WHEN estado_banco='Activo' AND cuenta_banco IS NOT NULL THEN 1 ELSE 0 END,N'Banco inactivo se rechaza antes por otra validación, 51502.'),
 (60,N'GenerarAsientoOperacion:32',N'Factura reconocida: AST-FAC-<id>, origen Factura y estado admitido',CASE WHEN reconocimientos>0 THEN 1 ELSE 0 END,N'Contabilizado, Activo o Emitida; Borrador no satisface esta búsqueda.'),
 (70,N'GenerarAsientoOperacion:34',N'Moneda de VENTAS documentada e igual a moneda base',CASE WHEN NULLIF(moneda_venta,'') IS NOT NULL AND moneda_venta=moneda_base THEN 1 ELSE 0 END,N'Consulta VENTAS.moneda, no sólo FACTURA.moneda; no convierte importes.'),
 (80,N'GuardarAsientoContable:23',N'Existe estado Borrador',CASE WHEN borradores=1 THEN 1 ELSE 0 END,N'Posterior a período abierto; duplicados causarían otro error SQL.'),
 (90,N'GuardarAsientoContable:34',N'Diario sigue activo y pertenece a la empresa',CASE WHEN empresa_diario=id_empresa AND activo=1 THEN 1 ELSE 0 END,N'Revalidación posterior; no tiene el mismo mapeo explícito HTTP que los primeros dos procedimientos.'),
 (100,N'ValidarConciliacionAsiento:55',N'Cuentas de control CxC y banco documentadas',CASE WHEN cuenta_cxc IS NOT NULL AND cuenta_banco IS NOT NULL THEN 1 ELSE 0 END,N'Comprobación anidada posterior, sin mapeo HTTP explícito 503. Reutiliza las cuentas actuales al generar un asiento nuevo.')
 ) x(Orden,ProcedimientoYLinea,Condicion,Cumple,Observacion)
)
SELECT N'02B_RESUMEN' Seccion,
 CASE WHEN NOT EXISTS(SELECT 1 FROM T) THEN N'NO EVALUABLE: contexto ausente o ambiguo'
 WHEN EXISTS(SELECT 1 FROM Pruebas WHERE Cumple=0) THEN N'CONDICIÓN INCUMPLIDA DETECTADA'
 ELSE N'NO SE DETECTA UNA CONDICIÓN 51508 INCUMPLIDA ACTUALMENTE' END Resultado,
 (SELECT MIN(Orden) FROM Pruebas WHERE Cumple=0) PrimerOrdenIncumplido,
 N'Revisar precondiciones y definiciones instaladas. Los datos pudieron cambiar después del error.' Alcance;


-- 03: precondiciones con otros códigos que pueden impedir alcanzar el 51508
;WITH Candidatos AS (
 SELECT f.id_factura,f.id_venta,f.id_empresa,b.id_cuenta_bancaria
 FROM dbo.FACTURA f JOIN dbo.CUENTA_BANCARIA b ON b.id_empresa=f.id_empresa
 WHERE f.numero_factura=N'FAC-000001' AND b.numero_cuenta=N'000-000001-0'
), T AS (SELECT * FROM Candidatos WHERE (SELECT COUNT_BIG(*) FROM Candidatos)=1)
, D AS (
 SELECT t.*,f.saldo_pendiente,f.moneda moneda_factura,ef.nombre_estado estado_factura,
 v.moneda moneda_venta,e.moneda_base,b.moneda moneda_banco,b.id_cuenta_contable cuenta_banco,
 eb.nombre_estado estado_banco,c.id_cuenta_contable cuenta_cxc,c.id_diario,c.id_distribucion_analitica,
 d.tipo,d.activo,d.id_empresa empresa_diario,
 (SELECT COUNT(*) FROM dbo.ESTADO WHERE nombre_estado='Activo') activos,
 (SELECT COUNT(*) FROM dbo.ESTADO_FACTURA WHERE nombre_estado='Emitida') emitidas,
 (SELECT COUNT(*) FROM dbo.ESTADO_FACTURA WHERE nombre_estado='Pagada') pagadas,
 (SELECT COUNT(*) FROM dbo.ESTADO WHERE nombre_estado='Borrador') borradores,
 (SELECT COUNT(*) FROM dbo.CONFIGURACION_CONTABLE WHERE id_empresa=t.id_empresa AND clave='CUENTA_CXC') configuraciones,
 (SELECT COUNT(*) FROM dbo.ASIENTO_CONTABLE a JOIN dbo.ESTADO s ON s.id_estado=a.id_estado
  WHERE a.id_empresa=t.id_empresa AND a.tipo_origen='Factura' AND a.numero_asiento=CONCAT('AST-FAC-',t.id_factura)
  AND s.nombre_estado IN('Contabilizado','Activo','Emitida')) reconocimientos
 FROM T t JOIN dbo.FACTURA f ON f.id_factura=t.id_factura
 JOIN dbo.EMPRESA e ON e.id_empresa=t.id_empresa
 LEFT JOIN dbo.VENTAS v ON v.id_venta=t.id_venta AND v.id_empresa=t.id_empresa
 LEFT JOIN dbo.ESTADO_FACTURA ef ON ef.id_estado_factura=f.id_estado_factura
 JOIN dbo.CUENTA_BANCARIA b ON b.id_cuenta_bancaria=t.id_cuenta_bancaria
 LEFT JOIN dbo.ESTADO eb ON eb.id_estado=b.id_estado
 LEFT JOIN dbo.CONFIGURACION_CONTABLE c ON c.id_empresa=t.id_empresa AND c.clave='CUENTA_CXC'
 LEFT JOIN dbo.DIARIO_CONTABLE d ON d.id_diario=c.id_diario
), Pruebas AS (
 SELECT D.id_empresa,D.id_factura,x.* FROM D CROSS APPLY (VALUES
 (10,N'RegistrarPagoCliente:19',N'Existe estado Activo',CASE WHEN activos=1 THEN 1 ELSE 0 END,N'La ausencia produce 51508 antes de escribir; duplicados causarían otro error SQL.'),
 (20,N'RegistrarPagoCliente:50',N'Emitida y Pagada únicos en ESTADO_FACTURA',CASE WHEN emitidas=1 AND pagadas=1 THEN 1 ELSE 0 END,N'Esta validación ocurre después de comprobar factura Emitida con saldo.'),
 (30,N'GenerarAsientoOperacion:27',N'CUENTA_CXC: cuenta, diario y distribución',CASE WHEN configuraciones=1 AND cuenta_cxc IS NOT NULL AND id_diario IS NOT NULL AND id_distribucion_analitica IS NOT NULL THEN 1 ELSE 0 END,N'Duplicados de configuración son además una anomalía de esquema.'),
 (40,N'GenerarAsientoOperacion:28',N'Diario activo de Bancos de la empresa',CASE WHEN empresa_diario=id_empresa AND tipo='Bancos' AND activo=1 THEN 1 ELSE 0 END,N'Un diario de Ventas no satisface el cobro.'),
 (50,N'GenerarAsientoOperacion:31',N'Cuenta contable del banco activo',CASE WHEN estado_banco='Activo' AND cuenta_banco IS NOT NULL THEN 1 ELSE 0 END,N'Banco inactivo se rechaza antes por otra validación, 51502.'),
 (60,N'GenerarAsientoOperacion:32',N'Factura reconocida: AST-FAC-<id>, origen Factura y estado admitido',CASE WHEN reconocimientos>0 THEN 1 ELSE 0 END,N'Contabilizado, Activo o Emitida; Borrador no satisface esta búsqueda.'),
 (70,N'GenerarAsientoOperacion:34',N'Moneda de VENTAS documentada e igual a moneda base',CASE WHEN NULLIF(moneda_venta,'') IS NOT NULL AND moneda_venta=moneda_base THEN 1 ELSE 0 END,N'Consulta VENTAS.moneda, no sólo FACTURA.moneda; no convierte importes.'),
 (80,N'GuardarAsientoContable:23',N'Existe estado Borrador',CASE WHEN borradores=1 THEN 1 ELSE 0 END,N'Posterior a período abierto; duplicados causarían otro error SQL.'),
 (90,N'GuardarAsientoContable:34',N'Diario sigue activo y pertenece a la empresa',CASE WHEN empresa_diario=id_empresa AND activo=1 THEN 1 ELSE 0 END,N'Revalidación posterior; no tiene el mismo mapeo explícito HTTP que los primeros dos procedimientos.'),
 (100,N'ValidarConciliacionAsiento:55',N'Cuentas de control CxC y banco documentadas',CASE WHEN cuenta_cxc IS NOT NULL AND cuenta_banco IS NOT NULL THEN 1 ELSE 0 END,N'Comprobación anidada posterior, sin mapeo HTTP explícito 503. Reutiliza las cuentas actuales al generar un asiento nuevo.')
 ) x(Orden,ProcedimientoYLinea,Condicion,Cumple,Observacion)
)
SELECT N'03_PRECONDICIONES' Seccion,id_empresa,id_factura,estado_factura,saldo_pendiente,
 (SELECT COUNT(*) FROM Pruebas) Comprobaciones51508Disponibles,
 estado_banco,moneda_factura,moneda_banco,
 (SELECT COUNT(*) FROM dbo.FACTURA f WHERE f.id_venta=D.id_venta) FacturasDeLaVenta,
 (SELECT COUNT(*) FROM dbo.CUENTA_POR_COBRAR c WHERE c.id_venta=D.id_venta) CuentasPorCobrar,
 CASE WHEN estado_factura='Emitida' AND saldo_pendiente>0 THEN N'ELEGIBLE' ELSE N'NO ELEGIBLE: puede rechazarse antes del asiento' END FacturaElegible,
 CASE WHEN estado_banco='Activo' AND NULLIF(TRIM(moneda_banco),'') IS NOT NULL
 AND UPPER(TRIM(moneda_banco))=UPPER(TRIM(moneda_factura)) THEN N'COMPATIBLE' ELSE N'RECHAZABLE ANTES: 51502' END BancoElegible,
 N'No se evalúan permisos, monto, método, fecha ni clave del POST. Tampoco se repite la operación.' Limitacion
FROM D;


-- 04: estados por nombre; los IDs se muestran, nunca se presuponen.
SELECT N'04_ESTADOS' Seccion,r.Catalogo,r.Nombre,r.Uso,
 CASE WHEN Catalogo=N'ESTADO' THEN (SELECT COUNT(*) FROM dbo.ESTADO e WHERE e.nombre_estado=r.Nombre)
 ELSE (SELECT COUNT(*) FROM dbo.ESTADO_FACTURA e WHERE e.nombre_estado=r.Nombre) END Cantidad,
 CASE WHEN Catalogo=N'ESTADO' THEN (SELECT STRING_AGG(CONVERT(nvarchar(max),id_estado),N',') FROM dbo.ESTADO e WHERE e.nombre_estado=r.Nombre)
 ELSE (SELECT STRING_AGG(CONVERT(nvarchar(max),id_estado_factura),N',') FROM dbo.ESTADO_FACTURA e WHERE e.nombre_estado=r.Nombre) END Identificadores
FROM (VALUES
 (N'ESTADO',N'Activo',N'Obligatorio: cobro y banco'),
 (N'ESTADO_FACTURA',N'Emitida',N'Obligatorio y único para cobro'),
 (N'ESTADO_FACTURA',N'Pagada',N'Obligatorio y único para cobro'),
 (N'ESTADO',N'Borrador',N'Obligatorio al generar el asiento'),
 (N'ESTADO',N'Emitida',N'ConfirmarFactura/reconocimiento; alternativa admitida por cobro'),
 (N'ESTADO',N'Contabilizado',N'Alternativa admitida para reconocimiento, no exigida por sí sola')
) r(Catalogo,Nombre,Uso);

-- 05: configuración CUENTA_CXC y cuenta, diario y distribución asociados
;WITH Candidatos AS (
 SELECT f.id_factura,f.id_venta,f.id_empresa,b.id_cuenta_bancaria
 FROM dbo.FACTURA f JOIN dbo.CUENTA_BANCARIA b ON b.id_empresa=f.id_empresa
 WHERE f.numero_factura=N'FAC-000001' AND b.numero_cuenta=N'000-000001-0'
), T AS (SELECT * FROM Candidatos WHERE (SELECT COUNT_BIG(*) FROM Candidatos)=1)

SELECT N'05_CUENTA_CXC' Seccion,t.id_empresa,c.id_configuracion,c.clave,c.id_cuenta_contable,
 cc.id_empresa EmpresaCuenta,cc.codigo CodigoCuenta,cc.nombre NombreCuenta,ec.nombre_estado EstadoCuenta,cc.permite_movimientos,
 c.id_diario,d.id_empresa EmpresaDiario,d.nombre Diario,d.tipo TipoDiario,d.activo DiarioActivo,
 c.id_distribucion_analitica,da.id_empresa EmpresaDistribucion,da.descripcion Distribucion,ed.nombre_estado EstadoDistribucion
FROM T t LEFT JOIN dbo.CONFIGURACION_CONTABLE c ON c.id_empresa=t.id_empresa AND c.clave='CUENTA_CXC'
LEFT JOIN dbo.CUENTA_CONTABLE cc ON cc.id_cuenta_contable=c.id_cuenta_contable
LEFT JOIN dbo.ESTADO ec ON ec.id_estado=cc.id_estado
LEFT JOIN dbo.DIARIO_CONTABLE d ON d.id_diario=c.id_diario
LEFT JOIN dbo.DISTRIBUCION_ANALITICA da ON da.id_distribucion_analitica=c.id_distribucion_analitica
LEFT JOIN dbo.ESTADO ed ON ed.id_estado=da.id_estado;


-- 06: cuenta bancaria y cuenta contable asociada
;WITH Candidatos AS (
 SELECT f.id_factura,f.id_venta,f.id_empresa,b.id_cuenta_bancaria
 FROM dbo.FACTURA f JOIN dbo.CUENTA_BANCARIA b ON b.id_empresa=f.id_empresa
 WHERE f.numero_factura=N'FAC-000001' AND b.numero_cuenta=N'000-000001-0'
), T AS (SELECT * FROM Candidatos WHERE (SELECT COUNT_BIG(*) FROM Candidatos)=1)

SELECT N'06_BANCO' Seccion,t.id_empresa,b.id_cuenta_bancaria,b.numero_cuenta,b.moneda,b.saldo_actual,
 eb.nombre_estado EstadoBanco,b.id_cuenta_contable,cc.id_empresa EmpresaCuentaContable,
 cc.codigo,cc.nombre,cc.naturaleza,cc.permite_movimientos,ec.nombre_estado EstadoCuentaContable
FROM T t JOIN dbo.CUENTA_BANCARIA b ON b.id_cuenta_bancaria=t.id_cuenta_bancaria
LEFT JOIN dbo.ESTADO eb ON eb.id_estado=b.id_estado
LEFT JOIN dbo.CUENTA_CONTABLE cc ON cc.id_cuenta_contable=b.id_cuenta_contable
LEFT JOIN dbo.ESTADO ec ON ec.id_estado=cc.id_estado;


-- 07: monedas y tipos de cambio; sólo saldos actuales, no históricos
;WITH Candidatos AS (
 SELECT f.id_factura,f.id_venta,f.id_empresa,b.id_cuenta_bancaria
 FROM dbo.FACTURA f JOIN dbo.CUENTA_BANCARIA b ON b.id_empresa=f.id_empresa
 WHERE f.numero_factura=N'FAC-000001' AND b.numero_cuenta=N'000-000001-0'
), T AS (SELECT * FROM Candidatos WHERE (SELECT COUNT_BIG(*) FROM Candidatos)=1)

SELECT N'07_FACTURA_Y_MONEDAS' Seccion,t.id_empresa,e.moneda_base,t.id_venta,
 v.moneda MonedaVenta,v.tipo_cambio TipoCambioVenta,f.id_factura,f.numero_factura,
 f.moneda MonedaFactura,f.tipo_cambio TipoCambioFactura,b.moneda MonedaBanco,
 ef.nombre_estado EstadoFactura,f.subtotal,f.impuesto,f.total,f.saldo_pendiente,f.fecha_emision,f.fecha_vencimiento
FROM T t JOIN dbo.EMPRESA e ON e.id_empresa=t.id_empresa JOIN dbo.FACTURA f ON f.id_factura=t.id_factura
LEFT JOIN dbo.VENTAS v ON v.id_venta=t.id_venta AND v.id_empresa=t.id_empresa
JOIN dbo.CUENTA_BANCARIA b ON b.id_cuenta_bancaria=t.id_cuenta_bancaria
LEFT JOIN dbo.ESTADO_FACTURA ef ON ef.id_estado_factura=f.id_estado_factura;


-- 08: asiento exacto de la factura y asientos de sus cobros
;WITH Candidatos AS (
 SELECT f.id_factura,f.id_venta,f.id_empresa,b.id_cuenta_bancaria
 FROM dbo.FACTURA f JOIN dbo.CUENTA_BANCARIA b ON b.id_empresa=f.id_empresa
 WHERE f.numero_factura=N'FAC-000001' AND b.numero_cuenta=N'000-000001-0'
), T AS (SELECT * FROM Candidatos WHERE (SELECT COUNT_BIG(*) FROM Candidatos)=1)

SELECT N'08_ASIENTOS' Seccion,t.id_factura,a.id_asiento,a.numero_asiento,a.tipo_origen,a.origen_id,
 a.fecha_asiento,ea.nombre_estado Estado,a.es_vigente,a.id_diario,a.id_asiento_revertido,a.id_asiento_anterior,
 a.moneda_documento,a.tipo_cambio_historico,a.total_debe,a.total_haber,
 (SELECT SUM(debe) FROM dbo.DETALLE_ASIENTO l WHERE l.id_asiento=a.id_asiento) DebeLineas,
 (SELECT SUM(haber) FROM dbo.DETALLE_ASIENTO l WHERE l.id_asiento=a.id_asiento) HaberLineas,
 CASE WHEN a.tipo_origen='Factura' AND a.numero_asiento=CONCAT('AST-FAC-',t.id_factura)
 AND ea.nombre_estado IN('Contabilizado','Activo','Emitida') THEN N'SATISFACE RECONOCIMIENTO'
 ELSE N'NO SATISFACE LA BÚSQUEDA EXACTA' END Evaluacion
FROM T t LEFT JOIN dbo.ASIENTO_CONTABLE a ON a.id_empresa=t.id_empresa AND (
 a.numero_asiento=CONCAT('AST-FAC-',t.id_factura) OR (a.tipo_origen='Factura' AND a.origen_id=t.id_factura)
 OR (a.tipo_origen='CobroVenta' AND EXISTS(SELECT 1 FROM dbo.PAGO_CLIENTE p
 JOIN dbo.CUENTA_POR_COBRAR c ON c.id_cuenta_cobrar=p.id_cuenta_cobrar WHERE c.id_venta=t.id_venta AND p.id_pago_cliente=a.origen_id)))
LEFT JOIN dbo.ESTADO ea ON ea.id_estado=a.id_estado ORDER BY a.id_asiento;


-- 09: saldos y pagos persistidos, sin atribuirlos automáticamente al intento fallido
;WITH Candidatos AS (
 SELECT f.id_factura,f.id_venta,f.id_empresa,b.id_cuenta_bancaria
 FROM dbo.FACTURA f JOIN dbo.CUENTA_BANCARIA b ON b.id_empresa=f.id_empresa
 WHERE f.numero_factura=N'FAC-000001' AND b.numero_cuenta=N'000-000001-0'
), T AS (SELECT * FROM Candidatos WHERE (SELECT COUNT_BIG(*) FROM Candidatos)=1)

SELECT N'09_SALDOS_ACTUALES' Seccion,t.id_factura,c.id_cuenta_cobrar,c.monto_original,c.saldo_pendiente SaldoCxC,
 f.total TotalFactura,f.saldo_pendiente SaldoFactura,
 (SELECT COUNT(*) FROM dbo.PAGO_CLIENTE p WHERE p.id_cuenta_cobrar=c.id_cuenta_cobrar) PagosPersistidos,
 COALESCE((SELECT SUM(p.monto) FROM dbo.PAGO_CLIENTE p WHERE p.id_cuenta_cobrar=c.id_cuenta_cobrar),0) SumaPagosPersistidos,
 CASE WHEN c.saldo_pendiente=f.saldo_pendiente THEN N'COINCIDEN' ELSE N'REVISAR' END Saldos,
 N'Sin saldo previo ni clave del POST no se atribuyen registros actuales a la solicitud fallida.' Advertencia
FROM T t JOIN dbo.FACTURA f ON f.id_factura=t.id_factura LEFT JOIN dbo.CUENTA_POR_COBRAR c ON c.id_venta=t.id_venta;


-- 09b: pagos y sus evidencias contables/de bitácora, sin mostrar claves de operación
;WITH Candidatos AS (
 SELECT f.id_factura,f.id_venta,f.id_empresa,b.id_cuenta_bancaria
 FROM dbo.FACTURA f JOIN dbo.CUENTA_BANCARIA b ON b.id_empresa=f.id_empresa
 WHERE f.numero_factura=N'FAC-000001' AND b.numero_cuenta=N'000-000001-0'
), T AS (SELECT * FROM Candidatos WHERE (SELECT COUNT_BIG(*) FROM Candidatos)=1)

SELECT N'09B_PAGOS' Seccion,p.id_pago_cliente,p.id_cuenta_cobrar,p.id_cuenta_bancaria,p.fecha_pago,p.monto,p.metodo_pago,
 ep.nombre_estado Estado,CASE WHEN p.clave_operacion IS NULL THEN N'SIN CLAVE' ELSE N'CON CLAVE' END Idempotencia,
 (SELECT COUNT(*) FROM dbo.ASIENTO_CONTABLE a WHERE a.id_empresa=t.id_empresa AND a.tipo_origen='CobroVenta' AND a.origen_id=p.id_pago_cliente) AsientosDelCobro,
 (SELECT COUNT(*) FROM dbo.BITACORA bi WHERE bi.id_empresa=t.id_empresa AND bi.tabla_afectada='PAGO_CLIENTE' AND bi.registro_id=CONVERT(varchar(100),p.id_pago_cliente)) EventosBitacora
FROM T t JOIN dbo.CUENTA_POR_COBRAR c ON c.id_venta=t.id_venta JOIN dbo.PAGO_CLIENTE p ON p.id_cuenta_cobrar=c.id_cuenta_cobrar
LEFT JOIN dbo.ESTADO ep ON ep.id_estado=p.id_estado ORDER BY p.id_pago_cliente;


-- 10: movimientos del banco; NO existe una FK directa del movimiento a la factura/pago
;WITH Candidatos AS (
 SELECT f.id_factura,f.id_venta,f.id_empresa,b.id_cuenta_bancaria
 FROM dbo.FACTURA f JOIN dbo.CUENTA_BANCARIA b ON b.id_empresa=f.id_empresa
 WHERE f.numero_factura=N'FAC-000001' AND b.numero_cuenta=N'000-000001-0'
), T AS (SELECT * FROM Candidatos WHERE (SELECT COUNT_BIG(*) FROM Candidatos)=1)

SELECT N'10_MOVIMIENTOS_BANCO' Seccion,m.id_movimiento_bancario,m.fecha_movimiento,m.tipo_movimiento,m.origen,m.monto,
 e.nombre_estado Estado,
 N'No existe vínculo directo con FAC-000001: coincidencias de monto/fecha/referencia no prueban identidad.' Advertencia
FROM T t JOIN dbo.MOVIMIENTO_BANCARIO m ON m.id_cuenta_bancaria=t.id_cuenta_bancaria
LEFT JOIN dbo.ESTADO e ON e.id_estado=m.id_estado ORDER BY m.id_movimiento_bancario;


-- 10b: saldo actual; no se inventa un saldo inicial o anterior
;WITH Candidatos AS (
 SELECT f.id_factura,f.id_venta,f.id_empresa,b.id_cuenta_bancaria
 FROM dbo.FACTURA f JOIN dbo.CUENTA_BANCARIA b ON b.id_empresa=f.id_empresa
 WHERE f.numero_factura=N'FAC-000001' AND b.numero_cuenta=N'000-000001-0'
), T AS (SELECT * FROM Candidatos WHERE (SELECT COUNT_BIG(*) FROM Candidatos)=1)

SELECT N'10B_RESUMEN_BANCO' Seccion,b.id_cuenta_bancaria,b.saldo_actual,
 (SELECT COUNT(*) FROM dbo.MOVIMIENTO_BANCARIO m WHERE m.id_cuenta_bancaria=b.id_cuenta_bancaria) MovimientosPersistidos,
 (SELECT COUNT(*) FROM dbo.PAGO_CLIENTE p WHERE p.id_cuenta_bancaria=b.id_cuenta_bancaria) PagosPersistidosEnBanco,
 N'CUENTA_BANCARIA no conserva saldo inicial ni saldo previo al intento. No se reconstruye historia ni se prueba qué solicitud cambió el saldo.' Limitacion
FROM T t JOIN dbo.CUENTA_BANCARIA b ON b.id_cuenta_bancaria=t.id_cuenta_bancaria;


-- 11: bitácora relacionada, excluyendo sus cuerpos y datos personales
;WITH Candidatos AS (
 SELECT f.id_factura,f.id_venta,f.id_empresa,b.id_cuenta_bancaria
 FROM dbo.FACTURA f JOIN dbo.CUENTA_BANCARIA b ON b.id_empresa=f.id_empresa
 WHERE f.numero_factura=N'FAC-000001' AND b.numero_cuenta=N'000-000001-0'
), T AS (SELECT * FROM Candidatos WHERE (SELECT COUNT_BIG(*) FROM Candidatos)=1)

SELECT N'11_BITACORA' Seccion,bi.id_bitacora,bi.fecha_accion,bi.tabla_afectada,bi.registro_id,bi.accion
FROM T t JOIN dbo.BITACORA bi ON bi.id_empresa=t.id_empresa AND (
 (bi.tabla_afectada='FACTURA' AND bi.registro_id=CONVERT(varchar(100),t.id_factura)) OR
 (bi.tabla_afectada='PAGO_CLIENTE' AND EXISTS(SELECT 1 FROM dbo.PAGO_CLIENTE p
 JOIN dbo.CUENTA_POR_COBRAR c ON c.id_cuenta_cobrar=p.id_cuenta_cobrar
 WHERE c.id_venta=t.id_venta AND bi.registro_id=CONVERT(varchar(100),p.id_pago_cliente)))) ORDER BY bi.id_bitacora;


-- 12: definiciones instaladas versus fuentes actuales del repositorio al preparar este archivo.
-- SHA-256 NVARCHAR/UTF-16LE, normalizando CRLF/CR y caracteres exteriores (BOM/tab/nueva línea/espacio).
-- Admite encabezados CREATE / ALTER / CREATE OR ALTER. No ejecuta ninguna definición.
-- COINCIDE acredita texto normalizado igual; DIFERENTE puede ser sólo formato/comentarios/corchetes.
-- No declarar diferencia funcional únicamente por un hash distinto. Se devuelve la definición para revisión.
-- NULL/objeto no visible puede indicar falta de VIEW DEFINITION; no afirmar que no está instalado.
;WITH Esperados AS (
 SELECT * FROM (VALUES
 (N'dbo.RegistrarPagoCliente',N'35A801224610CAA500B0FD0536E37E8AD10E2BD4AC27CD076FCECB488CFADA43',N'E7A69E301DC69B6DE91B62DF6CDEF0B7A3C3EABF814D217011B9AB85AD875BC0',N'0712339558CBFFBA470A029C320D7A97E3678AA8E48CE154C3BB44BD254A2831'),
 (N'dbo.GenerarAsientoOperacion',N'983C833480E1B47D397724E93E0253DBD62304F55363C2EFA8638B9927F9FAF2',N'05165E1C528E76F27753DB6758C80FFA3182DA0C4E5EA938601D76A1D5630F14',N'45F501A123F8CA52831EF3BE8829D281EFB310C6C2F075729C6FEC4C2661D891'),
 (N'dbo.GuardarAsientoContable',N'77ABB23E3A79B562F5BD9E241525DD5EB971DC1ACA03CBE2FEA2A48B9E4319E9',N'FFC2EA17963725462556293CB8AF22F36EEC06FB62812063DACA5EF07C3E079D',N'CE024011149AED190025764B56183104819C6263A23B3036C333361D5E5C68ED'),
 (N'dbo.ValidarConciliacionAsiento',N'FA0B315E767A31F78BE4A2CA5248884DDDD5E5187F1CF0DCC740FE2996C06CCC',N'CE0A4B945219F4D6FD546EA0AC20D73D4269938D2BC8A7F7B5C1DCAE2F65C811',N'476FCAE9786B702ADB620A92D9448E9EED3E6ED6CEEE8B28B1E51E869EFF5FF9'),
 (N'dbo.ValidarActorContable',N'0D93A6EEF53CAEE93BE69DC662E23846204F30A3D512E49978E88713590B3EF7',N'D0A2A965494BAF5D90DD3122C0827764FC7F958C729013259BE342B1AD6962CE',N'758E3EF070FB8A8E41E334E03DB735F527893ADC0563B409E666D2D75B6539D1'),
 (N'dbo.ValidarPeriodoContable',N'5666785B8B92DD2374A7B5364A559163353134831658B0F44476BFA5EAC0D1E3',N'A40537CD859FF27C799B4C00CF75220A104B0417FE9EA0CB2B27531D7FF721C3',N'5DE81DCCEBFEB569D2BB79DB2A64A099DBE062C203427B30D61EC643147EA611'),
 (N'dbo.ConfirmarFactura',N'4A09B832819308214B031C19319B809AB6023E16C25DAD2402FE4C5725A92B86',N'AA4C62117A1BDAF0D3692B58E2F53FA4C969C69D3AC4BE56F3DD083A67D981BD',N'E318F7C04AA0F72B077729C89F2DA9493DB8320D6D4B67F3502212413F5A2164'),
 (N'dbo.AsegurarCuentaPorCobrarFactura',N'DCC284691921A169E9D5D8A2850A9B95DDEFE2439E88DB1464E74B5A9A4580BE',N'BA0BD60B94EE7C5A81987FCB870EFA17918CD9B36EB92E2B3A83D0711AD2DAEA',N'4F8B54FA362C46744858FA1A35F58A14948AC58F56127B647ACD3AE0FCAC9477'),
 (N'dbo.FacturarOrdenDeVenta',N'6AD43FF402A580116355FF7C9BBA7C7ED28F7C1D7D6825B3099495ADB1D5282C',N'91A6737EE58D772DA15FEF92EDD170A0E27028375516D0C2CDA60A514DF60B4A',N'ACE4BAD26E09241721208C8DBD00971121024E4CE69FF3AB3CBA3B2B436AC822')
 ) x(Objeto,SHA256Create,SHA256Alter,SHA256CreateOrAlter)
), Definiciones AS (
 SELECT x.*,p.object_id,m.definition,m.uses_ansi_nulls,m.uses_quoted_identifier,
 TRIM(NCHAR(65279)+NCHAR(9)+NCHAR(10)+NCHAR(13)+N' ' FROM
 REPLACE(REPLACE(m.definition,NCHAR(13)+NCHAR(10),NCHAR(10)),NCHAR(13),NCHAR(10))) TextoNormalizado
 FROM Esperados x LEFT JOIN sys.procedures p ON p.object_id=OBJECT_ID(x.Objeto,N'P')
 LEFT JOIN sys.sql_modules m ON m.object_id=p.object_id
)
SELECT N'12_PROCEDIMIENTOS' Seccion,Objeto,
 CASE WHEN object_id IS NULL THEN N'NO VISIBLE O AUSENTE: verificar permisos/metadatos'
 WHEN definition IS NULL THEN N'DEFINICIÓN NO VISIBLE: requiere VIEW DEFINITION o revisar cifrado'
 WHEN CONVERT(varchar(64),HASHBYTES('SHA2_256',TextoNormalizado),2) IN(SHA256Create,SHA256Alter,SHA256CreateOrAlter)
 THEN N'COINCIDE CON REPOSITORIO (TEXTO NORMALIZADO)'
 ELSE N'DIFIERE TEXTO: comparar definición; formato distinto NO demuestra lógica distinta' END Comparacion,
 CONVERT(varchar(64),HASHBYTES('SHA2_256',TextoNormalizado),2) SHA256Instalado,
 SHA256Create,SHA256Alter,SHA256CreateOrAlter,uses_ansi_nulls,uses_quoted_identifier,definition DefinicionInstalada
FROM Definiciones ORDER BY Objeto;

SELECT N'13_ALCANCE' Seccion,
 N'LECTURA ÚNICAMENTE. No se probó ni repitió un cobro. La referencia HTTP no está vinculada como FK a movimientos.' Nota,
 N'El orden 51508 debe contrastarse con las definiciones instaladas. La ausencia de efectos actuales no prueba por sí sola el estado histórico.' Limitacion;