# Contabilidad — análisis previo de CON-001 a CON-014

Fecha: 1 de diciembre de 2026. Repositorio: HectorU2026/SistemaAseisa, rama JoséCruz, revisión `e16f3ec`. Análisis estático del checkout actual, no de una base publicada. El estado de Git estaba limpio al iniciar esta revisión. Único archivo creado: este documento.

## 1. Resultado ejecutivo

CON-001 a CON-006 cuentan con SQL, modelos, interfaces, DA, Flujo, controladores, servicios HTTP y páginas Razor. No deben reconstruirse. Presentan regresiones verificables estáticamente y diferencias frente a la navegación oficial, por lo que no se certifican completas. CON-007 tiene generación automática parcial dentro de Facturación/Compras, pero no satisface el evento de pago ni todos los datos y estados oficiales. CON-008 y CON-009 carecen de mantenimiento propio. CON-010 sólo tiene tabla y lectura parcial desde reportes; no tiene apertura/cierre ni barrera de escritura general. CON-011 a CON-014 no tienen catálogos o mantenimiento propio: porcentajes sueltos y configuración de cuentas no equivalen a impuestos ni diarios.

No se ejecutaron aplicaciones, pruebas funcionales, compilaciones, SSDT, procedimientos ni conexiones SQL. No se modificaron archivos de código, Excel, SQL, configuración o datos, ni se hizo commit/push. La existencia de código se diferencia de validación integral.

### Fuente oficial y conteo

Se leyó sin modificar `C:/Users/jacru/Downloads/G1_SC603_K_Requerimientos (5).xlsx`, hoja **Contabilidad**, celdas A2:G68. Columnas: HU, título, escenario, criterio, contexto, evento y resultado. Las celdas de HU vacías heredan la HU del bloque superior.

Hay **52 escenarios con criterio definido**: 5+5+2+5+5+2+2+5+2+4+5+5+2+3. Además, **C64 contiene un 3 sin criterio/contexto/evento/resultado** bajo CON-013: es un marcador incompleto y no se inventa un escenario número 53. La matriz conserva las filas oficiales para rastreo. La extracción se realizó leyendo los tipos de celda y textos compartidos de OpenXML; no se alteró el libro.

Los números de escenarios y descripciones de la matriz son oficiales; la arquitectura, fases, controles adicionales y decisiones señaladas como propuestas son recomendaciones técnicas.

## 2. Estado por historia y capa

| HU | Función | Backend/SQL | Frontend | Pruebas/estado global |
|---|---|---|---|---|
| CON-001 | Crear distribución | Implementado, proveedor/producto por empresa, decimal y auditoría | Formulario y catálogos de Compra | Parcial respecto a navegación oficial; integración pendiente |
| CON-002 | Editar distribución | Implementado; defecto de comprobación de activo | Formulario compartido, bloqueo visual de inactiva | Parcial; sin prueba de edición concurrente |
| CON-003 | Inhabilitar distribución | Implementado; falta rechazo de registro inexistente | Listado y confirmación, Admin/Contador | Parcial; falso éxito posible vía API |
| CON-004 | Crear cuenta | Implementado, raíz/hija, clasificación, auditoría | Formulario, selector principal | Parcial; redirección incorrecta tras guardar |
| CON-005 | Editar cuenta | Implementado; riesgo de borrar categoría de flujo | Formulario compartido | Parcial; retorno inválido y contrato incompleto |
| CON-006 | Inhabilitar cuenta | Implementado, bloquea hijas activas, conserva historia | Confirmación y habilitación adicional | Disponible; pendiente aceptación/navegación y regresión |
| CON-007 | Automáticos compra/pago venta | Compra genera Activo; factura venta genera Borrador opcional; pagos no generan asiento | Consulta del asiento de factura; historial contable es placeholder | Parcial, no cumple flujo completo |
| CON-008 | Editar automático | No hay endpoint/DA/SP de edición general de asiento | No hay formulario | Pendiente |
| CON-009 | Inhabilitar automático | No hay operación contable propia; factura cambia estado de su asiento | No hay mantenimiento de asiento | Pendiente, no confundir con inactivar factura |
| CON-010 | Abrir/cerrar períodos | Tabla; consulta de provisionalidad en balance | Sin mantenimiento | Pendiente, sin bloqueo general de escrituras |
| CON-011 | Crear impuesto | Sin tabla de catálogo ni CRUD | Sin página | Pendiente |
| CON-012 | Editar impuesto | Sin CRUD | Sin página | Pendiente |
| CON-013 | Inhabilitar impuesto | Sin CRUD | Sin página | Pendiente; marcador oficial adicional vacío |
| CON-014 | Crear diario | Sin tabla/contratos/operaciones | Sin página | Pendiente |

## 3. Inventario técnico y componentes reutilizables

### 3.1. SQL autoritativo

Proyecto responsable: `ASEISA.API/BD/BD.sqlproj`. No se propone duplicar definiciones en Seguridad.API; se conserva la organización de fuente única acordada.

| Objeto | Definición actual y límite |
|---|---|
| ASIENTO_CONTABLE | Cabecera con empresa, número, fecha DATE, descripción, tipo_origen, totales DECIMAL(18,2), estado y usuario. Sin diario, contacto, FK de período, id de origen estructurado, referencia independiente, versión ni fecha de modificación. Sin UQ empresa/número u origen ni CHECK de balance. |
| DETALLE_ASIENTO | Cuenta, distribución opcional, descripción, debe/haber DECIMAL(18,2). PK(asiento,cuenta): admite varias cuentas, pero no repetir una cuenta en líneas con diferentes distribuciones/contactos. FKs simples no garantizan coincidencia de empresa entre cabecera/cuenta/distribución. Sin CHECK de importes no negativos o exclusividad debe/haber. |
| PERIODO_CONTABLE | Empresa, año/mes, intervalo, cierre/usuario y estado. Sin UQ empresa/año/mes, CHECK de mes/fechas ni mecanismo anti-solapamiento. No hay procedimiento de apertura/cierre o validación de escrituras. |
| CONFIGURACION_CONTABLE | Clave/cuenta por empresa con UQ(empresa,clave). Reutilizable. La FK de cuenta no garantiza su empresa, actividad o aptitud para movimientos; no configura diarios/distribuciones. |
| CUENTA_CONTABLE | Jerarquía, naturaleza, tipo, nivel, permite_movimientos, conciliación, impuestos decimal opcional y categoría de flujo. FK compuesta de principal/empresa sí protege la jerarquía empresarial. No hay UQ empresa/código en tabla; SP comprueba duplicados con bloqueo. |
| DISTRIBUCION_ANALITICA | Empresa, proveedor/producto, importe, fecha automática, estado, referencia/unidad y fechas. FKs simples; SP valida la pertenencia. No representa por sí sola una regla de reparto porcentual ni catálogo de centros de costo. |
| TIPO_CUENTA | Catálogo con nombre/estado; CUENTA_CONTABLE usa texto tipo_cuenta, sin FK a este catálogo. No es un diario. |
| ESTADO / BITACORA | Reutilizables; varios procedimientos anteriores dependen de IDs 1/2. Bitácora recoge actor/empresa y valores de modificaciones. No hay estados contables separados o transición central. |
| PRODUCTO | Tasas compra/venta DECIMAL(8,4), cuentas de ingreso/gasto, costo y precio. No FK a IMPUESTO. FKs de cuentas no son compuestas con empresa. |
| DETALLE_ORDEN_COMPRA | Instantánea de tasa, descuento e impuesto por línea. Reutilizar, no recalcular historia desde catálogo actual. |
| DETALLE_COTIZACION / DETALLE_VENTA / DETALLE_FACTURA | Guardan porcentajes de impuesto/descuento. La facturación copia líneas. No son un catálogo de impuestos. |
| CUENTA_BANCARIA | Dispone de id_cuenta_contable, útil para débito de cobro; validar empresa y estado antes de reutilizar. |
| EMPRESA | Tiene id_cuenta_cxc/id_cuenta_impuesto_ventas además de CONFIGURACION_CONTABLE: dos fuentes potenciales. Los generadores revisados consultan CONFIGURACION_CONTABLE. |
| DEPRECIACION / DETALLE_CONCILIACION | FKs a asiento; cualquier cambio de PK o reversión debe conservar estas dependencias. |

Procedimientos actuales de catálogos: Agregar/Editar/Inhabilitar/HabilitarDistribucionAnalitica, ObtenerDistribucionesAnaliticas; AgregarCuentaContable, AgregarCuentaContableRaiz, Editar/Inhabilitar/HabilitarCuentaContable, ConsultarCuentasContables y ObtenerCuentasContables (selector bancario existente). No crear otro catálogo de cuentas para resolver las próximas HU.

Generadores: RegistrarFacturaCompraManual y FacturarOrdenDeVenta. Operaciones que consumen o cambian sus asientos: ObtenerFactura, ConfirmarFactura, RestablecerFactura, InactivarFactura y ReactivarFactura. Cobros: RegistrarPagoCliente y RegistrarPagoFactura. Activos: CalcularDepreciacionActivo, ObtenerHistorialDepreciacion. Reportes: ObtenerLibroMayor, ObtenerBalanceGeneralTotales, ObtenerBalanceGeneralDetalle, ObtenerFlujoEfectivo y VW_AdHoc_Asientos.

Las búsquedas de referencias a ASIENTO_CONTABLE, DETALLE_ASIENTO y PERIODO_CONTABLE identificaron esas rutas. No se encontró trigger contable que imponga cuadratura, períodos o generación automática. Los triggers actuales protegen usuarios/roles/bitácora; las funciones UsuarioVigente, EsAdministradorActivo y de superadministración son reutilizables para identidad, no sustituyen una validación contable. PostDeploy sólo inicializa cuatro estados de factura; no inicializa cuentas, períodos, diarios, impuestos ni configuración de asientos.

### 3.2. API y contratos existentes

Prefijo `/api`. Todos los parámetros de empresa/actor deben seguir derivándose del servidor.

| Recurso | Rutas existentes | Protección |
|---|---|---|
| CuentaContable | GET base, GET /{id}, POST base, POST /raiz, PUT /{id}, PUT /{id}/inhabilitar y /habilitar | Admin/Contador/Auxiliar para acceso; raíz y cambios de actividad Admin/Contador |
| DistribucionAnalitica | GET base y /{id}, POST base, PUT /{id}, PUT /{id}/inhabilitar y /habilitar | Admin/Contador/Auxiliar; actividad Admin/Contador |
| Compra | POST /Compra/FacturarOrdenCompra | JWT + contexto empresarial; restricción de roles de facturación está comentada, pendiente revisar sin aplicar SES-008 |
| Cotizacion | POST /Cotizacion/FacturarOrdenDeVenta/{idCotizacion} | Admin/Vendedor/Contador |
| Factura | GET base, /{id}, /estados; PUT /{id}/confirmar, /restablecer, /inactivar, /reactivar; POST /{id}/pagos | Consulta Vendedor/Contador; mutaciones indicadas Contador |
| Banco | POST /Banco/RegistrarPagoCliente; GET /ObtenerCuentasContables | Sin Authorize declarativo; varias acciones comprueban contexto, sin autorización de rol equivalente |
| ActivoFijo | POST /RegistrarActivoFijo, /CalcularDepreciacion y GET /ObtenerHistorialDepreciacion/empresa/{idEmpresa}/activo/{idActivoFijo} | Sin Authorize declarativo; revisar actor y empresa antes de conectarlo al motor |
| Reportes | GET /Reportes/ObtenerLibroMayor, /ObtenerBalanceGeneral, /ObtenerFlujoEfectivo; ad hoc y exportaciones | Sin Authorize declarativo; rutas financieras revisadas obtienen contexto, pero falta política de rol consistente |

No existen controladores propios de Asiento, PeriodoContable, Impuesto ni DiarioContable en el árbol inspeccionado. Seguridad.API no contiene una segunda contabilidad: aporta JWT/revalidación/sesión; no trasladar allí la lógica financiera.

Capas reutilizables: ICuentaContableDA/Flujo, IDistribucionAnaliticaDA/Flujo; respectivas implementaciones en DA/Flujo; Compra, Banco, Cotizacion, Factura y Reportes con contratos actuales. Los DA de cuentas/distribuciones usan CommandType.StoredProcedure explícito, parámetros que coinciden con los SP inspeccionados y aliases de respuesta. Flujo valida DataAnnotations. Impuestos/Importe usan decimal en C#, no adoptar el double del Excel para dinero.

### 3.3. Web

Rutas Razor existentes, sin asumir que hay `/Contabilidad/Index`:

- `/Contabilidad/Index_Contabilidad`: resumen del catálogo y accesos; el «Historial de asientos» es texto de futura disponibilidad, no un listado funcional.
- `/Contabilidad/Listado_DistribucionAnalitica` y `/Contabilidad/Formulario_DistribucionAnalitica?id=...`.
- `/Contabilidad/Listado_CuentaContable` y `/Contabilidad/Formulario_CuentaContable?id=...`; raíz mediante parámetro raiz.

Servicios CuentaContableApiService/DistribucionAnaliticaApiService, bearer por petición y ApiEndPoints:UrlBase. Distribuciones reutiliza `/api/Compra/catalogos` para proveedor/producto. No eliminar esa dependencia sin alternativa compatible; un nuevo catálogo contable mínimo podría evitar que falle por cambios de Compras, pero requiere adaptación coordinada.

Reutilizar contactos.css, contabilidad.css, clases conta-*, modales de habilitación/inhabilitación, Bootstrap, validación Razor y componentes de mensajes. No se encontraron páginas/servicios de gestión de asientos, impuestos, diarios o períodos. No confundir opciones futuras de menú o texto del panel con funcionalidades terminadas. Hay textos con voseo; normalizarlos a ustedeo en una futura implementación.

## 4. Hallazgos concretos de regresión y riesgo

| Prioridad | Evidencia | Hallazgo / impacto |
|---|---|---|
| Alta | Formulario_CuentaContable.cshtml.cs, retorno de guardado | Usa RedirectToPage("./Index"), pero sólo existe Index_Contabilidad y no se encontró alias en Program. Puede persistir correctamente y fallar al generar el retorno. Corregir luego sin repetir escritura ante error de navegación. |
| Alta | CuentaContableApiService.CuentaFila, Formulario_CuentaContable, ConsultarCuentasContables, EditarCuentaContable | CategoriaFlujo existe en Request/tabla y el SP la actualiza incluso con NULL. Web no la recoge ni envía y la consulta tampoco la selecciona. Una edición ordinaria puede borrar Efectivo/Operacion/Inversion/Financiamiento, alterando Flujo de efectivo. Reconciliar lectura y preservación antes de ampliar el módulo. |
| Alta | EditarDistribucionAnalitica.sql | Comprueba JSON_VALUE(@anterior,'$.activo')='false', pero la tabla guarda id_estado; el JSON no tiene activo. El bloqueo de inactivos no funciona en SQL. Web sí lo comprueba; llamada directa puede evadirlo. |
| Alta | InhabilitarDistribucionAnalitica.sql | No verifica @anterior inexistente ni @@ROWCOUNT antes de auditar y devolver id. Un ID ajeno/inexistente puede producir falso éxito y evento sin cambio, aunque el WHERE evita modificar otra empresa. |
| Alta | PERIODO_CONTABLE y búsqueda global de referencias | Sin barrera para registrar, editar, confirmar, inactivar o reactivar asientos en período cerrado. Etiqueta provisional de balance no es protección de escritura. |
| Alta | FacturarOrdenDeVenta | Si no hay CUENTA_CXC crea factura sin asiento. Si faltan cuentas de ingreso/IVA puede crear detalle incompleto mientras cabecera dice total_debe=total_haber. ConfirmarFactura detecta descuadre después, no en la generación. |
| Alta | RegistrarFacturaCompraManual | Genera asiento Activo, no Borrador; usa fecha factura, exige recepción, crea CxP incluso a contado. No valida período ni cuenta vigente/empresa de cada línea. Lecturas iniciales/duplicado se hacen antes de BEGIN TRAN. UPDATE condicional de OC dentro de transacción actúa como defensa de estado: no afirmar duplicado inevitable, pero llevar toda la validación a una unidad atómica verificable. |
| Alta | Reportes de balance | Suman detalles sin filtrar estado del asiento y sin exigir ac.id_empresa=cc.id_empresa. Con datos cruzados admitidos por FKs simples, el aislamiento de cuentas no basta. Incluyen Borrador/inactivos; afectan saldos oficiales. |
| Alta | LibroMayor/FlujoEfectivo | Excluyen sólo Borrador: cualquier otro estado, incluso Cancelado/Inactivo futuro, podría entrar en resultados. Definir whitelist de estados efectivos antes de CON-009. |
| Alta | InactivarFactura | Cuando era Emitida devuelve el asiento a Borrador, sin contrapartida de reversión. Conflicta con inmutabilidad/reversión propuesta y con reportes que incluyen borradores. No cambiar unilateralmente: coordinar Facturación/Reportes. |
| Media | Banco/ActivoFijo/ReportesController y Program API | No hay política global obligatoria ni Authorize uniforme. Contexto manual no equivale a permiso de rol. Activos recibe empresa en contrato/ruta; validar antes de integrar. Esto no autoriza aplicar SES-008. |
| Media | Cuentas/distribuciones, SQL y Web | Estados 1/2 fijos; catálogos no garantizan esas equivalencias por esquema. Reemplazar por nombres/catálogo, con contratos coherentes. |
| Media | FiltroCuentaContable | HabilitarCuentaContable emite 51411/51412 y el filtro local no los clasifica. Revisar interacción con traductor central para obtener conflicto controlado, no asumir 500 sin ejecución. |
| Media | Ediciones cuenta/distribución | Bloqueos SQL serializan escrituras, pero no hay versión esperada: último guardado puede sobrescribir cambios. Proponer control optimista sin confundirlo con los locks existentes. |
| Media | Distribuciones y flujos | SQL requiere proveedor/producto activos incluso en edición de historia; Web sólo ofrece activos. Falta decisión sobre conservar asociación histórica inactiva. |
| Media | Importes e impuestos | Se permiten importes de distribución e impuestos de cuenta negativos dentro de rango. Excel no define límites/unidad: decidir, no cambiar arbitrariamente. |
| Media | DistribucionAnaliticaApiService.ObtenerAsync | Un JSON null exitoso se convierte en lista vacía; distinguir contrato inválido de ausencia real. Manejo local técnico puede no distinguir 503 o resultado incierto de escritura. |

CON-001/002 y cancelaciones vuelven al listado de distribución, no al Index de Contabilidad solicitado. El formulario de cuenta cancela al listado. Son diferencias de aceptación, no necesariamente defectos de seguridad: acordar navegación consistente. EditarCuentaContable no acepta cambiar estado aunque CON-005 lo menciona; existen acciones de actividad separadas con roles más restrictivos. Mantener esa separación hasta decisión explícita.

## 5. Integraciones: eventos reales, existentes y pendientes

| Módulo | Evidencia actual | Consecuencia para CON-007 |
|---|---|---|
| Compras | Agregar/EditarCompra guardan orden/líneas y bitácora; sin asiento. RegistrarFacturaCompraManual crea CxP + asiento y marca Facturada | La operación más cercana a «compra finalizada» hoy es reconocer la factura de compra, no cotización, enviada ni confirmación de orden. Confirmar funcionalmente si la recepción previa es requisito. |
| Ventas | FacturarOrdenDeVenta transforma orden de venta en venta/factura, copia impuestos y opcionalmente crea AST-FAC-id | Es reconocimiento de factura, no cobro. No reutilizarlo como si registrara pago. |
| Facturación | ConfirmarFactura exige asiento cuadrado y lo lleva a Emitida. ObtenerFactura devuelve cabecera/líneas contables vinculadas por nombre | Reutilizar lectura/validación; no hay FK de factura→asiento. Crear una gestión genérica sin duplicar generación ni romper confirmación. |
| Bancos | BAN-003 encaja con POST Banco/RegistrarPagoCliente → RegistrarPagoCliente: PAGO_CLIENTE, CxC, saldo de banco, MOVIMIENTO_BANCARIO, BITACORA en transacción | Es el evento de pago de venta más explícito de CON-007. Falta asiento. Debe generarse una sola vez por id_pago_cliente y distinguir cobros parciales. |
| Cuentas por cobrar | Se actualiza en cobros. RegistrarPagoFactura crea PAGO_CLIENTE sin cuenta bancaria, actualiza factura/CxC, sin asiento ni movimiento bancario | Segunda entrada de cobro; definir si se integra al mismo evento o se exige banco/caja. Evitar dos asientos por un único cobro visto desde dos pantallas. |
| Cuentas por pagar | Obligación creada por factura compra; tabla PAGO_PROVEEDOR existe. No se identificó generador contable de pago proveedor | No implementar pago paralelo; coordinar alcance futuro y evitar confundir factura de compra con su pago. |
| Inventario | Cuentas/tasas en producto y recepción/movimientos existentes, sin generador de asientos encontrado en esos SP | No contabilizar cada recepción además de factura sin regla de devengo/valoración definida. |
| Activos | CalcularDepreciacionActivo guarda DEPRECIACION.id_asiento=NULL | Esquema preparado parcialmente, no contabilización de depreciación implementada. |
| Reportes | Libro mayor, balance, flujo y vista ad hoc consumen asientos | Alinear estados y empresa antes de exponer cancelación/contabilización; conservar montos históricos. |

### Evento recomendado (propuesta, requiere decisión)

Compra: reconocimiento confirmado de factura/obligación por la operación del servidor acordada, con origen estructurado. No generar por registro de orden. El momento exacto y tratamiento a contado deben acordarse con responsable financiero.

Pago venta: PAGO_CLIENTE confirmado dentro de la transacción de cobro; una clave de origen por pago. Reconocimiento de ingreso/IVA de factura y cancelación de CxC por cobro son hechos diferentes. No abonar ventas/IVA dos veces al cobrar una factura ya reconocida. Propuesta usual: débito banco/caja y crédito CxC por importe cobrado; no se declara regla oficial del Excel ni se modifica código.

Si falta configuración, el Excel pide advertencia, pero no define si se revierte el negocio o se persiste el pago/compra y queda contabilización pendiente. Debe decidirse antes de implementar; no permitir éxito silencioso ni duplicar operaciones al reintentar.

## 6. Reglas oficiales frente a modelo y propuestas

| Regla solicitada | Estado actual | Recomendación (no implementada) |
|---|---|---|
| Cabecera y múltiples líneas | Sí, con PK restrictiva por cuenta | Identificador de línea o número por asiento si se requiere repetir cuenta/distribución; evaluar migración antes de tocar PK |
| Débitos = créditos | Totales cabecera sin CHECK; ConfirmarFactura sí suma líneas | Validar líneas y cabecera al guardar/generar/contabilizar; no aceptar ambos lados positivos o negativos sin regla |
| Generación Borrador | Factura venta sí; compra Activo | Unificar semántica sin renombrar estados existentes a ciegas |
| Referencia/contacto/diario | Sin campos completos de HU | Añadir vínculos mínimos; contacto puede ser proveedor o cliente, decidir alcance (Excel dice proveedor incluso para pago de venta) |
| Distribución analítica | FK opcional, generador venta inserta NULL | Regla de selección/configuración por operación y cuándo es obligatoria |
| Origen e idempotencia | tipo_origen y número con id embebido | ID/clave de operación, unicidad empresarial y transacción; conservar correspondencia histórica |
| Configuración empresarial | Tabla de claves y cuentas producto/empresa | Una fuente canónica, validación de empresa/activo/permite_movimientos, diario y distribución por operación |
| Contabilización definitiva | Emitida en Facturación; Activo en Compras | Definir estados efectivos y transición explícita; roles según HU, no SES-008 |
| Inhabilitación/reversión | No hay gestión genérica; factura muta estado | Cancelar borrador sin borrarlo; asiento contabilizado debe revertirse si se adopta inmutabilidad. Esta reversión es propuesta, no texto explícito de CON-009 |
| Períodos cerrados | Tabla sin guardas generales | Servicio/SP común llamado en cada escritura, mismo bloqueo que cierre; validar fecha anterior y nueva en edición |
| Historia de impuestos | Tasas en líneas; cuentas actuales consultadas al generar | Catálogo sin recálculo retroactivo; snapshots de tasa/base/importes y cuentas/documento al reconocer |
| Decimal | Ya mayoritariamente decimal/DECIMAL | Mantener; double del Excel es descripción, no exigirlo para moneda |
| Auditoría/concurrencia | Catálogos transaccionales; factura rowversion; asiento sin versión | Reutilizar BITACORA y rowversion para nuevos mantenimientos; no registrar éxito que no ocurrió |
| Aislamiento | WHERE por empresa en catálogos; FK compuesta sólo en algunas relaciones | Validar todas las referencias y lectura de reportes por empresa; no confiar en FK simple |

## 7. Matriz de trazabilidad de los 52 escenarios

Leyenda: **E** = código existente revisado, sin ejecución de aceptación en esta tarea; **P** = parcial o con diferencia concreta; **N** = pendiente de implementación. En todas las filas la prueba integral está pendiente. El criterio se reproduce desde la columna D del Excel; la fila permite consultar E–G para evento/resultado exactos. No se declara «completo» por compilación previa.

| HU | Esc. | Fila Excel | Criterio oficial | Backend | Web / brecha principal | Estado |
| CON-001 | 1 | 3 | Creación de distribución analítica exitosa | Validación y operación existentes | Guarda; retorna al listado, no al Index oficial | P |
| CON-001 | 2 | 4 | Creación de distribución analítica incorrecta | Validación y operación existentes | Formulario/listado existentes; aceptación pendiente | E |
| CON-001 | 3 | 5 | Creación de distribución analítica en blanco | Validación y operación existentes | Formulario/listado existentes; aceptación pendiente | E |
| CON-001 | 4 | 6 | Se pone palabras en campo importe | Validación y operación existentes | Formulario/listado existentes; aceptación pendiente | E |
| CON-001 | 5 | 7 | Se cancela creación de distribución analítica | No requiere escritura | Cancelación al listado o cierre del modal; contrastar destino oficial | P |
| CON-002 | 1 | 9 | Edición de distribución analítica exitosa | Validación y operación existentes | Edición; comprobación SQL activo incorrecta | P |
| CON-002 | 2 | 10 | Edición de distribución analítica incorrecta | Validación y operación existentes | Formulario/listado existentes; aceptación pendiente | E |
| CON-002 | 3 | 11 | Edición de distribución analítica en blanco | Validación y operación existentes | Formulario/listado existentes; aceptación pendiente | E |
| CON-002 | 4 | 12 | Se pone palabras en campo importe | Validación y operación existentes | Formulario/listado existentes; aceptación pendiente | E |
| CON-002 | 5 | 13 | Se cancela edición de distribución analítica | No requiere escritura | Cancelación al listado o cierre del modal; contrastar destino oficial | P |
| CON-003 | 1 | 15 | Inhabilitación de distribución analítica exitosa | Validación y operación existentes | Modal; falso éxito posible con ID inexistente | P |
| CON-003 | 2 | 16 | Cancelación de la inhabilitación | No requiere escritura | Cancelación al listado o cierre del modal; contrastar destino oficial | P |
| CON-004 | 1 | 18 | Creación de cuenta contable exitosa | Validación y operación existentes | Guarda; retorno ./Index inexistente | P |
| CON-004 | 2 | 19 | Creación de cuenta contable incorrecta | Validación y operación existentes | Formulario/listado existentes; aceptación pendiente | E |
| CON-004 | 3 | 20 | Creación de cuenta contable en blanco | Validación y operación existentes | Formulario/listado existentes; aceptación pendiente | E |
| CON-004 | 4 | 21 | Se pone palabras en campo impuestos | Validación y operación existentes | Formulario/listado existentes; aceptación pendiente | E |
| CON-004 | 5 | 22 | Se cancela creación de cuenta contable | No requiere escritura | Cancelación al listado o cierre del modal; contrastar destino oficial | P |
| CON-005 | 1 | 24 | Edición de cuenta contable exitosa | Validación y operación existentes | Retorno inexistente; categoria_flujo puede borrarse | P |
| CON-005 | 2 | 25 | Edición de cuenta contable incorrecta | Validación y operación existentes | Formulario/listado existentes; aceptación pendiente; falta preservar CategoriaFlujo | E |
| CON-005 | 3 | 26 | Edición de cuenta contable en blanco | Validación y operación existentes | Formulario/listado existentes; aceptación pendiente; falta preservar CategoriaFlujo | E |
| CON-005 | 4 | 27 | Se pone palabras en campo impuestos | Validación y operación existentes | Formulario/listado existentes; aceptación pendiente; falta preservar CategoriaFlujo | E |
| CON-005 | 5 | 28 | Se cancela edición de cuenta contable | No requiere escritura | Cancelación al listado o cierre del modal; contrastar destino oficial; falta preservar CategoriaFlujo | P |
| CON-006 | 1 | 30 | Inhabilitación de cuenta contable exitosa | Validación y operación existentes | Modal y backend; confirmar navegación y estados fijos | P |
| CON-006 | 2 | 31 | Cancelación de la inhabilitación | No requiere escritura | Cancelación al listado o cierre del modal; contrastar destino oficial | P |
| CON-007 | 1 | 33 | Generación automática de asiento exitosa | Compra Activo / factura Borrador; pago sin asiento | Sin historial contable ni advertencia completa oficial | P |
| CON-007 | 2 | 34 | Generación automática fallida por falta de configuración de cuentas | Compra rechaza algunas cuentas; venta puede omitir asiento | Sin historial contable ni advertencia completa oficial | P |
| CON-008 | 1 | 36 | Edición de asiento automático exitosa | Sin edición general de asiento | Sin interfaz específica | N |
| CON-008 | 2 | 37 | Edición de asiento automático incorrecta | Sin edición general de asiento | Sin interfaz específica | N |
| CON-008 | 3 | 38 | Edición de asiento automático en blanco | Sin edición general de asiento | Sin interfaz específica | N |
| CON-008 | 4 | 39 | Se pone palabras en campos numéricos | Sin edición general de asiento | Sin interfaz específica | N |
| CON-008 | 5 | 40 | Se cancela edición de asiento automático | Sin edición general de asiento | Sin interfaz específica | N |
| CON-009 | 1 | 42 | Inhabilitación de asiento automático exitosa | Sin inhabilitación general de asiento | Sin interfaz específica | N |
| CON-009 | 2 | 43 | Cancelación de la inhabilitación | Sin inhabilitación general de asiento | Sin interfaz específica | N |
| CON-010 | 1 | 45 | Cierre de período contable exitoso | Sólo tabla; sin apertura/cierre/bloqueo | Sin interfaz específica | N |
| CON-010 | 2 | 46 | Apertura de período contable exitosa | Sólo tabla; sin apertura/cierre/bloqueo | Sin interfaz específica | N |
| CON-010 | 3 | 47 | Cancelación del cambio de estado | Sólo tabla; sin apertura/cierre/bloqueo | Sin interfaz específica | N |
| CON-010 | 4 | 48 | Bloqueo de alteraciones en período cerrado | Sólo tabla; sin apertura/cierre/bloqueo | Sin interfaz específica | N |
| CON-011 | 1 | 50 | Creación de impuesto exitosa | Sin catálogo/CRUD impuesto | Sin interfaz específica | N |
| CON-011 | 2 | 51 | Creación de impuesto incorrecta | Sin catálogo/CRUD impuesto | Sin interfaz específica | N |
| CON-011 | 3 | 52 | Creación de impuesto en blanco | Sin catálogo/CRUD impuesto | Sin interfaz específica | N |
| CON-011 | 4 | 53 | Se pone palabras en campo importe | Sin catálogo/CRUD impuesto | Sin interfaz específica | N |
| CON-011 | 5 | 54 | Se cancela creación de impuesto | Sin catálogo/CRUD impuesto | Sin interfaz específica | N |
| CON-012 | 1 | 56 | Edición de impuesto exitosa | Sin catálogo/edición impuesto | Sin interfaz específica | N |
| CON-012 | 2 | 57 | Edición de impuesto incorrecta | Sin catálogo/edición impuesto | Sin interfaz específica | N |
| CON-012 | 3 | 58 | Edición de impuesto en blanco | Sin catálogo/edición impuesto | Sin interfaz específica | N |
| CON-012 | 4 | 59 | Se pone palabras en campo importe | Sin catálogo/edición impuesto | Sin interfaz específica | N |
| CON-012 | 5 | 60 | Se cancela edición de impuesto | Sin catálogo/edición impuesto | Sin interfaz específica | N |
| CON-013 | 1 | 62 | Inhabilitación de impuesto exitosa | Sin catálogo/inhabilitación impuesto | Sin interfaz específica | N |
| CON-013 | 2 | 63 | Cancelación de la inhabilitación | Sin catálogo/inhabilitación impuesto | Sin interfaz específica | N |
| CON-014 | 1 | 66 | Creación de diario exitosa | Sin tabla ni creación diario | Sin interfaz específica | N |
| CON-014 | 2 | 67 | Creación de diario incorrecta | Sin tabla ni creación diario | Sin interfaz específica | N |
| CON-014 | 3 | 68 | Se cancela la creación del diario | Sin tabla ni creación diario | Sin interfaz específica | N |

## 8. Decisiones funcionales necesarias antes de implementar

1. **Compra finalizada:** confirmar reconocimiento al registrar/confirmar factura de compra, requisito de recepción y diferencia contado/crédito. La orden sola no devenga automáticamente. No resolver unilateralmente el bloqueo ya documentado en MODULO-COMPRAS.md.
2. **Pago de venta:** confirmar BAN-003 como entrada principal y coordinar RegistrarPagoFactura. Definir banco/caja para cobros sin cuenta bancaria, parciales, devoluciones y unicidad por pago. No confundirlo con facturación.
3. **Falta de configuración:** elegir transacción completa rechazada o negocio persistido con contabilización pendiente explícita y reintento idempotente. CON-007.2 sólo define la alerta, no la política transaccional.
4. **Estados contables:** Borrador, contabilizado definitivo y Cancelado; compatibilidad con Activo/Emitida heredados. CON-008 permite editar Estado, pero no dice que se pueda reactivar o editar cualquier asiento definitivo. Proponer acciones de contabilización separadas y correcciones por reversión; requiere aprobación funcional.
5. **Distribución/contacto:** CON-007 menciona proveedor incluso para cobro de venta. Decidir cliente/proveedor según origen, obligatoriedad de distribución, asignación por línea y valores por defecto. No inventar una distribución ni escoger TOP 1 arbitrario.
6. **Impuestos:** el Excel dice Importe, sin aclarar porcentaje o monto fijo, precisión, límites, alcance global/empresa y compra/venta. Hoy producto usa porcentajes; proponer catálogo por empresa y tasas, pero aprobar la interpretación. No convertir sin autorización los valores de CUENTA_CONTABLE.impuestos a un FK.
7. **Diarios:** definir tipos admitidos y alcance/unicidad de nombre/prefijo. El Excel exige cuenta de efectivo, ganancias y pérdidas para todos; aclarar su pertinencia para diarios de compras/ventas y si se aplicarán según tipo. Mientras no se aclare, no retirar obligatorios oficiales. No hay HU de creación manual de asiento: determinar dónde retorna CON-014 al hablar de «creación del asiento» (flujo automático/configuración o futuro formulario manual).
8. **Períodos:** frecuencia mensual, zona horaria/fecha de negocio, período inexistente (propuesta: denegar), solapamientos, reapertura y qué condiciones impiden cierre (borradores/asientos pendientes/descuadres). Excel autoriza abrir/cerrar a Admin/Contador; no agregar bloqueo irreversible ni permiso externo sin decisión.
9. **Cuenta/distribución usadas:** al inhabilitar, mantener historia y decidir bloqueo si son configuración predeterminada activa. Conservar las reglas legítimas de otros módulos. Acordar si nombres/tipos deben mostrarse históricamente o pueden reflejar el catálogo actual.
10. **Navegación y mensajes:** Excel pide Index Contabilidad y texto específico; Web usa listados y mensajes de validación por campo. Corregir la ruta realmente inválida de cuenta y acordar destinos coherentes; no considerar un 404 posterior al guardado como operación SQL fallida. Normalizar ustedeo sin modificar automáticamente textos oficiales del libro.
11. **Multimoneda:** asientos no guardan moneda/tipo de cambio; FACTURA sí. Definir contabilización en moneda base, fecha de tasa y diferencias cambiarias antes de integrar USD. Los decimales por sí solos no resuelven conversión.

El Excel usa double, RFN/RNF con numeración mixta y en CON-012 dice modificar Id. Se propone decimal y mantener IDs inmutables; son correcciones técnicas explícitas, no alteraciones silenciosas del requerimiento. Resolver C64 sin definición con la persona responsable del documento.

## 9. Arquitectura y orden recomendado

El orden propuesto por el usuario es viable, añadiendo una fase inicial corta de reconciliación y haciendo que el control de reportes se entregue junto al motor contable, no después de habilitar cancelaciones.

### Fase 0 — Reconciliar lo existente y acordar contratos

Corregir después de autorización los cuatro defectos de alta prioridad de CON-001 a CON-006: retorno inválido, preservación CategoriaFlujo, activo de distribución e inexistencia al inhabilitar. Alinear estados por catálogo y errores conocidos. Inventariar datos históricos con consultas autorizadas antes de proponer migración. Resolver decisiones de eventos, impuestos, diarios, moneda, estados y falla de configuración. Confirmar pruebas de regresión de los seis mantenimientos.

### Fase 1 — Impuestos (CON-011 a CON-013)

Catálogo mínimo con identidad, empresa (si se aprueba), nombre, valor/tasa, estado y versión. CRUD/inhabilitación sin borrar historia. Usar modelos/DA/Flujo/controlador y servicios Razor con el patrón actual. Integrar selección en producto sólo por dependencia indispensable acordada con Inventario; preservar tasas numéricas históricas en líneas y contratos vigentes. No basta crear el mantenimiento si Inventario sigue desconectado: declarar integración pendiente hasta adaptarlo coordinadamente.

### Fase 2 — Diarios y configuración (CON-014)

Catálogo y creación de diarios, referencias de cuentas válidas de la misma empresa, prefijo y secuencia segura. Reutilizar CONFIGURACION_CONTABLE para cuentas por tipo de evento y añadir referencia a diario/distribución cuando se defina; evitar dos fuentes empresariales de configuración. UI pequeña de diarios/configuración y retorno local al flujo acordado. No crear un segundo catálogo de cuentas.

### Fase 3 — Períodos (CON-010)

Mantenimiento abrir/cerrar con versión, auditoría y confirmación. Garantizar intervalos válidos y no solapados por empresa. Un SP de validación de período utilizado **dentro de la misma transacción** de cada escritura debe coordinar sus locks con cierre/reapertura. No sirve comprobarlo en C# y escribir después sin protección. En edición validar también fecha original, no permitir trasladar un asiento fuera de un mes cerrado para evadirlo. Definir cómo tratar período inexistente antes de activar guardas.

### Fase 4 — Núcleo de asientos y lectura (CON-007 a CON-009)

Un servicio contable del dominio en ASEISA.API, sin microservicio ni endpoint público para forzar generación arbitraria. Guardado transaccional cabecera/líneas, validación de balance y empresa, origen único y versión. Listado/historial, detalle, edición de borradores, cancelar y contabilizar mediante acciones controladas. Reversión de definitivos sólo si se aprueba como regla; preservar referencias de conciliación/depreciación y factura.

Alinear simultáneamente estado efectivo y empresa en LibroMayor, Balance, Flujo y consultas relacionadas. No habilitar Cancelado si los reportes lo seguirán sumando. Los estados del documento comercial y los estados del asiento deben estar relacionados por una regla explícita, no ser sinónimos.

### Fase 5 — Automatización coordinada (CON-007)

Integrar el evento aprobado de compra y pago de venta en sus transacciones existentes. Evitar envolver escrituras confirmadas en un segundo paso HTTP no atómico y evitar triggers que dupliquen los generadores actuales. Proponer un SP interno de generación reutilizable, con origen y fecha, que reciba datos de servidor y valide diario/cuentas/distribución/período. Si se adopta procesamiento posterior, exigir persistencia del pendiente y unicidad, no una tarea en memoria.

Preservar reconocimiento de factura ya existente y registrar el cobro contra CxC; no duplicar ingreso/IVA. Las dos entradas de pago deben converger en el mismo identificador de origen. Determinar la estrategia de datos previos sin regenerar todos los asientos de producción.

### Fase 6 — Aceptación y despliegue autorizado

Completar 52 escenarios oficiales y ampliaciones de seguridad/concurrencia. Compilar Web/API y DACPAC con herramientas SQL disponibles; revisar diff de esquema y respaldo/reversión para cualquier migración. Sólo con autorización posterior publicar en entorno sintético, ejecutar pruebas y posteriormente planificar producción. Esta etapa de análisis no ejecuta ninguno de esos cambios.

## 10. Cambios SQL candidatos (no implementados)

- Tablas nuevas IMPUESTO y DIARIO_CONTABLE sólo porque no existen catálogos equivalentes; mínimo de campos después de aprobar semántica.
- Extender ASIENTO_CONTABLE con diario, referencia/contacto según decisión, origen estructurado, versión/fecha de modificación y, si se aprueba reversión, referencia de asiento revertido. Evaluar moneda base/tasa.
- Restricción de unicidad por empresa y origen; secuencias de diario protegidas por transacción. Reconciliar primero duplicados existentes y prefijos AST-FAC/AST-CXP, sin eliminarlos.
- DETALLE_ASIENTO: si se requieren líneas repetidas por cuenta, nueva clave de línea; migración explícita con análisis de FKs/lectores antes de reemplazar PK. FKs o validaciones empresariales compuestas para cuentas y distribuciones, checks monetarios. La suma entre filas requiere SP transaccional, no un CHECK simple de cabecera.
- PERIODO_CONTABLE: checks de mes/intervalo y unicidad mensual si se aprueba; SP de apertura/cierre/consulta/guardia con no solapamiento. Mantener historial de reaperturas en BITACORA.
- CONFIGURACION_CONTABLE: conservar clave/empresa; validar empresa y actividad de cuenta y configuración de diario/distribución sin repetir reglas en cada pantalla. Revisar la duplicación con EMPRESA.
- Procedimientos de impuestos/diarios y asientos; adaptar sólo después los generadores, operaciones de factura y cobros acordados. Mantener las transacciones actuales y agregar cuadratura/idempotencia/guardia comunes.
- Reparar procedimientos de catálogos afectados, seleccionar/preservar CategoriaFlujo, y alinear filtros de estados y empresa de reportes.
- Catálogos iniciales idempotentes por nombre/clave; ningún estado/cuenta/diario con IDs fijos. No rellenar configuración financiera de una empresa real con valores ficticios.

No se necesita cambiar SQL de usuarios ni Seguridad.API para almacenar lógica financiera. Las referencias SQL secundarias, si se añaden para lectura de objetos compartidos, deben seguir siendo None enlazadas a la fuente autoritativa; no crear otro DACPAC publicable.

## 11. Organización propuesta de interfaces y archivos

Mantener el diseño de los mantenimientos actuales y un panel contable real con accesos por autorización existente. No implementar el menú de SES-008.

| Apartado | Pantallas propuestas | Comportamiento |
|---|---|---|
| Catálogo | Listados/formularios ya existentes | Corregir regresiones sin reconstrucción; navegación consistente |
| Impuestos | Listado, formulario crear/editar y modal inhabilitar | Tres HU en un mantenimiento, validaciones por campo |
| Diarios | Listado y formulario/diálogo crear | Cuentas de empresa, prefijo y retorno al flujo local permitido |
| Períodos | Listado por año, abrir/cerrar con modal | Fecha, estado, cierre/actor e historial; Admin/Contador |
| Asientos | Historial con filtros, detalle y edición de borrador | Origen visible, diario, líneas, balance, versión y acciones permitidas |
| Configuración | Sección de cuentas/diario/distribución por operación | Explicar falta de configuración; reutilizar selectores de cuentas |

No crear catorce pantallas independientes. Mantener los servicios HTTP con bearer, sin reintentar escrituras, errores seguros y antifalsificación. 401 sesión, 403 permisos, 404 registro de otra empresa/inexistente, 400 validación y 409 versión/estado/período cerrado, 503 dependencia técnica; el código definitivo debe seguir la convención central y no exponer SQL.

### Archivos existentes previsiblemente afectados

- `ASEISA.API/BD/BD.sqlproj`; tablas ASIENTO_CONTABLE, DETALLE_ASIENTO, PERIODO_CONTABLE, CONFIGURACION_CONTABLE y relaciones de producto/cuenta cuando se aprueben; procedimientos/vistas identificados en apartados 3–5.
- `ASEISA.API/API/Controllers/CuentaContableController.cs`, `DistribucionAnaliticaController.cs`; interfaces, modelos, DA y Flujo respectivos para regresiones/contratos.
- Nuevos contratos/capas/controladores de Impuesto, DiarioContable, PeriodoContable y AsientoContable, con registro de dependencias en Program.cs; nombres propuestos, no archivos creados.
- `ASEISA.Web/Web/Servicios/CuentaContableApiService.cs`, `DistribucionAnaliticaApiService.cs`; `Pages/Contabilidad` existentes, `wwwroot/css/contabilidad.css`; nuevos servicios y páginas de los cuatro apartados según la organización anterior. Reutilizar estilos, no duplicar contactos.css.
- Contratos y llamadas de CompraDA, BancoDA, FacturaDA, CotizacionDA y generadores SQL sólo en la fase de integración acordada. Controles de Banco/Activos/Reportes por dependencias identificadas, no cambios masivos de módulos ajenos.
- Manejo central de errores y revalidación: reutilización; añadir traducciones contables por procedimiento/código cuando corresponda, sin cambiar la semántica global para ocultar un error local.
- Pruebas nuevas y documentación de configuración/despliegue en fase autorizada. El único archivo creado ahora es este informe.

## 12. Plan de pruebas

### Estado de evidencia

No se ejecutó ninguno de los 52 escenarios desde API/SQL/navegador en esta revisión. Se inspeccionó código de pruebas existente; hay cobertura transversal de traducción de errores de distribución en PruebasManejoErrores, pero no se identificó una suite de aceptación que demuestre las 14 HU. Compilaciones de tareas previas no certifican este checkout integrado. No se intentó ejecutar ensamblados previamente bloqueados por Smart App Control.

### Aisladas, antes de SQL

- Modelos: obligatorios, nulos, espacios, importes/tasas, límites y precisión decimal; distinguir borrador parcial de operación inválida.
- Motor: varias líneas, igualdad exacta debe/haber, descuadre por centavos, líneas negativas o doble lado, selección por empresa/estado, origen único y distribución.
- Web/HTTP simulado: 52 escenarios con sus destinos/mensajes, cancelación sin escritura, POST-Redirect-GET, preservación ante error y resultados inciertos; IDs/empresa/actor no confiables.
- Regressiones CON-001–006: retorno real, Codigo fijo, CategoriaFlujo no borrada, inactiva por API rechazada, inexistencia no auditada como éxito, habilitación con error conocido y catálogos históricos.
- Autorización: Admin/Contador/Auxiliar según cada HU, Cliente y plataforma excluidos del ámbito empresarial, multirrol con permisos vigentes y revocación entre solicitudes. No basarse sólo en menú.

### Integración SQL en base sintética aislada (requiere autorización posterior)

Datos: empresas A/B, cuentas bancarias/efectivo/CxC/CxP/ingreso/gasto/IVA de cada una, diarios con prefijos, impuestos 0/4/13 según interpretación aprobada, distribuciones, período abierto y cerrado, usuarios de los roles oficiales. Resolver IDs desde registros creados, no usar producción ni asumir 1/2.

1. Ejecutar los 52 escenarios oficiales de la matriz, registrar HTTP, estado anterior/nuevo, una auditoría por éxito y navegación. El marcador vacío C64 no se inventa.
2. Dos peticiones simultáneas del mismo origen: un asiento; dos pagos parciales distintos: dos asientos, no una restricción que prohíba pagos legítimos. Reintento después de timeout devuelve/reconoce el resultado previo.
3. Cerrar período mientras se genera/edita/contabiliza/cancela: resultado serializable, sin movimiento posterior al cierre. Cambio de fecha no evade el período original. Reapertura sólo roles válidos y auditada.
4. Compra en cotización/enviada/orden sin asiento; evento de factura acordado produce Borrador una sola vez, con datos del servidor, cuentas y descuentos/IVA correctos. Pruebas contado/crédito, recepción y falta de configuración según decisión.
5. Pago BAN-003: saldo CxC, banco, movimiento, asiento y auditoría consistentes; pago vía Factura también según estrategia común. No duplicar ingreso/IVA ni mantener saldos divergentes entre FACTURA/CxC por usar entradas distintas.
6. IVA/tasas históricas: editar/inhabilitar catálogo o producto no cambia documentos anteriores ni reportes ya contabilizados. Selecciones nuevas excluyen inactivos, detalle conserva historia.
7. Reportes: borrador/cancelado no entran en saldos definitivos según regla aprobada; contabilizado/reversión sí correctamente, balance=mayor, flujo conforme a categoría preservada. Inserción sintética de referencias cruzadas debe rechazarse o no filtrarse a otra empresa.
8. Asiento de más de dos líneas, misma cuenta en distribuciones distintas si se aprueba; sumas de cabecera reconciliadas con detalle, condiciones contables protegidas también desde llamada directa a SP.
9. Migración: inventario de asientos heredados Activo/Emitida, origen por prefijo y duplicados, copia sintética para ensayar transformaciones sin borrar datos ni recontabilizar producción.

### Navegador y operativa

Verificar formularios, modales, catálogos vacíos/desconectados, accesos por URL directa, enlaces locales, mensajes específicos, cancelación sin cambios y retorno válido. Aceptar 52 escenarios con evidencia antes de declarar completo. Compilar aplicaciones y proyecto SQL antes de proponer publicación; no basta analizador sintáctico. Conservar bloqueo de Windows y usar únicamente un entorno autorizado cuando se disponga de él.

## 13. Cierre del análisis

El siguiente encargo de implementación debería aprobar primero las decisiones del apartado 8 y la fase 0. Después puede seguir Impuestos → Diarios/configuración → Períodos → Gestión de asientos/reportes → Automatización compra/cobro, preservando el trabajo de otros responsables. No continuar automáticamente a implementación a partir de este documento.