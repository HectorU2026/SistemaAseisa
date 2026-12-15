const fs=require('fs'),vm=require('vm'),assert=require('assert');let total=0;
function check(v,n){assert(v,n);console.log('OK '+n);total++;}
class E {constructor(tag){this.tag=tag;this.children=[];this.dataset={};this.listeners={};this.value='';this.textContent='';}append(...x){this.children.push(...x);}replaceChildren(...x){this.children=x;}addEventListener(n,f){this.listeners[n]=f;}remove(){this.removed=true;}}
const ids={};for(const n of ['diccionarioAdHoc','seleccionAdHoc','selectModulo','contenedorColumnas','datosAdHoc','exportacionesAdHoc','criteriosAdHoc','estadoConsulta'])ids[n]=new E(n);
ids.diccionarioAdHoc.textContent=JSON.stringify([{Vista:'VW_AdHoc_Facturas',Modulo:'Ventas',Nombre:'Facturas',Columnas:[{Columna:'IdentificacionCliente',Nombre:'Identificación del cliente'}]},{Vista:'VW_AdHoc_Inventario',Modulo:'Inventario',Nombre:'Inventario',Columnas:[{Columna:'Cantidad',Nombre:'Cantidad'}]}]);
ids.seleccionAdHoc.textContent=JSON.stringify(['{ "Vista": "VW_AdHoc_Facturas", "Columna": "IdentificacionCliente" }']);ids.selectModulo.value='Ventas';ids.datosAdHoc.children=['fila vieja'];
const doc={getElementById:n=>ids[n],createElement:n=>new E(n),createTextNode:t=>t};
vm.runInNewContext(fs.readFileSync('ASEISA.Web/Web/wwwroot/js/reporte-adhoc.js','utf8'),{document:doc});
const checks=()=>ids.contenedorColumnas.children.filter(c=>c.tag==='div').map(c=>c.children[0].children[0]);
check(checks().length===1&&checks()[0].checked,'selección restaurada por identificadores sin comparar JSON literal');
check(checks()[0].name==='ColumnasSeleccionadasJson','binding de columnas');
check(ids.contenedorColumnas.children[0].textContent==='Facturas','grupo amigable mediante textContent');
checks()[0].checked=false;checks()[0].listeners.change();
check(ids.datosAdHoc.children.length===0,'retira filas obsoletas al cambiar columna');
check(ids.exportacionesAdHoc.removed,'retira exportaciones al cambiar columna');
check(ids.estadoConsulta.dataset.estado==='modificada','estado modificado explícito');
ids.selectModulo.value='Inventario';ids.selectModulo.listeners.change();
check(checks().length===1&&!checks()[0].checked,'cambio de módulo limpia selección anterior');
check(ids.estadoConsulta.textContent.includes('Genere nuevamente'),'mensaje de reejecución');
ids.selectModulo.value='';ids.selectModulo.listeners.change();check(ids.contenedorColumnas.textContent.includes('Seleccione un módulo'),'módulo vacío orienta al usuario');
check(!fs.readFileSync('ASEISA.Web/Web/wwwroot/js/reporte-adhoc.js','utf8').includes('innerHTML'),'metadatos no se insertan como HTML');
console.log('TOTAL='+total);
