// Comprobaciones de navegación y catálogo; no ejecutan SQL ni funcionalidades pendientes.
const fs=require('fs'),assert=require('assert');let n=0;function caso(v,t){assert(v,t);n++;console.log('OK Navegación: '+t);}
const base='ASEISA.Web/Web/Pages/Reportes/',centro=fs.readFileSync(base+'Index.cshtml','utf8');
const categorias=[...centro.matchAll(/Id = "([^"]+)"[\s\S]*?Reportes = new\[\]\s*\{([\s\S]*?)\n\s{12}\}/g)].map(m=>({id:m[1],reportes:[...m[2].matchAll(/\(Icono: "[^"]+", Nombre: "([^"]+)", Ruta: "([^"]+)", Disponible: (true|false)\)/g)].map(r=>({nombre:r[1],ruta:r[2],disponible:r[3]==='true'}))}));
caso(categorias.length===4,'cuatro categorías existentes');const todos=categorias.flatMap(c=>c.reportes);
caso(todos.length===17,'catálogo completo sin borrar reportes pendientes');caso(new Set(todos.map(r=>r.ruta)).size===todos.length,'rutas únicas sin tarjetas duplicadas');caso(new Set(todos.map(r=>r.nombre.toLowerCase())).size===todos.length,'nombres únicos');
const categoria=r=>categorias.find(c=>c.reportes.some(x=>x.ruta===r))?.id;
caso(categoria('/Reportes/ReporteCuentasPorCobrar')==='ventas','cuentas por cobrar en Ventas');caso(categoria('/Reportes/ReporteCuentasPorPagar')==='compras','cuentas por pagar en Compras');
for(const r of ['EstadoResultados','BalanceComprobacion','BalanceGeneral','ReporteLibroMayor','ReporteFlujoEfectivo'])caso(categoria('/Reportes/'+r)==='finanzas',r+' en Finanzas/Contabilidad');
const pendientes=todos.filter(r=>!r.disponible).map(r=>r.ruta).sort();caso(JSON.stringify(pendientes)===JSON.stringify(['/Reportes/ReporteFiscal','/Reportes/MovimientosInventario','/Reportes/TrazabilidadProducto'].sort()),'pendientes conservan Próximamente sin habilitar módulos');
const activos=todos.filter(r=>r.disponible);caso(activos.length===14,'se conservan los catorce reportes disponibles, incluyendo Tablas Dinámicas');
for(const r of activos){const archivo='ASEISA.Web/Web/Pages'+r.ruta+'.cshtml';caso(fs.existsSync(archivo),r.ruta+' tiene página real');const s=fs.readFileSync(archivo,'utf8');caso((s.match(/<partial name="_VolverCentroReportes"\s*\/>/g)||[]).length===1,r.ruta+' tiene un solo regreso común');}
const parcial=fs.readFileSync('ASEISA.Web/Web/Pages/Shared/_VolverCentroReportes.cshtml','utf8');caso(parcial.includes('asp-page="/Reportes/Index"')&&!/https?:|javascript:|onclick/i.test(parcial),'regreso local mediante Razor, sin historial ni JavaScript');
const css=fs.readFileSync('ASEISA.Web/Web/wwwroot/css/Reportes.css','utf8');caso(css.includes('.rep-volver-centro:focus-visible'),'foco visible de teclado');
console.log('TOTAL='+n);
