const fs=require('fs'),vm=require('vm'),assert=require('assert/strict');
let n=0;const ctx={};vm.runInNewContext(fs.readFileSync('ASEISA.Web/Web/wwwroot/js/bancos-moneda.js','utf8'),ctx);
const api=ctx.BancosMoneda;function caso(nombre,f){f();n++;console.log('OK '+nombre);}
caso('CRC muestra colones',()=>assert.equal(api.simbolo('CRC'),'₡'));
caso('USD muestra dólares',()=>assert.equal(api.simbolo('USD'),'$'));
caso('normaliza código',()=>assert.equal(api.simbolo(' crc '),'₡'));
caso('sin selección no inventa dólares',()=>assert.equal(api.simbolo(''),''));
caso('moneda de factura tiene prioridad',()=>assert.equal(api.monedaOperacion('CRC','USD'),'CRC'));
caso('sin factura utiliza la moneda del banco',()=>assert.equal(api.monedaOperacion('','USD'),'USD'));
const eventos={},simbolo={textContent:''},select={value:'CRC',addEventListener:(n,f)=>eventos[n]=f};
const browser={document:{readyState:'complete',getElementById:id=>id==='Cuenta_Moneda'?select:null,querySelectorAll:()=>[simbolo]}};
vm.runInNewContext(fs.readFileSync('ASEISA.Web/Web/wwwroot/js/bancos-moneda.js','utf8'),browser);
caso('inicializa el formulario CRC',()=>assert.equal(simbolo.textContent,'₡'));
caso('cambio dinámico a USD',()=>{select.value='USD';eventos.change();assert.equal(simbolo.textContent,'$');});
console.log('TOTAL='+n+'; sin API ni SQL.');
