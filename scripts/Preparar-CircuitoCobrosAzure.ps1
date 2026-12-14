# Sólo artefactos locales; no conecta a Azure ni a SQL.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Salida,[switch]$IncluirSeguridad,[switch]$SoloAPI)
$ErrorActionPreference='Stop'
$raiz=Split-Path -Parent $PSScriptRoot
$destino=[IO.Path]::GetFullPath($Salida)
if((Test-Path $destino) -or $destino.StartsWith($raiz,[StringComparison]::OrdinalIgnoreCase)){throw 'Utilice una carpeta nueva fuera del repositorio.'}
New-Item -ItemType Directory $destino|Out-Null
$apps=@(@('Web','ASEISA.Web/Web/Web.csproj'),@('API','ASEISA.API/API/API.csproj'))
if($SoloAPI -and $IncluirSeguridad){throw 'Seleccione Sólo API o inclusión de Seguridad, no ambas.'}
if($SoloAPI){$apps=@(,@('API','ASEISA.API/API/API.csproj'))}
if($IncluirSeguridad){$apps+=,@('Seguridad','Seguridad/Seguridad.API/API/API.csproj')}
foreach($app in $apps){
 $dir=Join-Path $destino $app[0]
 dotnet publish (Join-Path $raiz $app[1]) -c Release --no-restore -o $dir *> (Join-Path $destino ($app[0]+'.log'))
 if($LASTEXITCODE){throw ('Falló publish '+$app[0])}
 foreach($f in Get-ChildItem $dir -Filter 'appsettings*.json'){
  $j=Get-Content $f.FullName -Raw|ConvertFrom-Json -AsHashtable
  function Sanear($o){foreach($k in @($o.Keys)){
   if($o[$k] -is [System.Collections.IDictionary]){Sanear $o[$k];continue}
   if($k -match '^(BD|key|Password|ClaveCifrado|Remitente|Nombre|UrlBase|SeguridadUrl|BaseUrl)$' -and $o[$k] -is [string]){$o[$k]=''}
   elseif($o[$k] -is [string] -and $o[$k] -match '(?i)localhost|127\.0\.0\.1|localdb|Data Source=|Server='){$o[$k]=''}
  }}
  # Los nombres de los métodos no son secretos; sanear sólo las secciones sensibles.
  foreach($sec in @('ConnectionStrings','Token','Email','Servicios','CorreoEnlaces','App')){if($j.ContainsKey($sec)){Sanear $j[$sec]}}
  foreach($sec in @('ApiEndPoints','ApiEndPointsSeguridad')){if($j.ContainsKey($sec)){$j[$sec]['UrlBase']=''}}
  if(!$j.ContainsKey('CorreoEnlaces') -and $app[0] -eq 'API'){$j['CorreoEnlaces']=@{}}
  if($j.ContainsKey('CorreoEnlaces')){$j['CorreoEnlaces']['EnviosHabilitados']=$false}
  $j|ConvertTo-Json -Depth 30|Set-Content $f.FullName -Encoding utf8
 }
 # Archivo explícito de Production, sin sustituir ni eliminar el catálogo base.
 $prod=if($app[0] -eq 'Web'){@{ApiEndPoints=@{UrlBase=''};ApiEndPointsSeguridad=@{UrlBase=''}}}else{@{ConnectionStrings=@{BD=''};Token=@{key=''};CorreoEnlaces=@{EnviosHabilitados=$false}}}
 $prod|ConvertTo-Json -Depth 8|Set-Content (Join-Path $dir 'appsettings.Production.json') -Encoding utf8
 $runtime=Get-Content (Join-Path $dir $(if($app[0] -eq 'Web'){'Web.runtimeconfig.json'}else{'API.runtimeconfig.json'})) -Raw|ConvertFrom-Json
 if($runtime.runtimeOptions.rollForward -ne 'LatestPatch' -or @($runtime.runtimeOptions.frameworks|Where-Object {$_.version -ne '10.0.15'}).Count){throw 'El paquete no declara el mínimo temporal autorizado.'}
 if($app[0] -eq 'Web'){
  $src=Get-Content (Join-Path $raiz 'ASEISA.Web/Web/appsettings.json') -Raw|ConvertFrom-Json
  $cfg=Get-Content (Join-Path $dir 'appsettings.json') -Raw|ConvertFrom-Json
  foreach($sec in @('ApiEndPoints','ApiEndPointsSeguridad')){
   if(($src.$sec.Metodos|ConvertTo-Json -Depth 8 -Compress) -ne ($cfg.$sec.Metodos|ConvertTo-Json -Depth 8 -Compress)){throw 'Catálogo de métodos alterado'}
  }
  if(!(Test-Path (Join-Path $dir 'wwwroot/img/logo-aseisa.png'))){throw 'Falta logo'}
 }
 if(Get-ChildItem $dir -Recurse -File|Where-Object {$_.Name -match 'secrets\.json|\.(pfx|key|sql|dacpac)$'}){throw 'Archivo sensible/no publicable'}
 foreach($f in Get-ChildItem $dir -Filter 'appsettings*.json'){
  $txt=Get-Content $f.FullName -Raw
  if($txt -match '(?i)localhost|127\.0\.0\.1|localdb|Password=|User ID='){throw 'Configuración local o credencial residual'}
 }
 $zip=Join-Path $destino ($app[0]+'-CircuitoCobros.zip')
 Compress-Archive -Path (Join-Path $dir '*') -DestinationPath $zip -CompressionLevel Optimal
}
Get-ChildItem $destino -Filter '*.zip'|ForEach-Object {[pscustomobject]@{Archivo=$_.Name;Bytes=$_.Length;SHA256=(Get-FileHash $_.FullName).Hash}}|ConvertTo-Json|Set-Content (Join-Path $destino 'SHA256.json')
Write-Output ('ENTREGA='+$destino)

