# Sólo compilación y archivos locales. No conecta a SQL, no publica en Azure ni envía correo.
[CmdletBinding()]
param(
 [string]$Salida=(Join-Path $env:TEMP ('ASEISA-Azure-Entrega-'+(Get-Date -Format 'yyyyMMdd-HHmmss'))),
 [string]$MSBuild="${env:ProgramFiles}/Microsoft Visual Studio/18/Community/MSBuild/Current/Bin/MSBuild.exe"
)
$ErrorActionPreference='Stop'
$raiz=Split-Path -Parent $PSScriptRoot
if(!(Test-Path -LiteralPath $MSBuild)){throw 'Indique MSBuild de Visual Studio con SSDT mediante -MSBuild.'}
if(Test-Path -LiteralPath $Salida){throw 'Use una carpeta de salida nueva; no se sobrescriben entregas.'}
$salidaCompleta=[IO.Path]::GetFullPath($Salida)
if($salidaCompleta.StartsWith([IO.Path]::GetFullPath($raiz),[StringComparison]::OrdinalIgnoreCase)){throw 'La salida debe estar fuera del repositorio.'}
New-Item -ItemType Directory -Path $salidaCompleta | Out-Null
$modelo=Join-Path $salidaCompleta '_modelo-compilacion'
New-Item -ItemType Directory -Path $modelo | Out-Null
$bd=Join-Path $raiz 'ASEISA.API/BD'
foreach($f in Get-ChildItem -LiteralPath $bd -Recurse -File){
 $rel=[IO.Path]::GetRelativePath($bd,$f.FullName)
 if($rel -match '^(bin|obj)[\\/]' -or $f.Extension -notin @('.sql','.sqlproj','.refactorlog')){continue}
 $destino=Join-Path $modelo $rel
 New-Item -ItemType Directory -Force -Path (Split-Path -Parent $destino) | Out-Null
 Copy-Item -LiteralPath $f.FullName -Destination $destino
}
# Mismo modelo autoritativo, sin el PostDeploy histórico. No se modifica BD.sqlproj original.
[xml]$proyecto=Get-Content -LiteralPath (Join-Path $modelo 'BD.sqlproj') -Raw
$ns=[Xml.XmlNamespaceManager]::new($proyecto.NameTable)
$ns.AddNamespace('m','http://schemas.microsoft.com/developer/msbuild/2003')
foreach($n in @($proyecto.SelectNodes('//m:PostDeploy',$ns))){$n.ParentNode.RemoveChild($n)|Out-Null}
$proyecto.Save((Join-Path $modelo 'BD.sqlproj'))
$dac=Join-Path $salidaCompleta 'esquema'
New-Item -ItemType Directory -Path $dac | Out-Null
& $MSBuild (Join-Path $modelo 'BD.sqlproj') /t:Rebuild /p:Configuration=Release /p:DSP=Microsoft.Data.Tools.Schema.Sql.SqlAzureV12DatabaseSchemaProvider "/p:OutputPath=$dac/" "/p:IntermediateOutputPath=$modelo/obj/" /v:minimal /nologo *> (Join-Path $salidaCompleta 'SqlAzure.log')
if($LASTEXITCODE -ne 0){throw 'Falló el modelo Azure; consulte SqlAzure.log.'}
foreach($app in @(@('Web','ASEISA.Web/Web/Web.csproj','Web.dll'),@('API','ASEISA.API/API/API.csproj','API.dll'),@('Seguridad','Seguridad/Seguridad.API/API/API.csproj','API.dll'))){
 $destino=Join-Path $salidaCompleta $app[0]
 dotnet publish (Join-Path $raiz $app[1]) -c Release --no-restore -o $destino -v:minimal *> (Join-Path $salidaCompleta ($app[0]+'.log'))
 if($LASTEXITCODE -ne 0){throw ('Falló publicación local '+$app[0])}
 if(!(Test-Path -LiteralPath (Join-Path $destino $app[2]))){throw 'Falta DLL principal.'}
 if($app[0] -eq 'Web' -and !(Test-Path -LiteralPath (Join-Path $destino 'wwwroot/img/logo-aseisa.png'))){throw 'Falta logo en Web publicado.'}
 if($app[0] -ne 'Web'){
  foreach($plantilla in @('RecuperarContrasena.html','RecuperarContrasena.txt')){
   if(!(Test-Path -LiteralPath (Join-Path $destino ('Correo/Plantillas/'+$plantilla)))){throw ('Falta plantilla '+$plantilla)}
  }
 }
 # Defaults de Production seguros; los valores reales se inyectan en App Service.
 $produccion=if($app[0] -eq 'Web'){
  @{ApiEndPoints=@{UrlBase=''};ApiEndPointsSeguridad=@{UrlBase=''}}
 }else{
  @{ConnectionStrings=@{BD=''};Token=@{key=''}}
 }
 if($app[0] -eq 'Seguridad'){$produccion.CorreoEnlaces=@{EnviosHabilitados=$false}}
 $produccion|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $destino 'appsettings.Production.json') -Encoding utf8
 Compress-Archive -Path (Join-Path $destino '*') -DestinationPath (Join-Path $salidaCompleta ($app[0]+'.zip'))
}
Copy-Item -LiteralPath (Join-Path $raiz 'deploy/azure/01-CatalogosIniciales.sql') -Destination $dac
Copy-Item -LiteralPath (Join-Path $raiz 'deploy/azure/AzureVacia.publish.xml') -Destination $dac
Copy-Item -LiteralPath (Join-Path $raiz 'deploy/azure/README.md') -Destination $salidaCompleta
$archivos=@('Web.zip','API.zip','Seguridad.zip','esquema/BD.dacpac','esquema/01-CatalogosIniciales.sql','esquema/AzureVacia.publish.xml')
$archivos|ForEach-Object{$f=Join-Path $salidaCompleta $_;[pscustomobject]@{Archivo=$_;SHA256=(Get-FileHash -LiteralPath $f -Algorithm SHA256).Hash;Bytes=(Get-Item -LiteralPath $f).Length}}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $salidaCompleta 'SHA256.json') -Encoding utf8
Write-Output ('ENTREGA='+$salidaCompleta)
