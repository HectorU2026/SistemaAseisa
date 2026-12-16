# Manejo integral de errores y mensajes de ASEISA

Fecha: 29 de noviembre de 2026. Implementación local transversal en ASEISA.API, Seguridad.API y ASEISA.Web. No implementa SES-008, modifica permisos, negocio, procedimientos, esquema, datos, configuraciones privadas, políticas de Windows ni envía correos. No hubo commit/push. Se conservan las modificaciones locales anteriores.

## Estrategia

Se centralizaron la clasificación, presentación y lectura de errores, conservando las respuestas exitosas y las rutas de negocio. Las API devuelven JSON, no pantallas HTML. Web ofrece una plantilla independiente del layout empresarial y mensajes dentro del formulario cuando corresponde.

Componentes compartidos en `Compartido/Errores`, enlazados sin paquetes ni proyecto nuevo:

- **MensajesErrores.cs:** catálogo por estado/código, mensajes seguros en español y lector compatible con ProblemDetails, objetos codigo/mensaje y texto JSON anterior. No se muestra JSON/HTML crudo como un mensaje.
- **ErroresSql.cs:** tabla explícita de pares procedimiento/número conocidos. No clasifica todo el intervalo 51000–51999 como validación. Contempla ambos proveedores SqlClient mediante metadatos de DbException; no expone el procedimiento ni el mensaje SQL.
- **ErroresApi.cs:** middleware común de excepciones, respuesta ProblemDetails y filtro de resultados de error de MVC. No envuelve ni modifica resultados exitosos y no almacena completos los PDF/JSON en un buffer. Se conservan codigo/mensaje, se agregan status/title/detail/type/traceId.

Las clases ErroresUsuariosMiddleware de las dos API conservan sus nombres y delegan al mecanismo común; ASEISA.API ya no lo limita a rutas de usuarios/plataforma. Program registra AddProblemDetails, el filtro y StatusCodePages para respuestas de error vacías. Los fallos técnicos de revalidación JWT siguen siendo 503 y ahora utilizan el mismo JSON; no se cambian las condiciones de validación, roles ni versión. IncludeErrorDetails queda deshabilitado en ambas API.

Si una respuesta ya comenzó, se registra una referencia segura y se interrumpe la conexión: no se concatena una página o un stack trace a un PDF/JSON parcial. No es posible cambiar un status ya enviado; el consumidor debe tratar la respuesta incompleta como resultado incierto y comprobar antes de repetir una escritura.

## Códigos y pantallas

| Estado | Uso | Página disponible |
|---|---|---|
| 400 | Solicitud/validación no válida | `/Error/400` |
| 401 | Sesión o identidad no válida | `/Error/401`, con acción Iniciar sesión |
| 403 | Acceso denegado | `/Error/403`, y `/Seguridad/AccesoDenegado` |
| 404 | Página/recurso no disponible | `/Error/404`; URL sin endpoint se resuelve antes de consultar la sesión |
| 409 | Duplicidad/conflicto/estado o dependencia | `/Error/409`; normalmente se informa dentro del formulario |
| 429 | Límite de solicitudes | `/Error/429` |
| 500 | Error inesperado o SQL técnico no reconocido | `/Error/500`, `/Error` |
| 503 | Indisponibilidad de dependencia/autorización | `/Error/503` |
| 504 | Timeout de dependencia | `/Error/504` |
| 405 | Método no permitido por una ruta real | `/Error/405` |
| 503 de sesión | No se pudo verificar la identidad por falla técnica | Renderización dedicada, no una nueva operación pública |

Otros estados HTTP válidos conservan su número con un mensaje genérico; no se inventan flujos para ellos. Estas rutas presentan pantallas reales y no provocan excepciones ni operaciones artificiales de prueba.

Error.cshtml, AccesoDenegado y Logout reutilizan `_PantallaError.cshtml`; RenderizadorErrores utiliza esa misma vista desde middleware. No consulta las API, no usa el layout protegido ni muestra nombre de usuario, empresa, menú o datos comerciales. Directivas públicas sólo para error/confirmación de salida; ningún endpoint empresarial recibe acceso anónimo nuevo.

La imagen suministrada orienta el diseño: cabecera azul oscuro ASEISA, fondo gris claro, tarjeta blanca centrada, código e iconografía roja, botones con gap, hover de 180 ms y foco visible. Se emplean SVG sin una nueva dependencia externa. CSS responsivo y prefers-reduced-motion; estilo aislado en errores.css. No se rediseña el ERP.

La plantilla está compilada con Razor. Su revisión visual real en navegador queda pendiente; no se afirma que se haya renderizado y comparado integralmente con la imagen.

## Sesión: falla técnica, reintento y salida

**EventosCookieErrores** compone SesionCookieEvents existente: delega ValidatePrincipal sin modificar su lógica. Personaliza Challenge/Forbid: la navegación anónima o con sesión revocada va al login; los consumidores JSON conservan 401. Forbid mantiene 403.

Cuando SesionCookieEvents marca NoDisponible, el middleware detiene el acceso con 503 y muestra **«No pudimos verificar su sesión»**, Reintentar y Cerrar sesión. La cookie no se usa para autorizar datos protegidos mientras no se verifica.

Reintentar hace GET a `/Seguridad/Reintentar?returnUrl=...`, que sigue protegido por la convención global. Antes del handler, vuelve a comprobarse la sesión. Si es válida, LocalRedirect regresa al destino local; si vuelve a fallar, se muestra la pantalla sin ciclos ni reintentos automáticos. Desde un POST sólo se conserva la ruta, no el body ni el handler de escritura. Nunca se repite la operación.

RutasError rechaza retornos externos, dobles barras, backslashes, controles/CRLF, destinos de error/login/salida/reintento y enlaces con token o contraseña. Se validan también tras decodificar. En caso inválido vuelve al inicio. No se imprimen valores de retorno como títulos/mensajes ni se registran URLs privadas.

La guarda de plataforma permite únicamente esta ruta técnica de reintento; los destinos empresariales siguen teniendo la guarda original. Una URL sin endpoint produce 404 público sin consultar las API y sin ampliar el acceso a ninguna página protegida.

### Cierre local seguro aun sin API

- Logout GET sólo muestra confirmación. No elimina la sesión ni ejecuta negocio.
- Logout POST llama SignOutAsync del esquema Cookies y vuelve al login; no contacta las API.
- Los dos enlaces de salida del layout se convierten en formularios POST con la misma presentación.
- Se mantiene antifalsificación de Razor. **No hay IgnoreAntiforgeryToken.**

Caso especial: una pantalla de sesión no verificable genera su token CSRF como anónimo, mientras el POST anónimo de Logout puede todavía leer una cookie de autenticación local antigua. AntiforgerySalidaFilter, limitado a ese PageModel y ordenado antes del filtro nativo, intenta la validación estándar y, si la identidad no coincide, comprueba el token/cookie con principal anónimo. Sólo esa salida puede pasar a contexto anónimo; no se utiliza para conceder datos ni permisos. Después, la validación nativa de Razor permanece activa. Token ausente/alterado o sin su cookie CSRF se rechaza con 400. Las pruebas aisladas comprueban los dos contextos y los rechazos; falta probar el ciclo completo de navegador.

## Clasificación de SQL y errores de negocio

No se modificó SQL. La traducción reconoce los pares presentes en las fuentes y resuelve mensajes públicos desde el catálogo:

- Duplicados conocidos → 409, con código de correo/usuario/identificación cuando se conoce; 2601/2627 desconocidos → duplicidad genérica, sin adivinar una columna.
- Dependencias FK 547 → 409; deadlock 1205 → conflicto controlado, sin reintento automático.
- Registro ausente conocido → 404; falta de permisos/contexto conocido → 403; datos inválidos conocidos → 400.
- Último administrador/superadministrador/rol, usuario inmutable y estado incompatible → códigos/mensajes controlados, sin nombres de constraints.
- Confirmación sensible rechazada → 403; límite de intentos → 429; espera fallida de un bloqueo administrativo → 503.
- Catálogos requeridos no disponibles → 503; invocación SQL técnicamente incorrecta/desconocida → 500; timeout -2 → 504; conexión no disponible conocida → 503.
- SQL no reconocido → 500 genérico y log técnico seguro. No se devuelve ex.Message.

Ejemplo de colisión resuelta: 51303 en AgregarDistribucionAnalitica significa proveedor no válido; en ProtegerRolesUsuario representa último administrador. Usar sólo el número produciría un mensaje incorrecto.

También existen varios mensajes bajo un mismo par, por ejemplo 51307 en InicializarSuperadministrador. Se devuelve un mensaje genérico sin exponer SQL; no es posible prometer una distinción fina de cada causa sin mejorar en otra intervención la nomenclatura/códigos de esos procedimientos. No se cambió su lógica para uniformarlos.

El filtro MVC conserva errores de validación por campo y los traduce a texto seguro cuando contienen información del serializador. Un BadRequest que contiene texto técnico identificable se convierte en error interno, no se muestra como si el usuario pudiera corregir una consulta SQL. Objetos codigo/mensaje anteriores siguen siendo legibles. Los consumidores externos que dependieran literalmente de un error JSON-string deberían adoptar el lector común; no cambian el verbo, la ruta ni la respuesta exitosa.

## Web, formularios y consumidores HTTP

- FiltroErroresPagina conserva los datos no sensibles, errores por campo y presentación inline de problemas resolubles. Elimina valores intentados y propiedades enlazadas de contraseña al retornar del handler. No guarda credenciales en TempData/cookies/logs.
- Si la API devuelve 401/403/404 y un PageModel lo capturó sin mostrar el status correspondiente, se conserva el estado: 401 elimina la cookie y redirige al login sólo en navegación HTML; 403/404 muestran su pantalla. 400/409/429 se mantienen dentro del formulario con su estado; problemas técnicos conservan 5xx y agregan mensajes sin afirmar fracaso definitivo de la escritura.
- UsuariosApiService y PlataformaApiService conservan códigos funcionales y distinguen timeout 504 de indisponibilidad 503. Los PageModels base dejan de atribuir todo 409 a correo duplicado o todo 400 al último administrador.
- Factura, Producto, CuentaContable y DistribucionAnalitica leen ProblemDetails y el contrato anterior mediante MensajesErrores.Leer. Lecturas de errores de Banco/Activos/Ventas se adaptan sin modificar el tratamiento de resultados exitosos.
- Los HttpClient creados directamente por PageModels se sustituyen por la fábrica ya registrada. ErroresHttpHandler registra fallos seguros, rechaza HTML inesperado/redirects como si fueran JSON y nunca reenvía una escritura. El cliente no sigue redirecciones automáticas.
- No se declara éxito por interpretar HTML como JSON ni se cambia un HTTP 5xx a un formulario aparentemente exitoso. Si se perdió la respuesta de una escritura, se indica que debe comprobarse el resultado antes de repetirla.
- Se conserva el mensaje genérico de recuperación pública; ahora indica que, si corresponde, el enlace **se programará**, sin afirmar que fue enviado/entregado. No revela si la cuenta existe. Registro público con respuesta perdida/JSON inválido indica resultado por verificar.
- Mensajes tocados utilizan ustedeo; se conserva el título de sesión solicitado literalmente. Las validaciones y reglas de negocio de los formularios no se cambian.

### AJAX y fetch

RutasError reconoce Accept application/json/application/problem+json, X-Requested-With: XMLHttpRequest, solicitudes de contenido JSON y rutas /api. En esos casos, errores Web devuelven JSON y códigos HTTP, no HTML de login/error.

Las validaciones de formulario solicitadas como JSON también devuelven JSON 400 con errores por campo, no HTML. Se agrega `AseisaMensajes.leerRespuesta` y `mostrar` en aseisa-mensajes.js, cargado por el layout. No sustituye fetch globalmente ni agrega reintentos. Detecta HTML/redirect/JSON inválido, no muestra mensajes técnicos y usa textContent para avisos. No se encontraron llamadas fetch propias en los scripts/páginas revisados; es un componente disponible para consumidores nuevos. Su uso aislado está probado, no un AJAX de negocio integral.

Ejemplo para los compañeros:

```javascript
const respuesta = await fetch(urlLocal, {
  method: 'POST',
  headers: { 'Accept': 'application/json', 'X-Requested-With': 'XMLHttpRequest' },
  body: formulario // conservar el token antifalsificación de la página
});
const resultado = await AseisaMensajes.leerRespuesta(respuesta, true);
```

No ejecutar ese ejemplo sobre datos reales como prueba. Para GET usar el indicador de escritura false. No volver a invocar fetch automáticamente en el catch.
## Logging y correlación

Se reutiliza ILogger con eventos 1004/1005 (API), 1010 (Web), 1011/1012 (dependencias/transporte) y 1013 (respuesta interrumpida). Se registran estado, tipo de excepción, número SQL cuando corresponde y referencia; nunca Message, stack completo, body, parámetros, cadenas de conexión, contraseña, JWT, cookie o enlace privado.

Respuestas de error incluyen traceId y, donde corresponde, X-Correlation-ID. El handler HTTP puede asociar la referencia de la API con la petición Web sin registrar la URL o cabeceras de autenticación. Las trazas automáticas informativas de Hosting.Diagnostics/HttpClient se restringen por código; los clientes Web quitan el logger de URL y usan el handler seguro. No se alteran appsettings ni secretos de usuario.

La bitácora funcional sigue separada. Un error técnico no se escribe manualmente en BITACORA ni se inventa un evento de éxito. Los métodos de recuperación no se prueban enviando correos reales.

## Módulos revisados y alcance de las correcciones

Se revisaron middleware/Program de las tres aplicaciones, los controladores empresariales y de plataforma, y PageModels/clientes de: usuarios, superadministración, login/registro/recuperación/salida, contactos, ventas/cotizaciones, facturación/flujo/pagadas/reportes, inventario/productos, cuentas contables, distribuciones analíticas, métodos/términos de pago, activos fijos, bancos, CxC, CxP y reportes generales. Se revisaron también el uso de TempData/ModelState y los scripts propios para AJAX.

Cambios son transversales o de presentación/consumo de errores. No se reescribieron controladores de los módulos de compañeros ni sus cálculos/estados/reglas. Las siguientes correcciones sí se efectuaron:

| Antes | Ahora |
|---|---|
| Falla de sesión mostraba texto plano | Tarjeta dedicada 503 sin navegación protegida y con recuperación segura |
| Ruta de error general no tenía Razor enrutable válido | /Error y códigos comparten una plantilla real |
| Logout GET modificaba autenticación | GET confirma; POST con CSRF cierra localmente sin API |
| Challenge/Forbid de cookie podía ocultar 401/403 en un redirect | Navegación 401 al login; JSON 401 sin redirección; 403 conserva pantalla/JSON; 401 de dependencia cierra cookie local |
| Middleware ASEISA cubría sólo usuarios/plataforma | Excepciones de toda la API, sin alterar autorizaciones |
| SQL desconocido podía clasificarse como 400 o 503 indiscriminadamente | Pares conocidos y clasificación de técnicos/conexión/timeout/conflicto |
| Número SQL repetido podía atribuir causa de otro módulo | Se incluye el procedimiento de origen, sin exponerlo al usuario |
| Texto/JSON/ProblemDetails interpretados de forma distinta | Lector común compatible y mensajes sanitizados |
| Costumbres de mostrar ex.Message o HTML/JSON crudo | Texto seguro y referencia; resultados no interpretables se rechazan |
| Todo 409 de usuarios sugería correo duplicado | Sólo códigos explícitos mencionan el campo; otros conflictos son genéricos |
| Todo 400 de plataforma mencionaba último administrador | Se presenta el código funcional o validación genérica correspondiente |
| Respuesta perdida de registro podía invitar a repetir sin advertencia | Se indica verificar el resultado antes de repetir |
| Recuperación sugería entrega del enlace | Mensaje condicional de programación, sin enumeración ni entrega confirmada |
| Password enlazado/intentado podía volver a un formulario fallido | Filtro limpia valores sensibles y conserva datos no sensibles/errores de campo |

### Problemas funcionales documentados, no intervenidos

- Los endpoints sin autorización y los alcances de propiedad detectados en SES-008-ANALISIS.md siguen pendientes. Manejar errores no concede ni reemplaza permisos: no se implementó SES-008 ni se modificó su matriz.
- Algunos procedimientos usan el mismo número para diferentes mensajes, incluso dentro del mismo procedimiento. Se devuelve categoría/mensaje genérico; una normalización SQL fina requeriría otra intervención. No se modificaron procedimientos sólo para mejorar mensajes.
- Existen flujos con códigos escalares y manejos específicos. El componente común respeta la decisión de negocio del controlador; no deduce si una compra, pago, depreciación o factura debía confirmar otro estado.
- Las pantallas con patrón de recuperación propio pueden requerir validación visual para evitar duplicar su alerta local con el resumen. Se evitó añadir un segundo mensaje general cuando ya existe uno y se preservaron errores por campo.
- No se corrigieron el fallback de empresa, identificadores de estado fijos ni defectos contractuales de módulos ajenos: pertenecen al endurecimiento funcional correspondiente.
- No se instaló ningún objeto SQL faltante (incluidos los de superadministradores de la entrega anterior). Un esquema desactualizado produce error técnico seguro y requiere su despliegue autorizado por separado.
- Se detectó en compilación NU1902 para Microsoft.AspNetCore.WebUtilities 2.3.10 en Seguridad.API/DA, con aviso de vulnerabilidad moderada existente. No se actualizaron paquetes ni se amplió la intervención; requiere revisión de dependencias aparte.

## Cómo utilizar el mecanismo común

Para API:

1. Mantenga la autorización/contexto/validaciones de la operación. No atrape una excepción técnica para devolver Ok o BadRequest(ex.Message).
2. Devuelva resultados de negocio HTTP correctos; deje las excepciones inesperadas al middleware. Si existe un error funcional conocido nuevo, agregue un par origen/número revisado y un código/mensaje en el catálogo, sin incorporar el texto SQL a la respuesta.
3. Mantenga los campos exitosos. Para un error nuevo, reutilice RespuestaErrorApi/ProblemDetails y codigo/mensaje; no cree una página HTML ni un endpoint público de prueba.
4. Registre la referencia y metadatos necesarios con ILogger, sin pasar la excepción completa si puede contener datos privados. No mezcle esto con BITACORA.

Para Web:

1. Use IHttpClientFactory o un servicio HTTP tipado ya registrado. No cree un HttpClient directo que eluda el handler común; no relaje certificados/TLS ni siga redirects a login como datos.
2. Para errores de respuesta use MensajesErrores.Leer; para excepciones use el mensaje controlado correspondiente. No concatene ex.Message o ReadAsStringAsync de un error al HTML.
3. En POST, mantenga los campos válidos, errores debajo del campo/ModelState y contraseñas vacías. Nunca guarde JWT, contraseña, token privado o cookie en TempData/logs.
4. Una operación exitosa sólo se comunica después de confirmar su resultado. Un envío en cola se informa como programado. Una respuesta perdida no autoriza repetir la escritura.
5. Para un error de navegación use el status real o la plantilla común; no redirija arbitrariamente a /Error para convertirlo en 200. No construya un returnUrl a partir de una URL externa.
6. Cierre sesión mediante POST con el token antifalsificación; la página GET existente sirve como confirmación para enlaces antiguos.
7. Para AJAX solicite JSON y use AseisaMensajes; no asuma que cualquier respuesta HTTP contiene JSON ni use innerHTML para mostrar errores.

## Compilación y validaciones realizadas

Las aplicaciones se compilaron con dotnet build --no-restore y salidas temporales separadas de los binarios abiertos en Visual Studio. No se ejecutaron las API/Web, SSDT ni el proyecto SQL. No se instalaron paquetes ni se usaron configuraciones o conexiones reales.

| Comprobación | Resultado |
|---|---|
| ASEISA.API | 0 errores; último build incremental reportó 2 advertencias NU1510 de referencias ya existentes |
| Seguridad.API | 0 errores; último build incremental reportó 3 advertencias existentes, incluyendo NU1902 y nulabilidad |
| ASEISA.Web | Compilación sin errores; 9 advertencias existentes de nulabilidad/variable no utilizada en el último build incremental |
| Runner ASEISA | Compilación sin errores ni advertencias; **180 pruebas aisladas aprobadas** |
| Runner Seguridad | Compila sin errores, 23 advertencias previas; **no se ejecutó** por el bloqueo anterior de Code Integrity |
| JavaScript errores | **9 pruebas aprobadas** del helper: JSON, HTML/redirect, 429, error técnico, timeout de escritura y textContent seguro |
| JavaScript formularios | **17 pruebas existentes aprobadas** de identificación, correo y teléfono |

Los conteos de advertencias cambian con la compilación incremental; no se hizo una limpieza transversal de proyectos/paquetes ajenos. No se declaran corregidas todas las advertencias.

De los 180 casos .NET, 52 son nuevos de manejo de errores y 128 son regresión existente. Se verificaron en memoria:

- Estados/contrato ProblemDetails y codigo/mensaje; distinción SQL funcional/técnico y colisión de números por origen.
- Excepciones genéricas/SQL simuladas/timeout sin detalles privados; validación por campo; texto privado y HTML descartados.
- Rutas locales/exteriores/recursivas, retorno a la página solicitada y JSON 503 de sesión sin HTML.
- GET Logout sin efecto, POST local sin API, CSRF anónimo tras falla de sesión y CSRF autenticado; rechazo de token ausente, alterado o sin cookie correspondiente. Las pruebas usan protección de datos efímera, no escriben un almacén permanente de claves.
- Transporte HTTP simulado: HTML no se interpreta como datos, un timeout no repite el POST.
- Conservación de campos y validaciones, limpieza de contraseña y valores intentados, 504 capturado por PageModel con incertidumbre y 401 sin ocultarse en redirect.
- Regresión de revalidación JWT/cookies, multirrol y formularios de administración/plataforma disponibles en el runner. La prueba de 503 comprueba código/status y ausencia de secreto en lugar de una frase literal con puntuación.

Estas pruebas usan los componentes de producto con SQL/HTTP/autenticación simulados o en memoria; no equivalen a navegar la Web real ni a probar SQL Server/SMTP. No se reintentaron ensamblados previamente bloqueados y no se crearon ejecutables para eludir políticas.

## Pruebas integrales/manuales pendientes

Sólo en entorno de desarrollo autorizado y con conexiones comprobadas, sin datos reales:

1. Navegar una URL inexistente y /Error/400, /401, /403, /404, /409, /429, /500, /503 y /504. Verificar status en Network, tarjeta móvil/escritorio, foco, hover, enlaces y ausencia del menú protegido. Estas páginas no provocan errores reales ni escriben SQL.
2. Con usuario empresarial y de plataforma, acceder a una página que no le corresponde; confirmar 403/pantalla y conservar las reglas actuales. No ampliar permisos para probar.
3. Sesión expirada/revocada: limpieza de cookie y redirección 302 al login con aviso; AJAX/API conserva 401. Falla técnica de Seguridad.API: 503 dedicado, cookie no utilizada para datos; recuperar el servicio y Reintentar debe volver a GET original también en plataforma.
4. Con Seguridad.API detenida, cierre POST local; comprobar CSRF de formulario real tanto tras falla como desde el layout, rechazo sin token y ausencia de llamadas a las API. Confirmar que GET Logout sólo pide confirmación.
5. Dependencias detenidas/timeout/respuesta inválida en un entorno sintético: 503/504 sin datos técnicos, sin reintentos de escritura y con advertencia de verificar estado. No provocar errores en servicios reales ni añadir endpoints artificiales.
6. Formularios reales de usuarios/plataforma y módulos de compañeros: validación, duplicados, estados, dependencias, límites, mensajes de éxito confirmados, conservación de datos y contraseña vacía. Comprobar que no aparezcan dos alertas redundantes.
7. Consumidores externos/JavaScript existentes: aceptar application/problem+json y codigo/mensaje; no mostrar JSON/HTML como texto ni confiar sólo en response.ok para un contrato que tenga resultado funcional propio.
8. Development y Production: errores inesperados sólo genéricos; logs con referencias sin tokens/password/URL privada. Ensayar respuesta parcialmente enviada con pruebas de integración aisladas, no con endpoints públicos permanentes.
9. Regresión integral de login, registro público, aprobación/roles, invitación/reset y auditoría de usuarios; superadministración propia/último habilitado; contabilidad/facturación/pagos/inventario sin alteración de negocio.

No se enviaron correos ni se tocaron bases reales o de prueba. No hay cambios SQL de esta entrega pendientes de publicar; los de entregas anteriores siguen requiriendo su aprobación y revisión independientes.

## Archivos nuevos y modificados de esta entrega

El listado siguiente se compara con el estado local al comenzar, no con HEAD: excluye cambios previos que se conservaron intactos. No se eliminaron archivos existentes.
| Estado | Archivo |
|---|---|
| Modificado | `ASEISA.API/Abstracciones/Abstracciones.csproj` |
| Modificado | `ASEISA.API/API/API.csproj` |
| Modificado | `ASEISA.API/API/Program.cs` |
| Modificado | `ASEISA.API/API/Seguridad/ErroresUsuariosMiddleware.cs` |
| Modificado | `ASEISA.API/API/Seguridad/RevalidacionJwtEvents.cs` |
| Modificado | `ASEISA.Web/Abstracciones/Abstracciones.csproj` |
| Nuevo | `ASEISA.Web/Web/Errores/AntiforgerySalidaFilter.cs` |
| Nuevo | `ASEISA.Web/Web/Errores/ErroresHttpHandler.cs` |
| Nuevo | `ASEISA.Web/Web/Errores/ErroresWebMiddleware.cs` |
| Nuevo | `ASEISA.Web/Web/Errores/ErrorPaginaVista.cs` |
| Nuevo | `ASEISA.Web/Web/Errores/EventosCookieErrores.cs` |
| Nuevo | `ASEISA.Web/Web/Errores/FiltroErroresPagina.cs` |
| Nuevo | `ASEISA.Web/Web/Errores/RenderizadorErrores.cs` |
| Modificado | `ASEISA.Web/Web/Pages/ActivosFijos/CalcularDepreciacion.cshtml.cs` |
| Modificado | `ASEISA.Web/Web/Pages/ActivosFijos/Listado.cshtml.cs` |
| Modificado | `ASEISA.Web/Web/Pages/ActivosFijos/RegistrarActivo.cshtml.cs` |
| Modificado | `ASEISA.Web/Web/Pages/Banco/AgregarCuentaBancaria.cshtml.cs` |
| Modificado | `ASEISA.Web/Web/Pages/Banco/Bancos.cshtml.cs` |
| Modificado | `ASEISA.Web/Web/Pages/Banco/Movimientos.cshtml.cs` |
| Modificado | `ASEISA.Web/Web/Pages/Banco/RegistrarPago.cshtml.cs` |
| Modificado | `ASEISA.Web/Web/Pages/CuentasPorCobrar/Listado.cshtml.cs` |
| Modificado | `ASEISA.Web/Web/Pages/CuentasPorPagar/CuentasPorPagar.cshtml.cs` |
| Nuevo | `ASEISA.Web/Web/Pages/Error.cshtml` |
| Nuevo | `ASEISA.Web/Web/Pages/Error.cshtml.cs` |
| Modificado | `ASEISA.Web/Web/Pages/Facturacion/Detalle.cshtml.cs` |
| Modificado | `ASEISA.Web/Web/Pages/Facturacion/Flujo.cshtml.cs` |
| Modificado | `ASEISA.Web/Web/Pages/Facturacion/Flujo/Detalle.cshtml.cs` |
| Modificado | `ASEISA.Web/Web/Pages/Facturacion/Listado.cshtml.cs` |
| Modificado | `ASEISA.Web/Web/Pages/Facturacion/Pagadas.cshtml.cs` |
| Modificado | `ASEISA.Web/Web/Pages/Facturacion/Pagadas/Detalle.cshtml.cs` |
| Modificado | `ASEISA.Web/Web/Pages/Facturacion/Reporte.cshtml.cs` |
| Modificado | `ASEISA.Web/Web/Pages/Facturacion/Reporte/Detalle.cshtml.cs` |
| Modificado | `ASEISA.Web/Web/Pages/Inventario/Listado.cshtml.cs` |
| Modificado | `ASEISA.Web/Web/Pages/Plataforma/PlataformaPageModel.cs` |
| Modificado | `ASEISA.Web/Web/Pages/Reportes/ReporteCuentasPorPagar.cshtml.cs` |
| Modificado | `ASEISA.Web/Web/Pages/Seguridad/AccesoDenegado.cshtml` |
| Modificado | `ASEISA.Web/Web/Pages/Seguridad/AccesoDenegado.cshtml.cs` |
| Modificado | `ASEISA.Web/Web/Pages/Seguridad/Logout.cshtml` |
| Modificado | `ASEISA.Web/Web/Pages/Seguridad/Logout.cshtml.cs` |
| Modificado | `ASEISA.Web/Web/Pages/Seguridad/Registro_aseisa.cshtml.cs` |
| Nuevo | `ASEISA.Web/Web/Pages/Seguridad/Reintentar.cshtml` |
| Nuevo | `ASEISA.Web/Web/Pages/Seguridad/Reintentar.cshtml.cs` |
| Modificado | `ASEISA.Web/Web/Pages/Seguridad/Restablecer_Contrasena.cshtml.cs` |
| Modificado | `ASEISA.Web/Web/Pages/Shared/_Layout.cshtml` |
| Nuevo | `ASEISA.Web/Web/Pages/Shared/_PantallaError.cshtml` |
| Modificado | `ASEISA.Web/Web/Pages/Usuarios/UsuariosPageModel.cs` |
| Modificado | `ASEISA.Web/Web/Pages/Ventas/ventas_canceladas.cshtml.cs` |
| Modificado | `ASEISA.Web/Web/Pages/Ventas/Ventas.cshtml.cs` |
| Modificado | `ASEISA.Web/Web/Program.cs` |
| Modificado | `ASEISA.Web/Web/Servicios/CuentaContableApiService.cs` |
| Modificado | `ASEISA.Web/Web/Servicios/DistribucionAnaliticaApiService.cs` |
| Modificado | `ASEISA.Web/Web/Servicios/FacturaApiService.cs` |
| Modificado | `ASEISA.Web/Web/Servicios/PlataformaApiService.cs` |
| Modificado | `ASEISA.Web/Web/Servicios/ProductoApiService.cs` |
| Modificado | `ASEISA.Web/Web/Servicios/UsuariosApiService.cs` |
| Modificado | `ASEISA.Web/Web/wwwroot/css/aseisa-erp.css` |
| Nuevo | `ASEISA.Web/Web/wwwroot/css/errores.css` |
| Nuevo | `ASEISA.Web/Web/wwwroot/js/aseisa-mensajes.js` |
| Nuevo | `Compartido/Errores/ErroresApi.cs` |
| Nuevo | `Compartido/Errores/ErroresSql.cs` |
| Nuevo | `Compartido/Errores/MensajesErrores.cs` |
| Nuevo | `MANEJO-ERRORES.md` |
| Modificado | `Seguridad/Seguridad.API/Abstracciones/Abstracciones.csproj` |
| Modificado | `Seguridad/Seguridad.API/API/API.csproj` |
| Modificado | `Seguridad/Seguridad.API/API/Program.cs` |
| Modificado | `Seguridad/Seguridad.API/API/Seguridad/ErroresUsuariosMiddleware.cs` |
| Modificado | `Seguridad/Seguridad.API/API/Seguridad/RevalidacionJwtEvents.cs` |
| Nuevo | `tests/RevalidacionIdentidad/aseisa-mensajes.cjs` |
| Modificado | `tests/RevalidacionIdentidad/ASEISA/RevalidacionIdentidad.ASEISA.csproj` |
| Modificado | `tests/RevalidacionIdentidad/Program.cs` |
| Nuevo | `tests/RevalidacionIdentidad/PruebasManejoErrores.cs` |
| Modificado | `tests/RevalidacionIdentidad/Seguridad/RevalidacionIdentidad.Seguridad.csproj` |


Verificado por comparación de huellas al inicio/final: no cambió ningún archivo SQL/SQLPROJ, appsettings/launchSettings, SES-008-ANALISIS.md ni DA/Flujo de negocio. No se eliminaron archivos previos.

## Corrección del flujo inicial de autenticación (29/11/2026)

Causa: RedirectToLogin renderizaba siempre 401, sustituyendo la navegación al formulario incluso sin cookie. Ahora EventosCookieErrores y las respuestas 401 del middleware/StatusCodePages usan NavegacionAutenticacion. No fue necesario cambiar Program.cs ni ErroresWebMiddleware: sus registros y orden conservan la revalidación antes de autorización y la interrupción 503 antes de ejecutar páginas protegidas.

| Situación | Navegación HTML | AJAX / JSON / ruta API / Bearer |
|---|---|---|
| Sin cookie | 302 al login con retorno local | 401 JSON |
| Cookie expirada, inválida o sesión revocada | Elimina cookie; 302 al login con aviso fijo | Elimina cookie; 401 JSON |
| Identidad vigente sin permiso | Pantalla 403 | 403 JSON |
| Falla técnica al verificar identidad | Pantalla 503, Reintentar/Cerrar sesión; conserva cookie sin autorizar | 503 JSON |

El aviso no acepta texto libre: sólo reconoce `aviso=sesion-finalizada`. El retorno se valida también después del login, excluyendo login, error, salida y reintento, además de rutas externas o sensibles. La página explícita `/Error/401` se conserva y no utiliza el redirect del renderizador. El título y los mensajes de login utilizan ustedeo.

Validación de esta corrección: Web compila con 0 errores (49 advertencias en la primera compilación; 9 en la recompilación incremental final, correspondientes a código preexistente); runner aislado compila sin errores ni advertencias. Se ejecutan 203 casos .NET sin SQL ni red: 180 de regresión y 23 nuevos sobre navegación, manejador nativo de cookies (incluida expiración real), eventos de redirección, eliminación local, administrador/superadministrador, respuestas JSON 401/403/503 y retornos sin ciclos. Las pruebas anteriores verifican revalidación con respuestas simuladas, revocación, indisponibilidad, roles y cierre local con antiforgery, incluso sin API. No se ejecutaron Web ni las API, SQL ni pruebas bloqueadas. Quedan pendientes navegación visual y los escenarios completos con API real disponible/indisponible y usuarios empresariales/plataforma en un entorno autorizado. No se declara validación integral.

Archivos de esta corrección: Web/Errores/{NavegacionAutenticacion (nuevo),EventosCookieErrores,ErrorPaginaVista,RenderizadorErrores,FiltroErroresPagina}.cs; Web/Servicios/SesionCookieEvents.cs; Web/Pages/Seguridad/Login.cshtml y Login.cshtml.cs; tests/RevalidacionIdentidad/{Program.cs,PruebasNavegacionLogin.cs (nuevo),ASEISA/RevalidacionIdentidad.ASEISA.csproj}; este documento. Ningún cambio SQL pendiente de esta corrección; sin cambios en bases, configuraciones, permisos o negocio, sin commit/push.

## Corrección del 404 posterior al login (29/11/2026)

### Causa comprobada antes de corregir

El POST de `/Seguridad/Login` creaba correctamente la cookie mediante SignInAsync. Después llamaba a `Usuario/ActualizarUltimoAcceso`, una ruta que no existe en los controladores actuales de ASEISA.API (queda una referencia antigua en la configuración, que no fue modificada). La excepción se capturaba en EjecutarSinBloquearLogin, pero ErroresHttpHandler ya había escrito `FalloDependenciaHttp=404` en la solicitud. FiltroErroresPagina sustituía posteriormente el LocalRedirectResult exitoso por StatusCodeResult(404). StatusCodePages renderizaba la pantalla en el mismo POST: no hubo un GET posterior ni una redirección a una ruta Razor inexistente. La cookie permanecía creada; de ahí que Ir al inicio funcionara.

Se reprodujo el 404 con el código anterior en una prueba que atraviesa formulario Razor real, antiforgery, handler, SignInAsync, filtro, ejecución del resultado y middleware. La aserción de PRG falló con HTTP 404. El registro de reproducción está fuera del repositorio, en los artefactos locales `login-404/reproduccion.log`.

### Corrección delimitada

- LoginModel elimina la llamada obsoleta y los dos métodos auxiliares vacíos/no bloqueantes que la ejecutaban. No se crea un endpoint ni se traslada una escritura a SQL; no se altera la auditoría del login de Seguridad.API. La operación auxiliar nunca llegaba a ejecutarse en el backend actual.
- Se conservan SignInAsync, vencimiento de cookie, generación de claims, todos los roles y revalidación posterior. El éxito empresarial devuelve 302 a `/` o al retorno local; plataforma devuelve 302 a `/Plataforma` (ruta convencional del PageModel `/Plataforma/Index`). El GET del login ya autenticado respeta también el ámbito.
- Un 401 devuelto por el POST de credenciales se presenta en el propio formulario con HTTP 401, sin reinterpretarlo como revocación de una sesión protegida ni redirigir al mismo login. El login marca exclusivamente su HttpRequestMessage mediante una opción interna de .NET (`CredencialesLogin`); no proviene del navegador. ErroresHttpHandler sólo exceptúa de la propagación global ese 401 esperado. No se omiten 403/404/5xx ni los 401 de operaciones protegidas. Las respuestas actuales HTTP 200 con ValidacionExitosa=false conservan su comportamiento anterior.
- Los errores técnicos del login tienen estado y mensaje técnicos genéricos (503/504/500), no el mensaje de credenciales incorrectas. No se muestran excepciones ni datos privados.
- RutasError excluye además `/Seguridad/AccesoDenegado` como retorno, conservando la exclusión de login, logout, reintento, errores y direcciones externas. Las páginas de destino continúan autorizándose y revalidándose antes de ejecutar su handler; no se otorgan permisos al seleccionar un retorno.
- Se revisaron Login.cshtml, OnGet/OnPost, eventos de cookie, middleware, filtro y Program.cs. El formulario ya hace POST a la misma ruta y mantiene la query de retorno; no requiere cambios HTML. No fue necesario modificar el orden de Program.cs, los eventos ni el filtro: no se deben ignorar globalmente los 404 para esconder esta regresión.

### Validación y límites

**Compilación:** ASEISA.Web y el proyecto de pruebas compilan con cero errores. Web mantiene 8 advertencias de nulabilidad preexistentes; el runner ahora enlaza también los modelos reales de login y presenta 5 advertencias preexistentes de esos archivos. No se recompilan API sin cambios ni SSDT.

**Pruebas aisladas:** se conservan y pasan los 203 casos anteriores, incluidos revalidación de identidad, roles, cookies, antiforgery y estados de error.

**Integración de componentes Web en memoria:** 71 comprobaciones nuevas; total **274 comprobaciones aprobadas**. El runner existente usa Razor SDK para compilar enlaces a las vistas y PageModels reales de Login, Index, plataforma, Error, Logout y Reintentar, sin copiar sus implementaciones. Ejecuta el pipeline de routing, cookie, revalidación, autorización, filtros, resultado MVC y presentación de errores en el mismo proceso, sin abrir puertos. Lee el formulario renderizado y su acción POST, obtiene el token antiforgery, envía el formulario, mantiene las cookies y sigue la redirección con un GET. Las API se sustituyen por un HttpMessageHandler ficticio; el layout empresarial no se incluye en este entorno de componentes.

Casos cubiertos: raíz anónima; éxito empresarial y de plataforma; credenciales incorrectas (contrato 200 anterior y HTTP 401); retorno protegido; sesión expirada real y revocada por respuesta de sesión 401; cierre de sesión y login posterior; indisponibilidad de sesión y reintento; fallo técnico de login y recuperación; retornos externos/recursivos/de error; autorización insuficiente 403; URL realmente inexistente 404; 404 real de la API de login; POST sin antiforgery rechazado antes de invocar la API. El transporte ficticio conserva el endpoint auxiliar con respuesta 404 para demostrar que el login corregido ya no lo solicita.

Comandos desde la raíz (el build de Web se ejecutó con OutDir temporal para conservar las salidas usadas por Visual Studio):

```text
dotnet build ASEISA.Web/Web/Web.csproj --no-restore
dotnet build tests/RevalidacionIdentidad/ASEISA/RevalidacionIdentidad.ASEISA.csproj --no-restore
dotnet run --project tests/RevalidacionIdentidad/ASEISA/RevalidacionIdentidad.ASEISA.csproj --no-build --no-restore
```

**Integración integral pendiente:** navegador y layout ERP con las dos API y SQL reales en un entorno autorizado, incluyendo cuenta empresarial, plataforma y caída/recuperación real del servicio. No se ejecutó Web.dll, no se intentaron ensamblados bloqueados ni se accedió a bases de datos. Las comprobaciones en memoria no certifican SQL, conectividad real, JWT emitidos realmente ni el comportamiento visual de un navegador.

### Archivos de esta corrección

- `ASEISA.Web/Web/Pages/Seguridad/Login.cshtml.cs`.
- `ASEISA.Web/Web/Errores/ErroresHttpHandler.cs`.
- `ASEISA.Web/Web/Errores/ErrorPaginaVista.cs`.
- `tests/RevalidacionIdentidad/ASEISA/RevalidacionIdentidad.ASEISA.csproj` (Razor SDK, enlaces a las vistas y clases reales; sin paquete nuevo).
- `tests/RevalidacionIdentidad/PruebasFlujoLogin.cs` (nuevo).
- `tests/RevalidacionIdentidad/Program.cs`.
- `MANEJO-ERRORES.md`.

Sin cambios en SQL, datos, permisos, configuración permanente, negocio, SES-008 o pantallas de error. Sin commit/push. Ningún SQL pendiente de publicar por esta corrección.

## Revisión integral de regresiones (29/11/2026)

### Alcance, evidencia y límites

Se revisaron los componentes transversales de Web y ambas API, la composición de autenticación/revalidación, IHttpClientFactory, el filtro de resultados API, el catálogo/lector de mensajes y las traducciones SQL. También los cambios anteriores de PageModels y servicios, comparados con HEAD y con los manifiestos locales de las entregas de errores. Se conserva el trabajo de los demás desarrolladores. Se inventariaron 56 PageModels (incluidas clases base), 16 grupos de carpetas/general; inventario local en los artefactos `regresiones/inventario-paginas.csv`.

**Evidencia manual recibida:** pantallas 500 de `/Ventas/Ventas` y `/CuentasPorCobrar/Listado`, referencias Web terminadas en `00000001` y `00000013`. Las pantallas por sí solas no identifican una excepción ni demuestran que proceda del manejo de errores.

**Salida de Visual Studio consultada sin ejecutar nuevas solicitudes:** en ASEISA.API se observaron un `Microsoft.Data.SqlClient.SqlException`, número **8144**, y un `InvalidOperationException` sin número SQL, ambos registrados por ErroresUsuariosMiddleware con estado 500 y sus propias referencias API. En Web se alcanzó a observar una respuesta 500 con HttpRequestException, compatible con propagación de un fallo de API. No se obtuvo el mensaje original completo ni una asociación retrospectiva inequívoca entre cada referencia Web y API. Durante la consulta se limpió accidentalmente el buffer de Salida de Web; se informó al usuario. No se borraron archivos ni datos y la salida de ASEISA.API se conservó. La falta de esa correlación se declara, no se sustituye por una causa supuesta.

**Límite SQL:** no se abrió una conexión ni se ejecutó ningún procedimiento. `ObtenerCuentasPorCobrar` escribe BITACORA incluso siendo una consulta: no se invocó. No se verificó la definición instalada de los procedimientos ni la configuración efectiva de los procesos iniciados por Visual Studio. No se atribuye un error a configuración de conexión o a un esquema desplegado concreto sin comprobarlo.

### Hallazgos y clasificación por módulo

En esta tabla, «estático» significa revisión del código, contratos y cambios; «simulado» usa los componentes reales de Web con respuestas de API ficticias; no equivale a validar SQL ni CRUD reales.

| Módulo | Error detectado | Causa raíz / hallazgo | Evidencia | Clasificación | Corrección aplicada | Resultado de pruebas | Pendientes |
|---|---|---|---|---|---|---|---|
| Autenticación | 401 inicial y 404 tras login de entregas anteriores | Challenge renderizaba 401 siempre; llamada obsoleta ActualizarUltimoAcceso sobrescribía el PRG con 404 | Reproducción anterior conservada; LoginModel, EventosCookieErrores, filtro y orden de Program revisados | Regresiones anteriores ya corregidas | Se conservan sus correcciones; no se reimplementan | Regresión GET/POST/antiforgery/cookie/PRG, expiración, revocación y recuperación 503 aprobada | Navegador/API reales después de reconstruir y reiniciar por el flujo autorizado |
| Ventas | 500 reportado | **Contrato DA/SQL desalineado:** CotizacionDA.ObtenerCotizaciones envía id_empresa, pagina, tamano_pagina, busqueda e id_estado_cotizacion; ObtenerCotizaciones.sql declara sólo los primeros tres. SQL 8144 es consistente con exceso de argumentos. Adicionalmente NombreCliente usa ToLower/Substring sin aceptar null/vacío y los SELECT usan nombres con guiones bajos sin configuración global de mapeo localizada | DA y procedimiento sin cambios respecto a HEAD; salida API con SqlException 8144; página real renderiza con JSON válido | Incompatibilidad preexistente DA/esquema de repositorio; sincronización instalada pendiente. No se afirma correlación histórica completa con la captura | Ninguna modificación en DA, SQL o vista de negocio | Listado Razor real simulado devuelve 200 y conserva datos/JWT; no se reprodujo un falso 500 con un contrato válido | Confirmar definición instalada de ObtenerCotizaciones y corregir el contrato con su responsable; revisar aliases y valores nulos antes de publicar |
| Facturación | 403 con Administrador | Web y API exigen Vendedor o Contador; Administrador solo no hereda esos roles | Authorize de Facturacion/Listado.cshtml.cs y FacturaController.cs, idéntico en HEAD; inventario SES-008 previo | Restricción previa legítima en el caso de Administrador sin otros roles | **No** se agregan permisos ni roles | Administrador solo recibe 403 antes de consultar API; Administrador+Contador llega al listado con 200 y JWT correcto | Comprobar roles efectivos del caso manual si se esperaba multirrol; cambios de matriz requieren decisión aparte |
| Cuentas por cobrar | 500 reportado | **Registro de dependencias ausente:** CuentasPorCobrarController exige ICuentaPorCobrarFlujo, pero Program.cs no registra ese servicio ni ICuentaPorCobrarDA. Impide activar el controlador. También existe incompatibilidad de nombres snake_case del SELECT frente a propiedades PascalCase, sin MatchNamesWithUnderscores localizado; el fallback empresarial 1 y la falta de Authorize son problemas previos | Constructor, Program actual y HEAD sin esos registros; salida API con InvalidOperationException compatible; DA/procedimiento revisados | Configuración de composición preexistente y defectos independientes; el mensaje original de la excepción queda pendiente | No se habilita el controlador ni se modifica autorización, mapeo o SQL | PageModel y vista reales con JSON válido devuelven 200; un 500 de API se conserva como 500, no listado vacío exitoso | Confirmar mensaje de activación; resolver DI, aliases y protección de empresa/actor de forma coordinada antes de habilitar. No invocar el procedimiento en producción para diagnosticar |
| Usuarios | Mensajes de negocio y autoadministración | El lector común perdía casing PascalCase y detalle por campo; quedó un «tu propia cuenta» en una conversión anterior al ustedeo | Contratos de UsuariosApiService/UsuariosPageModel; pruebas del lector y filtro | Regresión transversal de presentación | Lectura compatible; texto «su propia cuenta». Se conservan cuerpos 4xx y códigos como AUTOADMINISTRACION_NO_PERMITIDA | Regresión existente de formularios, múltiples roles y autoadministración; códigos PascalCase y validación por campo aprobados | CRUD, invitaciones y auditoría reales en entorno autorizado |
| Superadministración | Riesgo de interferencia con ámbito, confirmación y códigos de negocio | Servicios dependen de conservar cuerpo/código 4xx; no se deben lanzar globalmente todos los 4xx antes de interpretarlos | PlataformaApiService, Superadministradores, validación de ámbito y pruebas previas | Contratos conservados; no se localizó una nueva causa de los 500 reportados aquí | No se alteran confirmaciones, credenciales ni reglas de último superadministrador | Panel de plataforma real con API simulada, cookie y claims aprobados; pruebas anteriores de confirmación conservadas | Flujo completo de confirmación e invitación real, sin correos en esta revisión |
| Contactos | Riesgo de 403 presentado como 500 / pérdida de validaciones | Servicios antiguos expresan Forbidden con InvalidOperationException; páginas pueden capturarlo, pero el middleware debe conservar el estado original cuando llega sin manejar | ContactoApiService y patrón reproducido con TerminoPagoApiService; filtros revisados | Regresión de clasificación transversal comprobada | Middleware reconoce sólo un rechazo 403 registrado por el transporte y originado en Web.Servicios; no reclasifica excepciones locales arbitrarias | Servicio HTTP real simulado 403 antes daba 500 y ahora 403; un fallo local independiente conserva 500 | CRUD Contacto y sincronización CLIENTE/PROVEEDOR reales pendientes |
| Compras | Revisión preventiva | Backend parcial; no existe Razor Compras/Listado. No se debe convertir el 404 de una opción no implementada en éxito | Inventario y CompraController/DA revisados; traducciones explícitas ErroresSql | Funcionalidad previa parcial, no regresión de errores | Sin cambios de negocio o matriz | Contratos transversales de éxito, validación y errores comprobados; sin prueba CRUD del módulo | Pruebas propias de compras y concordancia SQL; no crear pantallas en esta tarea |
| Inventario | Revisión de listado, paginación y autorización | Cambio anterior sólo sustituye lectura de excepciones; JSON exitoso/paginado no debe ser modificado | Inventario/Listado y ProductoApiService comparados | Sin regresión funcional nueva confirmada por revisión estática | Lector común conserva validaciones | Respuesta JSON paginada preservada byte a byte por transporte; no se declara validado el inventario | Listado real y controles de costos/empresa pendientes; mantener roles actuales |
| Productos | Backend y catálogo compartido con Inventario | No se alteran datos ni reglas de producto; campo/code 400 debe conservar mensaje seguro | ProductoApiService y ProductoController revisados | Revisión estática, dependencias sin cambios | Lector de errores común | Conservación de 400/409/422 y contratos genéricos; sin ejecución de altas/bajas | Pruebas SQL y protección de campos sensibles preexistentes |
| Cuentas contables | Regresión de detalle de validación | El lector priorizaba detail/title genéricos frente a errors por campo | Diff de CuentaContableApiService y catálogo común | Regresión de presentación del lector | Prioriza errores de campo seguros, mantiene código conocido y respuesta original | Pruebas comunes de validación y cuerpos 4xx aprobadas; no CRUD real | Probar altas/edición/inactivación y dependencias en base aislada |
| Distribuciones analíticas | Mismo riesgo de validación | El lector anterior de este servicio tomaba el primer error por campo; el común lo perdía | Diff de DistribucionAnaliticaApiService | Regresión transversal de presentación | Restaurada prioridad de errors | Prueba de ProblemDetails con errors + detail aprobada | Reglas de porcentajes, dependencias y concurrencia reales pendientes |
| Cuentas por pagar | Revisión de consulta y contratos | PageModel cambió new HttpClient por factory; parámetros/aliases revisados en ObtenerCuentasPorPagar; no se ejecuta consulta | Diff de PageModel, CuentasPorPagarDA y SQL | Sin regresión nueva confirmada por revisión estática | Sin cambios de negocio | Transporte genérico de éxito/error comprobado; sin listado real del módulo | Comparar esquema instalado y lista con datos sintéticos |
| Bancos | Revisión de cuentas, movimientos y pagos | Los cambios previos centralizan cliente y mensajes; no cambian cálculos ni rutas. Hay endpoints con controles manuales, no se agrega una política nueva | Cuatro PageModels, servicios/controlador y diff revisados | Revisión estática; riesgos de autorización previos documentados en SES-008 | Sin cambios de negocio | Pruebas compartidas de cuerpos, errores y PRG; sin registrar pagos | Operaciones financieras y aislamiento real pendientes |
| Activos fijos | Revisión de registro, historial y depreciación | Cambios previos sólo en cliente/mensaje. Controlador sin Authorize es una deuda previa, no motivo para ampliar esta tarea | Tres PageModels y ActivoFijoController revisados | Revisión estática, defecto previo de protección | Sin cambios de negocio o permisos | Pruebas comunes, sin depreciación ni registro ejecutados | Validación específica de seguridad y contabilidad con responsable |
| Métodos y términos de pago | 403 convertido en 500 bajo propagación de excepción | TerminoPagoApiService.ValidarRespuesta arroja InvalidOperationException para Forbidden; middleware anterior la clasificaba 500 pese al 403 registrado | Prueba integrada `/PruebaTerminos` con servicio real y transporte ficticio: falló con 500 antes, pasa con 403 después | Regresión comprobada de presentación/clasificación | Corrección delimitada del middleware, sin cambiar el servicio de negocio ni consumir su cuerpo 4xx | Prueba de integración aprobada; catálogo vacío exitoso sigue siendo [] | Probar las páginas y CRUD completos con API/SQL reales |
| Reportes | Revisión de consulta y descargas | Los éxitos y archivos no deben ser convertidos a ProblemDetails; la consulta a reporte CxP sigue su propia regla empresarial | Reportes/PageModel, ReportesDA y filtros revisados | Sin regresión nueva confirmada por revisión estática | Sin cambios de cálculos ni SQL | PDF/binario/texto/JSON se conservan; FileContentResult conserva instancia y nombre de descarga | PDF/XML reales, encabezados/nombre y filtros de empresa pendientes |

### Correcciones transversales realizadas

1. **403 del servicio antiguo:** ErroresWebMiddleware conserva Forbidden sólo si existe un 403 registrado por ErroresHttpHandler y el InvalidOperationException se originó en `Web.Servicios`. Un error local independiente con un 403 antiguo en Items conserva 500 y se registra; no se esconde. No se cambian roles ni se transforma un rechazo en éxito.
2. **Validaciones y compatibilidad:** MensajesErrores.Leer prioriza los errores de campo seguros, tolera camelCase/PascalCase y sigue saneando información técnica. FiltroErroresApi serializa los objetos de error con las mismas convenciones Web que la respuesta MVC para interpretar Codigo/Mensaje correctamente. No se modifica el payload exitoso ni los contratos de negocio.
3. **Redirección inesperada de una API:** con AllowAutoRedirect=false, una respuesta 3xx no puede pasar como un listado vacío 200. El handler la trata como indisponibilidad de contrato 503, sin seguir Location ni repetir el envío. Se preservan los cuerpos 400/401/403/404/409/422 para los consumidores; los 5xx siguen interrumpiendo la operación. El 401 esperado del login conserva su excepción delimitada y el 401 de revalidación sigue llegando a SesionCookieEvents para revocar la cookie.
4. **Diagnóstico seguro:** los logs HTTP enlazan explícitamente referencia API y referencia Web. Web/API registran una ubicación limitada (tipo/método y número de línea, hasta cuatro frames de aplicación), sin rutas completas, Message, SQL, parámetros, body, credenciales ni tokens. No se envía esa ubicación en ProblemDetails ni HTML. No se crean archivos de log persistentes ni infraestructura adicional.
5. **Ustedeo:** corrección del texto de autoadministración a «su propia cuenta».

### Resultados de validación

| Comprobación | Resultado | Alcance real |
|---|---|---|
| Build ASEISA.Web | 0 errores, 48 advertencias | Incluye Razor y modelos; advertencias previas de nulabilidad |
| Build ASEISA.API | 0 errores, 83 advertencias | Sin compilar/publicar BD; advertencias previas |
| Build Seguridad.API | 0 errores, 44 advertencias | Incluye NU1902 previo de Microsoft.AspNetCore.WebUtilities 2.3.10; no se cambia paquete en esta revisión |
| Runner ASEISA | 0 errores, 16 advertencias de fuentes enlazadas | No carga Web.dll ni los ensamblados de las API bloqueados anteriormente |
| Pruebas .NET aisladas | **218 aprobadas** | Revalidación, cookies, modelos, antiforgery, traductores, contratos y transporte |
| Integración de componentes Web en memoria | **81 comprobaciones aprobadas** | Total .NET **299**. Razor y PageModels reales de login, Index, plataforma, Ventas, Cuentas por cobrar y Facturación; servicios HTTP reales con dependencias remotas simuladas; routing/autorización/cookie/middleware/filtros reales |
| JavaScript mensajes | **9 aprobadas** | Sin fetch ni servidor |
| JavaScript campos | **17 aprobadas** | Regresión de formularios, sin servidor |
| Pruebas manuales | Capturas del usuario y lectura de Output existentes | No se ejecutaron operaciones adicionales en las aplicaciones ni se modificaron datos |
| Integración con API/SQL reales | **Pendiente** | No se declara un módulo funcional por compilar o por responder correctamente un doble de prueba |

Las pruebas de transporte comprueban instancia, bytes y tipo de contenido JSON paginado/PDF/binario/texto; conservación de errores de negocio 4xx y rechazo de redirección inesperada; el filtro API conserva archivos exitosos. Las pruebas de integración comprueban JWT idéntico al entregado por el doble de Seguridad.API, empresa/usuario esperados en rutas, Administrador frente a Administrador+Contador, 403 legítimo, 500 legítimo, expiración/revocación/cierre/recuperación 503 y ausencia de falsas pantallas 404 en login. No prueban todos los CRUD de los módulos inventariados.

Comandos adicionales a los de la sección anterior:

```text
dotnet build ASEISA.API/API/API.csproj --no-restore
dotnet build Seguridad/Seguridad.API/API/API.csproj --no-restore
node tests/RevalidacionIdentidad/aseisa-mensajes.cjs
node tests/RevalidacionIdentidad/registro-campos.cjs
```

Los tres builds utilizaron OutDir temporal separado (`regresiones/bin/web`, `aseisa`, `seguridad`) para conservar las salidas usadas por Visual Studio. Los logs de compilación, reproducción del falso 500 y pruebas están fuera del repositorio en los artefactos locales `regresiones`. No se recompiló SSDT ni se reintentaron ejecuciones bloqueadas por Smart App Control.

### Pendientes concretos para cerrar los errores manuales

- **Ventas:** confirmar, sólo en un entorno autorizado, los parámetros de la definición instalada de dbo.ObtenerCotizaciones. Acordar con el responsable la sincronización DA/SQL de busqueda e id_estado_cotizacion y revisar aliases; no eliminar filtros ni agregar columnas para silenciar 8144. Si se desea correlación inequívoca del caso manual, conservar el par de referencias Web/API de una nueva captura de diagnóstico autorizada.
- **Cuentas por cobrar:** revisar con su responsable los registros ICuentaPorCobrarFlujo/CuentaPorCobrarFlujo e ICuentaPorCobrarDA/CuentaPorCobrarDA y resolver conjuntamente protección de empresa/actor y aliases. Habilitar DI sin revisar el endpoint actualmente sin Authorize ampliaría una exposición previa. No se lo habilita como arreglo del manejo de errores.
- **Facturación:** si la cuenta manual sólo tiene Administrador, el 403 corresponde al contrato vigente. Si tiene Contador/Vendedor además, recopilar roles vigentes/ref de revalidación para confirmar que se están reconstruyendo como corresponde. No modificar matriz en esta etapa.
- Para todos los módulos: pruebas con datos sintéticos y esquema sincronizado, contratos de errores de validación, descargas reales, rollback/concurrencia y auditoría, bajo permisos explícitos para el entorno. Las simulaciones no certifican persistencia ni el despliegue.

### Archivos modificados en esta revisión

- `ASEISA.Web/Web/Errores/ErroresHttpHandler.cs`.
- `ASEISA.Web/Web/Errores/ErroresWebMiddleware.cs`.
- `ASEISA.Web/Web/Pages/Usuarios/UsuariosPageModel.cs` (sólo ustedeo).
- `Compartido/Errores/ErroresApi.cs`.
- `Compartido/Errores/MensajesErrores.cs`.
- `tests/RevalidacionIdentidad/ASEISA/RevalidacionIdentidad.ASEISA.csproj` (enlaces a fuentes y vistas existentes).
- `tests/RevalidacionIdentidad/PruebasFlujoLogin.cs`.
- `tests/RevalidacionIdentidad/PruebasManejoErrores.cs`.
- `MANEJO-ERRORES.md`.

No se modifican DA, procedimientos, modelos/contratos públicos, controladores de negocio, permisos, configuraciones permanentes ni políticas de Windows. No se ejecutan SQL, migraciones, correos ni escrituras contra ninguna base. Sin commit/push. Ningún cambio SQL nuevo pendiente de publicar por esta revisión. Se conserva SES-008 como análisis, sin implementación.

## Corrección autorizada de Ventas, Cuentas por cobrar y Registrar Pago

Esta sección actualiza los pendientes de la revisión anterior: el usuario autorizó ahora corregir también sus causas funcionales. No se modificó ni publicó ninguna base de datos.

### Causas corregidas localmente

| Flujo | Causa | Corrección | Validación / límite |
|---|---|---|---|
| Ventas | CotizacionDA enviaba cinco parámetros y ObtenerCotizaciones declaraba tres; aliases no coincidían con el DTO. La consulta asociaba además el estado al catálogo ESTADO aunque la FK de COTIZACION apunta a ESTADO_COTIZACION | El procedimiento acepta busqueda e id_estado_cotizacion opcionales; total y página aplican los mismos filtros y relaciones. Se corrigen aliases, catálogo de estados y orden determinista. DA declara explícitamente StoredProcedure. La vista tolera NombreCliente ausente/vacío | Build de API/Web aprobado; sintaxis TSql160 correcta y parámetros revisados contra DA. Sigue pendiente ejecutar la consulta instalada y probar filtros/paginación con SQL |
| Cuentas por cobrar | Faltaban las dependencias del controlador y los aliases SQL no mapeaban correctamente los IDs, nombres, importes y fechas | Se registran DA/Flujo en Program.cs. SQL usa las propiedades del modelo y filtra tanto la empresa del cliente como la de la venta. Se elimina en Web el fallback silencioso a empresa 1; la búsqueda acepta datos opcionales sin NullReferenceException | Controlador y flujo reales activados por DI con DA ficticia; siete casos de identidad, empresa, actor y ruta aprobados. No se probó Dapper contra una base |
| Registrar Pago (abrir formulario) | CargarCatalogos consulta el mismo endpoint de Cuentas por cobrar: la dependencia ausente propagaba un 500 también en Bancos. Sin los aliases, el selector recibía IDs cero/datos incompletos | Comparte la corrección de CxC, sin crear otro endpoint ni ocultar el fallo. Se rechaza un contexto empresarial no válido y se elimina el fallback a empresa 1 | GET Razor real con ambos catálogos, POST simulado y GET del listado bancario aprobados |
| Registrar Pago (enviar) | El formulario debía respetar también los errores de conversión/validación de ModelState | Se verifica ModelState antes de enviar; se conservan los mensajes y catálogos ante rechazo, así como el PRG de éxito | Pago válido produce una sola llamada ficticia y 302 al listado; monto negativo no llama a API; exceso de saldo conserva 400 dentro del formulario. No se ejecutaron pagos ni modificaciones de saldos reales |

### Protección al habilitar Cuentas por cobrar

Se conserva la ruta `api/CuentasPorCobrar/empresa/{idEmpresa}/usuario/{idUsuario}` y el contrato de respuesta. El controlador exige autenticación, por lo que participa en la revalidación JWT existente. Comprueba los claims vigentes NameIdentifier y Empresa; si no existe contexto empresarial responde 401. Otra empresa u otro actor en la ruta responde 403 **sin invocar el flujo ni registrar auditoría**. El flujo sólo recibe los valores autenticados coincidentes. No se agregan roles ni se redefine la matriz SES-008; Superadministrador continúa separado del ámbito empresarial. La comprobación no se limita a ocultar botones.

No se cambia la lógica de actualización de saldos, estados contables ni transacción de RegistrarPagoCliente. La asignación histórica de estado del pago/cuentas bancarias se conserva; su correspondencia con los catálogos instalados debe verificarse al probar SQL. No se altera la restricción legítima de Facturación a Vendedor/Contador.

### Archivos modificados

- `ASEISA.API/API/Program.cs`.
- `ASEISA.API/API/Controllers/CuentasPorCobrarController.cs`.
- `ASEISA.API/DA/CotizacionDA.cs`.
- `ASEISA.API/BD/dbo/Stored Procedures/ObtenerCotizaciones.sql`.
- `ASEISA.API/BD/dbo/Stored Procedures/ObtenerCuentasPorCobrar.sql`.
- `ASEISA.Web/Web/Pages/Ventas/Ventas.cshtml`.
- `ASEISA.Web/Web/Pages/CuentasPorCobrar/Listado.cshtml.cs`.
- `ASEISA.Web/Web/Pages/Banco/RegistrarPago.cshtml.cs`.
- `tests/RevalidacionIdentidad/ASEISA/RevalidacionIdentidad.ASEISA.csproj`.
- `tests/RevalidacionIdentidad/Program.cs`.
- `tests/RevalidacionIdentidad/PruebasFlujoLogin.cs`.
- `tests/RevalidacionIdentidad/PruebasCuentasPorCobrar.cs` (nuevo).
- `MANEJO-ERRORES.md`.

### Validaciones de esta corrección

- **ASEISA.Web:** build sin errores; 48 advertencias previas.
- **ASEISA.API:** build sin errores; 81 advertencias.
- **Seguridad.API:** build sin errores; 58 advertencias (incluye advertencias previas de paquetes); no cambios funcionales en esta API.
- **Runner:** build sin errores; 24 advertencias de fuentes enlazadas. **312 comprobaciones aprobadas:** 225 aisladas (incluyen siete nuevas de controlador/DI) y 87 de integración Web en memoria (seis nuevas del flujo real de Bancos/Ventas). No se abrieron puertos ni conexiones SQL.
- **SQL:** ambos archivos parseados sin errores por Microsoft.SqlServer.TransactSql.ScriptDom, TSql160Parser; cinco parámetros de Cotizaciones y dos de CxC coinciden con DA. Esto es validación sintáctica y revisión de contrato, **no** compilación SSDT, ejecución del procedimiento ni validación integral del esquema.
- Los dos procedimientos siguen incluidos en el proyecto SQL autoritativo. No se duplican definiciones en Seguridad.API.
- Se conservan pruebas de 401/403/404/500/503 legítimos, sesión/cookies/revalidación, PRG, campos inválidos, JWT y separación empresarial. No se convierten fallos técnicos en respuestas exitosas.

### Aplicación pendiente y pruebas con SQL

Los cambios son locales. **Ventas seguirá pudiendo fallar con 8144 mientras la base conserve el procedimiento de tres parámetros. El formulario de pagos necesita los aliases corregidos de Cuentas por cobrar para recibir IDs utilizables.** Reiniciar sólo Web no actualiza procedimientos ni carga las nuevas dependencias en ASEISA.API.

Orden recomendado, sujeto al proceso de despliegue autorizado:

1. Compilar el proyecto SQL autoritativo con una plataforma compatible con la instancia en el entorno aprobado; revisar la comparación de esquemas. En esta tarea no se ejecutó SSDT ni se generó/publicó un DACPAC.
2. Revisar y aplicar **únicamente** las nuevas definiciones de `dbo.ObtenerCotizaciones` y `dbo.ObtenerCuentasPorCobrar` en la base de pruebas autorizada. Los nuevos parámetros son opcionales, para conservar llamadas anteriores de tres parámetros. No publicar todos los cambios que una comparación pudiera proponer sin revisión.
3. Reiniciar las compilaciones actuales de ASEISA.API y ASEISA.Web mediante Visual Studio para cargar la composición DI y los PageModels corregidos.
4. Con datos ficticios: comprobar filtros por número/cliente/estado, total y paginación, catálogo correcto de estados, filas sin nombres opcionales y aislamiento entre dos empresas.
5. Comprobar CxC con importe/fechas/IDs reales y actor de bitácora; rechazo de actor/empresa falsificados antes de SQL.
6. Abrir Registrar Pago; verificar opciones con IDs positivos, cuentas activas, importe válido/excesivo, saldo de factura y banco, movimiento y auditoría, transacción/rollback y concurrencia. Esas escrituras sólo deben probarse en una base sintética autorizada.

No se modificaron `ASEISA_BD`, `Aseisa_Pruebas` ni otras bases; no se invocaron procedimientos de negocio ni se enviaron correos. Sin configuraciones permanentes, políticas de Windows, commit o push. Hay **dos procedimientos SQL pendientes de publicar**; no se declara que los flujos estén validados integralmente en la instalación actual.
## Cotizaciones de venta: estado inicial y error de guardado

Se verificó mediante SELECT en JACP-DESKTOP130 / ASEISA_BD (ID 5) que COT-20261201-2031 no existe y que ESTADO_COTIZACION tiene cero filas. La FK FK_COTIZACION_ESTADO_COTIZACION está habilitada y es confiable. RegistrarCotizacion instalado coincide con la fuente y sus 14 parámetros coinciden con Dapper; el JSON PascalCase del detalle coincide con sus rutas OPENJSON. No se modificó el procedimiento ni se publicó SQL.

Bloqueo confirmado: Web enviaba IdEstado=1, aunque no existía ese estado. El registro no puede satisfacer la FK en esa condición. Además, el PageModel tomaba un ProblemDetails JSON como texto de MensajeError; el saneamiento de contenido técnico y el filtro de páginas lo sustituían por un aviso genérico de servicio. No se encontraron trazas persistidas de la solicitud manual original entre los logs disponibles: no se atribuye un código HTTP original observado ni un primer fallo de transporte que no fue capturado. La incompatibilidad del catálogo y el enmascaramiento se comprobaron con consultas y reproducción aislada del flujo Razor.

Correcciones: el alta resuelve exclusivamente el estado inicial Cotización por nombre en DA, rechazando catálogo ausente/duplicado antes de ejecutar el procedimiento. El alta no valida ni confía en el estado enviado por el navegador; la edición conserva su validación anterior. Se añadió el requisito explícito de autenticación al endpoint de alta y al formulario, sin cambiar rutas ni conceder roles adicionales. La empresa Web se obtiene del claim Empresa vigente, sin fallback a la empresa 1.

La falta del catálogo devuelve 503 con el código controlado CATALOGO_COTIZACION_NO_CONFIGURADO. El catálogo central, handler HTTP y filtro de páginas conservan solo ese código/mensaje de la lista permitida; no se propaga texto SQL. Otros 5xx mantienen sus códigos y mensajes técnicos saneados. Crear usa IHttpClientFactory, no repite POST y conserva encabezado y líneas/precios/tarifas para reconstruir el formulario, sin reemplazarlos por precios actuales del catálogo.

Validación actual: API, Web y Seguridad compilan sin errores en salidas temporales, con advertencias existentes. Suite ASEISA 413/413 y Seguridad 121/121, sin SQL ni red. JavaScript 62/62. Los casos nuevos usan el formulario Razor real y transporte API simulado: alta de 33900, contexto/estado/total manipulados ignorados, catálogo ausente 503 con causa específica y datos conservados, fallo técnico 500 sin detalles internos y PRG exitoso. No se ejecutó un registro real para comprobar persistencia.

Pendiente de autorización: scripts/Cotizaciones-EstadoInicial.sql incorpora únicamente Cotización de forma transaccional e idempotente, con guardas de instancia/base/ID y comprobación de duplicados. No fue ejecutado. No hay cambios estructurales SQL que publicar para esta corrección. Hasta incorporar ese dato, el guardado real seguirá bloqueado con el mensaje específico. Los demás estados del ciclo de Ventas también están ausentes y requieren revisión de su inicialización antes de probar transiciones posteriores; no se inventaron ni insertaron en esta intervención.

Archivos: ASEISA.API/DA/CotizacionDA.cs; ASEISA.API/Flujo/CotizacionFlujo.cs; ASEISA.API/API/Controllers/CotizacionController.cs; ASEISA.API/Abstracciones/Modelos/CatalogoCotizacionException.cs; ASEISA.Web/Web/Pages/Ventas/Crear.cshtml y su PageModel; ASEISA.Web/Web/Errores/ErroresHttpHandler.cs y FiltroErroresPagina.cs; Compartido/Errores/MensajesErrores.cs; tests/RevalidacionIdentidad/PruebasFlujoLogin.cs y ASEISA/RevalidacionIdentidad.ASEISA.csproj; el script preparado y este documento. Logs de compilación/pruebas: carpeta temporal ASEISA-Cotizacion. No hubo escrituras en ASEISA_BD, ventas manuales, commit ni push.

## Cotizaciones: importes y listado (2026-12-01)

Se reprodujo el envío numérico HTML 15000.00/13.00 bajo es-CR mediante el formulario Razor real. La conversión decimal fallaba y el PageModel ignoraba ModelState, permitiendo enviar precio cero e impuesto nulo. Crear y Editar ahora enlazan los números con cultura invariante sin separadores de agrupación, verifican ModelState, conservan los datos y rechazan formatos inválidos antes de llamar a la API. Los mensajes indican el formato esperado.

Compartido/Ventas/ImportesCotizacion.cs recalcula encabezados y líneas en Web y, obligatoriamente, en Flujo de API. Valida cantidad, escala decimal, rangos y desbordamientos, ignorando los totales enviados. Redondea por línea a dos decimales, AwayFromZero, con descuento antes de IVA; este criterio queda explícito para los casos de medio centavo. No altera precios del catálogo ni costos históricos. Se conserva precio cero explícito e impuesto exento, sin aceptar errores de conversión como ceros válidos.

El listado excluía todos los registros porque NOT IN recibía NULL al faltar Cancelada/Rechazada. ObtenerCotizaciones.sql ahora trata esos catálogos ausentes explícitamente, conservando empresa, filtros y paginación. La consulta equivalente de solo lectura pasó de cero visibles a uno. La cotización 2 continúa sin modificar, con importes cero: no debe utilizarse como operación válida para las pruebas contables.

Scripts preparados, NO ejecutados: scripts/Ventas-CompletarCatalogos.sql (transaccional e idempotente; actualmente faltan cinco estados de cotización y Emitida en ESTADO), y scripts/Ventas-ActualizarListado.sql (ALTER exclusivo del procedimiento de listado, con guardas de instancia/base/ID). PostDeployment incorpora los mismos estados para instalaciones futuras. No se requiere cambiar tablas ni publicar todo el DACPAC para esta corrección.

Validación: ASEISA 430/430, Seguridad 121/121 y JavaScript 62/62. Incluye creación y edición Razor bajo es-CR, importes 33900, formato inválido y coma decimal rechazados sin invocar guardado, estado inicial de edición distinto de 1 y cálculo autoritativo con importes manipulados. Transportes HTTP simulados; no acredita persistencia SQL real. API, Web y Seguridad compilan sin errores; persisten advertencias previas. SSDT genera DACPAC Sql160 sin errores en salida temporal ASEISA-Ventas-Importes. No se publicaron objetos ni se modificaron registros, conexiones permanentes, commit o push.

## Cancelación al informar errores y fechas de referencia de reportes

La excepción SqlDateTime overflow al editar la referencia CxC se abordó en la entrada Web, validación de Flujo y tipado DATE de Dapper; véase MODULO-REPORTES.md, sección «Corrección de referencia de vencimiento CxC/CxP».

RespuestaErrorApi.Escribir ahora comprueba RequestAborted antes de escribir y captura OperationCanceledException durante WriteAsJsonAsync únicamente cuando la solicitud realmente fue cancelada. El registro SolicitudRechazada de la excepción original sigue ocurriendo antes de escribir; no se ocultan cancelaciones independientes ni errores reales. Se mantienen ProblemDetails, código, referencia, cabeceras y saneamiento. El catch exterior de InvokeAsync no podía capturar una nueva excepción lanzada dentro de su propio bloque catch; la protección se coloca en el punto de escritura compartido por ambas API.

El estado 499 observado es compatible con abandono del cliente, no una nueva validación SQL. No se fuerza ni sustituye ningún error por 499. Pruebas con contextos/streams sintéticos verifican cancelación previa y durante escritura, conservación del registro original, respuesta 500 sin desconexión y propagación de cancelación ajena. La interacción navegador/API/SQL real sigue pendiente de la repetición manual descrita en MODULO-REPORTES.md.

Validación final de la corrección: suite general 6961 comprobaciones aprobadas en 26 suites, incluyendo pruebas específicas de cancelaciones en FechasReportes; Rebuild de ambas API y Web sin errores (con advertencias existentes). Resultados y limitaciones desglosados en MODULO-REPORTES.md. No se ejecutaron integraciones con SQL real.
