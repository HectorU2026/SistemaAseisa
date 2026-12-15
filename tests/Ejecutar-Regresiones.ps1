# Ejecuta únicamente suites aisladas. No conecta a SQL ni ejecuta los programas de integración con escrituras.
[CmdletBinding()]
param([string]$Salida=(Join-Path $env:TEMP ('ASEISA-Regresiones-'+(Get-Date -Format 'yyyyMMdd-HHmmss'))))
$ErrorActionPreference='Stop'
$raiz=Split-Path -Parent $PSScriptRoot
New-Item -ItemType Directory -Force $Salida | Out-Null
$resultados=[Collections.Generic.List[object]]::new()
function Ejecutar([string]$nombre,[string]$programa,[string[]]$argumentos){
 $log=Join-Path $Salida ($nombre+'.log')
 & $programa @argumentos *> $log
 $codigo=$LASTEXITCODE
 $contenido=Get-Content -LiteralPath $log -Raw
 $coincidencias=[regex]::Matches($contenido,'(?m)^TOTAL=(\d+)')
 $total=if($coincidencias.Count){[int]$coincidencias[$coincidencias.Count-1].Groups[1].Value}else{0}
 $estado=if($codigo -eq 0 -and $coincidencias.Count){'Aprobada'}else{'Fallida'}
 $resultados.Add([pscustomobject]@{Suite=$nombre;Estado=$estado;Aprobadas=$total;Salida=$codigo;Log=$log})
 Write-Output ("$nombre : $estado; TOTAL=$total; salida=$codigo")
}
Push-Location $raiz
try{
 foreach($suite in @(
  @('AdHoc','tests/AdHoc/AdHoc.csproj'),
  @('ReportesContables','tests/ReportesContables/ReportesContables.csproj'),
  @('ReportesConexion','tests/ReportesConexion/ReportesConexion.csproj'),
  @('CircuitoCobros','tests/CircuitoCobros/CircuitoCobros.csproj'),
  @('ConfiguracionWeb','tests/ConfiguracionWeb/ConfiguracionWeb.csproj'),
  @('AdministradoresEmpresa-Web','tests/AdministradoresEmpresa/Web/AdministradoresEmpresa.Web.csproj'),
  @('SES008-API','tests/SeguridadSes008/API/SeguridadSes008.API.csproj'),
  @('SES008-Web','tests/SeguridadSes008/Web/SeguridadSes008.Web.csproj'),
  @('SES008-Seguridad','tests/SeguridadSes008/Seguridad/SeguridadSes008.Seguridad.csproj'),
  @('ASEISA','tests/RevalidacionIdentidad/ASEISA/RevalidacionIdentidad.ASEISA.csproj'),
  @('Seguridad','tests/RevalidacionIdentidad/Seguridad/RevalidacionIdentidad.Seguridad.csproj'),
  @('Dapper','tests/MapeoBancos/MapeoBancos.csproj'),
  @('FechasReportes','tests/FechasReportes/FechasReportes.csproj'),
  @('FiltrosCxP','tests/FiltrosCuentasPorPagar/FiltrosCuentasPorPagar.csproj'),
  @('REP001-API','tests/ReportesVentas/API/ReportesVentas.API.csproj'),
  @('REP001-Web','tests/ReportesVentas/Web/ReportesVentas.Web.csproj')
 )){Ejecutar $suite[0] 'dotnet' @('run','--project',$suite[1],'-c','Release','--no-restore')}
 foreach($ruta in @('tests/AdHoc/constructor.cjs','tests/ActividadContable/modales.cjs','tests/ReportesContables/naturaleza.cjs','tests/CircuitoCobros/filtros.cjs','tests/DespliegueAzure/preparacion.cjs','tests/SeguridadSes008/semilla-comprador.cjs','tests/IntegracionMain/contratos-merge.cjs','tests/SeguridadSes008/contratos.cjs','tests/PanelPrincipal/fase2.cjs','tests/PanelPrincipal/panel.cjs','tests/RevalidacionIdentidad/contabilidad.cjs','tests/RevalidacionIdentidad/compras.cjs','tests/RevalidacionIdentidad/aseisa-mensajes.cjs','tests/RevalidacionIdentidad/registro-campos.cjs','tests/MapeoBancos/moneda.cjs','tests/ReportesVentas/sql-contratos.cjs','tests/ReportesVentas/rep002-contratos.cjs','tests/ReportesVentas/rep003-contratos.cjs','tests/ReportesVentas/rep004-contratos.cjs','tests/ReportesVentas/rep005-contratos.cjs','tests/ReportesVentas/navegacion-reportes.cjs')){Ejecutar ([IO.Path]::GetFileNameWithoutExtension($ruta)+'-JS') 'node' @($ruta)}
 & (Join-Path $raiz 'scripts/Comprobar-EsquemaSql.ps1') *> (Join-Path $Salida 'EsquemaSql.log')
 $resultados | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $Salida 'resultados.json') -Encoding utf8
 Write-Output 'Integraciones SQL: no ejecutadas. Requieren copia dedicada y fixtures autorizadas; nunca se sustituyen por ASEISA_BD o Aseisa_Pruebas.'
 if(@($resultados | Where-Object Estado -eq 'Fallida').Count){throw 'Una o más suites fallaron. Revise resultados.json y sus logs.'}
}finally{Pop-Location}
