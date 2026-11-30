const fs = require('fs');
const vm = require('vm');
const assert = require('assert/strict');
const codigo = fs.readFileSync('ASEISA.Web/Web/wwwroot/js/aseisa-mensajes.js','utf8');
const contexto = { };vm.runInNewContext(codigo,contexto);
const helper = contexto.AseisaMensajes;let total=0;
function respuesta(status,tipo,datos,redirected=false){return {status,ok:status<400,redirected,headers:{get:()=>tipo},json:async()=>datos};}
(async()=>{
  const contenido=await helper.leerRespuesta(respuesta(200,'application/json',{id:1}));assert.equal(contenido.id,1);total++;
  await assert.rejects(helper.leerRespuesta(respuesta(400,'application/problem+json',{mensaje:'Revise la identificación.'})),/identificación/);total++;
  await assert.rejects(helper.leerRespuesta(respuesta(503,'text/html',{})),/Servicio temporalmente/);total++;
  await assert.rejects(helper.leerRespuesta(respuesta(200,'text/html',{})),/Servicio temporalmente/);total++;
  await assert.rejects(helper.leerRespuesta(respuesta(200,'application/json',{},true)),/Servicio temporalmente/);total++;
  await assert.rejects(helper.leerRespuesta(respuesta(500,'application/problem+json',{mensaje:'SqlException SELECT dbo.USUARIO'})),e=>!e.message.includes('SqlException')&&!e.message.includes('dbo.'));total++;
  await assert.rejects(helper.leerRespuesta(respuesta(504,'application/problem+json',{}),true),/Verifique el resultado/);total++;
  await assert.rejects(helper.leerRespuesta(respuesta(429,'application/problem+json',{})),/Espere unos minutos/);total++;
  const nodo={setAttribute(){}};helper.mostrar(nodo,'<script>privado</script>');assert.equal(nodo.textContent,'Ocurrió un error inesperado.');total++;
  console.log('TOTAL='+total+'; sin fetch, API, SQL ni correos.');
})().catch(e=>{console.error(e.message);process.exitCode=1;});