// Comprobaciones estáticas complementarias: no ejecutan el procedimiento ni sustituyen la integración SQL.
const fs=require('fs'),assert=require('node:assert/strict');
const sql=fs.readFileSync('ASEISA.API/BD/dbo/Stored Procedures/ObtenerAnalisisVentas.sql','utf8');
const da=fs.readFileSync('ASEISA.API/DA/AnalisisVentasDA.cs','utf8');
let total=0;function check(c,n){assert(c,n);console.log('OK '+n);total++;}
check(!/\b(?:INSERT|UPDATE|DELETE|MERGE)\s+(?:INTO\s+)?dbo\./i.test(sql),'sin escrituras en tablas empresariales');
check(!/JOIN\s+dbo\.(DETALLE_|PAGO_|ROL_USUARIO)/i.test(sql),'sin relaciones que multipliquen encabezados');
check(/GROUP BY Moneda/.test(sql),'resúmenes por moneda');
check(/COUNT\(DISTINCT CASE WHEN EsOrden=1 THEN Operacion END\)/.test(sql),'órdenes contadas por origen distinto');
check(/CASE WHEN EsFacturada=1 THEN Total/.test(sql),'suma vendida sólo de facturas vigentes');
check(sql.includes("IN(N'Emitida',N'Pagada')"),'estados válidos resueltos por catálogo');
check(!/id_estado(?:_factura|_cotizacion)?\s*=\s*\d+/i.test(sql),'sin estados numéricos fijos');
check(sql.includes('o.Fecha>=@desde AND o.Fecha<DATEADD(DAY,1,@hasta)'),'incluye todo el último día');
check(sql.includes('NOT EXISTS(SELECT 1 FROM #facturas f WHERE f.id_cotizacion=c.id_cotizacion)'),'suprime etapa previa de operación ya facturada');
check(!/NOLOCK|sp_executesql|EXEC\s*\(/i.test(sql),'sin lecturas sucias ni SQL dinámico');
check(sql.includes('INTO #filtradas')&&sql.includes('FROM #filtradas GROUP BY Moneda'),'resumen y detalle parten del mismo conjunto materializado');
check(sql.includes('WHERE @exportar=1 OR Fila BETWEEN'),'exportación sin paginación conserva orden');
check((sql.match(/cl\.id_empresa=@id_empresa/g)||[]).length===3,'clientes acotados a empresa en todas las ramas');
check(sql.includes('v.id_empresa=f.id_empresa')&&sql.includes('c.id_empresa=@id_empresa'),'orígenes y facturas acotados a empresa');
check(da.includes('CommandType.StoredProcedure')&&da.includes('JsonSerializer.Serialize(filtro.Estados)'),'Dapper parametriza procedimiento y estados');
check(da.indexOf('ReadAsync<OperacionReporteVentas>')<da.indexOf('ReadAsync<ResumenVentasMoneda>'),'orden del contrato Dapper detalle/resumen');
check(sql.includes("CASE WHEN Moneda='SIN DOCUMENTAR' THEN NULL"),'no suma importes de moneda desconocida');
console.log('TOTAL='+total);
