# ASEISA: entrega inicial en Azure, sin datos locales

Destino autorizado para la preparación: rg-aseisa, Canada Central, aseisa-sql-server.database.windows.net / ASEISA_BD, autenticación SQL. Ningún comando ni script se ejecutó contra bases de datos durante esta preparación.

## Artefactos y compilación

Ejecutar localmente `scripts/Preparar-PaquetesAzure.ps1 -Salida <carpeta-nueva-fuera-del-repositorio>`. Requiere SDK .NET 10, restauración NuGet realizada y MSBuild/SSDT (parámetro -MSBuild si la ruta difiere). El acceso a Aseisa.Servicios 1.0.4 requiere GitHub Packages y read:packages en el equipo/agente de build; no incorporar el token al repositorio ni a los paquetes.

Se generan Web.zip, API.zip, Seguridad.zip, esquema/BD.dacpac, los scripts revisables y SHA256.json. Subir el contenido de cada ZIP a un App Service distinto, sin carpeta contenedora adicional. Web ejecuta Web.dll; ambas API ejecutan API.dll, en sitios distintos. No publicar Servicios ni Helpers como sitios. El directorio _modelo-compilacion es sólo una copia local de compilación; no desplegarlo.

**El DACPAC de esta entrega es Azure SQL y NO contiene PostDeploy.** Se compila una copia del proyecto autoritativo retirando exclusivamente el elemento PostDeploy; ni el proveedor permanente ni los SQL fuente se cambian. No sustituir este DACPAC por uno previo Sql160/Sql170 ni por el generado con el PostDeploy histórico.

## Orden seguro de instalación inicial (realizar manualmente después de revisar)

1. Confirmar que la base Azure es nueva, sin tablas empresariales ni datos. No usar la base local, no importar BACPAC ni .bak. Este paquete no traslada registros.
2. Con SqlPackage actualizado, generar DeployReport y Script usando esquema/BD.dacpac y AzureVacia.publish.xml. Introducir la autenticación SQL mediante el diálogo/gestor de secretos del equipo; el perfil no contiene usuario ni contraseña. Conservar BlockOnPossibleDataLoss=True, DropObjectsNotInSource=False, VerifyDeployment=True y AllowIncompatiblePlatform=False. IgnorePostDeployScript=True es una defensa adicional; el DACPAC ya no lleva ese script.
3. Revisar el plan: sólo objetos de esquema sobre destino vacío, sin INSERT/UPDATE del PostDeploy original. Publicar manualmente sólo después de esa revisión. No usar Update/Publish contra bases pobladas con este procedimiento.
4. Abrir 01-CatalogosIniciales.sql en SSMS conectado a Azure. Revisar destino y contenido. Mantiene @aprobar=0 por defecto; no crea datos así. Tras aprobar expresamente, cambiarlo a 1 y ejecutarlo manualmente. Protege servidor/base/EngineEdition, transacción, exclusión concurrente, duplicados y estado de instalación vacía. No contiene usuarios, contraseñas, hashes ni empresas. Se puede repetir antes de registrar empresas/usuarios: inserta sólo lo faltante y rechaza catálogos inactivos/ambiguos.
5. Verificar Activo=1 e Inactivo=2 y Cotización inicial=1: son compatibilidades heredadas de consumidores actuales. El script inserta en orden y verifica; no fuerza identidades, no renumera y no usa IDENTITY_INSERT/DBCC. Si falla esa validación, detenerse: posiblemente se ejecutó el PostDeploy original o ya se consumieron identidades. No arreglar IDs a mano ni repetir escrituras a ciegas. La reversión de una transacción no garantiza recuperar contadores IDENTITY.
6. Publicar las aplicaciones con las variables siguientes; mantener correo deshabilitado. Crear el primer Superadministrador con la opción de consola `--inicializar-superadministrador-sin-correo`, ejecutada manualmente desde una terminal privada y sólo sobre el destino confirmado (procedimiento detallado al final). No pasar ni generar hashes desde SQL. No habilitar una inicialización pública ni reinicializar una cuenta existente.
7. La opción sin correo crea y consume la invitación dentro de la misma transacción que el alta. Solicita y confirma una contraseña oculta, aplica la política existente y el consumo SQL existente anula el correo pendiente. No extraer tokens ni hashes de SQL. Ningún usuario ni contraseña inicial se incluye en esta entrega. La opción ordinaria anterior continúa requiriendo entrega de invitación.
8. Desde Superadministración crear la empresa y su administrador. Después configurar por interfaz métodos/términos de pago, impuestos, cuentas/distribuciones/diarios, período y claves contables. Son configuraciones de empresa y no se inventan en una base sin empresa. Sólo entonces se podrán registrar operaciones comerciales. Los datos sintéticos se prepararán en una fase posterior.

El PostDeploy anterior contiene un UPDATE de vigencia de asientos y crea Activo después de otros estados. No ejecutarlo en esta instalación; tampoco ejecutar los scripts locales que validan JACP-DESKTOP130/DB_ID=5. La semilla nueva reemplaza su inicialización global para esta entrega, sin modificar su comportamiento histórico en otros entornos.

## Alcance de los catálogos

Se incluyen estados generales, de factura/cotización/CxC, siete roles, tipos de cuenta bancaria y permisos/asignaciones de la matriz central SES-008. No se asigna ningún rol a usuarios. Cliente no obtiene acceso a módulos internos; Superadministrador sólo obtiene plataforma. Las tablas PERMISO/ROL_PERMISO documentan la misma matriz; la autorización efectiva sigue siendo la matriz central y la revalidación de identidad, no esas tablas por sí solas.

Los tipos Persona física/Persona jurídica, tipos de diario, naturaleza/clases contables y claves de configuración son valores del código/check constraints, no catálogos adicionales que deban inventarse. El diccionario Ad-Hoc se obtiene de sys.columns de las nueve vistas autorizadas, sin IDs ni uniones inventadas: llave queda NULL. En este arranque admite fuentes individuales; combinaciones de vistas sin una llave demostrable se rechazan. Las relaciones para análisis combinado requieren revisión posterior y no se rellenan con joins por empresa que multipliquen importes.

## Variables exactas por App Service

Todos: `ASPNETCORE_ENVIRONMENT=Production`. Habilitar HTTPS Only en Azure y certificados válidos. No utilizar certificados de desarrollo ni excepciones a TLS.

| Aplicación | Variable | Configuración requerida |
|---|---|---|
| Web | ApiEndPoints__UrlBase | URL HTTPS de ASEISA.API terminada en /api |
| Web | ApiEndPointsSeguridad__UrlBase | URL HTTPS de Seguridad.API terminada en /api |
| ASEISA.API y Seguridad.API | ConnectionStrings__BD | Conexión SQL a tcp:aseisa-sql-server.database.windows.net,1433; base ASEISA_BD; usuario/contraseña SQL en secreto; Encrypt=True; TrustServerCertificate=False; sin Integrated Security |
| Ambas API | Token__Issuer | Identificador de emisor idéntico en ambas |
| Ambas API | Token__Audience | Audiencia idéntica en ambas |
| Ambas API | Token__key | Misma clave secreta, mínimo 32 bytes; no usar la de ejemplo |
| ASEISA.API | Servicios__SeguridadUrl | URL HTTPS de Seguridad.API terminada en /api |
| Seguridad.API | Token__Expires | Duración entera en minutos, según política elegida |
| Seguridad.API | App__BaseUrl | URL HTTPS completa de Web /Seguridad/Cambiar_Contrasena |
| Seguridad.API | CorreoEnlaces__ClaveCifrado | Clave secreta de 32 bytes codificada en Base64, estable para la cola |
| Seguridad.API | CorreoEnlaces__EnviosHabilitados | **false inicialmente** |
| Ambas API, antes de usar correo | Email__Remitente | Cuenta remitente autorizada |
| Ambas API | Email__Nombre | Nombre visible del remitente |
| Ambas API | Email__Password | Secreto SMTP; nunca en Git/ZIP de configuración |

Las rutas de métodos ApiEndPoints/ApiEndPointsSeguridad ya están en appsettings; no sustituir toda la sección. Web no necesita acceso directo a SQL en los recorridos inspeccionados. User Secrets no se trasladan ni se cargan automáticamente en Production. Inyectar secretos mediante App Service/Key Vault. El preparador genera appsettings.Production.json con URLs, conexión y clave JWT vacías y con el despachador de invitaciones deshabilitado. Los overrides anteriores son obligatorios antes de arrancar; no subir secrets.json ni credenciales del feed. Los archivos appsettings.json conservan valores locales de referencia, que Production sustituye.

## Bloqueos y comprobaciones antes de entregar

- App Service admite .NET 10: verificar que el sitio tenga esa pila. Para Linux iniciar con `dotnet Web.dll` o `dotnet API.dll` según aplicación. Los paquetes son framework-dependent; no fijan un runtime del servidor local.
- HTTPS/proxy: Web no configura ForwardedHeaders explícitamente. Con IIS/App Service Windows verificar integración HTTPS; en Linux configurar los encabezados del proxy confiable y comprobar ausencia de bucles. No confiar en proxies arbitrarios ni habilitar una opción genérica sin revisar el hospedaje.
- Cookies: App Service persiste las claves Data Protection por slot; comprobar reinicio/login. Un cambio de slot o claves puede cerrar sesiones. No compartir secretos/cookies con otros entornos.
- Correo usa Gmail:587 STARTTLS fijado en el componente actual. No existen variables SMTP Host/Port. Verificar conectividad y credencial de aplicación del proveedor antes de habilitar envíos. La bandera desactiva el despachador de invitaciones; no es un bloqueo global de todos los correos comerciales, por lo que no disparar envío de cotizaciones durante el arranque.
- PDF: logo incrustado en API y logo estático Web verificados en el paquete. Se generaron PDF de prueba locales en las suites; validar dependencias nativas/fuentes en el sistema operativo Azure elegido, además de Excel y PDF sin registros.
- Fechas: Azure SQL opera con UTC y hay GETDATE/SYSDATETIME; App Service también puede usar UTC. Configurar zona en Web no cambia SQL. Verificar vencimientos/cierres cerca de medianoche con el negocio; no se modificó esa lógica ni se garantiza conversión de zona que el sistema no implementa.
- Autorización: login y 403 por rol, unión multirrol, revocación e aislamiento. Seguridad tiene una CORS local fija, pero Web llama a las API desde el servidor; no habilitar CORS * como solución.
- Publicar esquema antes de arrancar API/Seguridad. No ejecutar pruebas con escrituras contra la base local ni activar el correo en una copia con destinatarios reales.

No se ejecutaron scripts contra ninguna base, no se verificó el destino mediante conexión ni se desplegó a Azure. El modelo compilado y las pruebas estáticas no sustituyen la prueba integral de semilla e instalación en Azure.

Fuentes: [App Service .NET 10](https://learn.microsoft.com/en-us/azure/app-service/quickstart-dotnetcore), [SqlPackage y PostDeploy](https://learn.microsoft.com/sql/tools/sqlpackage/sqlpackage-publish), [cookies y slots](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/azure-apps/?view=aspnetcore-10.0).

## Resultado de la preparación — 8 de diciembre de 2026

- Publicación Release .NET 10: Web, ASEISA.API y Seguridad.API completadas sin errores. Advertencias observadas en estos logs de publicación: Web 11, API 3, Seguridad 2 (no equivalen a un recuento de rebuild completo).
- Modelo autoritativo compilado con SqlAzureV12DatabaseSchemaProvider: sin errores ni advertencias en el log. Se comprobó dentro del DACPAC el proveedor Azure y la ausencia de postdeploy.sql.
- Regresiones aisladas: 27 suites, 7.009 comprobaciones aprobadas, cero suites fallidas. Incluyen 20 comprobaciones nuevas de preparación Azure. No se ejecutaron integraciones SQL ni operaciones con escrituras.
- Validación de sintaxis del script inicial con ScriptDom SQL160 y del preparador PowerShell: correctas. Esto no demuestra la ejecución transaccional de la semilla; queda pendiente su revisión y prueba de instalación en el destino autorizado.
- ZIP verificados: logo Web presente; DLL principales y plantillas de correo presentes; appsettings.Production.json sin URLs/conexión/JWT locales y despachador de invitaciones deshabilitado; seis huellas SHA256 comprobadas.
- Entrega local: %TEMP%/ASEISA-Azure-Entrega-20261208. Resultados detallados: %TEMP%/ASEISA-Azure-Entrega-PruebasDefinitivas/resultados.json. No subir logs ni _modelo-compilacion a App Service.
- Advertencias pendientes: NU1902 por Microsoft.AspNetCore.WebUtilities 2.3.10 (GHSA-6527-9fp8-r4x6, gravedad moderada), NU1510 por referencias redundantes, nulabilidad y un using duplicado. No se cambió la versión de paquetes ni se refactorizaron módulos durante esta preparación. Revisar la dependencia vulnerable antes de declarar el entorno apto para uso público.
- El feed también emitió «No Authorization header detected»; la publicación local terminó con los paquetes disponibles. Un agente limpio necesitará su propia credencial read:packages.
- Pendientes en Azure: revisar plan/script, instalar esquema y semilla manualmente, configurar secretos, probar HTTPS/cookies/reinicio, primera invitación controlada, empresa/configuración y PDF nativo. No se realizó ninguna conexión a base de datos, publicación ni envío de correo en esta preparación.


## Actualización compatible de WebUtilities

Se fija Microsoft.AspNetCore.WebUtilities 2.3.14 en Seguridad/Helpers para sustituir la dependencia transitiva 2.3.10 de Microsoft.AspNetCore.Mvc.DataAnnotations. El aviso GHSA-6527-9fp8-r4x6 afecta 2.3.0–2.3.13 y documenta 2.3.14 como parche. Se mantiene la familia del paquete, sin migrar framework ni modificar los procesamientos de formularios. La auditoría NuGet de Helpers restaurado no reporta paquetes vulnerables. Las API con FrameworkReference siguen utilizando el shared framework de ASP.NET Core: mantener actualizado el runtime .NET 10 de App Service. Esta corrección reemplaza la limitación NU1902 registrada en la preparación anterior; los informes históricos se conservan.

Fuente: https://github.com/advisories/GHSA-6527-9fp8-r4x6

## Primer superadministrador sin correo (ejecutar después de desplegar esquema y semilla)

1. Usar el paquete Seguridad de esta entrega. No ejecutar sobre una base local ni sobre una instalación que ya tenga superadministrador. Mantener CorreoEnlaces__EnviosHabilitados=false en App Service y en el proceso de consola.
2. En SSMS, conectado al destino autorizado, consultar manualmente `SELECT CONVERT(NVARCHAR(128),SERVERPROPERTY('ServerName'))+'/'+DB_NAME() AS Destino;`. Conservar ese resultado exacto para la confirmación; no se adivina el nombre interno del servidor. Esta consulta no se ha ejecutado durante la preparación.
3. Extraer Seguridad.zip en una carpeta privada de una estación administrada con .NET 10 y acceso SQL restringido por firewall a su IP. Desde esa carpeta, configurar ASPNETCORE_ENVIRONMENT=Production y las variables de Seguridad documentadas arriba en el entorno temporal del proceso mediante el gestor de secretos autorizado. No escribir secretos en archivos, historial de comandos ni argumentos. La conexión debe usar SQL Authentication, TLS y el destino Azure confirmado. La clave de cifrado de enlaces sigue siendo obligatoria aunque no se envíe correo.
4. Abrir una terminal interactiva privada, sin grabación/transcripción, depuración ni redirecciones, en la carpeta extraída. Ejecutar `dotnet .\API.dll --inicializar-superadministrador-sin-correo`. No arrancar el servidor HTTP con ese comando. No agregar --environment: utilizar la variable de entorno.
5. Ingresar destino exacto, datos reales de la persona y correo correcto. Escribir una contraseña única elegida por el titular, de 12 a 128 caracteres, y confirmarla; no se muestra en pantalla ni se acepta por argumentos, variables o pipes. Escape cancela durante su ingreso. Escribir INICIALIZAR sólo después de verificar los datos. Se muestra el nombre de usuario generado, nunca la contraseña ni el token.
6. La transacción usa InicializarSuperadministrador (bloqueo y rechazo de inicialización repetida), CrearSolicitudContrasena y ConsumirSolicitudContrasena. Conserva PBKDF2, vigencia, versión, auditoría e invalidación de enlaces. Si el consumo devuelve falso o falla cualquier procedimiento, no hay commit: la transacción se revierte. El correo queda Anulado, sin token cifrado pendiente. No se introducen procedimientos SQL ni endpoints nuevos.
7. Cerrar la terminal y retirar sus variables temporales; conservar la contraseña en el gestor autorizado del titular. Iniciar sesión normalmente en Web y verificar el ámbito de plataforma. Un segundo intento debe ser rechazado por SQL. No usar esta opción como recuperación de una cuenta existente: utilizar los mecanismos normales de seguridad.

El correo del alta inicial no se verifica mediante una entrega externa en este procedimiento privilegiado; se conserva la semántica de inicialización inicial ya existente, que confía en el operador autorizado. Esto no habilita esta excepción para altas posteriores. El proceso necesita permisos SQL existentes de inicialización, sin exponerlos en Web ni agregar una puerta de administración pública. La captura usa memoria administrada temporal: no se promete borrado completo de todas las copias de un string; no tomar volcados ni ejecutar en una terminal compartida.

## Revisión del despliegue y ejecución posterior desde SSMS

La base ASEISA_BD ya existe. No usar el asistente «Deploy Data-tier Application» para intentar crear otra base con el mismo nombre. SSMS 22.7 o posterior permite comparar un DACPAC directamente y generar el script sin aplicarlo. Si su versión no incluye Schema Compare, utilizar SSDT como alternativa y revisar el SQL generado en SSMS.

1. En SSMS 22.7 o posterior, abrir Herramientas > Schema Compare (también Tareas > Schema Compare desde una base; verificar el origen porque ese acceso lo preselecciona). Alternativa en versiones anteriores: Visual Studio/SSDT, SQL > Schema Compare. Origen: archivo esquema/BD.dacpac de la entrega nueva; destino: conexión SQL a aseisa-sql-server.database.windows.net, base ASEISA_BD, con las credenciales ingresadas en el diálogo. No guardarlas en el repositorio. Alternativamente generar DeployReport y Script mediante SqlPackage con el perfil preparado y el gestor de credenciales de la estación.
2. Mantener BlockOnPossibleDataLoss=True, DropObjectsNotInSource=False y VerifyDeployment=True. El DACPAC debe carecer de postdeploy.sql. No seleccionar Apply/Actualizar. Ejecutar Compare/Comparar, revisar las acciones Add/Change/Delete y usar Generate Script/Generar script para abrir el SQL revisable y guardarlo localmente, sin ejecutarlo. Si aparecen eliminaciones, datos existentes, otra base o advertencias de pérdida, detenerse.
3. En SSMS usar Archivo > Abrir > Archivo para revisar ese SQL. Conectar a aseisa-sql-server.database.windows.net y seleccionar ASEISA_BD en la lista de bases. Revisar el destino también en el contenido generado. Si usa variables/directivas :setvar/:on error/GO de SSDT, habilitar Consulta > Modo SQLCMD y revisar todas sus variables. No ejecutar parcialmente por selección accidental.
4. Comprobar que sólo crea el esquema sobre el destino vacío y que no contiene los INSERT/UPDATE del PostDeploy histórico. Revisar también el XML DeployReport si se generó con SqlPackage. Conservar el script y el plan revisados. No desactivar verificaciones para forzar errores.
5. Sólo cuando el operador apruebe la revisión, ejecutar el script de esquema en SSMS (o realizar la publicación manual equivalente una única vez). Después abrir 01-CatalogosIniciales.sql en otra pestaña del mismo destino. Revisarlo con @aprobar=0; tras aprobar su contenido cambiarlo a 1 y ejecutarlo. No ejecutarlo antes del esquema ni después de crear usuarios/empresas.
6. Verificar los catálogos y recién entonces realizar la inicialización privada sin correo. Este procedimiento y todas sus escrituras quedan a cargo del operador: no se ejecutaron durante esta tarea.


Resultado final de esta corrección: 27 suites aisladas y 7.041 comprobaciones aprobadas, cero fallos (26 comprobaciones de preparación y 26 nuevas de inicialización/consola respecto del cierre anterior). Las tres publicaciones Release y el DACPAC Azure se regeneraron sin errores y sin NU1902 en sus logs. La auditoría de Helpers no reportó paquetes vulnerables. Se revisaron las seis huellas de entrega y el correo deshabilitado. Carpeta vigente: %TEMP%/ASEISA-Azure-Entrega-20261208-v2; resultados: %TEMP%/ASEISA-Azure-SinCorreo-Final/resultados.json. Persisten advertencias previas de nulabilidad/referencias. No se ejecutó la inicialización real ni se verificó rollback contra SQL: esas pruebas integrales requieren aprobación del operador y una instalación aislada. No hay cambios de esquema ni procedimientos nuevos en esta corrección.

Archivos afectados: Seguridad/Helpers/Helpers.csproj (parche transitivo); Seguridad/API/Program.cs y API/Seguridad/InicializacionInteractiva.cs (opción privada); Abstracciones/Flujo/IPlataformaCredencialesFlujo.cs y Abstracciones/DA/IPlataformaCredencialesDA.cs (contrato inicial); Flujo/PlataformaCredencialesFlujo.cs, DA/PlataformaCredencialesDA.cs (alta y consumo atómicos); Seguridad.Criptografia/ContrasenasSeguras.cs y Flujo/CredencialesFlujo.cs (misma política compartida); tests/SeguridadSes008/Seguridad/Program.cs y PruebasInicializacion.cs, tests/DespliegueAzure/preparacion.cjs (regresiones); este documento. Todas las rutas de Seguridad son relativas a Seguridad/Seguridad.API.

Guía oficial de comparación desde SSMS: https://learn.microsoft.com/en-us/ssms/schema-compare
