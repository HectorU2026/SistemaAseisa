(() => {
 const diccionario=JSON.parse(document.getElementById('diccionarioAdHoc').textContent);
 const seleccion=new Set(JSON.parse(document.getElementById('seleccionAdHoc').textContent).map(s=>{try{const c=JSON.parse(s);return c.Vista+'|'+c.Columna;}catch{return '';}}));
 const modulo=document.getElementById('selectModulo'), contenedor=document.getElementById('contenedorColumnas');
 function modificar(){
  document.getElementById('datosAdHoc').replaceChildren();
  document.getElementById('exportacionesAdHoc')?.remove();
  document.getElementById('criteriosAdHoc')?.remove();
  const estado=document.getElementById('estadoConsulta');estado.dataset.estado='modificada';estado.textContent='Configuración modificada. Genere nuevamente el reporte para consultar y exportar.';
 }
 function render(){
  contenedor.replaceChildren();
  if(!modulo.value){contenedor.textContent='Seleccione un módulo para elegir sus columnas.';return;}
  for(const vista of diccionario.filter(v=>v.Modulo===modulo.value)){
   const titulo=document.createElement('h3');titulo.className='adhoc-group-title';titulo.textContent=vista.Nombre;contenedor.append(titulo);
   for(const c of vista.Columnas){
    const div=document.createElement('div'),label=document.createElement('label'),input=document.createElement('input');
    div.className='form-check';label.className='form-check-label';input.className='form-check-input';input.type='checkbox';input.name='ColumnasSeleccionadasJson';input.value=JSON.stringify({Vista:vista.Vista,Columna:c.Columna});input.checked=seleccion.has(vista.Vista+'|'+c.Columna);
    input.addEventListener('change',()=>{const k=vista.Vista+'|'+c.Columna;if(input.checked)seleccion.add(k);else seleccion.delete(k);modificar();});
    label.append(input,document.createTextNode(' '+c.Nombre));div.append(label);contenedor.append(div);
   }
  }
 }
 modulo.addEventListener('change',()=>{seleccion.clear();render();modificar();});render();
})();
