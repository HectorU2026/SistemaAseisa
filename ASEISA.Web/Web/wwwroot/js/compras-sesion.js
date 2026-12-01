(function(root){
 'use strict'; const prefijo='aseisa.compras.';
 function limpiar(storage){try{for(let i=storage.length-1;i>=0;i--){const k=storage.key(i);if(k&&k.startsWith(prefijo))storage.removeItem(k);}}catch{}}
 function sincronizar(storage,scope){try{const anterior=storage.getItem(prefijo+'sesion');if(!scope||anterior!==scope)limpiar(storage);if(scope)storage.setItem(prefijo+'sesion',scope);}catch{}}
 root.ComprasBorradores={limpiar,sincronizar,prefijo};
 if(typeof document==='undefined')return;
 const scope=document.body.dataset.comprasSesion||'';try{sincronizar(root.sessionStorage,scope);}catch{}
 if(document.querySelector('[data-compra-registrada]'))try{root.sessionStorage.removeItem(prefijo+scope);}catch{}
 try{const aviso=root.sessionStorage.getItem(prefijo+'cancelacion');if(aviso==='Compra cancelada'||aviso==='Edición cancelada'){const div=document.createElement('div');div.className='alert alert-info';div.setAttribute('role','status');div.textContent=aviso;document.querySelector('main')?.prepend(div);root.sessionStorage.removeItem(prefijo+'cancelacion');}}catch{}
 document.addEventListener('submit',e=>{if(new URL(e.target.action,location.href).pathname.toLowerCase().endsWith('/seguridad/logout'))limpiar(root.sessionStorage);});
})(globalThis);