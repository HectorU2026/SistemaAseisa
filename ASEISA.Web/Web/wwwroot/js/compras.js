(function(root){
 'use strict';
 function decimal(texto,escala){const s=String(texto??'').trim();if(s.startsWith('-'))throw Error('No se pueden poner números negativos aquí');if(!/^\d+(\.\d+)?$/.test(s))throw Error('El campo solo admite números');const p=s.split('.');if((p[1]||'').length>escala)throw Error('Revise la cantidad de decimales');return BigInt(p[0])*10n**BigInt(escala)+BigInt((p[1]||'').padEnd(escala,'0')||'0');}
 function redondear(n,d){return (n+d/2n)/d;}
 function calcular(lineas,descuento){
  const pct=decimal(descuento,2);if(pct>10000n)throw Error('El descuento debe estar entre 0 y 100');
  if(!lineas.length||lineas.length>500)throw Error('Ingrese entre 1 y 500 productos');
  const ids=new Set();let subtotal=0n;
  const filas=lineas.map(l=>{const cantidad=decimal(l.cantidad,0),precio=decimal(l.precio,2),iva=decimal(l.iva,4),id=Number(l.id);
   if(!Number.isInteger(id)||id<=0||ids.has(id))throw Error('Seleccione productos válidos sin duplicados');ids.add(id);
   if(cantidad<=0n||cantidad>2147483647n)throw Error('La cantidad debe ser un entero positivo');
   const base=cantidad*precio;if(base>999999999999999999n)throw Error('El importe excede el límite permitido');subtotal+=base;
   return {id,base,iva,descuento:base*pct/10000n,resto:base*pct%10000n};
  });
  if(subtotal>999999999999999999n)throw Error('El subtotal excede el límite permitido');
  const rebaja=redondear(subtotal*pct,10000n);let pendientes=rebaja-filas.reduce((a,l)=>a+l.descuento,0n);
  const orden=[...filas].sort((a,b)=>a.resto===b.resto?a.id-b.id:a.resto>b.resto?-1:1);
  for(const l of orden){if(pendientes--<=0n)break;l.descuento++;}
  let impuesto=0n;for(const l of filas){l.impuesto=redondear((l.base-l.descuento)*l.iva,1000000n);l.total=l.base-l.descuento+l.impuesto;impuesto+=l.impuesto;}
  if(subtotal-rebaja+impuesto>999999999999999999n)throw Error('El total excede el límite permitido');
  return {subtotal,descuento:rebaja,neto:subtotal-rebaja,iva:impuesto,total:subtotal-rebaja+impuesto,lineas:filas};
 }
 function moneda(n,codigo='CRC'){return (codigo==='CRC'?'₡':codigo==='USD'?'US$':codigo+' ')+new Intl.NumberFormat('es-CR',{maximumFractionDigits:0}).format(n/100n)+','+(n%100n).toString().padStart(2,'0');}
 function hayDatos(d){return !!(d.proveedor||d.termino||d.estado||d.fecha||(d.descuento&&d.descuento!=='0')||d.lineas.some(l=>l.id||(l.cantidad&&l.cantidad!=='1')||(l.precio&&l.precio!=='0')));}
 function validarNumero(texto,tipo,badInput=false){try{if(!texto)throw Error(badInput?'El campo solo admite números':'Complete este campo.');const valor=decimal(texto,tipo==='cantidad'?0:2);if(tipo==='cantidad'&&(valor<=0n||valor>2147483647n))throw Error('La cantidad debe ser un entero mayor que cero.');if(tipo==='descuento'&&valor>10000n)throw Error('El descuento no puede superar 100 %.');return '';}catch(e){return e.message;}}
 function visible(error,exigir,tocado){return exigir||tocado?error:'';}
 root.ComprasCalculo={decimal,calcular,moneda,hayDatos,validarNumero,visible};
 if(typeof document==='undefined')return;
 document.querySelectorAll('form').forEach(form=>form.addEventListener('submit',()=>{if(!form.checkValidity())return;form.querySelectorAll('[data-compra-enviando]').forEach(b=>{b.disabled=true;b.setAttribute('aria-busy','true');});}));
 const anular=document.querySelector('#anularCompra');anular?.addEventListener('show.bs.modal',e=>{anular.querySelector('[data-id-anular]').value=e.relatedTarget.dataset.compraId;anular.querySelector('[data-consecutivo-anular]').textContent=e.relatedTarget.dataset.consecutivo;});
 const tarjeta=document.querySelector('[data-borrador-listado]');
 if(tarjeta){try{const clave='aseisa.compras.'+document.body.dataset.comprasSesion;const borrador=JSON.parse(sessionStorage.getItem(clave)||'null');if(borrador?.v===1&&hayDatos(borrador))tarjeta.hidden=false;tarjeta.querySelector('[data-descartar-listado]').addEventListener('click',()=>{const modal=document.querySelector('#descartarBorrador');modal.querySelector('[data-confirmar-descarte]').onclick=()=>{sessionStorage.removeItem(clave);tarjeta.hidden=true;bootstrap.Modal.getInstance(modal).hide();};new bootstrap.Modal(modal).show();});}catch{}}
 document.querySelectorAll('[data-transicion-compra]').forEach(form=>{form.addEventListener('submit',e=>{if(form.dataset.confirmado==='true')return;e.preventDefault();form.querySelector('button[type="submit"],button:not([type])').disabled=false;const modal=document.querySelector('#confirmarEstadoCompra');modal.querySelector('[data-estado-texto]').textContent=form.dataset.transicionCompra;modal.querySelector('[data-confirmar-estado]').onclick=()=>{form.dataset.confirmado='true';form.requestSubmit();bootstrap.Modal.getInstance(modal).hide();};new bootstrap.Modal(modal).show();});});
 const form=document.querySelector('[data-formulario-compra]');if(!form)return;
 const catalogo=JSON.parse(document.querySelector('[data-catalogo-compra]').textContent);const cuerpo=form.querySelector('[data-lineas-compra]');
 const editando=form.dataset.edicion==='true',scope=form.dataset.scope,clave='aseisa.compras.'+scope;
 const pref=name=>form.elements.namedItem('Formulario.'+name);
 let pendiente=false,cancelando=false,enviando=false,destino='';const guardarBoton=form.querySelector('[data-guardar-compra]'),catalogoIncompleto=guardarBoton.disabled;
 const aviso=document.querySelector('[data-borrador-aviso]');
 const mensaje=form.querySelector('[data-error-lineas]');
 function filas(){return [...cuerpo.querySelectorAll('[data-linea]')];}
 function leer(){return {v:1,moneda:form.dataset.moneda,proveedor:pref('IdProveedor').value,termino:pref('IdTerminoPago').value,estado:pref('IdEstado').value,fecha:pref('FechaRequerida').value,descuento:pref('PorcentajeDescuento').value,lineas:filas().map(f=>({id:f.querySelector('[data-producto]').value,cantidad:f.querySelector('[data-cantidad]').value,precio:f.querySelector('[data-precio]').value}))};}
 function guardar(){if(editando||!scope||pendiente||cancelando)return;try{const datos=leer();if(!hayDatos(datos)){borrar();return;}sessionStorage.setItem(clave,JSON.stringify(datos));return true;}catch{mensaje.textContent='No fue posible conservar el borrador en este navegador. Mantenga abierta la página.';return false;}}
 function borrar(){try{sessionStorage.removeItem(clave);}catch{}}
 function renumerar(){filas().forEach((f,i)=>{for(const [tipo,nombre] of [['producto','IdProducto'],['cantidad','Cantidad'],['precio','PrecioUnitario']])f.querySelector('[data-'+tipo+']').name='Formulario.Productos['+i+'].'+nombre;});}
 function ayuda(input,texto){input.setCustomValidity(texto);let span=input.parentElement.querySelector('[data-validacion-compra]');if(!span){span=document.createElement('span');span.dataset.validacionCompra='';span.className='text-danger d-block';span.setAttribute('aria-live','polite');input.after(span);}span.textContent=texto;if(!texto){const anterior=input.parentElement.querySelector('.field-validation-error');if(anterior)anterior.textContent='';}}
 function actualizar(exigir=false){renumerar();const validas=[];let completa=true;const ids=new Set();
  for(const f of filas()){
   const selector=f.querySelector('[data-producto]'),p=catalogo.find(p=>p.IdProducto===Number(selector.value));
   let errorProducto=!p?'Seleccione un producto.':ids.has(p.IdProducto)?'No repita un producto; ajuste su cantidad.':'';
   if(p)ids.add(p.IdProducto);ayuda(selector,exigir||selector.dataset.tocado?errorProducto:'');
   let valida=!errorProducto;
   for(const tipo of ['cantidad','precio']){const input=f.querySelector('[data-'+tipo+']');const error=validarNumero(input.value,tipo,input.validity.badInput);if(error)valida=false;ayuda(input,visible(error,exigir,input.dataset.tocado));}
   f.querySelector('[data-iva-linea]').textContent=p?String(p.PorcentajeIVA).replace(/(\.\d*?)0+$/,'$1').replace(/\.$/,'').replace('.',',')+' %':'—';f.querySelector('[data-total-linea]').textContent='—';
   if(valida)validas.push({id:p.IdProducto,cantidad:f.querySelector('[data-cantidad]').value,precio:f.querySelector('[data-precio]').value,iva:p.PorcentajeIVA});else completa=false;
  }
  const descuento=pref('PorcentajeDescuento');const errorDescuento=validarNumero(descuento.value,'descuento');ayuda(descuento,visible(errorDescuento,exigir,descuento.dataset.tocado));
  try{const r=validas.length&&!errorDescuento?calcular(validas,descuento.value):{subtotal:0n,descuento:0n,neto:0n,iva:0n,total:0n,lineas:[]};for(const k of ['subtotal','descuento','neto','iva','total'])form.querySelector('[data-'+k+']').textContent=moneda(r[k],form.dataset.moneda);for(const l of r.lineas){const f=filas().find(f=>Number(f.querySelector('[data-producto]').value)===l.id);f.querySelector('[data-total-linea]').textContent=moneda(l.total,form.dataset.moneda);}mensaje.textContent=validas.length&&!completa?'Cálculo provisional: complete las filas pendientes.':exigir&&!filas().length?'Ingrese al menos un producto.':'';return completa&&filas().length>0&&!errorDescuento;
  }catch(e){mensaje.textContent=e.message;return false;}
 }
 function agregar(datos){if(filas().length>=500){mensaje.textContent='Se permiten hasta 500 productos.';return;}const tr=document.createElement('tr');tr.dataset.linea='';const select=document.createElement('select');select.className='form-select';select.required=true;select.dataset.producto='';select.add(new Option('Seleccione',''));for(const p of catalogo){if(!editando||!p.Nombre.endsWith('(histórico)')||String(p.IdProducto)===String(datos?.id))select.add(new Option(p.Codigo+' · '+p.Nombre,p.IdProducto));}const td=document.createElement('td');td.append(select);tr.append(td);
  for(const [tipo,min,step,valor] of [['cantidad','1','1',datos?.cantidad??'1'],['precio','0','0.01',datos?.precio??'0']]){const celda=document.createElement('td'),input=document.createElement('input');Object.assign(input,{type:'number',min,step,value:String(valor),required:true,className:'form-control'});input.dataset[tipo]='';celda.append(input);tr.append(celda);}
  for(const tipo of ['ivaLinea','totalLinea']){const celda=document.createElement('td');celda.dataset[tipo]='';tr.append(celda);}const accion=document.createElement('td'),boton=document.createElement('button');boton.type='button';boton.className='btn btn-outline-danger btn-sm';boton.dataset.quitarProducto='';boton.setAttribute('aria-label','Quitar producto');const icono=document.createElement('i');icono.className='bi bi-trash';boton.append(icono,document.createTextNode(' Quitar'));accion.append(boton);tr.append(accion);cuerpo.append(tr);if(datos)select.value=datos.id;actualizar();}
 form.querySelector('[data-agregar-producto]').addEventListener('click',()=>{agregar();guardar();});
 cuerpo.addEventListener('click',e=>{if(e.target.closest('[data-quitar-producto]')){e.target.closest('tr').remove();actualizar();guardar();}});
 cuerpo.addEventListener('change',e=>{if(e.target.matches('[data-producto]')){e.target.dataset.tocado='true';const f=e.target.closest('tr'),p=catalogo.find(p=>p.IdProducto===Number(e.target.value));f.querySelector('[data-precio]').value=p?.CostoReferencia??'0';}actualizar();guardar();});
 form.addEventListener('input',e=>{e.target.dataset.tocado='true';actualizar();guardar();});pref('IdProveedor').addEventListener('change',()=>{const op=pref('IdProveedor').selectedOptions[0];if(op?.dataset.termino)pref('IdTerminoPago').value=op.dataset.termino;guardar();});
 let guardado=null;if(!editando&&scope)try{guardado=JSON.parse(sessionStorage.getItem(clave)||'null');}catch{borrar();}
 if(guardado&&guardado.v===1&&Array.isArray(guardado.lineas)&&guardado.lineas.length<=500&&form.dataset.servidorError!=='true'){
  pendiente=true;aviso.hidden=false;form.querySelector('[data-guardar-compra]').disabled=true;
  document.querySelector('[data-continuar-borrador]').addEventListener('click',()=>{if(guardado.moneda!==form.dataset.moneda){mensaje.textContent='La moneda base cambió. Revise el borrador antes de descartar y registrar nuevamente; no se convertirán sus importes automáticamente.';return;}pref('IdProveedor').value=guardado.proveedor;pref('IdTerminoPago').value=guardado.termino;pref('IdEstado').value=guardado.estado;pref('FechaRequerida').value=guardado.fecha;pref('PorcentajeDescuento').value=guardado.descuento;cuerpo.replaceChildren();guardado.lineas.forEach(l=>agregar(l));pendiente=false;aviso.hidden=true;form.querySelector('[data-guardar-compra]').disabled=catalogoIncompleto;actualizar();mensaje.textContent='Borrador recuperado. Revise los catálogos y los importes vigentes antes de guardar.';});
  document.querySelector('[data-descartar-borrador]').addEventListener('click',()=>{const modal=document.querySelector('#descartarBorrador');modal.querySelector('[data-confirmar-descarte]').onclick=()=>{borrar();pendiente=false;aviso.hidden=true;form.querySelector('[data-guardar-compra]').disabled=catalogoIncompleto;bootstrap.Modal.getInstance(modal).hide();};new bootstrap.Modal(modal).show();});
 }
 if(guardado&&new URL(location.href).searchParams.get('borrador')==='continuar'&&pendiente)document.querySelector('[data-continuar-borrador]').click();
 if(!filas().length)agregar();else actualizar();
 form.noValidate=true;form.addEventListener('submit',e=>{if(enviando){e.preventDefault();return;}if(pendiente||!actualizar(true)||!form.checkValidity()){e.preventDefault();form.reportValidity();return;}guardar();enviando=true;form.querySelector('[data-guardar-compra]').disabled=true;form.querySelector('[data-compra-cargando]').hidden=false;});
 document.querySelector('[data-volver-compra]').addEventListener('click',e=>{
  if(editando){document.querySelector('[data-cancelar-compra]').click();e.preventDefault();return;}
  if(!hayDatos(leer())&&!pendiente)return;e.preventDefault();destino=e.currentTarget.href;new bootstrap.Modal(document.querySelector('#salirCompra')).show();
 });
 document.querySelector('[data-salir-guardar]').addEventListener('click',()=>{try{if(!pendiente&&!guardar())throw Error();if(!sessionStorage.getItem(clave))throw Error();location.assign(destino);}catch{mensaje.textContent='No fue posible guardar el borrador. Mantenga abierta esta página.';bootstrap.Modal.getInstance(document.querySelector('#salirCompra')).hide();}});
 document.querySelector('[data-salir-descartar]').addEventListener('click',()=>{cancelando=true;borrar();location.assign(destino);});
 document.querySelectorAll('[data-cancelar-compra]').forEach(a=>a.addEventListener('click',e=>{e.preventDefault();destino=a.href;if(root.bootstrap){new bootstrap.Modal(document.querySelector('#cancelarCompra')).show();}else if(confirm(editando?'¿Cancelar edición?':'¿Cancelar registro?')){cancelando=true;if(!editando)borrar();try{sessionStorage.setItem('aseisa.compras.cancelacion',editando?'Edición cancelada':'Compra cancelada');}catch{}location.assign(destino);}}));
 document.querySelector('[data-confirmar-cancelacion]').addEventListener('click',()=>{cancelando=true;if(!editando)borrar();try{sessionStorage.setItem('aseisa.compras.cancelacion',editando?'Edición cancelada':'Compra cancelada');}catch{}location.assign(destino);});
 addEventListener('pagehide',guardar);addEventListener('pageshow',e=>{if(e.persisted&&enviando){enviando=false;guardarBoton.disabled=catalogoIncompleto;form.querySelector('[data-compra-cargando]').hidden=true;mensaje.textContent='Verifique si la compra fue registrada antes de intentar enviarla nuevamente.';}});
})(globalThis);
// Vista previa informativa; SQL calcula el vencimiento con el plazo histórico de la orden.
(()=>{if(typeof document==='undefined')return;const fecha=document.querySelector('[data-fecha-factura]'),salida=document.querySelector('[data-vencimiento-compra]');if(!fecha||!salida)return;function actualizar(){const dias=Number(salida.dataset.dias),d=new Date(fecha.value+'T00:00:00Z');if(!Number.isInteger(dias)||dias<=0||!Number.isFinite(d.getTime())){salida.textContent='Indique una fecha válida.';return;}d.setUTCDate(d.getUTCDate()+dias);salida.textContent=Number.isFinite(d.getTime())?new Intl.DateTimeFormat('es-CR',{timeZone:'UTC'}).format(d):'Revise la fecha y el plazo.';}fecha.addEventListener('input',actualizar);actualizar();})();
