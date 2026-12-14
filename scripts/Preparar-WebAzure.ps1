# Publicación local exclusiva de Web. No conecta a bases de datos ni despliega aplicaciones.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Salida)
$ErrorActionPreference='Stop'
$raiz=Split-Path -Parent $PSScriptRoot
$destino=[IO.Path]::GetFullPath($Salida)
if(Test-Path -LiteralPath $destino){throw 'Use una carpeta nueva; los paquetes anteriores se conservan.'}
if($destino.StartsWith([IO.Path]::GetFullPath($raiz),[StringComparison]::OrdinalIgnoreCase)){throw 'La salida debe estar fuera del repositorio.'}
New-Item -ItemType Directory -Path $destino|Out-Null
$web=Join-Path $destino 'Web'
dotnet publish (Join-Path $raiz 'ASEISA.Web/Web/Web.csproj') -c Release --no-restore -o $web *> (Join-Path $destino 'Web.log')
if($LASTEXITCODE -ne 0){throw 'Falló la publicación Release. Revise Web.log.'}
$origen=Get-Content (Join-Path $raiz 'ASEISA.Web/Web/appsettings.json') -Raw|ConvertFrom-Json
# Lista permitida: conservar configuración funcional; jamás copiar conexiones, JWT o credenciales.
$seguro=[ordered]@{Logging=@{LogLevel=@{Default='Warning';'Microsoft.AspNetCore'='Warning'}};AllowedHosts='*'}
foreach($seccion in @('ApiEndPoints','ApiEndPointsSeguridad')){
 $metodos=@($origen.$seccion.Metodos)
 $cantidad=if($seccion -eq 'ApiEndPoints'){57}else{4}
 if($metodos.Count -ne $cantidad -or @($metodos.Nombre|Sort-Object -Unique).Count -ne $cantidad){throw 'Catálogo incompleto o duplicado.'}
 foreach($m in $metodos){if([string]::IsNullOrWhiteSpace($m.Nombre)-or[string]::IsNullOrWhiteSpace($m.Valor)-or ![Uri]::IsWellFormedUriString($m.Valor,[UriKind]::Relative)){throw 'Método o ruta inválidos.'}}
 $seguro[$seccion]=@{UrlBase='';Metodos=@($metodos|ForEach-Object {@{Nombre=$_.Nombre;Valor=$_.Valor}})}
}
$seguro|ConvertTo-Json -Depth 8|Set-Content (Join-Path $web 'appsettings.json') -Encoding utf8
@{Logging=@{LogLevel=@{Default='Warning';'Microsoft.AspNetCore'='Warning'}}}|ConvertTo-Json -Depth 5|Set-Content (Join-Path $web 'appsettings.Development.json') -Encoding utf8
@{ApiEndPoints=@{UrlBase=''};ApiEndPointsSeguridad=@{UrlBase=''}}|ConvertTo-Json -Depth 5|Set-Content (Join-Path $web 'appsettings.Production.json') -Encoding utf8
foreach($archivo in @('Web.dll','Web.deps.json','Web.runtimeconfig.json','web.config','wwwroot/img/logo-aseisa.png')){if(!(Test-Path (Join-Path $web $archivo))){throw 'Contenido de publicación incompleto.'}}
$zip=Join-Path $destino 'Web-Administradores-v2.zip'
Compress-Archive -Path (Join-Path $web '*') -DestinationPath $zip -CompressionLevel Optimal
[pscustomobject]@{Archivo='Web-Administradores-v2.zip';SHA256=(Get-FileHash $zip).Hash;Bytes=(Get-Item $zip).Length}|ConvertTo-Json|Set-Content (Join-Path $destino 'SHA256.json') -Encoding utf8
Write-Output "PAQUETE=$zip"
Write-Output 'No declarar listo hasta ejecutar pruebas sobre este ZIP extraído.'
