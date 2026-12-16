(() => {
 const tipo=document.querySelector('[name="Datos.TipoCuenta"]');
 const naturaleza=document.querySelector('[name="Datos.Naturaleza"]');
 if(!tipo||!naturaleza)return;
 function filtrar(){
  const esperada=({Activo:'Deudora',Gasto:'Deudora',Pasivo:'Acreedora',Patrimonio:'Acreedora',Ingreso:'Acreedora'})[tipo.value];
  for(const opcion of naturaleza.options){opcion.disabled=!!opcion.value&&!!esperada&&opcion.value!==esperada;}
  naturaleza.setCustomValidity(esperada&&naturaleza.value&&naturaleza.value!==esperada?'La naturaleza no corresponde al tipo de cuenta.':'');
 }
 tipo.addEventListener('change',filtrar);naturaleza.addEventListener('change',filtrar);filtrar();
})();
