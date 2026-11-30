# SES-008 — Análisis de módulos y permisos de ASEISA

Fecha: 29 de noviembre de 2026. Revisión estática del checkout local de `HectorU2026/SistemaAseisa`, rama `JoséCruz`. Incluye cambios locales preexistentes. No presupone que el esquema esté publicado. Esta fase crea únicamente este documento: sin compilaciones, ejecución de aplicaciones, consultas SQL, migraciones, publicaciones, correos, commit ni push.

## 1. Alcance y conclusiones

SES-008 exige mostrar módulos y operaciones permitidos a Administrador, Contador, Vendedor, Auxiliar y Cliente, con protección efectiva fuera del menú. Superadministrador conserva un ámbito independiente.

Fuentes revisadas: 25 controladores de ASEISA.API, 6 de Seguridad.API; Razor y PageModels; Program de las tres aplicaciones; `_Layout`, `Index`; contexto JWT, sesión y cookie; DA/Flujo y SQL de los módulos; ROL/PERMISO/ROL_PERMISO/ROL_USUARIO y relaciones de clientes; PostDeploy y documentación local. Anexos A y B inventarían endpoints y rutas.

No hay un documento integral de historias/criterios de aceptación en el repositorio. Referencias explícitas encontradas: SES-008 (requerimiento actual), CONF-005 (métodos de pago), CONF-006/CONF-010 (documentación de usuarios), FAC-001 (facturar orden de venta), CON-006 (inhabilitar cuenta contable), ACT-003 (historial de depreciación). No se inventan otros identificadores ni se toman atributos comentados como requisitos aprobados.

Conclusiones:

1. La revalidación central existente es el punto adecuado para agregar permisos efectivos. Hoy sólo obtiene identidad, empresa, roles y versión; no PERMISO/ROL_PERMISO.
2. Las cuatro tablas permiten permisos globales por rol sin nuevas tablas ni infraestructura externa.
3. Web exige autenticación global; sólo parte de las páginas restringen roles. ASEISA.API no tiene FallbackPolicy; algunos endpoints no exigen identidad ni controlan la empresa a partir del actor.
4. Web oculta costos de productos a Vendedor/Auxiliar, pero la API devuelve esos datos igualmente.
5. Administrador no equivale a acceso universal: facturación ya restringe operaciones al Contador. No se elimina esa separación por inferencia.
6. Sin definir responsabilidades faltantes y propiedad de registros Cliente, no debe sembrarse una matriz definitiva.

### Convenciones

- **I**: implementación de código presente, no prueba integral ni confirmación de despliegue.
- **P**: parcial, por ejemplo backend sin pantalla o portada sin datos.
- **M**: menú/placeholder sin destino real.
- **Auth**: autenticación Web y revalidación por convención, sin rol específico.
- **A/C/V/X/L/B/S**: Administrador, Contador, Vendedor, Auxiliar, Cliente, Comprador, Superadministrador. B aparece en código, pero no es uno de los cinco roles solicitados.
- Archivos Razor relativos a `ASEISA.Web/Web/Pages`; la ruta es su carpeta/nombre sin extensión, más los parámetros de @page. API bajo `/api`.

## 2. Inventario de módulos y submódulos

### 2.1 General y gestión comercial

| Módulo / submódulo | Páginas y rutas | Controladores y operaciones | Estado y autorización | Historias / límites |
|---|---|---|---|---|
| Panel empresarial | `Index.cshtml`: `/`, `/Index`; anclas comercial, operaciones, finanzas, administracion | IndexModel.OnGet: tarjetas, indicadores y navegación | P; Auth; S se redirige a plataforma. Tarjetas estáticas, sin permisos; KPI «—», actividad/gráficos pendientes | SES-008; no hay servicio de indicadores integrado |
| Ventas: cotizaciones/órdenes | `Ventas/Ventas.cshtml`, `/Ventas/Ventas`; modales/formularios de acciones | CotizacionController: registrar/listar/detalle/editar/enviar correo, avanzar/retroceder/cancelar y facturar | I de listado/acciones, backend de registro/edición; sin página separada de alta/edición localizada. Web Auth; API contexto manual, sin rol salvo facturar A/V/C | FAC-001 cubre crear factura desde venta, no todo el flujo |
| Ventas canceladas/rechazadas | `Ventas/ventas_canceladas.cshtml` | Cotizacion.ObtenerCanceladasRechazadas: lista/filtros | I; Web Auth; API empresa derivada, sin rol | Sin HU numerada localizada |
| Facturas: listado/detalle | `Facturacion/Listado.cshtml`, `Detalle.cshtml` con `{idFactura:int}` | Factura: listado/estados/detalle, confirmar/restablecer/inactivar/reactivar, pagos, notas crédito, PDF/XML/envío | I; Web V/C; API consultas V/C y mutaciones/exportaciones/envíos C | FAC-001 para origen; A no hereda acceso |
| Facturas: flujo | `Facturacion/Flujo.cshtml`, `Flujo/Detalle.cshtml` | FacturaFlujo GET lista/detalle | I; Web V/C; API Authorize más comprobación manual V/C | Consultar flujo no concede modificar facturas |
| Facturas: pagadas | `Facturacion/Pagadas.cshtml`, `Pagadas/Detalle.cshtml` | FacturaPagada GET lista/detalle y pagos | I; Web C; API Authorize y comprobación manual C | Separar consulta de registrar pagos |
| Facturas: informes | `Facturacion/Reporte.cshtml`, `Reporte/Detalle.cshtml` | FacturaReporte GET lista/detalle | I; Web C; API Authorize y comprobación manual C | Distinto del catálogo general de Reportes |
| Clientes/contactos/proveedores comerciales | `Contacto/Listado_Contacto`, `Agregar_Contacto`, `Editar_Contacto`, `Detalle_Contacto` | Contacto: GET lista/detalle/catálogos-pago, POST, PUT editar/activar/desactivar | I; Web Auth; API A, contexto empresarial y objetivo validado; flujo sincroniza CLIENTE/PROVEEDOR | No hay mantenimiento Razor separado de proveedores. RolContacto no es rol de seguridad |

### 2.2 Operaciones

| Módulo / submódulo | Páginas y rutas | Controladores y operaciones | Estado y autorización | Límites |
|---|---|---|---|---|
| Inventario: consulta de productos | `Inventario/Listado.cshtml` | Producto.ObtenerProductos, filtros/paginación | I; Web/API A/C/X/B/V; costos/cuentas sólo visibles en HTML para A/C/B | La API no aplica esa protección de campos |
| Productos: alta/editar/inhabilitar | Sin formulario Razor de mantenimiento localizado | Producto.RegistrarProducto/EditarProducto A/C/B; InhabilitarProducto A/C | P; backend con controles de empresa; listado Razor sólo consulta | No inferir CRUD completo desde la tarjeta |
| Bodegas | Sin página propia | Bodega.RegistrarBodega A/C/B | P; sólo alta en controlador actual | No hay CRUD de bodegas completo |
| Recepción/movimientos de producto | Sin página propia localizada | IngresoProducto.RegistrarIngresoProducto A/C/B | P; backend valida actor/empresa/referencias/tipos de operación | No equivale a permiso de conteo físico |
| Conteo físico/existencias | Sin página propia localizada | InventarioFisico.RegistrarInventarioFisico y ObtenerExistencia A/C/B | P; backend valida actor/empresa/concurrencia/existencia/catálogos | Lectura de existencias distinta de catálogo de productos |
| Compras: órdenes y facturación | Tarjeta `/Compras/Listado` deshabilitada; página inexistente | Compra: GET lista/detalle/catálogos, POST alta, PUT editar/anular, POST FacturarOrdenCompra | P backend y M Web; anular A/C, otras acciones con contexto manual y roles comentados sin efecto | No construir páginas nuevas automáticamente para SES-008 |
| Activos: historial | `ActivosFijos/Listado.cshtml` | ActivoFijo.ObtenerHistorialDepreciacion por empresa/activo | I de consulta por ID, no catálogo completo; Web Auth; API sin Authorize, empresa en ruta | ACT-003 |
| Activos: registro | `ActivosFijos/RegistrarActivo.cshtml` | ActivoFijo.RegistrarActivoFijo | I; Web Auth; API sin Authorize, actor/empresa en body; SQL valida cuentas de empresa | FK de cuenta no autoriza al actor |
| Activos: depreciación | `ActivosFijos/CalcularDepreciacion.cshtml` | ActivoFijo.CalcularDepreciacion | I; Web Auth; API sin Authorize, actor/empresa en body | Operación con efectos contables, no consulta |

### 2.3 Finanzas, contabilidad y reportes

| Módulo / submódulo | Páginas y rutas | Controladores y operaciones | Estado y autorización | Límites / historias |
|---|---|---|---|---|
| Bancos: cuentas | `Banco/Bancos`, `Banco/AgregarCuentaBancaria` | Banco: consultar/registrar cuentas, tipos cuenta, cuentas contables | I; Web Auth; API sin Authorize, contexto manual excepto tipos de cuenta | Separar catálogo de selección y mantenimiento |
| Bancos: movimientos | `Banco/Movimientos` | Banco.ObtenerMovimientos | I; Web Auth; API contexto manual, sin rol | Proteger también totales |
| Bancos: pago cliente | `Banco/RegistrarPago` | Banco.RegistrarPagoCliente y catálogos bancos/CxC | I; Web Auth; API contexto manual, sobrescribe actor/empresa, sin rol | Segunda vía de pagos; no debe eludir permiso de Factura |
| Cuentas por cobrar | `CuentasPorCobrar/Listado` | CuentasPorCobrar GET empresa/usuario; SP ObtenerCuentasPorCobrar | I; Web Auth; API sin Authorize; parámetros recibidos; SQL devuelve cartera empresarial e inserta bitácora | No filtra propietario Cliente |
| Cuentas por pagar | `CuentasPorPagar/CuentasPorPagar` | CuentasPorPagar.ObtenerCuentasPorPagar, filtros/empresa | I; Web Auth; API sin Authorize; empresa en query; SQL filtra por orden de compra | No hay página completa dedicada a pago de proveedor en ese módulo |
| Contabilidad: portada | `Contabilidad/Index_Contabilidad` | Navegación | I; Web A/C/X | No hay CRUD Razor localizado de asientos/libro diario |
| Cuentas contables | `Contabilidad/Listado_CuentaContable`, `Formulario_CuentaContable/{id?}`, modo raíz | CuentaContable: GET lista/detalle, POST nodo/raíz, PUT editar/habilitar/inhabilitar | I; Web/API A/C/X; raíz y habilitar/inhabilitar sólo A/C; PageModel impide raíz a X | CON-006: inhabilitar sin borrar |
| Distribución analítica | `Contabilidad/Listado_DistribucionAnalitica`, `Formulario_DistribucionAnalitica/{id?}` | DistribucionAnalitica: GET lista/detalle, POST, PUT editar/habilitar/inhabilitar | I; Web/API A/C/X; habilitar/inhabilitar sólo A/C | No mezclar editar y cambiar estado |
| Reporte CxP | `Reportes/ReporteCuentasPorPagar` | Reportes.ObtenerReporteCuentaPorPagar → ObtenerReporteCuentasPorPagar | I; Web Auth; API contexto manual sin rol; SQL compara empresa orden/proveedor | Existe aunque tarjeta general de Reportes esté apagada |
| Balance general/libro mayor | Sin Razor dedicado localizado | Reportes.ObtenerBalanceGeneral/ObtenerLibroMayor | P; backend con contexto empresarial manual y sin rol | Tener tablas de asientos no implica módulo Web completo |
| Catálogo general de reportes | `/Reportes/Listado` inexistente/deshabilitado | Sin controlador dedicado de catálogo | M | Agrupar sólo reportes reales |

### 2.4 Administración, configuración, seguridad y plataforma

| Módulo / submódulo | Páginas y rutas | Controladores y operaciones | Estado y autorización | Historias / límites |
|---|---|---|---|---|
| Usuarios y solicitudes | `Usuarios/Index`, `Usuarios/Detalle/{id}` | ASEISA Usuario: listas/detalle/pendientes/catálogos; editar/estado/aprobar-rechazar/agregar-retirar roles | I; Web/API A; consultas filtran empresa y mutaciones SQL revalidan administrador, propia cuenta y último administrador | Dashboard apunta a `/Usuarios/Listado` ausente/deshabilitado, lateral `/Usuarios/Index` sí real |
| Registro administrativo | `Usuarios/Crear` | ASEISA Usuario.AgregarUsuario → Seguridad AdministracionUsuarios/Registrar | I; A en Web/ambas API; empresa del actor, roles/aprobación/invitación/auditoría | CONF-006 |
| Enlace administrativo | `Usuarios/Detalle/{id}` | ASEISA Usuario.RestablecerContrasenaUsuario → Seguridad AdministracionUsuarios/Restablecer | I; A, objetivo autorizado, outbox y enlace sin contraseña elegida por administrador | CONF-010 |
| Términos de pago | `TerminoPago/Listado_TerminoPago`, Agregar_TerminoPago, Editar_TerminoPago | TerminoPago GET/POST/PUT editar/activar/desactivar | I; Web Auth; API A, contexto empresarial | Leer catálogo para ventas no debe conceder mantenimiento |
| Métodos de pago | `MetodoPago/Listado_MetodoPago`, Agregar_MetodoPago, Editar_MetodoPago | MetodoPago GET/POST/PUT editar/activar/desactivar | I; Web Auth; API A, contexto empresarial | CONF-005 |
| Configuración general | `/Configuracion/Index` inexistente/deshabilitado | Sin módulo genérico implementado | M | No sembrar acceso a ruta ausente |
| Login/registro público/recuperación/establecimiento/salida | `Seguridad/Login`, Registro_aseisa, Restablecer_Contrasena, Cambiar_Contrasena, Logout | Seguridad Autenticacion.login/recuperarContrasena/cambiarContrasena, Usuario.RegistrarUsuario | I; excepciones anónimas Web/API; recuperación/consumo con limitador; Logout permitido anónimo | Flujos públicos, no permisos administrativos |
| Sesión/información propia | Sin perfil empresarial Razor dedicado localizado | Seguridad GET /Sesion; POST Usuario/ObtenerInformacionUsuario | I; Authorize y contexto vigente; consulta propia verifica identidad/correo/empresa | Respuesta histórica propia con Rol singular no sirve como fuente SES-008; usar sesión multirrol |
| Catálogo público de empresas | Consumido por registro público | ASEISA Empresa.ObtenerNombreEmpresa | I, anónimo; sólo ID/nombre comercial de empresas activas | Excepción pública deliberada, distinta de mantenimiento de plataforma |
| Bitácora empresarial interna | Sin GET/listado empresarial Razor localizado | Bitacora.RegistrarBitacora siempre Forbid; flujos usan IBitacoraDA | I auditoría interna, sin consulta Web empresarial | Nunca conceder escritura arbitraria a usuarios |
| Plataforma: panel/empresas | `/Plataforma`, Index, Empresas, Empresa/{id?} | Plataforma GET, POST/PUT empresas y estado | I código; S en Web/API y SQL; ámbito independiente | Fuera de matriz empresarial |
| Plataforma: administradores de empresa | Administradores, Administrador/{empresa?}/{id?} | ASEISA Plataforma editar/estado; Seguridad Plataforma altas/enlaces | I; S, empresa/objetivo/último administrador y auditoría | Distinto de registro administrativo ordinario |
| Plataforma: superadministradores | Superadministradores, Superadministrador/{id?} | Ambas API /Plataforma/superadministradores consultar/confirmación/ejecutar/datos | I código, S con contraseña de confirmación y protecciones propia/último habilitado | No se verificó despliegue; antecedente de procedimiento faltante comunicado por usuario |
| Plataforma: bitácora | `/Plataforma/Bitacora` | Plataforma GET eventos | I; S, ámbito nulo/empresa objetivo separada | No exponer eventos de plataforma a rol empresarial |
| Soporte/errores/plantillas | `/Seguridad/AccesoDenegado`, Shared/Error; Privacy.cshtml | Soporte Razor | AccesoDenegado hereda Auth; Shared/Error y Privacy no tienen @page ni PageModel | Program permite /Error anónimo, pero sólo se encontró Shared/Error: revisar ruta. No tratar partials como módulos |

La opción lateral «Usuarios y accesos» sólo abre el ancla Administración. No se localizaron módulos completos separados de compras Razor, proveedores Razor, asientos manuales Razor, CRUD de permisos/roles, perfil personal o consulta de bitácora empresarial. No se infieren módulos por la mera existencia de tablas.
## 3. Autorización actual, vulnerabilidades e inconsistencias

### 3.1 Controles centrales que deben conservarse

- Ambas API validan firma/algoritmo JWT permitido, emisor, audiencia y vencimiento. RevalidacionJwtEvents consulta SQL, compara VersionCredencial y reconstruye una identidad con empresa/roles vigentes. No conserva roles antiguos. ContextoUsuarioFlujo reutiliza sólo dentro de la solicitud.
- ObtenerContextoUsuarioAutorizado exige usuario aprobado/activo y ámbito/empresa válidos mediante UsuarioVigente. RolesJson incluye catálogo y asignaciones activos, incluso cero o varios roles. Hoy no evalúa PERMISO/ROL_PERMISO.
- Seguridad /Sesion devuelve identidad/empresa/roles/vencimiento revalidados. SesionCookieEvents reconsulta en cada petición Web protegida y conserva todos los roles; 401 revoca y 503 rechaza la petición sin autorizar con claims viejos. No hay una caché de permisos implementada.
- Web AuthorizeFolder("/") exige autenticación salvo excepciones públicas: no es autorización por módulo. StaticFiles está fuera de esas políticas; no debe contener información privada.
- Plataforma conserva Authorize(S), guardas SQL, confirmación sensible y empresa nula. Middlewares impiden usar plataforma para funciones empresariales autenticadas. No cierran endpoints anónimos al llamar sin identidad de plataforma.
- Usuarios/contactos/contabilidad/inventario mantienen reglas específicas de empresa/objetivo/estado y auditoría. Tener permiso no debe sustituirlas.

### 3.2 Sin Authorize no siempre significa la misma exposición

| Controlador/acciones ASEISA.API | Estado observado | Riesgo y tratamiento futuro |
|---|---|---|
| ActivoFijo: todas | Sin Authorize ni comprobación del principal; empresa/actor del request | Alta/depreciación/historial potencialmente accesibles sin JWT; auditoría suplantada y empresa arbitraria. Validar cuentas/FK no acredita al solicitante |
| CuentasPorPagar.ObtenerCuentasPorPagar | Sin Authorize/contexto; empresa de query | Lectura de cartera de empresa elegida por cliente |
| CuentasPorCobrar.ObtenerCuentasPorCobrar | Sin Authorize/contexto; empresa y usuario en ruta; SQL escribe bitácora | Lectura empresarial y auditoría con actor enviado libremente; no hay filtro de propietario |
| Banco.ObtenerTiposCuenta | Sin Authorize/contexto | Catálogo anónimo; decidir excepción pública, no parece requerido por registro |
| Banco restantes | Sin Authorize, pero helper exige NameIdentifier y obtiene empresa activa | Anónimo normalmente recibe 401; cualquier identidad vigente puede pasar sin permiso adicional. No afirmar que todos los pagos funcionan anónimamente |
| Compra salvo anular | Roles comentados sin efecto; helper usuario/empresa | Sin autorización por operación; anular sí A/C; facturar compra no tiene esa restricción declarativa |
| Cotizacion salvo facturar | Helper usuario/empresa y comparación de empresa en operaciones por ID | No diferencia por rol consultar/modificar/cancelar/enviar/transiciones; facturar sí A/V/C |
| Reportes: tres acciones | Helper usuario/empresa, sin Authorize/rol | No son consultas anónimas normales, pero no restringen al Cliente/otros roles vigentes |
| Empresa.ObtenerNombreEmpresa | Anónimo; SQL sólo empresas activas | Excepción actual requerida por selección de empresa del registro público; mantener catálogo mínimo, no cerrar ciegamente |

ASEISA.API no tiene FallbackPolicy ni filtro global de permisos. AddAuthentication/UseAuthentication intenta autenticar, pero no obliga a poseer un JWT válido donde no hay autorización. No asumir que context.Fail/Challenge detienen un endpoint sin Authorize: si no usa principal, puede continuar sin identidad, también ante fallos de consulta. Cada operación protegida debe exigir autenticación y permiso explícitos.

Seguridad.API: sus seis controladores tienen Authorize de clase, con A/S en administración/plataforma. Excepciones explícitas: login, registro público, recuperación y consumo de enlace. No se encontró un endpoint público para generar hashes. Mantener flujos públicos y sesión propia, sin convertirlos en permisos administrativos ni abrir auditoría interna.

### 3.3 URL directa y diferencias entre capas

- Sin restricción de rol propia: Ventas (2 páginas), Contacto (4), Banco (4), ActivosFijos (3), CxC, CxP, ReporteCuentasPorPagar, MetodoPago (3), TerminoPago (3), Index y AccesoDenegado. Un usuario autenticado puede solicitar esas páginas por URL. Algunas recibirán 403 de API; otras pueden cargar datos o efectuar operaciones. No se afirma explotación dinámica de cada handler.
- Contacto/Métodos/Términos: Web muestra página a cualquier autenticado, API exige A. Requiere alineación de GET, formularios/handlers y API, no sólo del menú.
- Facturación: tarjeta visible a todos, páginas V/C o C. A no obtiene acceso por ser administrador. No eliminar esa separación sin decisión.
- Inventario: roles de lectura coinciden, protección de campos no. PuedeVerCostos sólo afecta HTML; ProductoController/ProductoFlujo devuelven costos/cuentas de ObtenerProductos sin proyección por rol. Se necesita permiso y respuesta efectiva limitada.
- Contabilidad ya separa raíz y estados A/C de consulta/nodos/edición A/C/X. No colapsar todo en «editar».
- Banco.RegistrarPagoCliente y Factura/{id}/pagos son vías para registrar pagos: el endpoint menos protegido no debe eludir la regla del otro. Revisar también reportes, facturación de órdenes y exportaciones.
- Dashboard: 13 tarjetas, 9 marcadas disponibles y 4 futuras; grupos y cuatro KPI se muestran sin permisos. Usuarios aparece pendiente aunque ya tiene páginas; Compras no tiene Razor; Reportes sí tiene una página específica sin catálogo general.

### 3.4 Empresa y propiedad

1. Actor/empresa deben proceder del contexto revalidado. Campos de body/query sólo por compatibilidad y con discrepancia ignorada/rechazada; nunca autorizan ni permiten elegir empresa libremente.
2. PageModels CuentasPorCobrar, Banco/RegistrarPago y las tres páginas ActivosFijos tienen fallback a empresa 1. Deben fallar cerradamente si el claim es inválido. BancoController fija IdEstado=1; formularios de activos/pagos también. Son dependencias de catálogo incorrectas a revisar al endurecer esos flujos, no permisos válidos.
3. Detalle/lista/totales/PDF/XML/envíos deben filtrar empresa en SQL, incluidas relaciones. ObtenerCotizacionPorId sólo recibe ID; controlador compara empresa después: existe esa guarda, pero conviene trasladar el filtro al acceso a datos si se modifica el contrato.
4. Cliente: unión canónica CLIENTE.id_usuario=actor y CLIENTE.id_empresa=empresa vigente; después COTIZACION.id_cliente, VENTAS.id_cliente, CUENTA_POR_COBRAR.id_cliente y FACTURA por venta. No utilizar correo/nombre, usuario que registró VENTAS ni id_cliente del navegador como propietario autorizado.
5. CLIENTE tiene FK USUARIO e índice único filtrado id_usuario, pero la FK no garantiza misma empresa. Validar ambas condiciones. Sin cliente propio válido/activo: denegar, no fallback.
6. Aplicar alcance antes de recuperar listas/paginación/count/exportaciones, no filtrar en memoria una cartera ajena.
7. No se encontró un portal «mis facturas/cotizaciones» que aplique este criterio. Agregar L al rol permitido de los listados actuales expondría registros empresariales. Requiere decisión y adaptación específica.

### 3.5 Prioridad

| Prioridad | Hallazgo estático | Referencias | Acción propuesta |
|---|---|---|---|
| Alta | Activos/CxC/CxP sin autenticación efectiva y empresa/actor recibidos | Controladores, DA y SP del módulo | Cerrar antes de ampliar visibilidad de menú; contexto servidor y auditoría correcta |
| Alta | Costos/cuentas expuestos por API a X/V aunque se ocultan en HTML | Inventario.ListadoModel.PuedeVerCostos; ProductoController/Flujo; ObtenerProductos | ConsultarCostos y proyección de JSON |
| Alta | Cliente sin filtro de propiedad | ObtenerCuentasPorCobrar, Cotizacion/Factura/Reportes | No habilitar L por inferencia; definir alcance y consultas |
| Media/alta | Compra/cotizaciones/banca/reportes sólo comprueban identidad empresarial | Controladores/helpers | Permisos por operación y cierre seguro ante fallo de consulta |
| Media | Empresa 1 por defecto y estados fijos | PageModels y BancoController | Fallar cerrado y resolver catálogos por nombre |
| Media | Navegación estática y Web/API discordantes | _Layout, Index, PageModels | Catálogo común y políticas, incluyendo URL directa |
| Media | Comprador existe y no figura en los roles requeridos | Inventario y sus API | Decidir compatibilidad; no fusionar con Auxiliar ni revocar silenciosamente |
| Por comprobar | Objetos desplegados pueden no coincidir con fuentes | Antecedente de ConsultarSuperadministradores faltante | Preflight autorizado; esta fase no consultó bases |

Son hallazgos de revisión de código, no pruebas de penetración ni confirmación del entorno desplegado. No se corrigieron durante esta fase.

## 4. Modelo de permisos existente

| Tabla | Estructura | Relaciones/restricciones | Uso e implicación |
|---|---|---|---|
| ROL | id_rol IDENTITY PK, nombre VARCHAR(100), id_estado, fecha_creacion | FK ESTADO; sin UNIQUE(nombre) | Utilizado en login/contexto/gestión; comprobar duplicados antes de resolver por nombre |
| PERMISO | id_permiso IDENTITY PK; modulo y accion VARCHAR(100); pantalla VARCHAR(150) nullable; descripcion VARCHAR(300) nullable; id_estado | FK ESTADO; sin UNIQUE(modulo,accion) ni CHECK de nomenclatura | Suficiente para clave recurso/operación; pantalla es metadato, no autoridad de seguridad |
| ROL_PERMISO | id_rol, id_permiso, id_estado, fecha_asignacion | PK compuesta rol/permiso, FK a ambas tablas y ESTADO | Concesión global por rol; reactivar fila existente, no duplicarla |
| ROL_USUARIO | id_usuario, id_rol, id_estado, fecha_asignacion | PK compuesta usuario/rol; FK USUARIO/ROL/ESTADO; triggers de plataforma/último administrador | Compatible con multirrol; evaluar sin modificar asignaciones |

ROL/ROL_USUARIO se usan en ObtenerUsuario, ObtenerCandidatoAutenticacion, ObtenerContextoUsuarioAutorizado, funciones EsAdministradorActivo/EsSuperadministradorActivo/UsuarioVigente y procedimientos administrativos. Esas guardas son invariantes de identidad/negocio, no sustituyen permisos de operaciones generales.

PERMISO/ROL_PERMISO sólo aparecen en definiciones/enlaces SQL: no se encontró DA/Flujo/controlador/PageModel, evaluación de permisos ni SP de mantenimiento que los utilice. No hay una pantalla de administración de permisos operativa para reemplazar.

PostDeploy autoritativo sólo inserta cuatro estados de factura; no siembra permisos/asignaciones empresariales. InicializarSuperadministrador puede crear S si falta, pero no es semilla de roles empresariales. `ASEISA_BD.sql` raíz es definición histórica, no autoridad ni evidencia de filas instaladas. Sin consulta no se sabe si hay datos manuales en PERMISO/ROL_PERMISO.

ROL/PERMISO/ROL_PERMISO no contienen id_empresa. Propuesta: catálogo global por rol, aislamiento por identidad/recurso. Si se necesitan reglas distintas por empresa debe aprobarse otra decisión de modelo; no simularlas en pantalla/descripcion.

Conclusión: reutilizar las cuatro tablas. No se necesita MODULO, una tabla nueva de sesión, permisos directos de usuario ni un motor externo para SES-008 inicial.
### 4.1 Procedimientos y funciones relacionados, sin evaluador de permisos existente

- Autenticación/contexto: ObtenerUsuario, ObtenerCandidatoAutenticacion, ObtenerContextoUsuarioAutorizado y ObtenerEmpresaUsuarioActivo. Usan roles/estados/ámbito; ninguno agrega hoy permisos de ROL_PERMISO.
- Consultas administrativas: ObtenerUsuarios y ObtenerUsuarioPorId filtran empresa y devuelven multirrol; ObtenerSolicitudesClientesPendientes valida administrador y cliente; ObtenerCatalogosAdministracionUsuarios valida administrador y excluye S del catálogo ordinario.
- Mutaciones: RegistroUsuario, EditarUsuario, CambiarEstadoUsuario, GestionarRolUsuario y AprobarRegistroCliente; conservar revalidación empresarial y guardas específicas, no sustituir por un permiso visual.
- Plataforma/credenciales: InicializarSuperadministrador, ValidarAdministradorPlataforma, ConsultarPlataforma, GestionarAdministradorPlataforma, GestionarSuperadministrador, CrearSolicitudContrasena y funciones EsAdministradorActivo/EsSuperadministradorActivo/EsCuentaSuperadministrador/UsuarioVigente. No utilizarlos como una concesión empresarial global.
- Contactos: AgregarContacto, EditarContacto, CambiarEstadoContacto y ObtenerContactos consultan/sincronizan relaciones comerciales de cliente/proveedor. El uso de la palabra Cliente allí no significa un permiso para la identidad de seguridad Cliente.
- Legados InformacionUsuario e InformarionUsurio consultan usuario/rol comparando hash y estado recibido; no se encontraron consumidores C# que los invoquen por esos nombres. No reutilizarlos para SES-008 ni modificar autenticación en esta fase. El endpoint actual ObtenerInformacionUsuario usa el flujo vigente, no esos SP por el parecido de nombre.
- No se encontró procedimiento de consulta, concesión, revocación o mantenimiento de PERMISO/ROL_PERMISO. La ampliación propuesta de la consulta central evita introducir un evaluador SQL distinto por cada pantalla.

## 5. Matriz propuesta por rol empresarial

### 5.1 Lectura y criterio

Es propuesta para aprobación, no permisos instalados:

- `E(...)`: respaldado por restricción activa de código; candidato a conservar, sin afirmar prueba integral.
- `P(...)`: propuesta pendiente de decisión por falta de HU/criterio suficiente. No sembrar/habilitar antes de aprobar.
- `—`: denegado por defecto en esta propuesta, sin atribuir un requisito histórico inexistente; ampliarlo requiere decisión.
- Q consultar; R registrar; Ed editar; S cambiar estado; Ra crear raíz; Ap aprobar/rechazar; Ro agregar/retirar rol; En enlace administrativo; F facturar orden; Cf confirmar/restablecer factura; Pg registrar pago; NC nota crédito; Ex PDF/XML; Co envío correo; Dp depreciar; Ct consultar costos/cuentas; Rec recepción; Aj conteo/ajuste físico. Cada código se descompone en acciones independientes, no wildcard «todas».
- Qprop es alcance propio, distinto de consulta empresarial. P(Qprop) requiere adaptación de SQL y decisiones del portal, no está disponible hoy.
- Acceso al submódulo se deriva de una página/operación de entrada permitida. El grupo principal sólo aparece con descendientes visibles. Q no concede R/Ed/S ni el permiso padre concede todas sus operaciones.

| Módulo/submódulo | Administrador | Contador | Vendedor | Auxiliar | Cliente |
|---|---|---|---|---|---|
| Panel: tarjetas/KPI según autorización | E(acceso), KPI P | E(acceso), KPI P | E(acceso), KPI P | E(acceso), KPI P | E(acceso), contenido propio P |
| Ventas: cotizaciones, alta/edición/flujo | P(Q,R,Ed,S,Co) | P(Q) | P(Q,R,Ed,S,Co) | P(Q) | P(Qprop, aceptar/rechazar propia), sin habilitar hoy |
| Ventas: canceladas/rechazadas | P(Q) | P(Q) | P(Q) | — | P(Qprop) |
| Orden de venta: crear factura | E(F) | E(F) | E(F) | — | — |
| Facturas: consulta/detalle/flujo | P(Q) | E(Q) | E(Q) | — | P(Qprop) |
| Facturas: confirmar/restablecer/estados | —, decidir ampliación | E(Cf,S) | — | — | — |
| Facturas: pagos/notas crédito | —, decidir ampliación | E(Pg,NC) | — | — | — |
| Facturas: PDF/XML/envío | P(Ex,Co si se aprueba acceso) | E(Ex,Co) | — | — | P(Ex propio), Co por decidir |
| Facturas pagadas/informes | P(Q) | E(Q) | — | — | P(Qprop; no informe global) |
| Contactos: clientes/proveedores | E(Q,R,Ed,S) | P(Q) | P(Q,R,Ed, alcance por definir) | P(Q) | —, perfil propio es distinto |
| Productos: catálogo comercial | E(Q) | E(Q) | E(Q) | E(Q) | —, catálogo Cliente no documentado |
| Productos: costos/cuentas | E(Ct en UI; corregir API) | E(Ct en UI; corregir API) | — | — | — |
| Productos: alta/edición | E(R,Ed) | E(R,Ed) | — | P(R,Ed) | — |
| Productos: inhabilitar | E(S) | E(S) | — | — | — |
| Bodegas: alta backend | E(R) | E(R) | — | P(R) | — |
| Recepción/movimientos de producto | E(Rec) | E(Rec) | — | P(Rec) | — |
| Conteo físico/existencia | E(Aj,Q) | E(Aj,Q) | — | P(Aj,Q) | — |
| Compras: consulta/alta/edición backend | P(Q,R,Ed) | P(Q,R,Ed) | — | P(Q,R,Ed) | — |
| Compras: anular | E(S) | E(S) | — | — | — |
| Compras: facturar orden | P(F) | P(F) | — | P(F si se aprueba) | — |
| Activos: historial/consulta | P(Q) | P(Q) | — | P(Q) | — |
| Activos: registro/depreciación | P(R,Dp) | P(R,Dp) | — | — | — |
| Bancos: cuentas/movimientos | P(Q) | P(Q) | — | — | — |
| Bancos: registrar cuenta | P(R) | P(R) | — | — | — |
| Bancos: registrar pago cliente | —, decidir junto a Pg factura | P(Pg; alinear con E(Pg) Factura) | — | — | — |
| CxC: cartera/morosidad | P(Q) | P(Q) | P(Q limitado) | — | P(Qprop) |
| CxP: obligaciones | P(Q) | P(Q) | — | — | — |
| Cuentas contables: consulta/nodos/editar | E(Q,R,Ed) | E(Q,R,Ed) | — | E(Q,R,Ed) | — |
| Cuentas contables: raíz/estados | E(Ra,S) | E(Ra,S) | — | — | — |
| Distribución analítica: consulta/alta/editar | E(Q,R,Ed) | E(Q,R,Ed) | — | E(Q,R,Ed) | — |
| Distribución analítica: estados | E(S) | E(S) | — | — | — |
| Reporte CxP/balance/libro mayor (claves separadas) | P(Q por reporte) | P(Q por reporte) | — | P(Q sólo reportes aprobados) | — |
| Usuarios: consulta/solicitudes/catálogos | E(Q) | — | — | — | — |
| Usuarios: alta/editar/estados/aprobación/roles/enlace | E(R,Ed,S,Ap,Ro,En), guardas actuales | — | — | — | — |
| Métodos/términos de pago: mantenimiento | E(Q,R,Ed,S) | P(Q catálogo operativo) | P(Q catálogo operativo) | P(Q catálogo operativo) | — |
| Configuración general/compras Razor/catálogo general reportes | Sin acceso a rutas ausentes | Igual | Igual | Igual | Igual |
| Bitácora empresarial: consulta futura | P(Q; función no implementada) | — | — | — | — |
| Bitácora: escritura arbitraria | — | — | — | — | — |
| Sesión/información propia/salida y flujos públicos | Reglas actuales, no permiso administrativo | Igual | Igual | Igual | Igual |

Los E conservan restricciones encontradas; vacíos de autorización no se convierten en requisitos de acceso. Los P deben resolverse antes de cerrar rutas de ese flujo: otorgar por inferencia es escalada y denegar sin comunicar puede romper procesos. Implementar primero áreas con criterio aprobado; no atribuir acceso universal al Administrador. Superadministrador queda expresamente fuera de esta tabla.

### 5.2 Permisos y decisiones pendientes

| Decisión | Pregunta y efecto |
|---|---|
| D01 Administrador | ¿Consulta facturas/reportes? ¿También confirma/paga/notas/envía o sigue exclusivamente Contador? No hay bypass propuesto |
| D02 Comercial | ¿Quién crea/edita/cancela/envía/retrocede cotizaciones/órdenes? ¿Vendedor ve toda la empresa o sólo cartera asignada? |
| D03 Cliente | ¿Consulta/acepta/rechaza/descarga/paga/cambia perfil? ¿Qué pantallas propias habrá? No habilitar listado empresarial actual como portal |
| D04 Comprador | ¿Se conserva rol adicional, se redefine o se retira en otra migración? No sustituirlo por Auxiliar ni borrar asignaciones |
| D05 Auxiliar | ¿Contable/operativo? ¿Recepción/conteo/alta de producto/compras o sólo lectura? |
| D06 Contactos/catálogos | ¿Directorio completo o selección mínima para V/C/X? ¿Quién mantiene proveedores/asigna vendedores? |
| D07 Finanzas | ¿Quién consulta/registra cuentas/movimientos/pagos/cartera/CxP y cada reporte? |
| D08 Empresa | ¿Catálogo global por rol es suficiente? Personalización por empresa exigiría otro análisis |
| D09 Administración de permisos | ¿SES-008 sólo aplica catálogo aprobado o requiere CRUD de concesiones? Este último no se solicitó ni se propone automáticamente |
| D10 Datos sensibles | Ratificar costos/cuentas/exportaciones/destino correo como permisos separados: consultar no concede exportar/enviar |
| D11 Datos actuales | Verificar permisos manuales/roles duplicados antes de semilla/UNICIDAD; no se conoce contenido real |
| D12 Excepciones públicas | Mantener catálogo mínimo de empresas para registro; decidir tipos de cuenta; revisar destino /Error |

## 6. Propuesta técnica centralizada y sencilla

### 6.1 Catálogo y unión multirrol

Reutilizar PERMISO(modulo,accion) como clave estable: `Ventas.Cotizaciones/Consultar`, `Ventas.Cotizaciones/Editar`, `Facturacion.Facturas/RegistrarPago`, `Facturacion.Facturas/ConsultarPropios`, `Inventario.Productos/ConsultarCostos`, `Usuarios.Cuentas/AgregarRol`, `Usuarios.Cuentas/RetirarRol`. Mantener agregar/retirar separados. No usar rutas ni cadenas arbitrarias recibidas del navegador como autoridad.

Un catálogo pequeño de constantes/metadatos en Compartido, enlazado como los contratos actuales, define claves, grupos, páginas de entrada y descripción. Las concesiones viven en SQL; el árbol de navegación es metadato de aplicación. `pantalla` puede documentar una pantalla, pero no necesita contener todas las rutas ni controlar autorización. No se requiere nueva tabla MODULO ni dependencia externa. Usar comparación/nomenclatura consistente de claves en SQL y .NET (sin aliases libres, espacios o diferencias de mayúsculas que otorguen permisos inesperados).

Permisos efectivos = DISTINCT de ROL_USUARIO → ROL → ROL_PERMISO → PERMISO, con las cuatro asignaciones/catálogos activos mediante ESTADO.nombre_estado, identidad y empresa vigentes. No rol principal/reciente ni IDs fijos. Desactivar cualquier eslabón elimina esa concesión; otro rol puede seguir concediéndola. Clave desconocida o sin concesión: denegar.

No hay deny explícito en el modelo actual: unión de concesiones activas. Una prohibición absoluta futura requiere una semántica acordada, no cambiar orden de roles. Las guardas de empresa/propiedad/negocio no se eliminan por acumular permisos.

### 6.2 SQL, ambas API y cookie

1. Extender ObtenerContextoUsuarioAutorizado con PermisosJson conservando campos, una fila y RolesJson. Usuario vigente sin permisos devuelve lista vacía, no identidad inválida. Plataforma conserva roles pero no permisos empresariales.
2. Modelos internos/DA Dapper/Flujo en ambas API leen y validan la colección. JSON malformado/error técnico → respuesta genérica 503, sin ejecutar operación.
3. En ambos RevalidacionJwtEvents reconstruir claims Permiso exclusivamente desde SQL; ignorar permisos/roles antiguos del JWT. No hace falta incorporar permisos en el JWT emitido: cada API ya reconsulta. Medir tamaño de cookie/headers al agregar claims (incluido el token que hoy guarda Web); usar claves compactas y no descripciones/rutas redundantes para evitar límites de cabecera. Conservar criptografía, expiración, versión y ámbito actuales.
4. Requirement/Handler y políticas de claves controladas, p. ej. `Permiso:Facturacion.Facturas:RegistrarPago`, en cada API y Web. Evaluar principal revalidado/contexto scoped, sin SQL por botón o atributo. Reutilizar el contexto scoped en helpers cuando sea suficiente, en lugar de repetir ObtenerEmpresaUsuarioActivo por cada evaluación; conservar las comprobaciones transaccionales específicas. ASEISA.API no delega cada autorización a Seguridad.API; ambas protegen sus recursos con SQL compartido.
5. Agregar Permisos a /Sesion sin retirar Roles/campos existentes. SesionCookieEvents reconstruye todos los claims y renueva sólo al cambiar; conservar no-store, vencimiento y distinción 401/503. No completar permisos con claims viejos ni confiar en un Rol singular.
6. Sin caché entre solicitudes. Revocar PERMISO/ROL_PERMISO debe producir 403 en la siguiente operación con el mismo JWT de usuario vigente, sin exigir cambiar contraseña/version. Usuario/empresa/aprobación/versión inválidos siguen 401. Falla técnica 503. Para una escritura sensible, revalidar en la transacción cuando proceda: una lectura por solicitud no elimina la carrera entre autorización y escritura.

### 6.3 Web, menú y panel

- Políticas por página/carpeta y control del handler antes del efecto. Authorize sobre OnPost no implementa autorización por handler de Razor: usar filtro/guard central con mapeo handler→permiso o páginas separadas si es más claro. Reutilizar IAuthorizationService y mismas claves, no copiar listas de roles.
- Catálogo común para `_Layout` e `Index`: filtrar enlaces reales por permiso de entrada, después padres vacíos. No contar placeholders como módulos autorizados. Botones y acciones obedecen permisos independientes.
- Proteger URL GET directa y POST aunque el usuario conserve un formulario abierto con antiforgery válido. Autorizar antes de cargar datos/catálogos privados.
- Mantener diseño/hover/foco; no rediseñar pantallas. Panel sólo carga/representa KPI autorizados. Hoy no están integrados: SES-008 no debe inventar datos ni implementar nuevos reportes accidentalmente.
- Cero módulos: aviso controlado, cierre de sesión disponible y sin bucles. Permiso de «ver el panel» no concede módulos.
- Conservar navegación y políticas de plataforma sin asignarle concesiones empresariales.

### 6.4 API, recursos y contratos

Cada endpoint protegido, incluidas consultas/catálogos/PDF/XML/envíos/rutas alternativas, recibe política. Roles y políticas acumuladas se evalúan como AND: dejar atributos antiguos puede bloquear una concesión aprobada; sustituirlos coordinadamente, conservando guardas SQL específicas de administrador/superadministrador e invariantes.

FallbackPolicy autenticada sólo tras inventariar consumidores y excepciones públicas necesarias. No resuelve por sí sola permisos operativos. Preparar prueba de metadatos que detecte nuevas acciones de negocio sin política/excepción justificada.

Catálogos mínimos de selección sin costos/datos bancarios/mantenimiento cuando V/C los requieran; no conceder rol A ni todo ContactoController para cargar un combo. Reutilizar proyecciones/endpoints donde alcance y justificar cambios contractuales/consumidores si se requieren.

Cliente: separar ConsultarPropios y ConsultarEmpresa. Con Cliente+Contador se acumulan concesiones por operación/alcance: permiso empresarial explícito permite ese alcance, sólo propio exige dueño; nunca otra empresa. No usar «si tiene Cliente, restringir todo» ni «si tiene otro rol, permitir todo». SQL debe filtrar tenant/dueño para listas/detalle/totales/exportación y no confiar en id_cliente/es_admin/ver_todos recibidos. Recurso ajeno 404/403 uniforme sin enumeración, no token válido de otra empresa.

Productos: aplicar ConsultarCostos a JSON (proyección o campos nulos según contrato aprobado), no sólo HTML. Banca y Factura protegen misma operación de pago con la misma regla funcional, más sus validaciones de estado/transacción. La bitácora sigue generándose en servidor, no se abre el endpoint de escritura arbitraria.
## 7. Archivos que requeriría una implementación aprobada

Rutas propuestas, **no modificadas en esta fase**. Nombres de componentes nuevos sugeridos, sin necesidad de infraestructura adicional.

| Área | Archivos/componentes | Cambio previsto |
|---|---|---|
| Catálogo compartido | Nuevo `Compartido/Seguridad/CatalogoPermisos.cs` o equivalente; Abstracciones.csproj de las tres soluciones | Constantes y metadatos de claves/grupos/páginas enlazados, sin tres catálogos distintos |
| SQL/contexto | `ASEISA.API/BD/dbo/Stored Procedures/ObtenerContextoUsuarioAutorizado.sql` | PermisosJson con unión activa multirrol; conservar identidad y roles |
| Semilla SQL | Script de catálogo aprobado incluido en BD.sqlproj/PostDeploy; PERMISO.sql si se aprueba unicidad | Semilla idempotente revisada; no crear roles/usuarios implícitamente |
| Contexto ASEISA.API | `Abstracciones/Modelos/ContextoUsuarioAutorizado.cs`, `DA/ContextoUsuarioDA.cs`, `Flujo/ContextoUsuarioFlujo.cs`, `API/Seguridad/RevalidacionJwtEvents.cs`; interfaces sólo si cambia firma | Leer/validar/reconstruir permisos con misma consulta scoped |
| Contexto Seguridad.API | Homólogos en `Seguridad/Seguridad.API` y `API/Controllers/SesionController.cs` | Permisos efectivos en autorización y respuesta de sesión |
| Políticas | Requirement/Handler nuevo y registro en Program de ambas API y Web | Evaluación común y cierre seguro, sin motor externo |
| API empresarial | Los 23 controladores de ASEISA.API que no son de plataforma (anexo A) | Política por acción o excepción pública justificada. En Bitacora conservar prohibición explícita, no conceder escritura |
| Flujos inseguros | ActivoFijo/CuentasPorCobrar/CuentasPorPagar: controladores/Flujo/DA/interfaces/DTO necesarios | Derivar actor/empresa del contexto y validar relaciones; mantener contratos si es seguro |
| Propiedad Cliente | Consultas/DA/Flujo/SP de cotizaciones/facturas/CxC aprobados para L | Tenant/dueño en listas, count, detalle, totales, exportación y acciones; no habilitar prematuramente |
| Datos de producto | ProductoController/ProductoFlujo, ProductoCatalogoItem y consumidor si procede | Respuesta sin costos/cuentas cuando falte ConsultarCostos |
| Catálogos operativos | Contacto/MetodoPago/TerminoPago y consumidores aprobados | Separar lectura mínima y mantenimiento si lo requiere la matriz |
| Sesión Web | `Web/Servicios/SesionCookieEvents.cs`; generación de claims/login sólo si es necesario | Incorporar permisos sin perder multirrol, 401/503 ni expiración |
| Menú y páginas | `Pages/Shared/_Layout.cshtml`, `Pages/Index.cshtml(.cs)`, Program.cs; PageModels/handlers del anexo B | Políticas, visibilidad única y protección por URL/operación |
| SQL secundario | `Seguridad/Seguridad.API/BD/BD.sqlproj` sólo si hay nuevos enlaces; `scripts/Comprobar-EsquemaSql.ps1` si cambia inventario | None/Link únicamente; sin DACPAC secundario ni copias físicas |
| Pruebas/documentación | `tests/RevalidacionIdentidad/*` y casos de políticas/metadatos en ejecutor permitido; documentación SES-008 | Pruebas aisladas y matriz verificable, sin reintentar runner bloqueado |

Se incluyen consumidores/DA sólo donde la decisión exija ajustar datos. No se propone reconstruir módulos, crear compras Razor, CRUD gráfico de permisos, modificar contraseñas/invitaciones o la superadministración. Interfaces sin cambio de firma se conservan.

## 8. SQL necesario y despliegue futuro

1. **Obligatorio:** extender consulta central con permisos activos DISTINCT; conservar una fila, roles completos y predicados de identidad/ámbito/empresa.
2. **Tras aprobar matriz:** semilla idempotente PERMISO/ROL_PERMISO por nombres y claves con estados de catálogo, sin IDs fijos, usuarios nuevos ni reemplazo/borrado de roles/asignaciones desconocidas. Identificar primero concesiones manuales existentes. Sin MERGE global ni wildcard para Administrador.
3. **Recomendado condicionado a datos:** UNIQUE(modulo,accion) en PERMISO. Si hay duplicados, detener ese cambio y presentar reconciliación autorizada; no deduplicar automáticamente. UNIQUE(nombre) de ROL sólo con decisión/preflight, no condición para crear tablas nuevas.
4. **Si se habilita Cliente:** predicados tenant/propiedad en SP afectados. Parámetros internos de alcance controlados por servidor o procedimientos separados cuando eviten ampliar un contrato empresarial. Nunca autorizar con es_admin/ver_todos/dueño recibidos.
5. **Flujos con exposición:** cambios C#/parámetros internos y validaciones SQL necesarias de pertenencia; WHERE empresa=@valor_recibido no autentica. No agregar id_empresa innecesariamente a tablas: CxP deriva de ORDEN_COMPRA, por ejemplo.
6. **No necesarios:** tabla MODULO, sesiones nuevas, permisos por usuario, motor externo, reglas nuevas de hashes, bypass S ni modificación de triggers de plataforma.
7. **Preflight futuro de sólo lectura, con autorización:** instancia/base y Sql160, esquema de usuarios/plataforma instalado, catálogos/duplicados, PERMISO/ROL_PERMISO previos, permisos EXECUTE y vínculos CLIENTE/USUARIO por empresa. No se ejecutó aquí.
8. **Publicación futura:** sólo ASEISA.API/BD, compilación real SSDT Sql160, DACPAC/DeployReport/script revisados con protección de compatibilidad/pérdida de datos y ScriptDatabaseOptions=False. Respaldo/reversión y primera validación aislada bajo aprobación; despliegue coordinado de las aplicaciones. No reinicializar cuentas ni reconstruir bases para resolver dependencias.

## 9. Orden de implementación y plan de pruebas

### 9.1 Orden propuesto

1. Aprobar D01–D12 del área que se vaya a habilitar, especialmente Cliente, Comprador, pagos, roles de Administrador y alcance Vendedor. Documentar HU faltantes con responsables; distinguir conservación de concesiones de ampliación.
2. Preflight autorizado y catálogo de claves/alcances. No sembrar sobre datos reales desconocidos.
3. Contexto SQL → DA/Flujo → JWT de ambas API → /Sesion → cookie, políticas y pruebas aisladas. Plataforma sin permisos empresariales.
4. Cerrar endpoints de mayor riesgo, empresa/propiedad/proyecciones; mapear todas las acciones y vías alternativas. Adaptar catálogos operativos aprobados.
5. Políticas de páginas/handlers y navegación/panel únicos. No construir una funcionalidad ausente para que una tarjeta esté disponible.
6. Compilar/verificar contratos; luego pruebas SQL/API/Web en base sintética autorizada y despliegue coordinado con evidencia, no sólo capturas de menú.

### 9.2 Pruebas aisladas propuestas (no ejecutadas en esta fase)

| Grupo | Casos y resultado esperado |
|---|---|
| Multirrol | Cero/uno/varios roles, permisos duplicados, retirar un rol manteniendo concesión por otro. Sesión vigente sin permisos → 403, no 401 |
| Estados | Revocar ROL_USUARIO, ROL, ROL_PERMISO o PERMISO elimina concesión. ESTADO con IDs distintos de fixtures previas funciona |
| JWT/contexto | Firma/algoritmo/emisor/audiencia/vencimiento inválidos → 401. Usuario/empresa/aprobación/versión revocada → 401. Claims antiguos/falsos no conceden. SQL falla → 503 sin operación |
| Metadatos API | Cada acción de negocio tiene política o excepción pública justificada; comentarios no cuentan; acción nueva sin protección falla comprobación. Atributos AND no contradicen matriz |
| Web/handlers | GET y POST directos, antiforgery, acciones distintas de editar/estado/enlace; autorizar antes de cargar información y antes de efectos |
| Menú/panel | Sólo descendientes autorizados, padres vacíos ocultos, sin enlaces inexistentes, cero módulos sin bucle, KPI privado no consultado/renderizado |
| Cookie | ROL_PERMISO cambia y siguiente petición actualiza claims; todos los roles/permisos únicos, 401 revoca, 503 no usa cookie antigua para autorizar |
| Datos sensibles | Sin ConsultarCostos el JSON no revela costos/cuentas; con permiso devuelve lo aprobado; HTML oculto no basta |
| Contratos | Sesion agrega sin retirar campos, RolesJson/PermisosJson vacíos/malformados, sin credenciales expuestas, catálogo de lectura no concede mantenimiento |

### 9.3 Pruebas integrales pendientes en entorno autorizado

- Fixture ficticia de los cinco roles, multirrol incluido Cliente+Contador, dos empresas y dos propietarios Cliente; Comprador según decisión. No utilizar datos reales ni asumir que una Preview está aislada.
- Cada acción de matriz aprobada: 2xx y efecto correcto para autorizado; 403 sin efecto para otro rol; 401 para anónimo/JWT inválido. Repetir con mismo token después de revocar rol/permiso/estado. Error de BD → 503 sin operación.
- Activos/CxC/CxP: petición directa sin JWT y con actor/empresa alterados. Ni lectura ni auditoría suplantada. GET CxC no es prueba de sólo lectura: su SP escribe BITACORA.
- Cliente: sólo documentos/saldos propios, incluidos lista, detalle, conteo, PDF/XML, correo y acciones aprobadas; manipular empresa/cliente/factura no revela datos ajenos.
- Multirrol y alcance: permiso empresarial explícito sólo amplía la operación correspondiente; permiso propio no amplía otras. Nunca cruza empresas ni depende del orden de claims.
- Vías equivalentes: pagos Banco/Factura con permiso alineado; rechazos sin pagos/asientos/correos/bitácoras de éxito; facturar/cancelar/retroceder también validan estado.
- Concurrencia de revocación y escritura sensible: guardas transaccionales y respuesta acordada sin efectos parciales. Caché scoped no mantiene acceso en siguiente solicitud.
- Regresión de login/registro público/aprobación/multirrol/invitación/reset/version/outbox/auditoría. Plataforma conserva aislamiento, bootstrap único, propia cuenta/último habilitado y confirmación sensible, sin módulos empresariales.
- Recorrido real escritorio/móvil/teclado, URL manual, formulario abierto antes de revocación, estados 401/403/503 y mensajes controlados.
- Compilar tres aplicaciones y SQL real SSDT Sql160. Si Windows bloquea runner/API, suspender sin cambios de políticas/exclusiones ni binarios alternativos; documentar pendientes y usar entorno autorizado. Compilación y tests simulados no prueban SQL/API reales.

### 9.4 Validación efectuada en esta fase

Lectura estática e inventario de fuentes. No se compilaron/ejecutaron aplicaciones o pruebas ni se accedió a SQL Server. No se certifica instalación de objetos/concesiones ni ausencia de toda vulnerabilidad. Única escritura: este documento; fuentes y cambios locales previos se preservan.

## Anexo A. Inventario de endpoints declarados

Extraído de atributos del código actual. «Sin atributo» no implica que un helper permita anonimato: ver sección 3.2. Autorización de clase y acción se acumula; AllowAnonymous prevalece. FacturaFlujo además comprueba V/C manualmente; FacturaPagada/FacturaReporte comprueban C. No se consideran roles comentados.
### ASEISA.API/API/Controllers

| Controlador | Verbo y ruta | Autorización de clase | Autorización de acción |
|---|---|---|---|
| ActivoFijoController | `POST /api/ActivoFijo/RegistrarActivoFijo` | Sin atributo | Sin atributo |
| ActivoFijoController | `POST /api/ActivoFijo/CalcularDepreciacion` | Sin atributo | Sin atributo |
| ActivoFijoController | `GET /api/ActivoFijo/ObtenerHistorialDepreciacion/empresa/{idEmpresa}/activo/{idActivoFijo}` | Sin atributo | Sin atributo |
| BancoController | `POST /api/Banco/RegistrarCuentaBancaria` | Sin atributo | Sin atributo |
| BancoController | `GET /api/Banco/ObtenerCuentasBancarias` | Sin atributo | Sin atributo |
| BancoController | `GET /api/Banco/ObtenerTiposCuenta` | Sin atributo | Sin atributo |
| BancoController | `GET /api/Banco/ObtenerCuentasContables` | Sin atributo | Sin atributo |
| BancoController | `POST /api/Banco/RegistrarPagoCliente` | Sin atributo | Sin atributo |
| BancoController | `GET /api/Banco/ObtenerMovimientos` | Sin atributo | Sin atributo |
| BitacoraController | `POST /api/Bitacora/RegistrarBitacora` | Autenticado | Sin atributo |
| BodegaController | `POST /api/Bodega/RegistrarBodega` | Sin atributo | Roles: Administrador,Contador,Comprador |
| CompraController | `POST /api/Compra` | Sin atributo | Sin atributo |
| CompraController | `PUT /api/Compra/{idCompra:int}` | Sin atributo | Sin atributo |
| CompraController | `GET /api/Compra` | Sin atributo | Sin atributo |
| CompraController | `GET /api/Compra/{idCompra:int}` | Sin atributo | Sin atributo |
| CompraController | `GET /api/Compra/catalogos` | Sin atributo | Sin atributo |
| CompraController | `PUT /api/Compra/{idCompra:int}/anular` | Sin atributo | Roles: Administrador,Contador |
| CompraController | `POST /api/Compra/FacturarOrdenCompra` | Sin atributo | Sin atributo |
| ContactoController | `POST /api/Contacto` | Roles: Administrador | Sin atributo |
| ContactoController | `PUT /api/Contacto/{idContacto:int}` | Roles: Administrador | Sin atributo |
| ContactoController | `GET /api/Contacto` | Roles: Administrador | Sin atributo |
| ContactoController | `GET /api/Contacto/{idContacto:int}` | Roles: Administrador | Sin atributo |
| ContactoController | `GET /api/Contacto/catalogos-pago` | Roles: Administrador | Sin atributo |
| ContactoController | `PUT /api/Contacto/{idContacto:int}/activar` | Roles: Administrador | Sin atributo |
| ContactoController | `PUT /api/Contacto/{idContacto:int}/desactivar` | Roles: Administrador | Sin atributo |
| CotizacionController | `POST /api/Cotizacion/RegistrarCotizacionFlujo` | Sin atributo | Sin atributo |
| CotizacionController | `PUT /api/Cotizacion/AvanzarCotizacionEnviadaFlujo` | Sin atributo | Sin atributo |
| CotizacionController | `GET /api/Cotizacion/ObtenerCotizacionPorId/{idCotizacion}` | Sin atributo | Sin atributo |
| CotizacionController | `PUT /api/Cotizacion/EnviarCotizacionPorCorreo` | Sin atributo | Sin atributo |
| CotizacionController | `PUT /api/Cotizacion/RetrocederCotizacionEnviada` | Sin atributo | Sin atributo |
| CotizacionController | `PUT /api/Cotizacion/AvanzarCotizacionAOrdenDeVenta` | Sin atributo | Sin atributo |
| CotizacionController | `POST /api/Cotizacion/FacturarOrdenDeVenta/{idCotizacion}` | Sin atributo | Roles: Administrador,Vendedor,Contador |
| CotizacionController | `GET /api/Cotizacion/ObtenerCanceladasRechazadas` | Sin atributo | Sin atributo |
| CotizacionController | `GET /api/Cotizacion/ObtenerCotizacionesFlujo` | Sin atributo | Sin atributo |
| CotizacionController | `PUT /api/Cotizacion/EditarCotizacionFlujo` | Sin atributo | Sin atributo |
| CotizacionController | `PUT /api/Cotizacion/CancelarCotizacionFlujo` | Sin atributo | Sin atributo |
| CotizacionController | `PUT /api/Cotizacion/RetrocederAEnviada` | Sin atributo | Sin atributo |
| CuentaContableController | `GET /api/CuentaContable` | Roles: Administrador,Contador,Auxiliar | Sin atributo |
| CuentaContableController | `GET /api/CuentaContable/{id:int:min(1)}` | Roles: Administrador,Contador,Auxiliar | Sin atributo |
| CuentaContableController | `POST /api/CuentaContable` | Roles: Administrador,Contador,Auxiliar | Sin atributo |
| CuentaContableController | `POST /api/CuentaContable/raiz` | Roles: Administrador,Contador,Auxiliar | Roles: Administrador,Contador |
| CuentaContableController | `PUT /api/CuentaContable/{id:int:min(1)}` | Roles: Administrador,Contador,Auxiliar | Sin atributo |
| CuentaContableController | `PUT /api/CuentaContable/{id:int:min(1)}/inhabilitar` | Roles: Administrador,Contador,Auxiliar | Roles: Administrador,Contador |
| CuentaContableController | `PUT /api/CuentaContable/{id:int:min(1)}/habilitar` | Roles: Administrador,Contador,Auxiliar | Roles: Administrador,Contador |
| CuentasPorCobrarController | `GET /api/CuentasPorCobrar/empresa/{idEmpresa}/usuario/{idUsuario}` | Sin atributo | Sin atributo |
| CuentasPorPagarController | `GET /api/CuentasPorPagar/ObtenerCuentasPorPagar` | Sin atributo | Sin atributo |
| DistribucionAnaliticaController | `GET /api/DistribucionAnalitica` | Roles: Administrador,Contador,Auxiliar | Sin atributo |
| DistribucionAnaliticaController | `GET /api/DistribucionAnalitica/{id:int:min(1)}` | Roles: Administrador,Contador,Auxiliar | Sin atributo |
| DistribucionAnaliticaController | `POST /api/DistribucionAnalitica` | Roles: Administrador,Contador,Auxiliar | Sin atributo |
| DistribucionAnaliticaController | `PUT /api/DistribucionAnalitica/{id:int:min(1)}` | Roles: Administrador,Contador,Auxiliar | Sin atributo |
| DistribucionAnaliticaController | `PUT /api/DistribucionAnalitica/{id:int:min(1)}/inhabilitar` | Roles: Administrador,Contador,Auxiliar | Roles: Administrador,Contador |
| DistribucionAnaliticaController | `PUT /api/DistribucionAnalitica/{id:int:min(1)}/habilitar` | Roles: Administrador,Contador,Auxiliar | Roles: Administrador,Contador |
| EmpresaController | `GET /api/Empresa/ObtenerNombreEmpresa` | Sin atributo | Sin atributo |
| FacturaController | `GET /api/Factura` | Roles: Vendedor,Contador | Sin atributo |
| FacturaController | `GET /api/Factura/estados` | Roles: Vendedor,Contador | Sin atributo |
| FacturaController | `GET /api/Factura/{idFactura:int}` | Roles: Vendedor,Contador | Sin atributo |
| FacturaController | `PUT /api/Factura/{idFactura:int}/confirmar` | Roles: Vendedor,Contador | Roles: Contador |
| FacturaController | `PUT /api/Factura/{idFactura:int}/restablecer` | Roles: Vendedor,Contador | Roles: Contador |
| FacturaController | `PUT /api/Factura/{idFactura:int}/inactivar` | Roles: Vendedor,Contador | Roles: Contador |
| FacturaController | `PUT /api/Factura/{idFactura:int}/reactivar` | Roles: Vendedor,Contador | Roles: Contador |
| FacturaController | `POST /api/Factura/{idFactura:int}/pagos` | Roles: Vendedor,Contador | Roles: Contador |
| FacturaController | `POST /api/Factura/{idFactura:int}/notas-credito` | Roles: Vendedor,Contador | Roles: Contador |
| FacturaController | `GET /api/Factura/{idFactura:int}/pdf` | Roles: Vendedor,Contador | Roles: Contador |
| FacturaController | `GET /api/Factura/{idFactura:int}/xml` | Roles: Vendedor,Contador | Roles: Contador |
| FacturaController | `POST /api/Factura/{idFactura:int}/xml/enviar` | Roles: Vendedor,Contador | Roles: Contador |
| FacturaController | `POST /api/Factura/{idFactura:int}/enviar` | Roles: Vendedor,Contador | Roles: Contador |
| FacturaFlujoController | `GET /api/Factura/flujo` | Autenticado | Sin atributo |
| FacturaFlujoController | `GET /api/Factura/flujo/{idFactura:int}` | Autenticado | Sin atributo |
| FacturaPagadaController | `GET /api/Factura/pagadas` | Autenticado | Sin atributo |
| FacturaPagadaController | `GET /api/Factura/pagadas/{idFactura:int}` | Autenticado | Sin atributo |
| FacturaReporteController | `GET /api/Factura/reporte` | Autenticado | Sin atributo |
| FacturaReporteController | `GET /api/Factura/reporte/{idFactura:int}` | Autenticado | Sin atributo |
| IngresoProductoController | `POST /api/IngresoProducto/RegistrarIngresoProducto` | Roles: Administrador,Contador,Comprador | Sin atributo |
| InventarioFisicoController | `POST /api/InventarioFisico/RegistrarInventarioFisico` | Roles: Administrador,Contador,Comprador | Sin atributo |
| InventarioFisicoController | `GET /api/InventarioFisico/ObtenerExistencia` | Roles: Administrador,Contador,Comprador | Sin atributo |
| MetodoPagoController | `GET /api/MetodoPago` | Roles: Administrador | Sin atributo |
| MetodoPagoController | `POST /api/MetodoPago` | Roles: Administrador | Sin atributo |
| MetodoPagoController | `PUT /api/MetodoPago/{idMetodoPago:int}` | Roles: Administrador | Sin atributo |
| MetodoPagoController | `PUT /api/MetodoPago/{idMetodoPago:int}/activar` | Roles: Administrador | Sin atributo |
| MetodoPagoController | `PUT /api/MetodoPago/{idMetodoPago:int}/desactivar` | Roles: Administrador | Sin atributo |
| PlataformaController | `GET /api/Plataforma` | Roles: Superadministrador | Sin atributo |
| PlataformaController | `PUT /api/Plataforma/empresas/{empresa:int:min(1)}/estado` | Roles: Superadministrador | Sin atributo |
| PlataformaController | `POST /api/Plataforma/empresas` | Roles: Superadministrador | Sin atributo |
| PlataformaController | `PUT /api/Plataforma/empresas/{empresa:int:min(1)}` | Roles: Superadministrador | Sin atributo |
| PlataformaController | `POST /api/Plataforma/empresas/{empresa:int:min(1)}/administradores` | Roles: Superadministrador | Sin atributo |
| PlataformaController | `PUT /api/Plataforma/empresas/{empresa:int:min(1)}/administradores/{usuario:int:min(1)}` | Roles: Superadministrador | Sin atributo |
| PlataformaController | `PUT /api/Plataforma/empresas/{empresa:int:min(1)}/administradores/{usuario:int:min(1)}/estado` | Roles: Superadministrador | Sin atributo |
| PlataformaController | `POST /api/Plataforma/empresas/{empresa:int:min(1)}/administradores/{usuario:int:min(1)}/enlace` | Roles: Superadministrador | Sin atributo |
| ProductoController | `POST /api/Producto/RegistrarProducto` | Sin atributo | Roles: Administrador,Contador,Comprador |
| ProductoController | `POST /api/Producto/EditarProducto` | Sin atributo | Roles: Administrador,Contador,Comprador |
| ProductoController | `POST /api/Producto/InhabilitarProducto` | Sin atributo | Roles: Administrador,Contador |
| ProductoController | `GET /api/Producto/ObtenerProductos` | Sin atributo | Roles: Administrador,Contador,Auxiliar,Comprador,Vendedor |
| ReportesController | `GET /api/Reportes/ObtenerBalanceGeneral` | Sin atributo | Sin atributo |
| ReportesController | `GET /api/Reportes/ObtenerLibroMayor` | Sin atributo | Sin atributo |
| ReportesController | `GET /api/Reportes/ObtenerReporteCuentaPorPagar` | Sin atributo | Sin atributo |
| SuperadministradoresController | `GET /api/Plataforma/superadministradores` | Roles: Superadministrador | Sin atributo |
| SuperadministradoresController | `POST /api/Plataforma/superadministradores/confirmacion` | Roles: Superadministrador | Sin atributo |
| SuperadministradoresController | `POST /api/Plataforma/superadministradores/ejecutar` | Roles: Superadministrador | Sin atributo |
| SuperadministradoresController | `PUT /api/Plataforma/superadministradores/datos` | Roles: Superadministrador | Sin atributo |
| TerminoPagoController | `GET /api/TerminoPago` | Roles: Administrador | Sin atributo |
| TerminoPagoController | `POST /api/TerminoPago` | Roles: Administrador | Sin atributo |
| TerminoPagoController | `PUT /api/TerminoPago/{idTerminoPago:int}` | Roles: Administrador | Sin atributo |
| TerminoPagoController | `PUT /api/TerminoPago/{idTerminoPago:int}/activar` | Roles: Administrador | Sin atributo |
| TerminoPagoController | `PUT /api/TerminoPago/{idTerminoPago:int}/desactivar` | Roles: Administrador | Sin atributo |
| UsuarioController | `GET /api/Usuario/ObtenerUsuarios` | Sin atributo | Roles: Administrador |
| UsuarioController | `GET /api/Usuario/ObtenerUsuarioPorId/{idUsuario:int}` | Sin atributo | Roles: Administrador |
| UsuarioController | `PUT /api/Usuario/EditarUsuario/{idUsuario:int}` | Sin atributo | Roles: Administrador |
| UsuarioController | `PUT /api/Usuario/CambiarEstadoUsuario/{idUsuario:int}` | Sin atributo | Roles: Administrador |
| UsuarioController | `POST /api/Usuario/AsignarRolUsuario/{idUsuario:int}` | Sin atributo | Roles: Administrador |
| UsuarioController | `GET /api/Usuario/ObtenerSolicitudesClientesPendientes` | Sin atributo | Roles: Administrador |
| UsuarioController | `PUT /api/Usuario/AprobarRegistroCliente/{idUsuario:int}` | Sin atributo | Roles: Administrador |
| UsuarioController | `POST /api/Usuario/AgregarUsuario` | Sin atributo | Roles: Administrador |
| UsuarioController | `DELETE /api/Usuario/RetirarRolUsuario/{idUsuario:int}/roles/{idRol:int}` | Sin atributo | Roles: Administrador |
| UsuarioController | `GET /api/Usuario/Catalogos` | Sin atributo | Roles: Administrador |
| UsuarioController | `POST /api/Usuario/RestablecerContrasenaUsuario/{idUsuario:int:min(1)}` | Sin atributo | Roles: Administrador |

### Seguridad/Seguridad.API/API/Controllers

| Controlador | Verbo y ruta | Autorización de clase | Autorización de acción |
|---|---|---|---|
| AdministracionUsuariosController | `POST /api/AdministracionUsuarios/Registrar` | Roles: Administrador | Sin atributo |
| AdministracionUsuariosController | `POST /api/AdministracionUsuarios/Restablecer/{idUsuario:int:min(1)}` | Roles: Administrador | Sin atributo |
| AutenticacionController | `POST /api/Autenticacion/login` | Autenticado | AllowAnonymous |
| AutenticacionController | `POST /api/Autenticacion/recuperarContrasena` | Autenticado | AllowAnonymous |
| AutenticacionController | `POST /api/Autenticacion/cambiarContrasena` | Autenticado | AllowAnonymous |
| PlataformaController | `POST /api/Plataforma/empresas/{empresa:int:min(1)}/administradores` | Roles: Superadministrador | Sin atributo |
| PlataformaController | `POST /api/Plataforma/empresas/{empresa:int:min(1)}/administradores/{usuario:int:min(1)}/enlace` | Roles: Superadministrador | Sin atributo |
| SesionController | `GET /api/Sesion` | Autenticado | Sin atributo |
| SuperadministradoresController | `GET /api/Plataforma/superadministradores` | Roles: Superadministrador | Sin atributo |
| SuperadministradoresController | `POST /api/Plataforma/superadministradores/confirmacion` | Roles: Superadministrador | Sin atributo |
| SuperadministradoresController | `POST /api/Plataforma/superadministradores/ejecutar` | Roles: Superadministrador | Sin atributo |
| SuperadministradoresController | `PUT /api/Plataforma/superadministradores/datos` | Roles: Superadministrador | Sin atributo |
| UsuarioController | `POST /api/Usuario/ObtenerInformacionUsuario` | Autenticado | Sin atributo |
| UsuarioController | `POST /api/Usuario/RegistrarUsuario` | Autenticado | AllowAnonymous |

Total de acciones HTTP declaradas extraídas: **129**. No incluye middlewares, Swagger ni servidores externos.

## Anexo B. Inventario completo de páginas Razor enrutables

Se listan sólo archivos con @page, no layout, partials ni páginas sin directiva. Ruta convencional derivada de Pages y parámetros declarados; Index admite también su ruta de carpeta. Query strings de filtros/IDs no reemplazan el contexto autenticado.

| Archivo bajo Pages | Ruta convencional | Autorización Web |
|---|---|---|
| `ActivosFijos/CalcularDepreciacion.cshtml` | `/ActivosFijos/CalcularDepreciacion` | Autenticado por convención global |
| `ActivosFijos/Listado.cshtml` | `/ActivosFijos/Listado` | Autenticado por convención global |
| `ActivosFijos/RegistrarActivo.cshtml` | `/ActivosFijos/RegistrarActivo` | Autenticado por convención global |
| `Banco/AgregarCuentaBancaria.cshtml` | `/Banco/AgregarCuentaBancaria` | Autenticado por convención global |
| `Banco/Bancos.cshtml` | `/Banco/Bancos` | Autenticado por convención global |
| `Banco/Movimientos.cshtml` | `/Banco/Movimientos` | Autenticado por convención global |
| `Banco/RegistrarPago.cshtml` | `/Banco/RegistrarPago` | Autenticado por convención global |
| `Contabilidad/Formulario_CuentaContable.cshtml` | `/Contabilidad/Formulario_CuentaContable/{id:int:min(1)?}` | Roles: Administrador,Contador,Auxiliar + convención |
| `Contabilidad/Formulario_DistribucionAnalitica.cshtml` | `/Contabilidad/Formulario_DistribucionAnalitica/{id:int:min(1)?}` | Roles: Administrador,Contador,Auxiliar + convención |
| `Contabilidad/Index_Contabilidad.cshtml` | `/Contabilidad/Index_Contabilidad` | Roles: Administrador,Contador,Auxiliar + convención |
| `Contabilidad/Listado_CuentaContable.cshtml` | `/Contabilidad/Listado_CuentaContable` | Roles: Administrador,Contador,Auxiliar + convención |
| `Contabilidad/Listado_DistribucionAnalitica.cshtml` | `/Contabilidad/Listado_DistribucionAnalitica` | Roles: Administrador,Contador,Auxiliar + convención |
| `Contacto/Agregar_Contacto.cshtml` | `/Contacto/Agregar_Contacto` | Autenticado por convención global |
| `Contacto/Detalle_Contacto.cshtml` | `/Contacto/Detalle_Contacto` | Autenticado por convención global |
| `Contacto/Editar_Contacto.cshtml` | `/Contacto/Editar_Contacto` | Autenticado por convención global |
| `Contacto/Listado_Contacto.cshtml` | `/Contacto/Listado_Contacto` | Autenticado por convención global |
| `CuentasPorCobrar/Listado.cshtml` | `/CuentasPorCobrar/Listado` | Autenticado por convención global |
| `CuentasPorPagar/CuentasPorPagar.cshtml` | `/CuentasPorPagar/CuentasPorPagar` | Autenticado por convención global |
| `Facturacion/Detalle.cshtml` | `/Facturacion/Detalle/{idFactura:int}` | Roles: Vendedor,Contador + convención |
| `Facturacion/Flujo.cshtml` | `/Facturacion/Flujo` | Roles: Vendedor,Contador + convención |
| `Facturacion/Flujo/Detalle.cshtml` | `/Facturacion/Flujo/Detalle/{idFactura:int}` | Roles: Vendedor,Contador + convención |
| `Facturacion/Listado.cshtml` | `/Facturacion/Listado` | Roles: Vendedor,Contador + convención |
| `Facturacion/Pagadas.cshtml` | `/Facturacion/Pagadas` | Roles: Contador + convención |
| `Facturacion/Pagadas/Detalle.cshtml` | `/Facturacion/Pagadas/Detalle/{idFactura:int}` | Roles: Contador + convención |
| `Facturacion/Reporte.cshtml` | `/Facturacion/Reporte` | Roles: Contador + convención |
| `Facturacion/Reporte/Detalle.cshtml` | `/Facturacion/Reporte/Detalle/{idFactura:int}` | Roles: Contador + convención |
| `Index.cshtml` | `/Index` | Autenticado por convención global |
| `Inventario/Listado.cshtml` | `/Inventario/Listado` | Roles: Administrador,Contador,Auxiliar,Comprador,Vendedor + convención |
| `MetodoPago/Agregar_MetodoPago.cshtml` | `/MetodoPago/Agregar_MetodoPago` | Autenticado por convención global |
| `MetodoPago/Editar_MetodoPago.cshtml` | `/MetodoPago/Editar_MetodoPago` | Autenticado por convención global |
| `MetodoPago/Listado_MetodoPago.cshtml` | `/MetodoPago/Listado_MetodoPago` | Autenticado por convención global |
| `Plataforma/Administrador.cshtml` | `/Plataforma/Administrador/{empresa:int?}/{id:int?}` | Roles: Superadministrador + convención |
| `Plataforma/Administradores.cshtml` | `/Plataforma/Administradores` | Roles: Superadministrador + convención |
| `Plataforma/Bitacora.cshtml` | `/Plataforma/Bitacora` | Roles: Superadministrador + convención |
| `Plataforma/Empresa.cshtml` | `/Plataforma/Empresa/{id:int?}` | Roles: Superadministrador + convención |
| `Plataforma/Empresas.cshtml` | `/Plataforma/Empresas` | Roles: Superadministrador + convención |
| `Plataforma/Index.cshtml` | `/Plataforma/Index` | Roles: Superadministrador + convención |
| `Plataforma/Superadministrador.cshtml` | `/Plataforma/Superadministrador/{id:int?}` | Roles: Superadministrador + convención |
| `Plataforma/Superadministradores.cshtml` | `/Plataforma/Superadministradores` | Roles: Superadministrador + convención |
| `Reportes/ReporteCuentasPorPagar.cshtml` | `/Reportes/ReporteCuentasPorPagar` | Autenticado por convención global |
| `Seguridad/AccesoDenegado.cshtml` | `/Seguridad/AccesoDenegado` | Autenticado por convención global |
| `Seguridad/Cambiar_Contrasena.cshtml` | `/Seguridad/Cambiar_Contrasena` | Anónimo por convención explícita |
| `Seguridad/Login.cshtml` | `/Seguridad/Login` | Anónimo por convención explícita |
| `Seguridad/Logout.cshtml` | `/Seguridad/Logout` | Anónimo por convención explícita |
| `Seguridad/Registro_aseisa.cshtml` | `/Seguridad/Registro_aseisa` | Anónimo por convención explícita |
| `Seguridad/Restablecer_Contrasena.cshtml` | `/Seguridad/Restablecer_Contrasena` | Anónimo por convención explícita |
| `TerminoPago/Agregar_TerminoPago.cshtml` | `/TerminoPago/Agregar_TerminoPago` | Autenticado por convención global |
| `TerminoPago/Editar_TerminoPago.cshtml` | `/TerminoPago/Editar_TerminoPago` | Autenticado por convención global |
| `TerminoPago/Listado_TerminoPago.cshtml` | `/TerminoPago/Listado_TerminoPago` | Autenticado por convención global |
| `Usuarios/Crear.cshtml` | `/Usuarios/Crear` | Roles: Administrador + convención |
| `Usuarios/Detalle.cshtml` | `/Usuarios/Detalle/{id:int}` | Roles: Administrador + convención |
| `Usuarios/Index.cshtml` | `/Usuarios/Index` | Roles: Administrador + convención |
| `Ventas/ventas_canceladas.cshtml` | `/Ventas/ventas_canceladas` | Autenticado por convención global |
| `Ventas/Ventas.cshtml` | `/Ventas/Ventas` | Autenticado por convención global |

Total de archivos Razor con @page: **54**. Métodos OnGet/OnPost no son rutas de API; las operaciones de cada página se describen en sección 2. El anexo no convierte Auth en un permiso por rol.
