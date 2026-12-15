# Configuración General: navegación simplificada — 2026-12-14

## Cambios autorizados

Se retiraron del centro los seis accesos contables duplicados: Impuestos, Diarios, Períodos, Parámetros contables, Cuentas y Distribuciones. Todos permanecen en Contabilidad, con sus páginas, endpoints, permisos y reglas de negocio intactos. El centro conserva únicamente Términos de pago y Métodos de pago, ambos con el permiso Administrador que tenían antes. Se agruparon como Catálogos comerciales, con dos tarjetas responsivas equilibradas.

Se retiró la tarjeta informativa Datos de la empresa/Ámbito de plataforma: no tenía enlace ni acción y no era una función editable del centro. La gestión de empresa continúa en Superadministración sin modificación. Se eliminaron su marcador visual y las categorías que quedaban innecesarias; no hay separadores o grupos vacíos.

## Roles y compatibilidad de navegación

| Identidad | Centro simplificado | Funciones conservadas |
|---|---|---|
| Administrador | Dos tarjetas, menú visible | Catálogos de pago y todos sus accesos contables previos |
| Contador | Menú de configuración sin destinos desaparece; un marcador directo al centro redirige a Contabilidad | Impuestos/diarios/períodos/cuentas/distribuciones y parámetros, según permisos existentes |
| Auxiliar | Mismo retorno seguro a Contabilidad | Consulta contable; no se le conceden parámetros ni acciones administrativas |
| Administrador combinado con otros roles | Unión de permisos; conserva ambas tarjetas | No se pierde acceso por poseer además un rol de consulta |
| Contador combinado con Vendedor o Auxiliar | Acceso contable y parámetros conservados por unión de permisos | Sin elevación al catálogo de pagos |
| Comprador, Vendedor o Cliente sin rol adicional autorizado | Centro sigue bloqueado | No se amplían permisos empresariales |
| Superadministrador | Continúa redirigido a plataforma | Separación de ámbitos preservada |

CentroConfiguracion.Para sigue usando Any(usuario.IsInRole), y no se cambió PermisosSistema ni la autorización de las páginas de destino. Las rutas anteriores existen; el retorno de Contador/Auxiliar evita una página vacía o un 403 nuevo para esos marcadores. Es una reorganización del acceso, no la eliminación de funcionalidades.

## Archivos de esta reorganización

- ASEISA.Web/Web/Modelos/CentroConfiguracion.cs: lista de dos accesos y categoría común; sin cambios de roles de los catálogos conservados.
- ASEISA.Web/Web/Pages/Configuracion/Index.cshtml: texto preciso, dos columnas adaptables y retirada del marcador informativo sin acción.
- ASEISA.Web/Web/Pages/Configuracion/Index.cshtml.cs: redirección de marcadores previos de Contador/Auxiliar al módulo contable; autenticación y plataforma intactas.
- tests/ReportesVentas/Web/Program.cs: pruebas reales de Razor/navegación, registro de servicio simulado de cuentas y adaptación de las comprobaciones antiguas a la ubicación autorizada. No se retiró la comprobación de permisos: ahora verifica el destino real en Contabilidad.
- CONFIGURACION-GENERAL-ANALISIS.md, este informe y MODULO-CONTABILIDAD.md: documentación del estado vigente y mejoras futuras.

Las correcciones anteriores de inhabilitación siguen en los archivos descritos en CONTABILIDAD-INHABILITACION-REVISION.md, sin revertirse ni ampliarse a reglas contables nuevas.

## Pruebas y límites

El ejecutor Razor verifica Administrador, Contador, Auxiliar, Comprador, Vendedor, Cliente, Superadministrador y combinaciones Administrador|Vendedor, Administrador|Auxiliar, Vendedor|Contador y Contador|Auxiliar. Comprueba dos tarjetas, destinos de pago, ausencia de marcadores, acceso a los cinco mantenimientos contables de consulta y parámetros según el rol, redirecciones y ausencia de un grupo vacío de configuración en el menú.

Se ejecuta también la suite general con las regresiones de inhabilitación: el submit usa los valores realmente renderizados por Razor y mantiene antiforgery, validación y conflictos; la prueba JavaScript conserva confirmación y prevención de doble envío. En este encargo NO se ejecuta el integrador con escrituras de LocalDB ni se modifican bases de datos. Las 28 pruebas HTTP/SQL de la corrección anterior constan como evidencia previa, no como ejecución nueva.

No se accedió a Azure ni se hicieron clics de navegador allí. La revisión de presentación se basa en el HTML real de Razor, las clases de diseño existentes y la ausencia de elementos innecesarios; queda la comprobación visual manual posterior en la aplicación publicada.

## Publicación conjunta posterior

Para aplicar conjuntamente inhabilitación y navegación: ASEISA.Web por formularios, handlers y centro; ASEISA.API por los códigos funcionales específicos de las restricciones de cuentas raíz/principal. Si la API corregida ya se publicó y verificó, esta reorganización por sí sola sólo requiere publicar Web. Seguridad.API no tiene cambio funcional que requiera republicación para esta tarea. No hay objetos SQL ni datos que sincronizar.

No se generaron nuevos ZIP ni se publicó automáticamente. Mantener las variables existentes y la excepción temporal de runtime .NET 10.0.15 ya documentada. Conservar los paquetes anteriores antes de una futura actualización autorizada.

## Mejoras futuras, no implementadas

Modo claro/oscuro/sistema, tamaño de letra, densidad visual o persistencia de preferencias siguen como propuestas en CONFIGURACION-GENERAL-ANALISIS.md. No se añadieron controles de tema, localStorage, API de preferencias, estilos de tema ni cambios a gráficos/layouts por esa causa.

Sin commit, push, despliegue ni modificación de bases de datos. Se preservan cálculos financieros, Costo de Ventas, MonedaEmpresa y exportaciones previas.

Validación final: 35 suites aprobadas, 7.649 comprobaciones, cero fallos. Incluyen 384 comprobaciones Razor de Reportes/Web, 551 de revalidación ASEISA y 10 JavaScript de modales contables. Compilaciones Release de Web y API aprobadas. Las integraciones SQL con escrituras no se ejecutaron en esta fase por la restricción de no modificar bases de datos.

## Cierre manual confirmado en Azure — 2026-12-14

El usuario confirmó después de publicar API y Web: Configuración General muestra únicamente Términos y Métodos de pago; Contabilidad conserva sus funcionalidades. Navegación satisfactoria de Administrador, Contador, Auxiliar, Vendedor y Cliente. Auxiliar accede a Existencias; Vendedor y Cliente reciben HTTP 403 al acceder directamente al Centro de Reportes, conforme al Excel y SES-008. Mediante SQL, el usuario confirmó las siete asignaciones activas de Reportes: Administrador (consultar, existencias, exportar), Contador (consultar, existencias, exportar) y Auxiliar (existencias).

Comprobación manual completada en Azure para REP-005, informada por el usuario: con rol únicamente Auxiliar, consulta permitida y resultados consistentes con Inventario; botones de exportación ocultos; GET directo de Excel y PDF desde la sesión del navegador devuelve HTTP 403; página de acceso denegado correcta. Se probó Web, no directamente los endpoints de API. La revisión local posterior de autorización ejecutó 2.361 comprobaciones Web y 2.514 API, todas aprobadas (4.875; ejecución separada, no sumar como pruebas únicas a la suite general).

Se confirmaron también la habilitación/inhabilitación y los mensajes contables descritos en CONTABILIDAD-INHABILITACION-REVISION.md y la regresión financiera sin cambios. Las frases anteriores sobre publicación/pruebas manuales pendientes describen el estado histórico previo a esta confirmación. Codex únicamente documentó el resultado informado, sin acceder a Azure. Preferencias visuales continúan sin implementar.
