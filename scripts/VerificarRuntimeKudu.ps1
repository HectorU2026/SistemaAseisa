# Ejecutar manualmente en PowerShell de Kudu del App Service Windows.
# No imprime variables de entorno, appsettings, credenciales ni líneas de comandos.
param([ValidateRange(0,2147483647)][int]$PidAplicacion=0)
foreach($hostDotnet in @('C:\Program Files\dotnet\dotnet.exe','C:\Program Files (x86)\dotnet\dotnet.exe')){
 if(Test-Path $hostDotnet){Write-Output "Runtimes instalados: $hostDotnet";& $hostDotnet --list-runtimes}
}
$root='D:\home\site\wwwroot'
foreach($file in @('Web.runtimeconfig.json','API.runtimeconfig.json')){
 $path=Join-Path $root $file
 if(Test-Path $path){$j=Get-Content $path -Raw|ConvertFrom-Json;Write-Output "Requisitos del artefacto $file";$j.runtimeOptions.frameworks|Select-Object name,version;Write-Output "RollForward: $($j.runtimeOptions.rollForward)"}
}
foreach($file in @('Web.deps.json','API.deps.json')){
 $path=Join-Path $root $file
 if(Test-Path $path){$j=Get-Content $path -Raw|ConvertFrom-Json;Write-Output "Paquetes del artefacto $file";$j.libraries.PSObject.Properties.Name|Where-Object {$_ -match '^(Microsoft.Bcl.Cryptography|System.Text.Json|System.Formats.Cbor)/'}}
}
if($PidAplicacion -gt 0){
 try{(Get-Process -Id $PidAplicacion -ErrorAction Stop).Modules|Where-Object ModuleName -eq 'coreclr.dll'|ForEach-Object {[pscustomobject]@{Proceso=$PidAplicacion;Modulo=$_.FileName;Version=$_.FileVersionInfo.ProductVersion}}}
 catch{Write-Warning 'No se pudo leer el módulo del PID. No elevar privilegios ni inferir el runtime cargado a partir del stack.'}
}else{Write-Output 'Para acreditar el runtime realmente cargado, identifique el PID del ERP en Process Explorer de Kudu (no el proceso .scm) y ejecute con -PidAplicacion <PID>.'}
