# Superadministración de ASEISA

## Estado y alcance

Implementación local en ASEISA.API, Seguridad.API, ASEISA.Web y el proyecto autoritativo ASEISA.API/BD. En esta entrega no se ha publicado SQL, modificado datos ni enviado correos. La cuenta inicial creada previamente por el operador se conserva sin modificaciones. No se implementó SES-008 ni un catálogo de permisos de módulos empresariales.

Las tres aplicaciones y los dos ejecutores de pruebas compilan. Se ejecutaron 128 casos aislados de ASEISA y 17 JavaScript en la ampliación actual; no equivalen a pruebas integrales. El ejecutor Seguridad sólo se compila por su bloqueo previo de Smart App Control. No se modificaron políticas ni se intentó eludir ese bloqueo.

## Modelo de identidad y dependencias

USUARIO.id_empresa pasa a nullable y se agrega es_plataforma BIT NOT NULL DEFAULT 0. CK_USUARIO_Ambito exige empresa para identidades ordinarias y empresa nula para plataforma. Los usuarios existentes conservan su empresa, roles y versión; no se trasladan ni convierten cuentas automáticamente. No se crean empresas ficticias ni se utiliza cero como empresa de plataforma.

El rol Superadministrador se resuelve por nombre en el catálogo; sólo la utilidad manual puede crear la primera cuenta y el rol si falta. Deben existir los estados Activo/Inactivo y un catálogo no ambiguo. Las cuentas de plataforma sólo pueden tener ese rol, incluso considerando asignaciones ordinarias inactivas. Triggers protegen asignaciones y cambios de nombre/estado del rol. Existe una sección protegida para administrar otras cuentas de plataforma; no permite administrar la propia cuenta.

Se revisaron USUARIO, ROL_USUARIO, ROL, EMPRESA, BITACORA, SOLICITUD_CONTRASENA y CORREO_ENLACE, DA/Flujo de contexto en ambas API, login, JWT, sesión HTTP, cookie y consumidores administrativos. Las tablas comerciales continúan sin cambios. Las consultas administrativas ordinarias siguen utilizando empresa obligatoria y sus catálogos excluyen Superadministrador.

## Autenticación, autorización y sesiones

Se conserva firma, algoritmo permitido, emisor, audiencia, expiración y VersionCredencial. Un JWT de plataforma contiene Ambito=Plataforma y NO contiene Empresa. El ámbito del JWT no otorga permisos: SQL vuelve a comprobar identidad aprobada/activa y rol exclusivo. Una identidad ordinaria sin empresa, plataforma con empresa, roles mezclados o versión anterior se rechaza. Se reconstruyen los claims sin conservar roles antiguos y no se agrega caché entre solicitudes.

ObtenerContextoUsuarioAutorizado acepta empresa nula sólo con una cuenta de plataforma vigente. ObtenerUsuario y ObtenerCandidatoAutenticacion admiten la identidad de plataforma a través de UsuarioVigente/EsSuperadministradorActivo. El contrato con hash sigue siendo interno. /api/Sesion devuelve IdEmpresa nullable para plataforma; Web reconstruye cookie y ámbito, mantiene 401 frente a revocación y 503 frente a indisponibilidad sin autorizar con claims antiguos.

Los nuevos controladores /api/Plataforma de ambas API exigen Superadministrador y vuelven a comprobarlo en SQL. Un middleware impide que una identidad de plataforma utilice otros endpoints empresariales, salvo /api/Sesion. Web bloquea sus páginas empresariales y dirige el login y /Index al panel de plataforma. El menú ordinario no se rediseña: sólo se sustituye para el superadministrador.

La protección nueva no equivale a una auditoría general de endpoints anónimos preexistentes de otros módulos: ese endurecimiento y SES-008 siguen fuera de este alcance. No se agregó una política global que cambie los contratos públicos existentes.

## Empresas y administradores

Panel: total de empresas, activas, inactivas, administradores registrados y empresas sin administradores habilitados. Listados con búsqueda/filtro, detalle, alta, edición y activación/desactivación. No hay eliminación física. Al desactivar una empresa, UsuarioVigente impide login y la siguiente revalidación de JWT/cookie revoca el acceso de sus usuarios.

La empresa objetivo siempre se valida en SQL. La cédula jurídica se normaliza sin guiones y su duplicidad se comprueba con bloqueos de rango; nombres, correo, teléfono, dirección y moneda respetan los tamaños del modelo. Se reutilizan las reglas de usuarios y las máscaras para formularios equivalentes.

La sección de administradores sólo administra usuarios con asignación Administrador activa y catálogo activo. Incluye cuentas con usuario inactivo para poder habilitarlas. El alta selecciona una empresa activa y resuelve en servidor el rol Administrador y estado Activo; el navegador no elige otro rol ni una contraseña. Se reutiliza CredencialesFlujo y su transacción de alta, solicitud y outbox. Activación/desactivación y edición nunca cambian la empresa ni regeneran el nombre de usuario.

ProtegerAdministradorEmpresa toma un applock transaccional por empresa. CambiarEstadoUsuario, GestionarRolUsuario y GestionarAdministradorPlataforma lo toman antes de modificar identidades. Los triggers de USUARIO, ROL_USUARIO y ROL vuelven a verificar el último administrador habilitado de empresas activas; incluyen protección para sentencias directas y multirregistro. Retirar un rol no modifica los demás. La restricción devuelve error funcional 51303. Los bloqueos pueden producir espera o rollback por deadlock para operaciones directas que no respeten el orden; no se reintenta ciegamente una escritura.

Una empresa nueva puede empezar sin administradores para permitir incorporarle el primero. No se obliga a inventar una cuenta al crearla. Reactivar una empresa sin administradores no otorga acceso: el panel lo señala y permite incorporar uno. Una empresa activa que ya tiene un administrador habilitado no puede perder el último mediante las operaciones protegidas. Las empresas inactivas conservan cuentas y relaciones.

## Auditoría

BITACORA.id_empresa es nullable. Los eventos de plataforma usan NULL y guardan la empresa afectada en id_empresa_objetivo, con FK; las consultas empresariales por id_empresa no los incluyen. ValidarAmbitoBitacora impide mezclar ámbitos del actor. La pantalla de plataforma consulta sólo eventos de plataforma y muestra los últimos 200, con IDs, acción y fecha. No devuelve valores de contraseñas, hashes, tokens, sobres cifrados ni datos de operaciones empresariales.

Se conserva la auditoría de alta, invitación, login, contraseña, roles y estados. Las operaciones nuevas de empresas y administradores registran al actor de plataforma. No se duplicó la auditoría del registro público.

## Invitaciones, recuperación y credenciales

SOLICITUD_CONTRASENA admite empresa nula para cuentas de plataforma. Emisión, reserva del correo y consumo comparan empresas nulas correctamente, revalidan UsuarioVigente, estado, correo y versión. La recuperación pública permite una cuenta de plataforma elegible, con la respuesta genérica habitual. El flujo empresarial conserva su restricción a administradores de la empresa objetivo. El nuevo flujo de superadministradores exige confirmación de identidad para emitir enlaces a otras cuentas de plataforma; la inicialización sigue siendo la única emisión administrativa para la propia cuenta nueva.

Se conservan vencimiento de 30 minutos, un solo uso, hash del token, sobre AES-GCM, cola SQL, reservas/reintentos y consumo transaccional. Cambiar la contraseña incrementa la versión también para plataforma. La credencial inicial es aleatoria, desconocida y hasheada mediante ContrasenasSeguras.Crear; no se entrega ni registra. El primer acceso requiere establecer una contraseña mediante el enlace. La inicialización y el alta no envían SMTP en la petición.

## Configuración

No se agregaron secretos nuevos ni archivos de configuración permanentes.

- Ambas API: conexión al destino autorizado y JWT compatibles. Usar el almacén de secretos/variables del entorno, sin copiar contraseñas al repositorio.
- ASEISA.API: Servicios:SeguridadUrl con URL HTTPS de Seguridad.API incluyendo /api. Se reenvía el Bearer; TLS se valida y el cliente interno no sigue redirecciones.
- Seguridad.API: CorreoEnlaces:ClaveCifrado (Base64 de 32 bytes, estable y respaldada), App:BaseUrl (URL HTTPS completa de Web /Seguridad/Cambiar_Contrasena), Email:Remitente, Email:Nombre y Email:Password en secretos. CorreoEnlaces:EnviosHabilitados sigue deshabilitado por defecto y sólo debe habilitarse con autorización de destinatarios/entorno. Remitente Gmail con contraseña de aplicación según el componente SMTP actual.
- Web: ApiEndPoints:UrlBase y ApiEndPointsSeguridad existentes. Certificados locales confiables; no omitir la validación TLS.
- Verificar permisos EXECUTE de los procedimientos nuevos y permisos requeridos por el repositorio actual. La identidad usada sólo para la inicialización debe ser operativa/manual y restringirse después de utilizarla; no otorgar permisos de inicialización a consumidores Web.

## Inicializar la primera cuenta (NO ejecutado)

Requiere antes: esquema instalado bajo autorización separada, preflight sin cuentas heredadas de superadministración, estados requeridos, configuración anterior y conexión efectiva confirmada. Hacer respaldo y revisar el plan de despliegue antes. La utility no publica tablas ni instala catálogos de estados.

Desde la raíz del repositorio, en PowerShell, con configuración Development y secretos del proyecto Seguridad.API apuntando exclusivamente al destino aprobado:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet build .\Seguridad\Seguridad.API\API\API.csproj -c Debug
dotnet run --project .\Seguridad\Seguridad.API\API\API.csproj --no-build --no-restore --no-launch-profile -- --inicializar-superadministrador
```

Si Windows bloquea cualquier ensamblado, detenerse y usar un entorno autorizado; no cambiar políticas ni generar ejecutables alternativos. Estos comandos son instrucciones para un operador, no se ejecutaron en esta implementación.

La utilidad pide destino exacto `instancia/base`, nombre, primer apellido, segundo apellido opcional, correo y cédula física; valida con PersonaPlataforma. El operador escribe INICIALIZAR para confirmar. La DA consulta SERVERPROPERTY('ServerName') y DB_NAME() y exige coincidencia con el destino confirmado antes de abrir la transacción de escritura. No debe confirmarse una base por suposición ni reutilizar valores de otro ambiente.

Se crea una cuenta aprobada, activa, sin empresa y con credencial aleatoria desconocida; se asigna exclusivamente Superadministrador, se registra el evento y se persiste su invitación en la misma transacción externa. Un applock global y comprobación de todas las cuentas/asignaciones de superadministración impiden inicializaciones concurrentes o repetidas, incluso con cuentas inactivas. Si falla la invitación, toda la creación revierte. No se inicia servidor HTTP ni trabajador SMTP en este modo.

Después de la inicialización, arrancar Seguridad.API normalmente en el destino aprobado para que el trabajador procese la cola, sólo cuando el envío esté autorizado. El destinatario establece su contraseña. No volver a ejecutar la inicialización como mecanismo de recuperación; utilizar la recuperación existente.

## SQL incremental y compatibilidad

Única fuente: ASEISA.API/BD. Seguridad.API/BD permanece con 38 enlaces None; no produce DACPAC.

Cambios de tablas: USUARIO (empresa nullable, es_plataforma y CHECK), BITACORA (empresa nullable y empresa objetivo), SOLICITUD_CONTRASENA (empresa nullable). No se reescriben asignaciones existentes ni se altera la tabla EMPRESA.

Funciones nuevas: EsSuperadministradorActivo y UsuarioVigente.
Procedimientos nuevos: InicializarSuperadministrador, ConsultarPlataforma, GuardarEmpresaPlataforma, CambiarEstadoEmpresaPlataforma, GestionarAdministradorPlataforma, ValidarAdministradorPlataforma y ProtegerAdministradorEmpresa.
Triggers nuevos: ProtegerUsuarioPlataforma, ProtegerRolesUsuario, ProtegerRolPlataforma y ValidarAmbitoBitacora.
Procedimientos adaptados: ObtenerContextoUsuarioAutorizado, ObtenerUsuario, ObtenerCandidatoAutenticacion, RegistroUsuario, CrearSolicitudContrasena, ConsumirSolicitudContrasena, TomarCorreoEnlace, CambiarEstadoUsuario y GestionarRolUsuario. Se conserva la asignación de @estado_nuevo de CambiarEstadoUsuario.

Compilación temporal real de SQL Server 2022, sin modificar permanentemente DSP:

```powershell
& 'C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe' .\ASEISA.API\BD\BD.sqlproj /t:Rebuild /p:Configuration=Debug /p:VisualStudioVersion=18.0 /p:DSP=Microsoft.Data.Tools.Schema.Sql.Sql160DatabaseSchemaProvider /p:OutputPath=C:\Temp\ASEISA-Superadministracion-Sql160\
```

Ajustar sólo la ruta de MSBuild si la instalación autorizada de Visual Studio es otra. No ejecutar Publish. El proyecto conserva su plataforma predeterminada Sql170 y la referencia a master correspondiente; no utilizar ese DACPAC predeterminado contra SQL Server 2022. La compilación de esta entrega se realizó realmente con SSDT/Sql160 y se empaquetó PostDeploy sin ejecutarlo.

Antes de cualquier publicación:
1. Ejecutar bajo autorización el script de sólo lectura scripts/Verificar-Previa-Superadministracion.sql. Si existen asignaciones heredadas de Superadministrador con empresa, detener la migración de esas cuentas: requieren decisión y plan manual; no se convierten automáticamente. La inicialización se negará a crear otra cuenta mientras existan.
2. Revisar catálogos duplicados, datos inconsistentes y cédulas de empresas duplicadas. No corregir datos reales sin autorización.
3. Generar DeployReport/script del esquema completo, con compatibilidad y protección de pérdida de datos activas. Revisar también los cambios SQL previos del repositorio; no publicar sólo un subconjunto que omita dependencias.
4. Revisar ALTER de columnas, CHECK/FK y triggers, permisos, PostDeploy, respaldo y reversión. Tras crear cuentas con empresa nula, no se puede volver ciegamente a NOT NULL: una reversión requiere un plan de datos aprobado.
5. Publicar sólo en una base aislada bajo autorización separada y desplegar ambas API/Web coordinadamente. JWT empresariales existentes conservan sus reglas; cuentas de plataforma nuevas sólo funcionan con todo este esquema instalado.

## Validaciones y pruebas pendientes

Realizado: compilación de las tres aplicaciones sin errores (con advertencias previas), compilación de ambos ejecutores, 90 pruebas aisladas ASEISA, 17 JavaScript y comprobación de 29 enlaces. Casos nuevos: JWT de plataforma sin empresa, exclusividad, rechazo de identidades ordinarias sin empresa, empresa prohibida en plataforma, rol revocado, versión anterior y cookies de plataforma. Los consumidores protegidos no ejecutan la operación ante autorización denegada.

Pendiente de entorno autorizado y datos sintéticos:
- Inicialización única y dos inicializaciones concurrentes; fallo entre creación/invitación debe revertir todo. Cuenta inactiva previa también debe bloquear reinicialización.
- Verificar datos y CHECK, exclusividad de roles y triggers con sentencias simples/multirregistro.
- Registrar empresa, alta de primer administrador y posteriores, duplicados y validación de objetivos ajenos.
- Dos desactivaciones o retiradas simultáneas del rol Administrador: al menos uno debe permanecer habilitado en empresa activa. Probar operaciones ordinarias y de plataforma, cambios de catálogo y rollback por deadlock.
- Login inicial sólo tras establecer contraseña, JWT/cookie de plataforma, sesión revocada tras cambio, enlaces concurrentes/expirados/reemplazados y reinicio de la cola. SMTP únicamente con destinatarios ficticios autorizados.
- Desactivación de empresa: usuarios afectados reciben 401 en la siguiente revalidación; otra empresa continúa operando. Reactivación no altera roles ni contraseñas.
- Rechazo de usuarios ordinarios en endpoints y páginas de plataforma; rechazo de plataforma en operaciones empresariales autenticadas; comprobar que auditorías de plataforma no aparezcan en consultas empresariales.
- Recorrido visual de escritorio/móvil, filtros, formularios, modales, errores y accesos directos. No se inició Web contra una conexión desconocida para probar el diseño.

No se afirma validación integral de SQL, API, concurrencia o SMTP. La decisión sobre posibles cuentas heredadas de superadministración queda pendiente del preflight autorizado; el resto de componentes está preparado sin migrar datos.
## Ajuste del alta de administradores: persona y empresa separadas

El formulario `/Plataforma/Administrador/{empresa}` muestra Empresa asociada como sólo lectura con nombre obtenido del backend. La empresa fija se determina exclusivamente desde los valores de ruta del servidor, sin aceptar una sustitución desde campos POST. Desde Administradores > Nuevo administrador se utiliza `/Plataforma/Administrador`, con un selector de empresas activas. Se conservan los campos y la selección ante errores.

El alta de la cuenta representa a una persona física: se retira NombreRazonSocial de PersonaPlataforma y del formulario. TipoCliente conserva por compatibilidad su nombre técnico, pero sólo admite Persona física; se muestra readonly y se valida también en ambas API. La cédula personal usa la máscara/regla física existente. No se agregaron DIMEX, pasaporte u otros tipos no definidos. Las validaciones de razón social de EMPRESA y de los registros público/ordinario permanecen intactas.

Seguridad.API fija Persona física y sigue resolviendo Administrador y estado desde el catálogo. ValidarAdministradorPlataforma y RegistroUsuario conservan la comprobación SQL del superadministrador vigente y la empresa activa; no hubo cambios SQL. Credenciales, invitaciones, auditoría y protección del último administrador no se alteraron.

Validación del ajuste: las tres aplicaciones compilan sin errores en salidas temporales, con advertencias existentes. Pasaron 102 casos aislados .NET, incluidos 12 nuevos de contrato y handlers del formulario con HTTP simulado: sin razón social, rechazo del tipo jurídico, empresa contextual, rechazo de sustitución por POST, selector de activas, selección obligatoria, empresa inactiva/inexistente, alta general y conservación de datos ante errores. Pendiente revisión visual y prueba integral contra las API/SQL en entorno autorizado. No se consultaron ni modificaron bases, configuraciones o secretos; no hubo publicación, correos, commit ni push.
## Superadministradores adicionales — implementación local

Nueva sección **Plataforma > Superadministradores**, después de Administradores: búsqueda por nombre/apellidos, cédula (con o sin máscara), correo o usuario y filtro Activo/Inactivo. El usuario autenticado aparece con «Tu cuenta», sin Administrar. Web bloquea GET/POST propio antes de HTTP y SQL rechaza tanto la consulta administrativa propia como las mutaciones. No hay eliminación física ni edición de empresa, ámbito, roles o nombre de usuario.

Rutas nuevas en ambas API: GET `/api/Plataforma/superadministradores?usuario=...`, POST `/confirmacion`, POST `/ejecutar` y PUT `/datos` bajo ese prefijo. Exigen Superadministrador, JWT criptográficamente válido y revalidación central vigente. ASEISA.API es una fachada HTTPS sin redirecciones hacia Seguridad.API; reenvía el Bearer. Seguridad.API concentra la comprobación de contraseña, DA/Flujo, criptografía e invitaciones. Los contratos nuevos están enlazados desde Compartido/Plataforma/Superadministradores.cs.

### Confirmación de identidad y operaciones

Web emite una intención desde el servidor y luego remite la contraseña actual por HTTPS. No guarda contraseña ni confirmación en cookies, TempData o almacenamiento del navegador. El formulario siempre renderiza la contraseña vacía, limpia ModelState/modelo después del POST y borra los controles al cerrar modales o abandonar la página.

Seguridad.API verifica la contraseña con ContrasenasSeguras.Verificar. Cada intención contiene solamente hashes de la confirmación aleatoria de 256 bits, del JWT exacto y de la representación canónica de operación/datos, junto al actor, objetivo, versión y vencimiento. La contraseña actual no se persiste. El JWT incluye un jti aleatorio por inicio de sesión; es necesario **cerrar sesión y volver a entrar** tras actualizar las aplicaciones para utilizar las operaciones nuevas. Los JWT antiguos mantienen el comportamiento existente, pero no sirven para estas operaciones.

Confirmación: vence en 2 minutos, una reserva/intento de contraseña por intención y consumo transaccional en la mutación. Se limita a 20 intenciones/minuto y 5 intentos fallidos o pendientes de validación por actor en 15 minutos, incluyendo sesiones distintas. Los procesos interrumpidos después de reservar también cuentan de forma conservadora. 429 indica límite temporal; 403 rechaza contraseña/confirmación/permisos; 400 datos incompatibles; 409 duplicados; 503 fallo técnico. Se conserva 401 para JWT/sesión revocados o sin jti en el nuevo flujo. No se reintenta automáticamente una mutación cuyo resultado sea incierto.

Crear, Estado, Enlace y Correo requieren confirmación. Datos sólo permite modificar información personal con el mismo correo existente; no sirve para eludir la confirmación del cambio de correo. La operación, todos sus datos y el objetivo deben coincidir exactamente con la intención reservada. SQL vuelve a validar al actor y su versión al consumir. La consulta del hash del actor sólo existe en el contrato interno DA, nunca en respuestas HTTP. Los endpoints nuevos envían no-store.

El alta resuelve estados y rol desde los catálogos, genera el usuario inmutable y una contraseña aleatoria desconocida con ContrasenasSeguras.Crear. CredencialesFlujo se reutiliza mediante un contrato adicional; no se duplican token, cifrado, invitaciones ni envío. GestionarSuperadministrador crea cuenta, rol exclusivo, perfil, solicitud y outbox en la misma transacción, con auditoría de actor de plataforma. Un error revierte toda el alta.

### Cambio de correo y cuenta existente

Cambiar el correo de otra cuenta incrementa version_credencial, invalida solicitudes/correos pendientes anteriores y establece correo_verificado=0. Se reserva la dirección nueva mediante la unicidad de USUARIO.correo y se crea un enlace VerificarCorreo para esa dirección. La cuenta queda excluida de EsSuperadministradorActivo y no puede iniciar sesión ni reutilizar JWT antiguos hasta consumirlo.

La página de establecimiento de contraseña existente consume el enlace con la misma validación y transacción de un solo uso. Sólo entonces marca el correo verificado, establece la contraseña elegida por el destinatario e incrementa nuevamente la versión. Conserva id_estado: verificar el correo de una cuenta inactiva **no la activa**. Se permite reenviar esa verificación con otra confirmación; la recuperación pública no autoriza una cuenta pendiente de verificación. Un enlace sustituido, vencido, consumido o de una versión/dirección anterior no es válido.

PERFIL_SUPERADMINISTRADOR guarda cédula física normalizada única y teléfono opcional XXXX-XXXX. El bootstrap anterior no persistía estos datos; no se inventan ni se rellenan datos de la cuenta ya existente. Cuando falte perfil se muestra «Sin registrar». La duplicidad de cédulas se garantiza sobre perfiles registrados; una cédula histórica desconocida no puede compararse sin una regularización de datos autorizada aparte. Las futuras inicializaciones sí guardan el perfil. La utilidad sigue rechazando cualquier cuenta o asignación Superadministrador previa, incluso inactiva; no es un flujo de recuperación ni alta ordinaria.

### Último superadministrador y concurrencia

ProtegerSuperadministradores serializa operaciones de plataforma mediante un applock transaccional global. Se reutilizan y amplían los triggers de usuario, asignaciones y catálogo para conservar al menos una cuenta activa, aprobada, verificada y con rol exclusivo vigente. Los triggers sólo solicitan este bloqueo para cambios de plataforma; no se serializan innecesariamente todas las operaciones empresariales. El consumo de enlaces de plataforma lo adquiere antes del bloqueo de usuario. Las sentencias SQL directas que bloqueen filas antes de entrar a un trigger pueden sufrir deadlock y rollback; la seguridad se mantiene denegando la escritura, sin reintentos ciegos. Esto requiere prueba concurrente real antes de producción.

### SQL pendiente de publicar

Nuevos objetos autoritativos (9):
- dbo.PERFIL_SUPERADMINISTRADOR y dbo.CONFIRMACION_PLATAFORMA (tablas, constraints e índice de intenciones).
- dbo.EsCuentaSuperadministrador (función estructural, independiente de actividad/verificación para administrar cuentas inactivas).
- dbo.ProtegerSuperadministradores, dbo.ConsultarSuperadministradores, dbo.CrearConfirmacionPlataforma, dbo.ReservarConfirmacionPlataforma, dbo.ValidarConfirmacionPlataforma y dbo.GestionarSuperadministrador.

Modificados: USUARIO (correo_verificado DEFAULT 1 para conservar compatibilidad de cuentas existentes), EsSuperadministradorActivo, CHECK de propósitos en SOLICITUD_CONTRASENA, InicializarSuperadministrador, CrearSolicitudContrasena, TomarCorreoEnlace, ConsumirSolicitudContrasena y tres triggers de protección existentes. CrearSolicitudContrasena conserva parámetros anteriores y agrega confirmación interna y un control opcional de resultset para la composición transaccional; los consumidores anteriores siguen recibiendo su fila habitual. No se modificaron RegistroUsuario, ObtenerUsuario ni CambiarEstadoUsuario en esta ampliación.

BD.sqlproj autoritativo compila los objetos. El secundario añade 9 enlaces None y conserva todos sus bloqueos de compilación/publicación. Comprobar-EsquemaSql.ps1 verifica los 38 enlaces. No hay nuevas copias físicas SQL.

### Compilación y pruebas de esta entrega

- ASEISA.API, Seguridad.API y ASEISA.Web: compilación sin errores a salidas temporales, sin iniciar aplicaciones ni interferir con los binarios abiertos en Visual Studio. Persisten advertencias de nulabilidad, modelo heredado y System.Data.SqlClient obsoleto; no se hizo una migración transversal de proveedor.
- Proyecto autoritativo: compilación **real MSBuild/SSDT Sql160** con referencia master 160, sin errores ni advertencias SQL. Se generó un DACPAC temporal separado; el proyecto conserva Sql170 permanentemente. PostDeploy se empaquetó, no se ejecutó.
- Ejecutores ASEISA y Seguridad: ambos compilan. Sólo se ejecutó ASEISA: **128 pruebas aisladas aprobadas**, 21 nuevas de contratos y handlers con HTTP simulado (sin SQL/red). Incluyen normalización, campos restringidos, propia cuenta GET/POST, contraseña obligatoria, confirmación encadenada, rechazo/límite, edición sin cambio de correo, cambio de correo, estado, enlace y limpieza de credenciales.
- **17 pruebas JavaScript** existentes aprobadas de máscaras, correo y teléfono compartidos.
- PruebasConfirmacionSuper compila contra el flujo real de Seguridad, con DA/credenciales simulados: contraseña incorrecta/correcta, reserva rechazada y prohibición de operación sensible por ruta Datos. **No se ejecutó** por la limitación previa de Code Integrity. No se afirma haber probado en C# la expiración o concurrencia implementadas en SQL.
- Comprobación de referencias SQL aprobada. No se consultaron/modificaron bases ni secretos; no se enviaron correos, publicaron objetos, ejecutaron servicios, modificaron políticas, hicieron commits o push.

### Configuración y prueba del segundo superadministrador

No requiere secretos nuevos. Se reutilizan JWT compatible en ambas API, Servicios:SeguridadUrl, URLs Web/API, CorreoEnlaces:ClaveCifrado estable, App:BaseUrl, configuración SMTP y CorreoEnlaces:EnviosHabilitados. No habilitar envíos en un entorno con destinatarios no autorizados. La tabla de confirmaciones conserva metadatos sin secretos; definir retención operativa bajo autorización si el volumen lo requiere.

Antes de probar:
1. En un entorno aislado autorizado, respaldo/reversión y DeployReport/script completo del DACPAC Sql160, con protecciones de plataforma/pérdida de datos y ScriptDatabaseOptions=False. Revisar cambios previos y PostDeploy; esta entrega **no publica** nada.
2. Publicar bajo autorización separada y desplegar ambas API/Web coordinadamente. Verificar permisos EXECUTE de procedimientos nuevos y permisos de las tablas necesarias, sin dar al navegador acceso SQL ni al hash del actor.
3. Iniciar sesión nuevamente como superadministrador existente. Abrir Plataforma > Superadministradores. Comprobar «Tu cuenta» sin Administrar y rechazo de ruta/POST propio; no cambiar la cuenta real para probar.
4. Nuevo superadministrador: datos sintéticos de persona física, correo de pruebas controlado y **contraseña actual del actor**, sin contraseña nueva/empresa/roles. Verificar creación única, perfil, rol, solicitud/outbox y auditoría. Forzar un fallo de invitación en una base sintética para comprobar rollback total.
5. Sólo con envío autorizado, procesar invitación, establecer contraseña y entrar como la nueva cuenta. Probar enlaces de un uso, expiración, sustitución y consumo simultáneo.
6. Entre cuentas sintéticas distintas: editar datos, desactivar/reactivar y enviar restablecimiento. Probar contraseña incorrecta, límite 429, confirmación vencida/reutilizada y cambios de actor/JWT/objetivo/datos. Ningún rechazo debe ejecutar la operación.
7. Cambiar correo sintético: revocación inmediata, cancelación del sobre/enlace anterior, dirección pendiente sin acceso, verificación y nueva contraseña. Probar cuenta inactiva para asegurar que verificar no reactiva. Comprobar duplicados de correo/cédula y usuario generado.
8. Concurrencia: dos desactivaciones cruzadas y cambios de rol/catálogo/multirregistro deben conservar al menos un superadministrador habilitado o revertir la transacción. Probar segunda inicialización, incluida existencia de cuenta inactiva. Verificar que las cuentas empresariales no accedan a ninguna ruta nueva y que sus catálogos sigan excluyendo Superadministrador.
9. Revisar visualmente escritorio/móvil, modales, teclado, hover y mensajes. Regresión de registro público, usuarios/administradores empresariales, sesiones y auditoría. No declarar validación integral hasta completar estas pruebas contra SQL/API reales.
## Corrección de administradores empresariales — 2026-12-08

Causa confirmada: Razor enlazaba simultáneamente Alta y Edicion. En el alta, el modelo de edición ausente producía cuatro errores (Nombre, PrimerApellido y dos de Correo); el filtro central saneaba los mensajes predeterminados en inglés y los convertía en cuatro mensajes genéricos. El handler devolvía el formulario antes de registrar, por lo que no había una excepción ni una llamada de alta que registrar en las API. La edición presentaba el problema inverso.

Solución: ambos modelos usan BindNever y cada handler ejecuta TryUpdateModelAsync con prefijo y lista explícita de campos del modelo activo. Se conservan DataAnnotations, valores de ModelState, autorización, empresa fijada por ruta y validaciones del servidor. No se limpia globalmente ModelState. Los errores conocidos se asocian a campos con mensajes españoles compartidos con los atributos de validación del navegador; el correo duplicado conserva su asociación al campo. Los errores técnicos siguen pasando por el mecanismo central existente.

Diagnóstico: evento estructurado 1201 / ValidacionAdministrador, nivel Warning, únicamente Handler, Claves, Cantidad y Referencia. No registra valores, mensajes de excepciones ni cuerpos. Buscar ese evento y su referencia en los logs de Web; no habilitar registro de cuerpos para diagnosticar estos formularios.

### Validaciones ejecutadas

- Regresión completa: 28 suites, 7.371 comprobaciones aprobadas, ninguna fallida. Incluye 330 comprobaciones nuevas del formulario y sus controles.
- Razor real en Development y Production: 58 solicitudes por ambiente, 116 en total, con model binding, antiforgery, filtros de permisos y errores activos. Transporte HTTP de backend sintético: no se afirma una prueba contra Azure. Altas/ediciones válidas e inválidas, ausencia del modelo inactivo, mensajes por campo, conservación de valores, empresa/roles manipulados, duplicados, errores técnicos saneados, acciones y acceso denegado comprobados.
- Integración SQL real: 14 comprobaciones aprobadas contra una instancia LocalDB privada y una base sintética nueva. Usa Flujo/DA/procedimientos reales: rol/empresa asignados por servidor, PBKDF2, invitación persistida con correo deshabilitado, duplicidad, empresa inactiva, actor no autorizado, auditoría y rollback íntegro inducido después del alta. Cero llamadas SMTP. No se consultó ni modificó ASEISA_BD ni Azure.
- La suite SQL es optativa y queda fuera del ejecutor normal: rechaza conexiones externas y bases pobladas. Sus fuentes están en tests/AdministradoresEmpresa/Integracion; la suite Razor está en tests/AdministradoresEmpresa/Web. Los resultados locales están en %TEMP%/ASEISA-AdminEmpresa-Regresiones-Final/resultados.json y %TEMP%/ASEISA-AdminEmpresa-SQL-20261208/integridad-validada.log.

### Revisión preventiva (sin cambios en otros módulos)

- Contabilidad/Catalogos: tres modelos, con eliminación selectiva de prefijos inactivos existente; no se confirmó un defecto equivalente. Detalle_Asiento también delimita los campos de cada acción y conserva sus pruebas.
- Compras/Detalle: conviven Factura y Estado; el retorno de una acción de estado fallida podría conservar errores ajenos de Factura. Riesgo identificado estáticamente, pendiente de reproducción y autorización separada.
- Plataforma/Empresa y Plataforma/Superadministrador: algunas acciones limpian globalmente ModelState y podrían perder errores de conversión. Riesgo preventivo, no corregido en esta tarea ni demostrado como incidencia funcional nueva.
- Limitación previa independiente: USUARIO no almacena teléfono/dirección; RegistroUsuario sólo los persiste para CLIENTE. Los campos opcionales enviados al crear un administrador no quedan persistidos como datos de usuario. Resolverlo exigiría una decisión y cambios fuera de este defecto; no se modificaron tablas ni contratos.

### Alcance de publicación y pendientes

Sólo debe volver a publicarse ASEISA.Web. No hay cambios SQL, de Seguridad.API o ASEISA.API que sincronizar. CorreoEnlaces__EnviosHabilitados permanece false; la creación conserva la invitación pendiente y no activa una entrega. La configuración HTTPS de enlaces y la clave de cifrado siguen siendo obligatorias en Seguridad. No se implementó activación empresarial sin correo.

Repetir en Azure, después de la publicación manual: inicio como superadministrador, alta válida en empresa activa, alta/edición con campos inválidos, duplicado de correo y conservación de valores, edición válida, rechazo de empresa/rol manipulados y evento 1201 sin datos personales. La prueba integral de transporte entre los tres App Services y la presentación visual móvil quedan pendientes de esa verificación manual. No repetir altas exitosas pensando que el correo deshabilitado implica que no se registraron.

Archivos productivos modificados: ASEISA.Web/Web/Pages/Plataforma/Administrador.cshtml y Administrador.cshtml.cs. Pruebas: tests/AdministradoresEmpresa (dos proyectos) y tests/Ejecutar-Regresiones.ps1. Documentación: este archivo y deploy/azure/README.md. No se realizaron commits, pushes ni publicaciones.

## Corrección definitiva del artefacto Web — 2026-12-08

El paquete inicial Web-Administradores.zip quedó invalidado por vaciar appsettings.json y eliminar los catálogos. No volver a desplegarlo. Se conserva como evidencia. La corrección del formulario no se revirtió.

La entrega vigente Web-Administradores-v2.zip conserva exactamente los 4 métodos de Seguridad y 57 de negocio, retira selectivamente configuración sensible/local y valida los catálogos al arrancar (evento 1202). El login registra únicamente etapa/tipo/referencia ante un error inesperado (evento 1203).

Resultados actuales: 29 suites / 7.452 comprobaciones y 63 comprobaciones integrales adicionales desde el ZIP definitivo, contra API v2 y LocalDB privada, todo aprobado. El recorrido real incluye login válido/incorrecto, cookie, panel, empresas, bitácora, alta y edición con validaciones, invitación pendiente sin despacho, logout y rechazo de arranque con configuración incompleta. Se mantuvieron roles, empresa, antiforgery y validación SQL. No hay actualizaciones de base de datos ni API. Los detalles, diferencias, SHA-256, comandos y reversión están en la sección vigente de deploy/azure/README.md.

No se activaron cuentas empresariales sin correo ni se cambió EnviosHabilitados=false. Azure queda pendiente de la comprobación manual tras el despliegue; no se accedió al entorno desplegado. Continúan los riesgos preventivos y la limitación de teléfono/dirección previamente documentados. No se modificaron otros formularios.
