# Configuración General y preferencias visuales — análisis 2026-12-14

> Actualización posterior autorizada: la navegación se simplificó a Términos y Métodos de pago. Véase CONFIGURACION-NAVEGACION.md. Este documento conserva el análisis previo; las preferencias visuales siguen sin implementarse.

El análisis de preferencias no modifica estilos, layouts, permisos ni datos.

## Estado anterior a la simplificación autorizada

CentroConfiguracion.cs define nueve tarjetas; Index.cshtml es un índice de enlaces, no otro mantenimiento. Las seis opciones contables (Impuestos, Diarios, Períodos, Parámetros contables, Cuentas y Distribuciones) llevan exactamente a las mismas páginas de Contabilidad y, por ellas, a los mismos servicios/endpoints/Flujo/DA/SQL. No hay datos duplicados ni doble implementación contable. Los filtros de roles del centro complementan, no sustituyen, autorización Web/API/SQL. La unión multirrol está en Para(usuario) mediante Roles.Any(usuario.IsInRole); Superadministrador se redirige al ámbito de plataforma y no recibe operaciones empresariales.

| Acceso | Destino real | Roles mostrados en el centro |
|---|---|---|
| Impuestos / diarios / períodos | /Contabilidad/Catalogos/{apartado} | Administrador, Contador, Auxiliar; las acciones tienen permisos adicionales |
| Parámetros contables | /Contabilidad/Catalogos/configuracion | Administrador, Contador |
| Cuentas / distribuciones | Listado_CuentaContable / Listado_DistribucionAnalitica | Administrador, Contador, Auxiliar; consulta y modificación diferenciadas |
| Términos de pago | /TerminoPago/Listado_TerminoPago | Administrador |
| Métodos de pago | /MetodoPago/Listado_MetodoPago | Administrador |
| Datos de empresa | Sin enlace; texto informativo de gestión por Superadministración | Administrador, Contador, Auxiliar |

Configuración General no tiene endpoints CRUD propios: IndexModel verifica visibilidad/autenticación y agrupa enlaces. Términos y Métodos no aparecen en el índice de Contabilidad; son accesos no duplicados allí. En el layout, este centro es su acceso visible principal detectado. Ocultar todo el apartado sin reubicar esos enlaces reduce descubribilidad y puede dejar sus flujos sin entrada normal. No se identificó una HU que obligue a una segunda página contable, pero conservar acceso a las funciones de catálogos y sus roles es indispensable; la justificación SES-008 y sus pruebas de CentroConfiguracion deben revisarse antes de cambiarlo.

## Recomendación sobre duplicados

No ocultar completamente ahora: renombrar o reorganizar como «Configuración empresarial» sería menos riesgoso; mantener Términos/Métodos y la nota de empresa, y evitar o agrupar enlaces contables repetidos sólo tras decidir su navegación alternativa. Quitar una tarjeta no es revocar un permiso ni bloquear una URL. Si se decide ocultar temporalmente, reubicar primero ambos catálogos, preservar rutas, API y acceso por roles; actualizar pruebas de SES-008/Panel/CentroConfiguracion y manuales. Estimación orientativa 2–4 horas con revisión y pruebas, sin backend nuevo.

## Viabilidad de preferencias

Bootstrap local es 5.3.3, con soporte de temas; el layout carga site.css y aseisa-erp.css, y cada módulo añade su CSS. Hay 23 archivos CSS locales. aseisa-erp.css ya define variables --erp-*, pero fondo de body, tarjetas, tablas, formularios y otros módulos tienen colores/píxeles fijos. contabilidad.css usa fondo blanco y colores explícitos; Reportes.css y 47 coincidencias de estilos inline/colores/tamaños en páginas de reportes requieren revisión. Cambiar sólo data-bs-theme no tematiza toda la aplicación.

El panel usa SVG creados por panel-principal.js, con colores explícitos para líneas, texto y categorías; no basta suponer que una biblioteca Chart.js adaptará los gráficos. Hay layouts de errores/autenticación/plataforma y páginas especiales que deben comprobarse por separado. Las exportaciones Excel/PDF son generadores del servidor y deben conservar su identidad/papel claro independientemente de la preferencia del navegador.

### Alternativa A: preferencias locales del navegador (recomendada como primera fase futura)

- Tema claro/oscuro/sistema con data-bs-theme y variables semánticas propias. Escuchar prefers-color-scheme sólo en modo sistema; aplicar preferencia antes del primer pintado para evitar destellos.
- Fuente pequeña/normal/grande con variable de escala y rem. El html actual impone 14px/16px por breakpoint, y los módulos usan px: aumentar sólo html no escala todo. Evitar zoom global/transform que rompa modales, tablas y responsividad.
- Persistir únicamente valores permitidos en localStorage, con versión, try/catch por almacenamiento bloqueado y fallback claro/sistema. No guardar tokens, roles ni datos contables allí. Decidir si la preferencia es por navegador o separada por usuario; no inventar un ID del usuario actual si no hay contexto verificable.
- Interfaz de preferencias accesible a los roles a los que se autorice, separada de permisos para catálogos. No ampliar Configuración General empresarial a Vendedor/Cliente sólo para darles tema; crear acceso personal/menú de usuario con autenticación y sin datos internos.
- Otras opciones pequeñas: reducir animaciones respetando prefers-reduced-motion; densidad de tablas con límites de accesibilidad; restablecer preferencias. No alterar moneda, fechas o cálculos como «preferencias visuales».

Archivos posibles: Pages/Configuracion/Index.cshtml/.cshtml.cs si se redefine con autorización; mejor una página Preferencias independiente; Pages/Shared/_Layout.cshtml y layouts especiales; wwwroot/js/preferencias.js nuevo; wwwroot/css/aseisa-erp.css y variables/overrides por módulo; site.css; panel-principal.js; pruebas de navegación/JavaScript/visual. CentroConfiguracion y _Layout sólo si se reorganizan los accesos. No SQL ni API nueva para una preferencia puramente local.

Esfuerzo: persistencia/controles 4–6 h; variables y pantallas principales 6–10 h; gráficos, layouts especiales, contraste y regresión responsive 6–12 h. Total 16–28 h (2–4 jornadas), según alcance y revisión. Un prototipo limitado a layout+Bootstrap puede tomar 4–8 h, pero debe declararse parcial y no como tema completo del ERP.

### Alternativa B: preferencias por usuario y entre dispositivos

Requiere contrato/API autenticada, almacenamiento nuevo o mecanismo de perfil existente verificado, validación de valores y permiso sobre el propio usuario, concurrencia y fallback local. No usar el selector de empresa como identidad de preferencias ni permitir editar preferencias de otro usuario. Cambios SQL necesitan autorización; no existe en el código revisado un circuito completo listo para reutilizar. Incremento estimado 8–16 h sobre la alternativa A; total 24–44 h, más coordinación de esquema/despliegue. No implica cambios al costeo ni a las integraciones comerciales.

## Riesgos y pruebas futuras

Contraste WCAG y foco visible; gráficas/estados distinguibles sin depender sólo del color; tablas anchas y campos legibles; zoom 200%, móvil y modales; sin cambios en captura de importes/fecha; persistencia y restablecimiento; localStorage no disponible; cambio del sistema en vivo; aislamiento de usuarios si se promete preferencia por usuario; PDF/Excel independientes del tema; roles, URLs directas y navegación a Términos/Métodos. No usar filter:invert() como «modo oscuro»: altera logo, colores semánticos e imágenes.

Las horas son estimación técnica, no promesa de implementación ni trabajo autorizado en esta fase. No se implementó ninguna preferencia ni ocultamiento del menú.
