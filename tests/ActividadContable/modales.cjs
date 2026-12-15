'use strict';
const fs=require('node:fs'),vm=require('node:vm'),assert=require('node:assert/strict');let n=0;
const check=(x,m)=>{assert.ok(x,m);n++;console.log('OK JS '+m)};
const view=fs.readFileSync('ASEISA.Web/Web/Pages/Contabilidad/Listado_CuentaContable.cshtml','utf8');
const script=view.match(/<script>([\s\S]*?)<\/script>/)[1];const elements=new Map();
const get=id=>{if(!elements.has(id))elements.set(id,{value:'',textContent:'',className:'',addEventListener:(e,f)=>{get(id).listener=f},querySelector:()=>get(id+'-icon')});return elements.get(id)};
vm.runInNewContext(script,{document:{getElementById:get}});
for(const habilitar of [false,true]){get('modalEstadoCuenta').listener({relatedTarget:{dataset:{id:'17',nombre:'Cuenta sintética',habilitar:String(habilitar)}}});check(get('idEstadoCuenta').value==='17','modal conserva id');check(get('habilitarEstadoCuenta').value===String(habilitar),'modal envía acción '+habilitar);check(get('confirmarEstadoCuenta').textContent===(habilitar?'Habilitar':'Inhabilitar'),'confirmación coherente');}
let sent=0,shown=0;const modal={querySelector:s=>s.includes('texto')?message:accept},message={},accept={};const button={disabled:false};
const form={dataset:{contaConfirmar:'¿Confirma?'},checkValidity:()=>true,querySelectorAll:()=>[button],addEventListener:(e,f)=>form.handler=f,requestSubmit:()=>{const e=event();form.handler(e);if(!e.defaultPrevented)sent++}};
function event(){return{defaultPrevented:false,preventDefault(){this.defaultPrevented=true}}}
class Modal{constructor(x){this.x=x;Modal.current=this}show(){shown++}hide(){}static getInstance(){return Modal.current}}
vm.runInNewContext(fs.readFileSync('ASEISA.Web/Web/wwwroot/js/contabilidad.js','utf8'),{document:{querySelector:s=>s==='#confirmacionContable'?modal:null,querySelectorAll:()=>[form]},bootstrap:{Modal},Intl,BigInt,globalThis:{}});
form.handler(event());check(shown===1&&sent===0,'confirmación no envía antes de aceptar');check(message.textContent==='¿Confirma?','modal usa texto');accept.onclick();check(sent===1&&button.disabled,'aceptación envía una vez y bloquea botón');form.handler(event());check(sent===1,'evita doble envío');
console.log('TOTAL='+n);
