# Guardas locales de la publicación: no conectar a Azure.
param([Parameter(Mandatory)][string]$Entrega)
$ErrorActionPreference='Stop'
foreach($app in @('Web','API','Seguridad')){
 $dir=Join-Path $Entrega $app
 $principal=if($app -eq 'Web'){'Web'}else{'API'}
 $cfg=Get-Content (Join-Path $dir ($principal+'.runtimeconfig.json')) -Raw|ConvertFrom-Json
 if($cfg.runtimeOptions.rollForward -ne 'LatestPatch' -or @($cfg.runtimeOptions.frameworks).Count -ne 2 -or @($cfg.runtimeOptions.frameworks|Where-Object {$_.version -ne '10.0.15'}).Count){throw "Runtime mínimo incorrecto: $app"}
 $deps=Get-Content (Join-Path $dir ($principal+'.deps.json')) -Raw|ConvertFrom-Json
 $libs=@($deps.libraries.PSObject.Properties.Name)
 if($app -ne 'Seguridad' -and $libs -notcontains 'Microsoft.Bcl.Cryptography/10.0.16'){throw "Falta parche Cryptography: $app"}
 foreach($lib in $libs){if($lib -match '^(Microsoft.Bcl.Cryptography|System.Text.Json|System.Formats.Cbor)/(\d+\.\d+\.\d+)$' -and [version]$Matches[2] -ge [version]'10.0.0' -and [version]$Matches[2] -lt [version]'10.0.16'){throw "Dependencia afectada: $lib"};if($lib -match '^Microsoft.AspNetCore.Mvc.Core/(.+)$' -and [version]$Matches[1] -lt [version]'2.3.15'){throw "MVC vulnerable: $lib"}}
 Write-Output "OK ${app}: runtime mínimo y dependencias del aviso"
}

