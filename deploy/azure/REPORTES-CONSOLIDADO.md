# Despliegue consolidado de Reportes — 15/12/2026

## Estado y alcance

Preparación local terminada. NO se ejecutó Azure CLI, SQL contra Azure, publicación, commit ni push. Rama JoséCruz; índice vacío. Se preservaron los cambios anteriores mediante comparación SHA256 de todos los archivos pendientes al comenzar: cero diferencias antes de agregar esta documentación.

El inventario inicial de esta entrega contiene 38 archivos modificados y 18 nuevos; esta guía agrega un archivo nuevo. Lista exacta: Archivos-pendientes.txt en la carpeta de entrega; las rutas no incluyen bin/obj generados. Los cambios funcionales son Ad-Hoc: Web/API/Flujo/DA, contratos, nueve vistas, dos procedimientos, instantáneas, presentación/exportación y pruebas. Los cuatro documentos de inhabilitación/SES008 y MODULO-REPORTES conservan el cierre manual previo. Los tres documentos/scripts de inventario se conservan exclusivamente como diagnóstico/propuesta. No se implementó inventario perpetuo ni se alteraron reglas financieras. El cambio de 01-CatalogosIniciales.sql excluye claves técnicas del diccionario para futuras instalaciones; NO ejecutar ese inicializador en Azure para esta actualización.

## Artefactos y pruebas

Carpeta persistente: C:\Users\jacru\ASEISA-Respaldos\2026-12-15-Reportes-Consolidado-112940

| ZIP | Bytes | SHA256 |
|---|---:|---|
| API-Reportes-Consolidado-net10.0.15.zip | 55326041 | A53C467977D56E090FFDA83C97A7F4230D1FAA01E3E3D7D77FDD869BB24F3D02 |
| Web-Reportes-Consolidado-net10.0.15.zip | 7776490 | 7005BE3832728A67D34E2320B6612A44C05D8315D19C6FF592D7A683FF684080 |

Release, framework-dependent net10.0; mínimo Microsoft.NETCore.App/Microsoft.AspNetCore.App 10.0.15 y LatestPatch. SDK privado 10.0.404. API incluye controlador, DA/Flujo, exportador, caché de instantáneas y contratos. Web incluye Razor, servicios, CSS/JS, logo y catálogos completos: 57 métodos API + 4 Seguridad. Microsoft.Bcl.Cryptography 10.0.16 preservado. No se generó ZIP de Seguridad.

ZIP extraído: todos los archivos coinciden por hash con la carpeta publicada; web.config en raíz. Saneamiento de secretos/destinos locales aplicado por el preparador existente, preservando métodos. ZIP no incluye SQL/DACPAC, secretos.json ni claves privadas. Las variables de entorno siguen siendo necesarias y NO se sobrescriben.

- Regresión nueva: 37 suites, 7797 comprobaciones aprobadas, 0 fallidas. Los totales de las suites AdHoc 117, Razor 403 y JS constructor 10 están incluidos, no sumarlos otra vez.
- Ensamblados exactos extraídos del ZIP: AdHoc 117/117 (incluye Excel/PDF reales y pruebas de controlador/cache); Razor 403/403 en Production, con servidor HTTP de pruebas y dependencia API simulada. No equivale a probar el inicio de sesión completo contra las API desplegadas.
- Integración SQL previa de estas mismas fuentes: 26/26 en LocalDB sintética aislada; en esta preparación se repitieron actualización/idempotencia/reversión/rollback: 7/7. No se ejecutó SQL en una base real. La instancia sintética quedó detenida.
- API y Web Release sin errores; API dos advertencias NU1510 de referencias redundantes. Seguridad Release sin errores, dos NU1903 (ver seguridad). Sql160 y AzureV12 compilados desde copia sin PostDeploy histórico; no publicar esos DACPAC. ScriptDom Sql160: cuatro scripts exteriores válidos; validación anterior adicional de sus 22 cuerpos dinámicos válida y fuentes sin cambios.
- git diff --check sin errores. No se actualizó ninguna dependencia.

Logs generales: C:\Users\jacru\AppData\Local\Temp\ASEISA-Reportes-Consolidado-Pruebas-20261215-112847. Pruebas sobre ZIP y compilaciones en la carpeta persistente. La autenticación SQL real equivalente a Azure no fue reproducida aquí; LocalDB usa autenticación integrada. Tampoco se accedió a Azure para contrastar las once definiciones actuales.

## Advertencia de seguridad: no declarar libre de bloqueos

Seguridad/Helpers y Seguridad/DA resuelven Microsoft.AspNetCore.Mvc.Core 2.3.12; la compilación informa NU1903, GHSA-c35g-x539-955v / CVE-2026-133298. El aviso también incluye ASP.NET Core runtime 10.0.0–10.0.15. Trata de consumo excesivo de recursos en model binding de índices de colecciones con diferencias de mayúsculas. Correcciones publicadas: paquete 2.3.15 y runtime 10.0.16. No se ha probado explotación ni se presume que afecte sólo a una API.

Fuente: https://github.com/advisories/GHSA-c35g-x539-955v

La excepción temporal previa del runtime y el aviso del paquete NO significan ausencia de riesgo. No se corrigieron por la restricción de no cambiar componentes ajenos sin informar; no se preparó Seguridad. Antes de publicar, resolver o aceptar expresamente este hallazgo adicional. Para resolverlo: tarea separada de actualización compatible y pruebas de las tres aplicaciones, junto con comprobación del runtime real de Azure. Los ZIP actuales son funcionalmente validados localmente, no una certificación de seguridad ni autorización de despliegue.

## SQL, dependencias y respaldo

Secuencia de archivos en scripts/:
1. AdHoc-RespaldarDefiniciones.sql: sólo lectura, antes de actualizar.
2. AdHoc-ActualizarRelaciones.sql: nueve vistas VW_AdHoc y ObtenerReporteAdHoc/ObtenerDiccionarioDatos.
3. AdHoc-VerificarActualizacion.sql: sólo lectura, después.
4. AdHoc-RevertirRelaciones.sql: alternativa de rollback, no ejecutar en el recorrido exitoso.

Actualización/reversión: lote único, sin SQLCMD ni GO; aprobación @aprobar bit=0. Comprueban servidor aseisa-sql-server, ASEISA_BD, EngineEdition 5 y ausencia de transacción externa. CREATE OR ALTER en transacción con XACT_ABORT/TRY/CATCH/rollback. No INSERT/UPDATE/DELETE de datos comerciales, tablas nuevas ni cambios de reconocimiento contable. Repetición idempotente; las relaciones usan claves reales y aislamiento empresarial, no DISTINCT. Detección TOP límite+1 y orden por claves físicas ocultas. No ejecutar fragmentos ni cambiar las guardias del destino.

ANTES: conectar SSMS manualmente al servidor Azure; ejecutar sólo el respaldo de definiciones. Deben ser once objetos legibles. En SSMS generar cada vista/procedimiento como ALTER y guardar los once archivos completos, opciones ANSI/QUOTED y permisos fuera de Git. No depender de una celda de resultados truncada. NULL en definición requiere VIEW DEFINITION; detenerse. Comparar con la versión anterior incluida en el script de reversión: si Azure contiene diferencias adicionales, DETENERSE y preparar rollback con lo realmente instalado. El rollback del repositorio restaura HEAD 4b9f1e5, no se afirma que sea copia del estado Azure.

Además revisar en Azure Portal la retención y punto recuperable de Azure SQL (Backups/Restore), suscripción y créditos Azure for Students. Si se requiere probar recuperación, restaurar a una base NUEVA con nombre distinto y revisar coste; nunca sobrescribir ASEISA_BD ni cambiar conexiones. Un archivo de definiciones no es respaldo de datos. No confiar en un backup de App Service F1: conservar ZIP previos, hashes y versión realmente desplegada. No se ejecutaron estas comprobaciones remotas aquí.

Precondiciones: detener escrituras de usuarios mediante ventana anunciada; validar once objetos, catálogos y cuentas actuales; guardar conteos/sumas del script antes y después. Con aprobación de despliegue, cambiar sólo @aprobar a 1 en una copia revisada del incremental y ejecutar lote completo desde SSMS. Error: transacción debe revertir; revisar mensaje y definiciones antes de reintentar. Postverificación exige nueve vistas con dos claves de orden, relaciones Factura/Venta, cero claves técnicas en catálogo y ninguna duplicación de diccionario. Las claves ocultas no deben ser seleccionables desde el constructor.

No Schema Compare completo, no PostDeploy, no recreación de restricciones ni inicializadores. No cambios manuales en facturas/pagos/asientos. API+Web+SQL son una entrega coordinada: no dejar mezcla de versiones.

## Ejecución manual en PowerShell/Azure CLI

Este procedimiento NO se ha ejecutado. Requiere aprobación del hallazgo de seguridad y ventana de mantenimiento. Comprobar cada código de salida; detenerse al primer fallo. No usar --debug ni imprimir appsettings completos, tokens o credenciales.

```powershell
$rg = 'rg-aseisa'
$entrega = 'C:\Users\jacru\ASEISA-Respaldos\2026-12-15-Reportes-Consolidado-112940'
$apiZip = Join-Path $entrega 'API-Reportes-Consolidado-net10.0.15.zip'
$webZip = Join-Path $entrega 'Web-Reportes-Consolidado-net10.0.15.zip'
$esperados = Get-Content (Join-Path $entrega 'SHA256.json') -Raw | ConvertFrom-Json
foreach ($f in $esperados) {
  $p = Join-Path $entrega $f.Archivo
  if ((Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash -ne $f.SHA256) { throw 'Hash incorrecto' }
}
az account show --query '{Suscripcion:name,Id:id,Tenant:tenantId}' -o table
foreach ($n in @('aseisa-api','aseisa-web','aseisa-seguridad')) {
  az webapp show -g $rg -n $n --query '{Nombre:name,Estado:state,Host:defaultHostName,HTTPS:httpsOnly}' -o table
  if ($LASTEXITCODE -ne 0) { throw 'No se pudo verificar la aplicación' }
  az webapp config appsettings list -g $rg -n $n --query '[].name' -o tsv
}
az sql db show -g $rg -s aseisa-sql-server -n ASEISA_BD --query '{Nombre:name,Estado:status,Edicion:edition,PrimerPunto:earliestRestoreDate}' -o table
```

Confirmar suscripción/destinos antes de continuar. Los comandos listan nombres de variables, no valores. Revisar valores sólo en la interfaz segura de Azure. Conservar URLs, claves y envío de correos en el estado operativo decidido anteriormente. Guardar evidencia de versión desde Kudu (ensamblados/hashes) y comprobar que los ZIP anteriores corresponden realmente a lo instalado.

```powershell
az webapp stop -g $rg -n aseisa-web
if ($LASTEXITCODE -ne 0) { throw 'No se detuvo Web' }
az webapp stop -g $rg -n aseisa-api
if ($LASTEXITCODE -ne 0) { throw 'No se detuvo API' }
```

Seguridad permanece sin cambios. Verificar estado Stopped de Web/API. Ejecutar AHORA la secuencia SQL manual anterior y revisar todos sus resultados. No continuar si faltan objetos, claves o si cambian conteos comerciales/sumas.

```powershell
az webapp deploy -g $rg -n aseisa-api --src-path $apiZip --type zip --restart false
if ($LASTEXITCODE -ne 0) { throw 'Falló despliegue API; mantener mantenimiento' }
az webapp deploy -g $rg -n aseisa-web --src-path $webZip --type zip --restart false
if ($LASTEXITCODE -ne 0) { throw 'Falló despliegue Web; mantener mantenimiento' }
az webapp start -g $rg -n aseisa-api
if ($LASTEXITCODE -ne 0) { throw 'API no inició' }
az webapp show -g $rg -n aseisa-api --query '{Estado:state,Host:defaultHostName}' -o table
```

La opción restart false evita solicitar reinicio posterior; no equivale a una barrera de tráfico garantizada. Verificar estado después de cada deploy. Si Kudu rechaza la publicación con la aplicación detenida, NO cambiar autenticación/configuración como solución: detenerse y revisar; cualquier arranque temporal debe mantener Web cerrada y ventana de mantenimiento. En F1 no se presupone slot de staging, Always On ni despliegue sin interrupción. Considerar arranque frío y límites de recursos; no reintentar escrituras.

Obtener host real con webapp show, no inventar dominio. Consultar API /api/Reportes/Diccionario sin sesión debe rechazar autenticación (401), no prueba acceso SQL. No aceptar 503 como disponibilidad normal. Tras verificar inicio API y logs:

```powershell
az webapp start -g $rg -n aseisa-web
if ($LASTEXITCODE -ne 0) { throw 'Web no inició' }
az webapp show -g $rg -n aseisa-web --query '{Estado:state,Host:defaultHostName}' -o table
```

Abrir Web, iniciar sesión y realizar checklist; respuestas 200 de login o estado Running no bastan. Confirmar consultas SQL y exportaciones autenticadas. Descargar logs existentes sin habilitar configuraciones adicionales:

```powershell
az webapp log download -g $rg -n aseisa-api --log-file (Join-Path $entrega 'Logs-API-Posteriores.zip')
az webapp log download -g $rg -n aseisa-web --log-file (Join-Path $entrega 'Logs-Web-Posteriores.zip')
```

Guardar logs de manera privada; buscar referencia/estado/número SQL sin compartir datos personales. No establecer variables de entorno ni publicar Seguridad.

Referencia opciones CLI: https://learn.microsoft.com/en-us/cli/azure/webapp?view=azure-cli-latest#az-webapp-deploy

## Reversión

ZIP previos verificados y conservados en C:\Users\jacru\ASEISA-Respaldos\2026-12-14-Inhabilitacion-Navegacion-165449:
- API-Inhabilitacion-Navegacion-net10.0.15.zip: BFB4A46A66C8CDF229BC7ED73E4B0A91276CD114BF6F0AC90B65517B5CEB8A28.
- Web-Inhabilitacion-Navegacion-net10.0.15.zip: AC0494463A70E0CD8FD8E75E388E6B6FBE3CB4768CFCE9C869EBD23272D2503F.

Ante error crítico, cerrar Web y API con los comandos anteriores. Si el incremental falló antes de COMMIT, comprobar rollback; no ejecutar reversión ciegamente. Si se confirmó y se necesita volver, restaurar los once objetos desde respaldo exacto o AdHoc-RevertirRelaciones.sql SÓLO si se confirmó coincidencia previa. Aprobación manual 1 y lote completo; verificar definiciones y conteos. Publicar API y Web anteriores como pareja, mismo procedimiento --restart false, iniciar API luego Web y repetir regresión financiera. No restaurar datos completos rutinariamente por este cambio de definiciones. Recuperación PITR a base separada sólo si existe una incidencia de datos demostrada y con autorización específica.

```powershell
$anterior = 'C:\Users\jacru\ASEISA-Respaldos\2026-12-14-Inhabilitacion-Navegacion-165449'
az webapp deploy -g $rg -n aseisa-api --src-path (Join-Path $anterior 'API-Inhabilitacion-Navegacion-net10.0.15.zip') --type zip --restart false
# Comprobar salida antes del siguiente comando.
az webapp deploy -g $rg -n aseisa-web --src-path (Join-Path $anterior 'Web-Inhabilitacion-Navegacion-net10.0.15.zip') --type zip --restart false
# Comprobar salida; iniciar API, comprobar logs, iniciar Web y validar.
```

## Checklist indispensable antes de declarar estable

1. Administrador y Contador: acceso constructor y consulta de los nueve orígenes; módulo y columnas conservados tras generar, sin columnas produce validación clara; Limpiar restablece. Cambiar selección elimina resultados y exportaciones anteriores; un solo botón por formato.
2. Facturas: 16 columnas incluidas en Web/Excel; orden, encabezados, fechas, moneda y números legibles, identificación conservada como texto. Excel/PDF con cero filas deben generar documento informativo. Comparar valores de todos los registros, no sólo cantidad.
3. Relación Facturas–Detalle: dos líneas del escenario FAC-000001, subtotal 95000 e IVA 12350/total 107350 del encabezado. Los importes del encabezado se repiten por línea y NO se suman. Relación Facturas–Ventas: una fila por pareja real, factura Pagada/saldo 0; sin producto cartesiano. Rechazar combinaciones distintas y tres orígenes, también desde solicitudes manipuladas.
4. Generar consulta y exportar ambos formatos: mismos datos capturados/columnas. Truncamiento visible cuando supere el límite; orden estable entre consultas. PDF debe distribuir columnas en bloques legibles y repetir contexto. No generar operaciones comerciales para llenar datos de prueba.
5. Esperar más de cinco minutos: exportar instantánea caducada exige regenerar; no reconsulta silenciosamente. Nueva consulta permite exportar. Otra sesión/usuario/empresa no puede reutilizar identificador de instantánea.
6. REP001–005: filtros, orden, Excel/PDF; Auxiliar sólo consulta Existencias, exportaciones Web 403; Vendedor/Cliente Centro de Reportes 403. Sin ampliar permisos. Usar cuentas existentes autorizadas; no cambiar roles para esta prueba.
7. Finanzas: Balance de Comprobación débitos/créditos CRC299450, siete cuentas; Mayor CxC0 y Bancos107350; CxP84750; ingresos95000/utilidad20000; Balance activos117100/pasivos97100/patrimonio20000, si no cambiaron datos. Filtros/fechas, vacío CxC PDF compacto y Excel; ningún 503 MonedaEmpresa. No efectuar cobros ni ajustes para esta regresión de consulta.
8. Revisar logs, sin excepciones nuevas; catálogo técnico oculto y aislamiento en todas las consultas/exportaciones.

Complementarias: límites de caché 2MiB/entrada, 8MiB/global, cuatro instantáneas por usuario/empresa y dos exportaciones simultáneas; reinicio pierde caché de forma controlada; más datos/repeticiones/LEFT JOIN sin relación, pruebas móviles y varios tamaños PDF. Tienen respaldo automatizado, pero no se atribuye una prueba manual Azure hasta realizarla.

Los reportes financieros reflejan los asientos existentes. La integración completa Inventario–Contabilidad sigue pendiente; documentación INVENTARIO-CONTABILIDAD-DIAGNOSTICO.md e INVENTARIO-PERPETUO-PROPUESTA.md intacta, sin ajustes históricos ni etapas implementadas.
## Respaldo real contrastado (15/12/2026)

Las once definiciones de Respaldo-AdHoc-Azure-Antes.sql coinciden por tokens con AdHoc-RevertirRelaciones.sql; no requiere reversión específica. Informe local COMPROBACION-RESPALDO-AZURE.md en la entrega. Antes de actualizar/revertir, anteponer al lote completo SET ANSI_NULLS ON; SET QUOTED_IDENTIFIER ON; para conservar las opciones del respaldo. Ejecutar y revisar scripts/AdHoc-VerificarPermisosObjetos.sql (sólo lectura); si existen firmas de módulos o permisos de columna afectados, detener y revisar. El usuario confirma los ocho conteos esperados y punto de recuperación desde 08/12/2026, y decide posponer temporalmente la actualización de seguridad. Estas comprobaciones no fueron ejecutadas contra Azure por el agente. ZIP anteriores nuevamente verificados e intactos.


## Despliegue ejecutado y aceptado por el usuario — cierre 15/12/2026

El usuario confirma que ejecutó la actualización de nueve vistas/dos procedimientos y publicó API y Web de la entrega 2026-12-15-Reportes-Consolidado-112940. Seguridad no forma parte de esta entrega. El respaldo de las once definiciones reales se conserva en Respaldo-AdHoc-Azure-Antes.sql (33780 bytes; SHA256 19442A6628FEAE2271AC373C55033E49D5C8A2DCEA5361CB8751B88DEFBEA9A4), y se comprobó equivalencia funcional con el script de reversión. Los paquetes publicados, tamaños y hashes son los de la tabla de esta guía; los dos ZIP anteriores permanecen disponibles para reversión. El punto recuperable de Azure SQL desde 08/12/2026 fue informado por el usuario; no se ejecutó una restauración de prueba por Codex.

La secuencia documentada de respaldo, ventana de mantenimiento, actualización SQL, verificación y publicación coordinada queda como procedimiento de esta entrega. La confirmación recibida acredita los hitos SQL/API/Web y aceptación funcional; no se dispone de transcripción de cada comando, hora exacta, orden de reinicio ni resultados de permisos/firmas para certificarlos individualmente. No se inventan esos datos. No es necesario repetir el despliegue por este cierre documental.

PA-01 a PA-11: once resultados satisfactorios, según la comunicación del usuario. Alcance confirmado: relaciones A/B; rechazo funcional de combinaciones incompatibles; Excel/PDF con sus columnas y registros; conservación, cambio de módulo, limpieza y caducidad; regresión comercial/financiera. La búsqueda de patrones en logs API/Web no encontró las excepciones SQL/HTTP/inesperadas buscadas. No equivale a afirmar que todos los endpoints o todos los logs del servicio estén libres de incidencias.

Pendientes de comprobación manual específica en esta ronda: aislamiento/inmutabilidad complementarios del snapshot, exportaciones financieras y fuentes individuales sin registro detallado. Las once pruebas principales no se desglosan aquí con nombres inventados: se conserva el identificador PA-01–PA-11 informado. El checklist previo sigue siendo referencia; sólo se consideran completados los recorridos expresamente confirmados. Zona horaria, vulnerabilidades y reconocimiento de Costo de Ventas/inventario perpetuo continúan pendientes. El usuario ratificó posponer temporalmente las actualizaciones de seguridad; el riesgo no está corregido.

No hubo operaciones remotas de Codex durante este cierre. Se autorizaron únicamente los commits/push a JoséCruz después de las comprobaciones locales finales.
