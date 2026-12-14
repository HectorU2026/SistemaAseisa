// Comprobaciones estáticas. No ejecutan SQL ni sustituyen una prueba transaccional aislada.
const fs=require('fs'),assert=require('node:assert/strict');let n=0;function caso(c,m){assert(c,m);console.log('OK REP002 SQL: '+m);n++;}
const leer=p=>fs.readFileSync('ASEISA.API/BD/dbo/'+p,'utf8');
const validar=leer('Stored Procedures/ValidarResponsableVenta.sql'),editar=leer('Stored Procedures/EditarCotizacion.sql'),crear=leer('Stored Procedures/RegistrarCotizacion.sql'),facturar=leer('Stored Procedures/FacturarOrdenDeVenta.sql'),reporte=leer('Stored Procedures/ObtenerVentasPorVendedor.sql');
for(const tabla of ['COTIZACION','VENTAS']){const sql=leer('Tables/'+tabla+'.sql');caso(sql.includes('[id_vendedor_responsable] INT NULL'),tabla+' conserva NULL para históricos');caso(sql.includes('FOREIGN KEY ([id_vendedor_responsable],[id_empresa])'),tabla+' comprueba empresa mediante FK compuesta');}
caso(validar.includes('@responsable<>@actor')&&validar.includes('THROW 51701'),'Vendedor no puede asignar a otra persona');
caso(validar.includes("r.nombre='Administrador' AND u.id_usuario=@actor"),'Administrador puede declarar su propia gestión');
caso(validar.includes("u.estado_aprobacion='Aprobado'")&&validar.includes('u.id_empresa=@empresa')&&validar.includes("e.nombre_estado='Activo'"),'asignación comprueba empresa, aprobación y actividad');
caso(validar.includes("ea.nombre_estado='Activo'")&&validar.includes("er.nombre_estado='Activo'"),'asignación comprueba rol y asignación activos');
caso(crear.indexOf('ValidarResponsableVenta')<crear.indexOf('INSERT INTO dbo.COTIZACION'),'creación valida antes de persistir');
caso(editar.includes('WITH (UPDLOCK, HOLDLOCK)')&&editar.includes('@cambiar_vendedor=0 OR @id_vendedor_responsable IS NULL'),'edición serializada y conservación de solicitudes antiguas');
caso(editar.includes('IF EXISTS(SELECT 1 FROM dbo.VENTAS')&&editar.includes('THROW 51703'),'no reasigna operaciones facturadas');
caso(editar.includes("'EDITAR', @anterior, @nuevo")&&editar.includes('SELECT * FROM dbo.COTIZACION'),'bitácora conserva responsable anterior y nuevo en un solo evento');
caso(facturar.includes('SELECT @id_vendedor_responsable=id_vendedor_responsable FROM dbo.COTIZACION WITH(UPDLOCK,HOLDLOCK)'),'facturación copia snapshot bajo bloqueo de cotización');
caso(facturar.includes('@id_cotizacion, @id_vendedor_responsable, @id_usuario, @numero_venta'),'responsable y actor se almacenan separados');
caso(!/UPDATE\s+(?:dbo\.)?(?:COTIZACION|VENTAS)\s+SET\s+id_vendedor_responsable/i.test(facturar),'no completa atribuciones históricas al facturar');
for(const disparador of ['ProtegerResponsableVenta','ProtegerResponsableCotizacion'])caso(leer('Triggers/'+disparador+'.sql').includes('THROW 51703'),disparador+' bloquea cambios posteriores');
caso(reporte.includes('v.id_vendedor_responsable IdVendedor')&&!reporte.includes('v.id_usuario')&&!reporte.includes('CONTACTO'),'atribución no deriva de facturador ni contacto actual');
caso(reporte.includes("IN(N'Emitida',N'Pagada')"),'sólo facturas vigentes generan monto vendido');
caso(!/JOIN\s+dbo\.(DETALLE|PAGO|ROL_USUARIO)/i.test(reporte),'no multiplica facturas por líneas, pagos o roles');
caso(reporte.includes('GROUP BY IdVendedor,Vendedor,Activo,Moneda')&&reporte.includes("Moneda='SIN DOCUMENTAR' THEN NULL"),'agrupa por responsable y moneda sin sumar moneda desconocida');
caso(reporte.includes('@incluir_inactivos=1 OR u.Activo=1 OR v.id_vendedor_responsable IS NULL'),'históricos inactivos opcionales y desconocidos explícitos');
caso(reporte.includes("COALESCE(u.Nombre,N'Sin vendedor identificado')"),'no inventa responsables históricos');
caso(reporte.includes('f.id_empresa=@empresa')&&reporte.includes('v.id_empresa=f.id_empresa')&&reporte.includes('c.id_empresa=@empresa'),'aislamiento en factura, venta y cliente');
caso(reporte.includes('f.fecha_emision<DATEADD(DAY,1,@hasta)')&&reporte.includes('ORDER BY Moneda ASC'),'fechas inclusivas y ranking separado por moneda');
caso(reporte.includes('WHERE @exportar=1 OR Fila BETWEEN'),'exportaciones incluyen todos los grupos');
const script=fs.readFileSync('scripts/Reportes-ActualizarREP002.sql','utf8');
caso(script.includes('@confirmar_respaldo BIT=0')&&script.includes('SERVERPROPERTY')&&script.includes('DB_NAME()<>@base_esperada')&&script.includes('DB_ID()<>@id_base_esperada'),'script exige revisión, respaldo y destino exacto');
caso(script.includes('BEGIN TRANSACTION')&&script.includes('ROLLBACK TRANSACTION')&&script.includes('COL_LENGTH'),'script transaccional con columnas idempotentes');
caso(script.includes('is_not_trusted=1')&&script.includes('sys.foreign_key_columns')&&script.includes('i.has_filter=0'),'script revisa equivalencia y confianza de restricciones');
const fuentes=['Functions/EsResponsableComercialVigente.sql','Stored Procedures/ValidarResponsableVenta.sql','Stored Procedures/ObtenerResponsablesVenta.sql','Stored Procedures/RegistrarCotizacion.sql','Stored Procedures/EditarCotizacion.sql','Stored Procedures/ObtenerCotizacionPorId.sql','Stored Procedures/FacturarOrdenDeVenta.sql','Stored Procedures/ObtenerVentasPorVendedor.sql','Triggers/ProtegerResponsableCotizacion.sql','Triggers/ProtegerResponsableVenta.sql'];
for(const fuente of fuentes){const canon=leer(fuente).trim().replace(/^CREATE\s+(PROCEDURE|FUNCTION|TRIGGER)/i,'CREATE OR ALTER $1').replaceAll("'","''");const vigente=fuente==='Stored Procedures/FacturarOrdenDeVenta.sql'?fs.readFileSync('scripts/Contabilidad-ActualizarReportesFinancieros.sql','utf8'):script;caso(vigente.replace(/\r\n/g,'\n').includes(canon.replace(/\r\n/g,'\n')),'actualización vigente coincide con '+fuente);}
console.log('TOTAL='+n);
