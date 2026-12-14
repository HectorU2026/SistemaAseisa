# Corrección de MonedaEmpresa — 2026-12-14

## Causa y cambio puntual

ReportesDA copiaba _sqlConnection.ConnectionString después de abrirla. Con autenticación SQL y PersistSecurityInfo=false, SqlClient oculta la contraseña al devolver esa propiedad: la conexión reconstruida podía fallar con 18456. MonedaEmpresa ahora ejecuta la consulta parametrizada por empresa sobre la misma conexión del reporte. Libro Mayor, Flujo de Efectivo, Estado de Resultados y Balance de Comprobación consumen completamente los resultados y disponen GridReader en un bloque using antes de consultar moneda. Balance General usa consultas bufferizadas secuenciales sobre esa misma conexión; CxP consume su consulta antes de validar moneda. Se eliminaron todas las reconstrucciones y usos de ConnectionString en ReportesDA.

No se habilitó MARS ni PersistSecurityInfo, no se alteraron SQL, importes, criterios de reconocimiento, permisos, aislamiento empresarial, credenciales o datos históricos. No se introdujo una configuración alternativa. Se conserva .NET mínimo 10.0.15/LatestPatch, framework-dependent y Microsoft.Bcl.Cryptography 10.0.16. El riesgo residual del runtime autorizado sigue documentado en SEGURIDAD-CVE-2026-128145.md.

## Revisión de patrones equivalentes

Se revisaron las demás ocurrencias en ASEISA.API: CotizacionDA (seis), FacturaDA (dos), ProductoDA (una) y UsuarioDA (doce). Son candidatos al mismo problema si la conexión compartida se abrió antes dentro del scope. FacturaDA y ProductoDA mezclan consultas sobre la instancia compartida con copias de su cadena; CotizacionDA también lo hace. Esto no acredita una nueva incidencia en los recorridos actuales. UsuarioDA utiliza copias sin abrir directamente el campo, pero el repositorio es compartido por scope y no debe suponerse que su conexión nunca se abrió. Se documentan como revisión pendiente independiente; no se modificaron esos módulos ni se amplió esta corrección a sus procesos operativos.

## Pruebas y limitación explícita

144 comprobaciones específicas aprobadas: conexión inicialmente abierta/cerrada, tres rondas consecutivas de seis reportes y Mayor de Bancos/CxC; ciclo de vida conservado; lectores cerrados sin MARS; credencial ficticia ignorada por Windows y ocultada por SqlClient; moneda CRC; aislamiento empresarial; regresión Balance/Resultados/General; Excel reales de tres hojas y PDF reales de Mayor, Efectivo y CxP; HTTP Production desde el ZIP extraído, anónimo 401, Auxiliar 403, Administrador autorizado, otro tenant sin datos ajenos; CoreCLR real 10.0.15. Se repitieron las consultas/exportaciones desde HTTP. Se comparó una huella de asientos/facturas/pagos/movimientos antes y después sin cambios financieros. Se analizaron seis PDF reales (uno por página), legibles y con CRC.

LIMITACIÓN: no se ejecutó login SQL real. Sólo se utilizó la fixture LocalDB existente, con autenticación integrada y PersistSecurityInfo=false/MARS=false. La contraseña ficticia ignorada por Windows permite comprobar la ocultación y la independencia del código respecto a ConnectionString, pero NO reproduce la autenticación SQL de Azure. El servicio MSSQLSERVER local no se acreditó como entorno sintético y no se utilizó; no se crearon usuarios/logins ni se ejecutaron scripts SQL para prepararlo. Las pruebas no sustituyen una comprobación posterior en Azure con sus credenciales ya configuradas.

El ejecutor tests/ReportesConexion admite conexión SQL real exclusivamente a un servidor loopback sintético y base ASEISA_Cobros_Pruebas_yyyyMMddHHmmss previamente preparados. Se proporciona mediante ASEISA_PRUEBA_CONEXION_REPORTES, no argumentos, archivos ni logs. Rechaza servidores externos/Azure, MARS y PersistSecurityInfo=true. Sin variable ejecuta dos guardas de fuente; con ella ejecuta sólo consultas y exportaciones sobre una fixture existente, sin instalar esquema o datos. ASEISA_PRUEBA_SALIDA_REPORTES designa la carpeta temporal. ASEISA_PRUEBA_API_DIRECTORIO permite verificar la API extraída. No confundir ese soporte con un escenario ejecutado.

## Archivos de esta corrección

- ASEISA.API/DA/ReportesDA.cs: reutilización y lectores.
- scripts/Preparar-CircuitoCobrosAzure.ps1: opción SoloAPI para no generar Web/Seguridad.
- tests/ReportesConexion/ReportesConexion.csproj, Program.cs, HttpChecks.cs y README.md: guardas, integración de lectura y ZIP.
- tests/Ejecutar-Regresiones.ps1: incorpora las dos guardas sin activar acceso a SQL.
- deploy/azure/CORRECCION-MONEDAEMPRESA.md y MODULO-CONTABILIDAD.md: evidencia, limitaciones e instrucciones.

## Publicación manual exclusiva de API

1. Conservar el ZIP anterior API-Contabilidad-Temporal-net10.0.15.zip y su hash. Esta actualización NO requiere sincronización SQL, reparación de registros ni cambios de variables. No repetir las actualizaciones de esquema anteriores.
2. Verificar el hash del nuevo ZIP contra SHA256.json. Subir únicamente el ZIP de API; no publicar logs, pruebas, configuraciones sintéticas ni carpetas auxiliares.
3. En ventana controlada actualizar exclusivamente aseisa-api. No publicar Web ni Seguridad. Conservar sus variables, HTTPS y conexiones existentes; no agregar Persist Security Info=true ni MultipleActiveResultSets=true.
4. Con Azure CLI autenticado, el operador puede usar: az webapp deploy --resource-group rg-aseisa --name aseisa-api --src-path "RUTA_COMPLETA_DEL_ZIP" --type zip --restart true . Este comando no fue ejecutado por Codex.
5. Probar Libro Mayor en Bancos y CxC, dos consultas consecutivas, Excel y PDF; Flujo de Efectivo y CxP; regresión de Balance de Comprobación, Resultados y General. Mantener los filtros/fechas de aceptación y comprobar cifras actuales, no forzar valores históricos si hubo operaciones nuevas. Revisar que no se repita 18456 y que CRC se conserve. Verificar con Administrador/Contador, denegación Auxiliar y separación entre empresas. No realizar cobros ni recrear asientos para validar un reporte.
6. Si falla, conservar referencias y logs saneados. Volver a desplegar exclusivamente el ZIP anterior de API; no cambiar la base ni credenciales. Web y Seguridad no requieren reversión porque no se actualizan en esta entrega.

No se accedió a Azure, no se ejecutaron scripts SQL ni escrituras financieras, no hubo commits, push o cambios de rama. Los cambios anteriores permanecen preservados.

Paquete: C:\Users\jacru\AppData\Local\Temp\ASEISA-API-MonedaEmpresa-20261214-125125\API-MonedaEmpresa-net10.0.15.zip
Bytes: 55309554
SHA256: E3AE0F8D268AC82EE3C26CAA4172B4BF7C476C9ABD8E85BFCD2ABF4F77736ABC

Cierre de regresiones: 34 suites, 7514 comprobaciones aprobadas, 0 fallidas; dos guardas se repiten en las 144 comprobaciones específicas. Compilación Release de API sin errores; auditoría NuGet de API sin dependencias vulnerables informadas. No es certificación de runtime corregido: la excepción temporal 10.0.15 permanece. Advertencias previas de nulabilidad/NU1510 no suprimidas. git diff --check satisfactorio.

