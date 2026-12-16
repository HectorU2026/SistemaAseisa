# Sólo lecturas de configuración pública; ejecutar manualmente con Azure CLI autenticado.
# No inicia/detiene aplicaciones ni cambia configuración.
$ErrorActionPreference='Stop'
az account show --query '{nombre:name,estado:state}' --output json
if($LASTEXITCODE){throw 'Compruebe su sesión de Azure CLI y suscripción.'}
foreach($app in @('aseisa-web','aseisa-api','aseisa-seguridad')){
 Write-Output "Aplicación: $app"
 az webapp config show --resource-group rg-aseisa --name $app --query '{stack:netFrameworkVersion,proceso32bits:use32BitWorkerProcess}' --output json
 if($LASTEXITCODE){throw 'No se pudo leer la configuración; no se modificó nada.'}
}
Write-Output 'El stack no acredita el parche cargado. Compruébelo en Kudu con VerificarRuntimeKudu.ps1; no consultar ni compartir App Settings/secretos.'
