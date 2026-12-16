# SES-008 — Seguridad, roles y permisos

> Estado vigente: consulte «Cierre técnico final» al final de este documento. Los resultados anteriores se conservan como evidencia histórica.

## Fuente y revisión inicial

Excel oficial: `G1_SC603_K_Requerimientos (5).xlsx`, leído sin modificarlo. Matriz registrada antes de implementar cambios funcionales. El análisis SES-008-ANALISIS.md es histórico (29 de noviembre) y no representa los módulos integrados actualmente.

## Matriz oficial por historia

| Hoja / HU | Roles que declara la historia | Escenarios | Funcionalidad oficial |
|---|---|---:|---|
| Inicio de Sesión / SES-001 | administrador, contador, vendedor, auxiliar, cliente final | 6 | Como administrador, contador, vendedor, auxiliar o cliente final quiero iniciar sesion con mi correo y contraseña para acceder al sistema segun mi rol |
| Inicio de Sesión / SES-002 | administrador, contador, vendedor, auxiliar, cliente final | 7 | Como administrador, contador, vendedor, auxiliar o cliente final quiero recuperar mi contraseña cuando la haya olvidado para poder volver a acceder al sistema |
| Inicio de Sesión / SES-003 | administrador, contador, vendedor, auxiliar, cliente final | 3 | Como administrador, contador, vendedor, auxiliar o cliente final quiero cerrar sesion en el sistema para proteger mi cuenta |
| Inicio de Sesión / SES-004 | cliente final | 7 | Como cliente final quiero registrarme en el sistema para poder acceder al mismo |
| Inicio de Sesión / SES-005 | administrador | 7 | Como administrador quiero consultar el listado de usuarios registrados para administrar los accesos al sistema |
| Inicio de Sesión / SES-006 | administrador | 6 | Como administrador quiero editar la información de un usuario para mantener actualizados los accesos al sistema |
| Inicio de Sesión / SES-007 | administrador | 5 | Como administrador quiero inactivar la cuenta de un usuario para quitarle su acceso al sistema sin eliminar su información |
| Inicio de Sesión / SES-008 | administrador, contador, vendedor, auxiliar, cliente final | 4 | Como administrador, contador, vendedor, auxiliar o cliente final quiero que el sistema muestre los modulos a los que tengo acceso segun mi rol para interactuar con la información requerida |
| Inicio de Sesión / SES--009 | administrador | 2 | Como administrador quiero que las contraseñas de los usuarios se almacenen de forma segura en la base de datos para proteger la información de los usuarios |
| Ventas / VEN-001 | vendedor | 5 | Como vendedor quiero crear una cotización desde cero, junto con sus productos, para iniciar el proceso de venta con un cliente |
| Ventas / VEN-002 | vendedor | 7 | Como vendedor quiero consultar la lista de cotizaciones y ordenes de venta para dar seguimiento a los procesos comerciales |
| Ventas / VEN-003 | vendedor | 7 | Como vendedor quiero editar una cotización en estado "Cotización", modificando en un mismo formulario, para ajustar la información antes de enviarla al cliente |
| Ventas / VEN-004 | vendedor | 4 | Como vendedor quiero cancelar una cotización en estado de "Cotización" o "Cotización Enviada" para descartar negociaciones |
| Ventas / VEN-005 | vendedor | 4 | Como vendedor quiero que una cotización que se encuentre en estado "Cotización"  valide que su información este completa para avanzarla a la etapa "Cotización Enviada" |
| Ventas / VEN-006 | vendedor | 5 | Como vendedor quiero enviar la cotización por correo electronico desde la etapa "Cotización Enviada" para hacersela llegar al cliente |
| Ventas / VEN-007 | vendedor | 4 | Como vendedor quiero retornar una cotización de la etapa "Cotización Enviada" a "Cotización" para modificar información cuando el cliente solicite cambios |
| Ventas / VEN-008 | vendedor | 4 | Como vendedor quiero marcar una cotización en "Cotización Enviada" como aceptada para convertirla en una "Orden de Venta" |
| Ventas / VEN-009 | vendedor, contador | 7 | Como vendedor, contador quiera acceder a la pantalla de una Orden de Venta para crear la facturación de la orden. |
| Ventas / VEN-010 | vendedor | 6 | Como vendedor quiero consultar las cotizaciones canceladas o rechazadas para dar seguimiento a las negociaciones que no prosperaron |
| Ventas / VEN-011 | vendedor | 2 | Como vendedor quiero que la lista de cotizaciones cargue rapidamente para no perder tiempo en la busqueda de información |
| Facturación / FAC-001 | vendedor, contador | 8 | Como vendedor o contador quiero crear una factura a partir de una orden de venta para formalizar el cobro al cliente |
| Facturación / FAC-002 | vendedor, contador | 8 | Como vendedor o contador quiero consultar la lista de facturas, con todos sus atributos, para dar seguimiento a los cobros |
| Facturación / FAC-003 | contador | 9 | Como contador quiero editar el estado de una factura, para confirmar o corregir el documento antes del cobro |
| Facturación / FAC-004 | contador | 7 | Como contador quiero inactivar (anular) una factura para dejarla sin efecto sin eliminar su información historica |
| Facturación / FAC-005 | contador | 7 | Como contador quiero agregar (registrar) el pago de una factura mediante el boton "Pagar" para actualizar el saldo pendiente |
| Facturación / FAC-006 | contador | 7 | Como contador quiero agregar una nota de credito mediante el boton "Nota de credito" para gestionar la devolución o anulación parcial de una factura |
| Facturación / FAC-007 | contador | 3 | Como contador quiero enviar una factura confirmada por correo electronico al cliente para formalizar su entrega |
| Facturación / FAC-008 | contador | 3 | Como contador quiero descargar/enviar el XML de una factura confirmada para cumplir con la normativa 4.4 de la Dirección General de Tributación Directa |
| Facturación / FAC-009 | contador | 3 | Como contador quiero generar la vista previa e imprimir una factura confirmada para entregarla fisicamente al cliente |
| Facturación / FAC-010 | vendedor, contador | 7 | Como vendedor o contador quiero realizar la consulta de estado de flujo de las facturas relacionadas a una orden de venta para verificar cuanto se ha facturado y cobrado |
| Facturación / FAC-011 | contador | 7 | Como contador quiero consultar el reporte de facturación por periodo para conocer los ingresos facturados de la empresa |
| Facturación / FAC-012 | contador | 7 | Como contador quiero consultar las facturas pagadas para verificar los cobros ya completados de la empresa |
| Facturación / FAC--013 | contador | 2 | Como contador quiero que las facturas enviadas por correo electronico, el sistema cumplan con la normativa 4.4 de la Dirección General de Tributación Directa para evitar sanciones o multas |
| Cuentas por Cobrar / CXC-001 | contador | 7 | Como contador quiero consultar el listado de facturas de venta registradas a credito, dividido por cliente y por factura, mostrando si cada una esta vigente o en atraso, para dar seguimiento al cobro |
| Cuentas por Cobrar / CXC-002 | contador | 1 | Como contador quiero que calcular automaticamente los dias de atraso de las facturas para conocer tiempo total |
| Compras / COM-001 | administrador, contador, comprador | 7 | Como administrador, contador, comprador, quiero registrar compras para llevar el control de lo que voy comprando  |
| Compras / COM-002 | administrador, contador, comprador | 5 | Como administrador, contador, comprador quiero editar compras para corregir errores de escritura en las compras guardadas |
| Compras / COM-003 | administrador, contador | 2 | Como administrador, contador quiero anular compras del historial para eliminar del sistema facturas erróneas o canceladas coon el proveedor |
| Compras / COM-004 | administrador, contador, auxiliar, comprador, cliente | 4 | Como administrador, contador, auxiliar, comprador, cliente quiero ver las compras realizadas, para llevar un control de lo que voy comprando  |
| Compras / COM-005 | administrador, contador, comprador | 1 | Como administrador, contador, comprador quiero tocar el botón de editar las compras realizadas, para corregir errores de escritura |
| Compras / COM-006 | administrador, contador | 1 | Como administrador, contador quiero tocar el botón de cancelar las compras realizadas, para quitar las compras que se cancelaron con el proveedor |
| Compras / COM-007 | administrador, contador, comprador | 3 | Como administrador, contador, comprador quiero crear una factura manualmente con los datos de la compra ya escritos, para no tener que digitar la factura desde cero |
| Compras / COM-008 | administrador, contador, comprador | 1 | Como administrador, contador, comprador quiero tocar el botón de crear una factura manualmente con los datos de la compra ya escritos, para no tener que digitar la factura desde cero |
| Inventario / INV-001 | administrador, contador, comprador | 4 | Como administrador, contador, comprador quiero crear una nueva bodega para registrar productos en las sedes de la empresa |
| Inventario / INV-002 | administrador, contador, comprador | 4 | Como administrador, contador, comprador quiero registrar productos nuevos en el catálogo para poderlo vender |
| Inventario / INV-003 | administrador, contador, comprador | 5 | Como administrador, contador, comprador quiero editar productos para corregir errores al registrarlos |
| Inventario / INV-004 | administrador, contador | 2 | Como administrador, contador,  quiero borrar(Inhabilitar) productos que ya no se van a vender para que el vendedor no intente vender productos que no hay |
| Inventario / INV-005 | administrador, contador, auxiliar, comprador, vendedor | 6 | Como administrador, contador, auxiliar, comprador, vendedor quiero ver la lista de productos del sistema  |
| Inventario / INV-006 | administrador, contador, comprador | 5 | Como administrador,  contador, comprador, quiero registrar inventario físico, para visualizar si hay errores entre lo que hay registrado en el sistema y los productos que se tienen físicamente en el inventario |
| Inventario / INV-007 | administrador, contador, comprador | 5 | Como administrador, contador, comprador quiero registrar los productos que ingresan para sumar la cantidad de existencias de los productos que hay disponibles para vender |
| Cuentas por pagar / CXP-001 | administrador, contador, auxiliar | 2 | Como administrador, contador, auxiliar quiero ver el historial de cuentas por pagar para saber la plata que le debo a los proveedores |
| Cuentas por pagar / CXP-002 | administrador, contador, auxiliar | 2 | Como administrador, contador, auxiliar quiero filtrar las facturas por proveedor para ver lo que le debo a un proveedor en específico |
| Cuentas por pagar / CXP-003 | administrador, contador, auxiliar | 2 | Como administrador, contador, auxiliar quiero filtrar las facturas por estado para poder determinar una prioridad de pago según la fecha de pago  |
| Bancos / BAN-001 | administrador, contador | 5 | Como administrador, contador, quiero registrar una cuenta bancaria de la empresa para poder realizar conciliaciones bancarias y llevar control del saldo real de la empresa en el sistema |
| Bancos / BAN-002 | administrador, contador | 3 | Como administrador, contador, quiero subir un extracto bancario (tipo CSV/Excel) para poder realizar la conciliación bancaria  |
| Bancos / BAN-003 | administrador, contador | 5 | Como administrador, contador, quiero registrar los pagos que han realizado por las facturas de venta para llevar el saldo real de los ingresos que tiene la empresa  |
| Bancos / BAN-004 | administrador, contador, auxiliar | 4 | Como administrador, contador, auxiliar quiero ver el historial del movimiento bancario del sistema (ingresos y egresos) para compararlos con la conciliación bancaria del archivo del extracto  |
| Activos / ACT-001 | administrador, contador | 5 | Como administrador, contador quiero registrar un activo de la empresa para llevar el control de los bienes de la empresa y calcular su depreciación |
| Activos / ACT-002 | administrador, contador | 5 | Como administrador, contador, quiero calcular la depreciación del activo para saber cómo se irá depreciando con el pasar de los meses |
| Activos / ACT-003 | administrador, contador, auxiliar | 3 | Como administrador, contador, auxiliar quiero ver la depreciación del activo a forma de historial para saber su valor real actual y ver cómo se ha ido depreciando |
| Contabilidad / CON-001 | administrador, contador, auxiliar | 5 | Como administrador, contador, auxiliar quiero crear una distribución analítica para poder utilizarla en los asientos  |
| Contabilidad / CON-002 | administrador, contador, auxiliar | 5 | Como administrador, contador, auxiliar quiero editar una distribución analítica para poder utilizarla en los asientos  |
| Contabilidad / CON-003 | administrador, contador | 2 | Como administrador, contador quiero borrar(Inhabilitar) una distribución analítica para no utilizarla en los asientos  |
| Contabilidad / CON-004 | administrador, contador, auxiliar | 5 | Como administrador, contador, auxiliar quiero crear una cuenta contable para utilizarla en los asientos  |
| Contabilidad / CON-005 | administrador, contador, auxiliar | 5 | Como administrador, contador, auxiliar quiero editar una cuenta contable para utilizarla en los asientos  |
| Contabilidad / CON-006 | administrador, contador | 2 | Como administrador, contador quiero borrar(Inhabilitar) una cuenta contable para no utilizarla en los asientos  |
| Contabilidad / CON-007 | administrador, contador, auxiliar | 2 | Como administrador, contador, auxiliar quiero generar un asiento de forma automática a partir de una compra o pago de venta para no tener que hacerlo desde 0, así optimizar el tiempo  |
| Contabilidad / CON-008 | administrador, contador, auxiliar | 5 | Como administrador, contador, auxiliar quiero editar un asiento generado de forma automática, para corregir errores o escribir cambios que hubieron |
| Contabilidad / CON-009 | administrador, contador, auxiliar | 2 | Como administrador, contador, auxiliar quiero borrar(Inhabilitar) un asiento generado de forma automática, para quitar asientos que se hayan hecho por error |
| Contabilidad / CON-010 | administrador, contador | 4 | Como administrador, contador quiero cerrar o abrir períodos contables para evitar que se alteren los datos de los meses ya reportados  |
| Contabilidad / CON-011 | administrador, contador, auxiliar | 5 | Como administrador, contador, auxiliar quiero crear los distintos tipos de impuestos para poder utilizarlos cuando se registra productos en el inventario  |
| Contabilidad / CON-012 | administrador, contador, auxiliar | 5 | Como administrador, contador, auxiliar quiero editar los distintos tipos de impuestos para poder utilizarlos cuando se registra productos en el inventario  |
| Contabilidad / CON-013 | administrador, contador | 3 | Como administrador, contador, quiero borrar(Inhabilitar) los distintos tipos de impuestos para poder utilizarlos cuando se registra productos en el inventario  |
| Contabilidad / CON-014 | administrador, contador, auxiliar | 3 | Como administrador, contador, auxiliar quiero crear un diario contable para poder clasificar y registrar correctamente los asientos de la empresa |
| Reportes / REP-001 | administrador, contador | 5 | Como administrador y contador quiero generar un reporte de análisis de ventas para conocer la cantidad y el valor de las ventas realizadas durante un periodo determinado  |
| Reportes / REP-002 | administrador, contador | 5 | Como administrador y contador quiero generar un reporte de ventas por vendedor para evaluar el desempeño comercial de cada vendedor |
| Reportes / REP-003 | administrador, contador | 5 | Como administrador y contador quiero generar un reporte de ventas por cliente para analizar las compras realizadas por los clientes |
| Reportes / REP-004 | administrador, contador | 5 | Como administrador y contador quiero generar un reporte de análisis de compras para conocer las órdenes de compra que se realizaron en un determinado período de tiempo |
| Reportes / REP-005 | administrador, contador, auxiliar | 5 | Como administrador, contador y auxiliar quiero consultar el reporte de existencias para saber cómo está la disponibilidad actual de los productos |
| Reportes / REP-006 | administrador, contador, auxiliar | 5 | Como administrador, contador y auxiliar quiero generar el historial de movimientos de inventario para consultar las entradas, salidas y transferencias realizadas |
| Reportes / REP-007 | administrador, contador, auxiliar | 5 | Como administrador, contador y auxiliar quiero generar un análisis de movimientos de inventario para conocer la trazabilidad compelta de un producto |
| Reportes / REP-008 | administrador, contador | 5 | Como administrador y contador quiero generar el balance general para conocer la situación financiera de la empresa |
| Reportes / REP-009 | administrador, contador | 5 | Como administrador y contador quiero generar el estado de resultados para analizar las utilidades o pérdidas obtenidas udrante un período de tiempo |
| Reportes / REP-010 | administrador, contador | 5 | Como administrador y contador quiero generar el estado de flujo de efectivo para analizar los moviminetos de efectivo de la empresa |
| Reportes / REP-011 | administrador, contador | 5 | Como administrador y contador quiero generar el balance de comprobación para verificar la consistencia de las cuentas contables |
| Reportes / REP-012 | administrador, contador | 5 | Como administrador y contador quiero generar el libro mayor para consultar el detalle de movimientos en cada cuenta contable |
| Reportes / REP-013 | administrador, contador | 5 | Como administrador y contador quiero generar el reporte de cuentas por cobrar para conocer las facturas pendientes de pago de los clientes |
| Reportes / REP-014 | administrador, contador | 5 | Como administrador y contador quiero generar el reporte de cuentas por pagar para conocer las obligaciones pendientes de los proveedores |
| Reportes / REP-015 | administrador, contador | 5 | Como administrador y contador quiero generar el reporte fiscal para analizar los impuestos de ventas y compras antes de presentar las obligaciones tributarias |
| Reportes / REP-016 | administrador | 5 | Como administrador quiero generar un resumen ejecutivo para poyar la toma de decisiones generales |
| Reportes / REP-017 | administrador, contador | 5 | Como administrador y contador quiero filtrar la información de los reportes para obtener únicamente los datos que necesito analizar |
| Reportes / REP-018 | administrador, contador | 5 | Como administrador y contador quiero buscar información específica dentro de un reporte para localizar registros rápidamente |
| Reportes / REP-019 | administrador, contador | 5 | Como administrador y contador quiero ordenar la información de un reporte para facilitar su análisis |
| Reportes / REP-020 | administrador, contador | 5 | Como administrador y contador quiero exportar cualquier reporte en formato Excel para compartir o continuar con su respectivo análisis |
| Reportes / REP-021 | administrador, contador | 5 | Como administrador y contador quiero exportar cualquier reporte en formato PDF para compartir o imprimir |
| Reportes / REP-022 | administrador, contador | 5 | Como administrador y contador quiero generar reportes Ad-Hoc para construir consultas personalizadas según mis necesidades de información |
| Reportes / REP-023 | administrador, contador | 5 | Como administrador y contador quiero generar tablas dinámicas para resumir y analizar datos |
| Configuración / CONF-001 | administrador | 6 | Como administrador quiero registrar un contacto para almacenar la información de clientes y proveedores |
| Configuración / CONF-002 | administrador | 5 | Como administrador quiero editar la información de un contacto para mantener actualizados sus datos |
| Configuración / CONF-003 | administrador | 5 | Como administrador quiero consultar el listado de contactos para localizar rápidamente clientes y proveedores |
| Configuración / CONF-004 | administrador | 5 | Como administrador quiero desactivar un contacto para impedir su utilización sin eliminar su historial |
| Configuración / CONF-005 | administrador | 5 | Como administrador quiero configurar los términos y métodos de pago predeterminados de un contacto para agilizar los procesos comerciales |
| Configuración / CONF-006 | administrador | 6 | Como administrador quiero registrar usuarios para permitir el acceso al sistema |
| Configuración / CONF-007 | administrador | 5 | Como administrador quiero editar la información de un usaurio para actualizar sus datos. |
| Configuración / CONF-008 | administrador | 5 | Como administrador quiero activar o desactivar usuarios para controlar el acceso al sistema |
| Configuración / CONF-009 | administrador | 5 | Como administrador quiero asignar un rol a un usuario para controlar los permisos disponibles en el ERP |
| Configuración / CONF-010 | administrador | 4 | Como administrador quiero restablecer la contraseña de un usuario para recuperar el acceso al sistema cuando sea necesario |
| Requerimientos no funcionales / RNF-001 | sistema | 3 | Como sistema quiero bloquear la edición o eliminación de cualquier asiento o apunte contable si la fecha del asiento pertenece a un periodo fiscal o mes que ya fue cerrado por el contador para que los datos sean inmutables y reales  |
| Requerimientos no funcionales / RNF-002 | sistema | 2 | Como sistema quiero validar el tipo de archivo en el formulario de conciliación de bancos, permitiendo únicamente extensiones .csv y .xlsx, para evitar archivos que no sean requeridos o puedan afectar al sistema  |
| Requerimientos no funcionales / RFN-003 | sistema | 1 | Como sistema quiero que todos los ID´s se generen de forma autoincremental para llevar un control en la base de datos |
| Requerimientos no funcionales / RNF-004 | sistema | 1 | Como sistema quiero  que todas las fechas de ingreso de los formularios se ingrese de manera automática para asegurar la integridad de los datos |
| Requerimientos no funcionales / RNF-005 | sistema | 1 | Como sistema quiero  que todas las fechas de modificación de los formularios se ingrese de manera automática para asegurar la integridad de los datos |
| Requerimientos no funcionales / RNF-006 | sistema | 1 | Como sistema quiero que todas las modificaciones que se hagan se guarde en la base de datos qué usuario hizo el cambio para tener control de la auditoría interna de la empresa en el sistema |
| Requerimientos no funcionales / RNF-007 | sistema | 1 | Como sistema quiero que todos los estados booleanos se registren en estado true de forma automática  |
| Requerimientos no funcionales / RNF-008 | sistema | 1 | Como sistema quiero que todo lo que esté en estado false no se visualice para poder utilizarlo al hacer distintos tipos de registros |

## Decisiones y contradicciones detectadas antes de cambios

- COM-001/002: historia incluye Comprador, escenarios mencionan Auxiliar. Resolución confirmada por el usuario: creación/edición sólo A/C/Comprador; Auxiliar exclusivamente consulta. Consulta COM-004 para Auxiliar no es ambigua.
- COM-004: menciona Cliente sin relación de propiedad fiable. No habilitar lectura de todas las compras empresariales. Resolución confirmada por el usuario: Cliente bloqueado en Web y API; cualquier adquisición propia futura deberá ser una funcionalidad distinta de Ventas/Facturación con propiedad verificable.
- REP-005/006/007 incluyen Auxiliar, pero REP-017 a REP-021 describen herramientas genéricas para A/C. Resolución confirmada: todas las exportaciones, incluidas REP-005, quedan exclusivamente para A/C. Auxiliar conserva consulta de costos, filtros, búsqueda, ordenamiento y paginación de REP-005.
- Administrador no hereda Facturación ni otras operaciones que sólo describen Contador/Vendedor. El acceso de Administrador a cotizaciones fue autorizado expresamente en REP-002; se conserva como excepción documentada de la matriz original.
- Configuración contable, contabilización/reversión/corrección, superadministración y bitácoras son extensiones existentes. Mantener restricciones explícitas ya autorizadas; no inferir acceso universal.
- PERMISO/ROL_PERMISO existen, sin consumidores ni inicialización encontrada en el código. No interpretar asignaciones no verificadas ni sembrar permisos automáticamente. La primera matriz central se aplica a los roles activos obtenidos mediante revalidación; no se introducen cachés de permisos.
- Catálogo de empresas activas usado por registro público: endpoint público legítimo de nombres comerciales/identificadores activos, no consulta privada empresarial. Conservarlo con excepción explícita y contrato limitado.

## Estado de implementación

Implementación centralizada realizada. El usuario informó pruebas manuales satisfactorias desde Web contra ASEISA_BD; el cierre final detalla su alcance. Las pruebas automatizadas usan dependencias simuladas y no certifican toda la integración SQL. No se modificó ninguna base de datos durante esta revisión.

### Resolución INV-005 confirmada

En el catálogo de productos, costos, impuestos de compra y cuentas contables sólo para Administrador/Contador/Comprador. Vendedor y Auxiliar reciben únicamente campos generales, también en la API. REP-005 conserva consulta de costos para Auxiliar como permiso independiente. Se aplica unión de roles; modificar productos se evalúa por separado.

## Permisos efectivos implementados

Fuente ejecutable: `Compartido/Seguridad/PermisosSistema.cs`, compartida por las tres aplicaciones. Se aplica la unión de roles activos; Superadministrador permanece fuera del ámbito empresarial incluso con otros roles.

| Permiso | Roles |
|---|---|
| `usuarios` | Administrador |
| `contactos` | Administrador |
| `configuracion` | Administrador, Contador, Auxiliar |
| `pagos.configurar` | Administrador |
| `ventas.consultar` | Administrador, Vendedor |
| `ventas.gestionar` | Administrador, Vendedor |
| `ventas.facturar` | Vendedor, Contador |
| `ventas.detalle.facturar` | Administrador, Vendedor, Contador |
| `facturas.consultar` | Vendedor, Contador |
| `facturas.gestionar` | Contador |
| `compras.consultar` | Administrador, Contador, Auxiliar, Comprador |
| `compras.gestionar` | Administrador, Contador, Comprador |
| `compras.anular` | Administrador, Contador |
| `compras.facturar` | Administrador, Contador, Comprador |
| `inventario.consultar` | Administrador, Contador, Auxiliar, Comprador, Vendedor |
| `inventario.gestionar` | Administrador, Contador, Comprador |
| `inventario.estado` | Administrador, Contador |
| `inventario.costos` | Administrador, Contador, Comprador |
| `activos.consultar` | Administrador, Contador, Auxiliar |
| `activos.gestionar` | Administrador, Contador |
| `bancos.consultar` | Administrador, Contador, Auxiliar |
| `bancos.gestionar` | Administrador, Contador |
| `bancos.cobrar` | Administrador, Contador |
| `cxc.consultar` | Contador |
| `cxp.consultar` | Administrador, Contador, Auxiliar |
| `contabilidad.consultar` | Administrador, Contador, Auxiliar |
| `contabilidad.gestionar` | Administrador, Contador, Auxiliar |
| `contabilidad.administrar` | Administrador, Contador |
| `reportes.exportar` | Administrador, Contador |
| `reportes.consultar` | Administrador, Contador |
| `reportes.existencias` | Administrador, Contador, Auxiliar |
| `bitacora` | Administrador, Contador |
| `plataforma` | Superadministrador |

## Implementación por módulos

- **Seguridad compartida:** ambas API requieren autenticación por defecto y aplican el filtro central antes de ejecutar negocio. En Web, la política SES008 se evalúa antes de activar PageModel y el filtro comprueba el handler seleccionado. El TagHelper compartido retira acciones no autorizadas; panel, menú y reportes ocultan módulos y categorías vacías. Se conservan firma/algoritmo/emisor/audiencia/vencimiento JWT, versión de credenciales y revalidación SQL/cookies. No hay caché nueva.
- **Usuarios y plataforma:** Administrador sólo administra su empresa; Superadministrador sólo plataforma. Se conservan autoadministración bloqueada, último administrador, confirmaciones y sesiones. El registro de Cliente no concede lectura empresarial general. Login, registro, recuperación y selector público limitado de empresas activas mantienen su acceso legítimo.
- **Contactos:** mantenimiento de Administrador; catálogo mínimo separado de clientes activos para Ventas. Catálogo mínimo de términos activos para facturar. Estos selectores no amplían permisos de mantenimiento.
- **Ventas/Facturación:** Vendedor/Administrador gestionan cotizaciones (excepción previa autorizada REP002). Contador puede consultar órdenes por facturar sin obtener el resto de cotizaciones: bandera impuesta por API y filtro SQL tanto en conteo como filas, más validación por ID. Facturar Vendedor/Contador; mantenimiento de Facturación Contador. Las transiciones revisadas sobre documentos ajenos devuelven 404 antes de operar. No cambian importes, estados, vendedor histórico, inventarios ni contabilización.
- **Compras:** consulta A/C/Auxiliar/Comprador; crear/editar/transición A/C/Comprador; anular A/C; facturar A/C/Comprador; Cliente bloqueado. Se agregan comprobaciones SQL de actor vigente y rol. Auxiliar no recibe el catálogo de costos de referencia utilizado por el editor.
- **Inventario:** consulta general A/C/Auxiliar/Comprador/Vendedor, gestión A/C/Comprador, inhabilitación A/C. Para Vendedor/Auxiliar, el payload de productos omite costo, impuestos de compra y cuentas contables, sin limitarse a ocultar columnas. Multirrol con A/C/Comprador conserva campos autorizados. REP005 sigue siendo una lectura independiente.
- **Activos:** gestión/depreciación A/C, historial A/C/Auxiliar. Actor/empresa del navegador se reemplazan por el contexto autenticado; historial ajeno 404 sin consulta. Escrituras SQL validan actor vigente.
- **Bancos:** gestión/cobros A/C y movimientos A/C/Auxiliar. Auxiliar sólo recibe catálogo bancario mínimo sin saldo/cuentas contables. Un resultado de forma inesperada se rechaza 503, sin exponer campos. RegistrarCuentaBancaria comprueba cuenta contable activa, con movimientos y de la empresa. El catálogo mínimo de facturas para cobros permite BAN003 a Administrador sin conceder CXC completo.
- **CXC/CXP:** CXC sólo Contador, salvo catálogo mínimo necesario para cobros A/C. CXP A/C/Auxiliar. Se conserva la selección dinámica de estados y la lógica de pagos/saldos.
- **Contabilidad:** consulta/mantenimiento ordinario A/C/Auxiliar; períodos, actividad, configuración, raíz y correcciones/reversiones conservan el alcance más estricto A/C existente. Se mantienen período, rowversion, conciliación comercial, transacciones, unicidad y auditoría. No se modifica CON009.
- **Reportes:** REP001–004 y financieros A/C; REP005 consulta A/C/Auxiliar. Exportar cualquier reporte sólo A/C, también por URL directa y API. Auxiliar conserva costos/filtros/búsqueda/orden/paginación en REP005. No se implementan reportes pendientes.
- **Panel/bitácora:** indicadores, gráficos, tarjetas y actividad se derivan de permisos efectivos. Bitácora empresarial de lectura A/C, conservando el alcance financiero de Contador; la API legacy de escritura no se habilita. Plataforma mantiene su bitácora independiente.

## Errores

Una plantilla compartida para 400, 401, 403, 404, 405, 409, 429, 500, 503 y 504 incorpora el logo original, ustedeo y referencia. Se conservan códigos HTTP, JSON para solicitudes no HTML, login automático en navegación normal sin sesión y 503 ante imposibilidad técnica de verificar identidad. /Error/401 conserva la pantalla explícita. La recuperación usa GET local y nunca repite automáticamente una escritura. No expone SQL, excepciones ni secretos.

## SQL pendiente de sincronización

No hay tablas, columnas, índices, catálogos ni asignaciones de permisos nuevas. `scripts/SES008-Actualizar.sql` contiene diez definiciones CREATE OR ALTER idénticas al proyecto autoritativo. Destino: JACP-DESKTOP130 / ASEISA_BD / ID5. Confirmación `@aprobar=0`, transacción y rollback. No fue ejecutado.

| Procedimiento | Cambio |
|---|---|
| ValidarActorCompra | Parámetro opcional anular; A/C para anulación y A/C/Comprador para otras gestiones. |
| AgregarCompra, EditarCompra, CambiarEstadoCompra, AnularCompra | Validar actor vigente/rol antes de operar. |
| ObtenerCotizaciones | Parámetro opcional solo_ordenes_facturables, impuesto por API para Contador; mismo alcance en conteo y filas. |
| RegistrarActivoFijo, CalcularDepreciacionActivo | Actor vigente A/C. |
| RegistrarCuentaBancaria | Parámetro opcional actor (ausencia denegada), pertenencia y vigencia de cuenta contable. |
| RegistrarPagoCliente | Actor A/C, sin ampliar Auxiliar. |

La API suministra actor desde el contexto; IdUsuario de cuenta bancaria es interno y JsonIgnore. Coordinar SQL y API: una API antigua que no envíe actor ya no podrá registrar cuentas. No es necesario publicar todo el DACPAC. El proyecto SQL secundario de Seguridad conserva sus enlaces None y el bloqueo de publicación.

## Pruebas y evidencia

Las nuevas matrices levantan HTTP local con identidades ficticias y un filtro que detiene solicitudes autorizadas antes de negocio/DA. La omisión de antiforgery sólo pertenece a esa fixture de permisos. Las pruebas existentes de cookies, PRG y antiforgery siguen ejecutándose por separado. No se envían correos ni se llama SQL.

- 172 endpoints de ASEISA.API y 14 de Seguridad.API: anonimato, once combinaciones de roles, unión, separación de plataforma y decisiones oficiales independientes de la matriz.
- 94 páginas Razor compiladas: GET/POST, handlers sensibles, exportaciones directas, diez pantallas de error reales y recuperación de consulta.
- Controladores reales con flujos simulados: contexto empresarial manipulado, historial ajeno sin consulta, payload de productos y catálogo bancario mínimo, rechazo 503 de respuesta inesperada.
- Regresiones existentes: autenticación/revocación, usuarios, Compras, Ventas, Contabilidad, Bancos, CXP, panel, bitácora, REP001–005, exportaciones reales y JavaScript.
- REP005 conserva pruebas de archivos/filtros con Contador, agregando 403 para Auxiliar en Excel/PDF. La aceptación de cotización ajena ahora espera 404 y conserva la comprobación de que no se ejecuta. Los dobles del flujo de login usan las nuevas rutas de catálogos. La identidad multirrol de prueba ahora incluye autenticación explícita y se agrega el caso inverso: claims sin autenticar no conceden permisos. No se eliminaron ni deshabilitaron pruebas.
- `tests/SeguridadSes008/contratos.cjs` verifica correspondencia exacta del script con diez fuentes SQL, destino y aprobación desactivada. ScriptDom160 valida sintaxis. SSDT compila el modelo completo con Sql160 sin cambiar el proveedor permanente.

Los resultados de cierre se registran debajo. Ninguna prueba contra SQL real se presenta como ejecutada.

## Pasos manuales pendientes

1. Preparar respaldo y copia aislada con conexiones verificadas. Revisar las diez definiciones del script y mantener @aprobar=0 hasta la autorización humana. No aceptar diferencias ajenas en Schema Compare.
2. Sincronizar los procedimientos y desplegar/reiniciar las tres aplicaciones coordinadamente. No se requieren nuevos secretos ni cambios permanentes de conexiones.
3. Probar todos los roles y combinaciones: módulos, acciones, categorías vacías, panel y acceso directo. Cliente no ve datos empresariales generales; Superadministrador mantiene ámbito de plataforma.
4. Auxiliar: productos sin costos/impuestos de compra/cuentas; REP005 con costos pero sin exportación (403 por acceso directo); Compras sólo lectura; movimientos bancarios sin gestión/cobros.
5. Comprador: crear/editar/facturar compras válidas, sin anulación. A/C: anulación según estado/reglas existentes. Comprobar auditoría y rollback.
6. Vendedor y Administrador: cotizaciones conforme a permisos. Contador sin Vendedor: sólo órdenes por facturar, sin mutar cotizaciones. Verificar catálogos mínimos y conservación del vendedor responsable durante todo el circuito.
7. A/C: registro bancario con actor/empresa manipulados y cuenta contable ajena/inactiva/sin movimientos: rechazo sin crear registro indebido. Repetir cobro y conciliación contable usando catálogo mínimo.
8. Activos y restantes módulos: probar IDs ajenos con dos empresas de prueba; no consultar ni mutar recursos externos. Repetir exportaciones manipuladas.
9. Cambiar roles, actividad de usuario/empresa y aprobación durante sesión en la copia autorizada: siguiente solicitud refleja el cambio. Verificar JWT alterado/vencido, sesión revocada y 503 sin datos antiguos cuando la API no responde.
10. Revisar errores en escritorio/móvil, teclado, referencia, login sin cookie, expiración/cierre y 503 con opción de cerrar sesión. Ningún enlace debe repetir escrituras.
11. Repetir circuitos cotización→factura→cobro y compra→recepción→factura. Verificar saldos, asientos, períodos, idempotencia y auditoría contra SQL en la copia aislada.

## Limitaciones

- No se consultó ni modificó ASEISA_BD ni Aseisa_Pruebas. No se publicó SQL ni se enviaron correos. No hay pruebas de escritura reales.
- Matriz versionada en código sobre roles vigentes; no se incorpora un editor de PERMISO/ROL_PERMISO ni se siembran datos no verificados.
- Funcionalidades no implementadas previamente, reportes futuros y portales de registros propios de Cliente permanecen fuera del alcance; no se inventa propiedad.
- Persisten advertencias anteriores de nulabilidad/paquetes. Seguridad mantiene NU1902 para Microsoft.AspNetCore.WebUtilities 2.3.10: requiere revisión específica de dependencias antes de producción. No se actualizaron paquetes silenciosamente.
- Pruebas con dobles y revisión estática no sustituyen validación SQL, concurrencia real ni auditoría de penetración.

## Archivos modificados y nuevos

- `ASEISA.API/API/API.csproj`
- `ASEISA.API/API/Controllers/ActivoFijoController.cs`
- `ASEISA.API/API/Controllers/BancoController.cs`
- `ASEISA.API/API/Controllers/CatalogoCobrosController.cs`
- `ASEISA.API/API/Controllers/CatalogoFacturacionController.cs`
- `ASEISA.API/API/Controllers/CatalogoVentasController.cs`
- `ASEISA.API/API/Controllers/CompraController.cs`
- `ASEISA.API/API/Controllers/CotizacionController.cs`
- `ASEISA.API/API/Controllers/EmpresaController.cs`
- `ASEISA.API/API/Controllers/ExistenciasController.cs`
- `ASEISA.API/API/Controllers/ProductoController.cs`
- `ASEISA.API/API/Program.cs`
- `ASEISA.API/Abstracciones/Abstracciones.csproj`
- `ASEISA.API/Abstracciones/Modelos/Cotizacion.cs`
- `ASEISA.API/Abstracciones/Modelos/CuentaBancaria.cs`
- `ASEISA.API/BD/dbo/Stored Procedures/AgregarCompra.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/AnularCompra.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/CalcularDepreciacionActivo.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/CambiarEstadoCompra.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/EditarCompra.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/ObtenerCotizaciones.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/RegistrarActivoFijo.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/RegistrarCuentaBancaria.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/RegistrarPagoCliente.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/ValidarActorCompra.sql`
- `ASEISA.API/DA/BancoDA.cs`
- `ASEISA.API/DA/CotizacionDA.cs`
- `ASEISA.Web/Abstracciones/Abstracciones.csproj`
- `ASEISA.Web/Web/Errores/ErrorPaginaVista.cs`
- `ASEISA.Web/Web/Errores/FiltroPermisosPagina.cs`
- `ASEISA.Web/Web/Errores/RenderizadorErrores.cs`
- `ASEISA.Web/Web/Pages/Banco/RegistrarPago.cshtml.cs`
- `ASEISA.Web/Web/Pages/Index.cshtml`
- `ASEISA.Web/Web/Pages/Reportes/Existencias.cshtml.cs`
- `ASEISA.Web/Web/Pages/Reportes/Index.cshtml`
- `ASEISA.Web/Web/Pages/Shared/_Layout.cshtml`
- `ASEISA.Web/Web/Pages/Shared/_PantallaError.cshtml`
- `ASEISA.Web/Web/Pages/Ventas/Crear.cshtml.cs`
- `ASEISA.Web/Web/Pages/Ventas/Detalle.cshtml.cs`
- `ASEISA.Web/Web/Pages/Ventas/Editar.cshtml.cs`
- `ASEISA.Web/Web/Pages/Ventas/Ventas.cshtml`
- `ASEISA.Web/Web/Pages/Ventas/Ventas.cshtml.cs`
- `ASEISA.Web/Web/Pages/_ViewImports.cshtml`
- `ASEISA.Web/Web/Program.cs`
- `ASEISA.Web/Web/Seguridad/PermisosPagina.cs`
- `ASEISA.Web/Web/TagHelpers/PermisoTagHelper.cs`
- `ASEISA.Web/Web/wwwroot/css/errores.css`
- `Compartido/Errores/ErroresSql.cs`
- `Compartido/PanelPrincipal.cs`
- `Compartido/Seguridad/FiltroPermisosApi.cs`
- `Compartido/Seguridad/PermisosSistema.cs`
- `SEGURIDAD-SES008.md`
- `Seguridad/Seguridad.API/API/API.csproj`
- `Seguridad/Seguridad.API/API/Program.cs`
- `Seguridad/Seguridad.API/Abstracciones/Abstracciones.csproj`
- `scripts/SES008-Actualizar.sql`
- `tests/Ejecutar-Regresiones.ps1`
- `tests/ReportesVentas/API/PruebasExistencias.cs`
- `tests/ReportesVentas/API/PruebasPanelPrincipal.cs`
- `tests/ReportesVentas/API/PruebasVentasVendedor.cs`
- `tests/ReportesVentas/Web/Program.cs`
- `tests/RevalidacionIdentidad/ASEISA/RevalidacionIdentidad.ASEISA.csproj`
- `tests/RevalidacionIdentidad/PruebasFlujoLogin.cs`
- `tests/SeguridadSes008/API/Program.cs`
- `tests/SeguridadSes008/API/PruebasDatos.cs`
- `tests/SeguridadSes008/API/SeguridadSes008.API.csproj`
- `tests/SeguridadSes008/Seguridad/Program.cs`
- `tests/SeguridadSes008/Seguridad/SeguridadSes008.Seguridad.csproj`
- `tests/SeguridadSes008/Web/Program.cs`
- `tests/SeguridadSes008/Web/SeguridadSes008.Web.csproj`
- `tests/SeguridadSes008/contratos.cjs`

## Resultados de cierre — 7 de diciembre de 2026

**6047 comprobaciones aprobadas en 23 suites; cero fallidas, omitidas o bloqueadas en las suites aisladas ejecutadas.** Las integraciones SQL no se ejecutaron y permanecen pendientes por alcance, fuera de ese total. No hubo bloqueo de Smart App Control en esta ejecución.

| Suite | Aprobadas | Resultado |
|---|---:|---|
| SES008-API | 2160 | Aprobada |
| SES008-Web | 2003 | Aprobada |
| SES008-Seguridad | 235 | Aprobada |
| ASEISA | 523 | Aprobada |
| Seguridad | 121 | Aprobada |
| Dapper | 7 | Aprobada |
| FiltrosCxP | 16 | Aprobada |
| REP001-API | 458 | Aprobada |
| REP001-Web | 203 | Aprobada |
| contratos-JS | 22 | Aprobada |
| fase2-JS | 29 | Aprobada |
| panel-JS | 27 | Aprobada |
| contabilidad-JS | 13 | Aprobada |
| compras-JS | 23 | Aprobada |
| aseisa-mensajes-JS | 9 | Aprobada |
| registro-campos-JS | 17 | Aprobada |
| moneda-JS | 8 | Aprobada |
| sql-contratos-JS | 17 | Aprobada |
| rep002-contratos-JS | 39 | Aprobada |
| rep003-contratos-JS | 22 | Aprobada |
| rep004-contratos-JS | 24 | Aprobada |
| rep005-contratos-JS | 30 | Aprobada |
| navegacion-reportes-JS | 41 | Aprobada |

Logs y resultados JSON: `C:/Users/jacru/AppData/Local/Temp/ASEISA-SES008-CierreDefinitivo/`.

| Compilación | Resultado |
|---|---|
| ASEISA.API Release | 0 errores; 3 advertencias en compilación incremental (paquetes/servicio existente). |
| Seguridad.API Release | 0 errores; 2 advertencias transitivas NU1902 del mismo paquete existente. |
| ASEISA.Web Release | 0 errores, 0 advertencias en compilación incremental. |
| BD autoritativo, Rebuild Sql160 | DACPAC generado, sin errores ni advertencias en el registro de SSDT. |

Logs .NET: `C:/Users/jacru/AppData/Local/Temp/ASEISA-SES008-Compilacion/`. DACPAC: `C:/Users/jacru/AppData/Local/Temp/ASEISA-SES008-Sql160/BD.dacpac`. SHA256: `032201755A8B6AAD0AEE84BCB87361B2D8A858386FD66258054154FC4A3F5EA8`. Se utilizó el proveedor Sql160 únicamente como parámetro temporal.

La sintaxis del script preparado pasó ScriptDom160 y los 22 contratos JS comprueban sus diez definiciones exactas. No se publicó ni ejecutó. `git diff --check` no informa errores de espacios.

Revisión visual con Chrome sobre servidor local ficticio: error 403 a 1365×900 y error 503 con emulación móvil de 390×900. Logo original cargado; anchura del documento 390 y tarjeta 362 px, sin desplazamiento horizontal en móvil. Las diez pantallas tienen además pruebas de estado HTTP, referencia y plantilla real. Capturas temporales: `C:/Users/jacru/AppData/Local/Temp/ASEISA-SES008-Visual/`. Servidor y navegador de revisión cerrados.

La entrega queda preparada para revisión y prueba manual en una copia autorizada; no equivale a certificación integral contra ASEISA_BD. No se realizó commit ni push.

## Revisión posterior al merge 10f2b79

La integración con main se revisó tomando f096cc24 como referencia. Nuevos PDF, Ad-Hoc y Tablas Dinámicas conservan A/C para consulta/exportación según la matriz; todas las exportaciones se clasifican explícitamente como reportes.exportar. Se reforzó el aislamiento en el SQL compartido de Ad-Hoc y sus vistas y se preservó la separación de plataforma y los permisos multirrol. CxC ya no repara saldos durante lecturas. Consulte INTEGRACION-MAIN-SES008.md para objetos SQL pendientes, contratos multimoneda, pruebas y limitaciones actuales; los resultados de la sección anterior corresponden al cierre original de SES008.


## Cierre técnico final

### Resultado y alcance

SES-008 queda técnicamente preparada para revisión del diff y commit por el usuario: controles efectivos en servidor, pruebas aisladas satisfactorias, compilaciones completas sin errores y pruebas manuales satisfactorias informadas por el usuario. Esto no equivale a una certificación integral de todos los endpoints contra SQL real ni a una aprobación de despliegue. No se realizaron conexiones, escrituras o publicaciones contra bases de datos, cambios de configuración, commits, push ni merges en este cierre.

Se preservó el trabajo pendiente de la integración con main, documentado en INTEGRACION-MAIN-SES008.md, y se ejecutaron sus regresiones. La única modificación de producción nueva de este cierre es la inicialización del catálogo Comprador en PostDeploy; no se reescribieron funcionalidades ordinarias de Web/API.

### Autorización revisada

- Web: Compartido/Seguridad/PermisosSistema.cs centraliza permisos acumulados por roles. ASEISA.Web/Web/Seguridad/PermisosPagina.cs aplica la política antes de activar el PageModel y Errores/FiltroPermisosPagina.cs protege el handler seleccionado, incluyendo accesos directos.
- API: Compartido/Seguridad/FiltroPermisosApi.cs y la política autenticada por defecto protegen los endpoints. Las excepciones públicas son explícitas. Exportaciones Excel/PDF requieren Administrador o Contador; Auxiliar no obtiene esa autorización por consultar REP-005.
- Identidad: se conservan firma, algoritmo, emisor, audiencia y vigencia del JWT, junto con la consulta centralizada de identidad vigente. Las pruebas adicionales verifican que el mismo JWT pierda Comprador cuando SQL ya no devuelve ese rol y sea rechazado al dejar de existir un contexto activo.
- SQL: ObtenerContextoUsuarioAutorizado, UsuarioVigente, ValidarActorCompra y ValidarActorContable verifican vigencia de usuario/empresa, aprobación y roles/asignaciones activos según corresponda. El contexto empresarial y los filtros de empresa no se sustituyen por parámetros del navegador.
- Información sensible: se verificó la proyección real de productos; Vendedor/Auxiliar no reciben costos, impuestos de compra ni cuentas contables. Vendedor+Comprador obtiene los campos autorizados por Comprador.
- Plataforma: Superadministrador permanece separado del ámbito empresarial. La unión multirrol no habilita exportaciones cuando sólo se combinan Vendedor y Comprador.

No se identificó un nuevo defecto funcional de autorización en esta revisión. La cobertura automatizada de rutas usa recursos controlados antes de ejecutar ciertas operaciones de negocio; no demuestra por sí sola todas las restricciones de cada procedimiento en una base real.

### Pruebas manuales informadas por el usuario

Origen de evidencia: aplicación Web utilizando ASEISA_BD. Resultado informado: satisfactorio en los trece casos siguientes. Codex no repitió estas operaciones ni verificó sus escrituras.

| Caso | Resultado informado |
|---|---|
| Módulos, categorías, indicadores y acciones según roles | Satisfactorio |
| Ocultamiento de funcionalidades no autorizadas | Satisfactorio |
| Creación/edición de compras como Comprador | Satisfactorio |
| Creación/edición de cotizaciones como Vendedor | Satisfactorio |
| Consulta de listado y detalle de facturas | Satisfactorio |
| Costos/cuentas contables de productos restringidos para Vendedor | Satisfactorio |
| Consulta/edición de productos como Comprador | Satisfactorio |
| URL directa no autorizada devuelve 403 | Satisfactorio |
| Pantalla de acceso denegado con logo original | Satisfactorio |
| Cliente restringido en módulos internos | Satisfactorio |
| Unión de Vendedor y Comprador | Satisfactorio |
| Revocación de permisos durante sesión activa | Satisfactorio |
| Bloqueo de usuario inactivado durante sesión activa | Satisfactorio |

### Catálogo Comprador y sincronización

Causa: el código reconocía Comprador, pero Script.PostDeployment.sql no lo inicializaba. Se agregó una semilla compartida literalmente con scripts/SES008-InicializarComprador.sql. Busca el estado Activo y el rol por nombre, sin IDs fijos. Inserta sólo cuando falta, conservando el ID, fecha y asignaciones del rol activo canónico existente. No modifica usuarios, asignaciones ni tablas de permisos.

La semilla usa transacción, rollback y bloqueos de catálogo porque ROL carece de unicidad por nombre. Rechaza duplicados, un estado Activo ambiguo o un rol existente inactivo/no canónico, en lugar de elegirlo o reactivarlo silenciosamente. La comparación de nombre tiene intercalación explícita y comprobación canónica; no cambia la intercalación de la base.

El script incremental está preparado, NO ejecutado. Su aprobación está desactivada (@aprobar=0) y valida instancia JACP-DESKTOP130, base ASEISA_BD e ID 5. Procedimiento recomendado:

1. Revisar el archivo y respaldar antes de aplicarlo. Ejecutarlo con aprobación 0 únicamente consulta el catálogo después de validar el destino.
2. Si ya existe Comprador activo con nombre exacto, conservarlo: el bloque aprobado será una operación sin cambios.
3. Si falta, el usuario puede cambiar @aprobar a 1 y ejecutarlo personalmente en el destino revisado. Para otro entorno, adaptar deliberadamente las tres comprobaciones de destino, conservando las protecciones.
4. Si hay duplicados, nombre no canónico o estado inactivo, resolver expresamente el catálogo; el script aborta sin reasignar usuarios.
5. Comprobar la aparición del rol y su asignación mediante los mecanismos administrativos existentes.

Schema Compare de objetos no garantiza ejecutar semillas de PostDeploy. No ejecutar el PostDeploy completo sólo para crear este rol: contiene otras inicializaciones históricas fuera del alcance. Este cierre no cambia procedimientos ni requiere sincronizar nuevas estructuras. La instalación efectiva de los objetos pendientes de la integración previa no se volvió a consultar; consulte INTEGRACION-MAIN-SES008.md y compare antes de aplicar scripts anteriores.

### Archivos de este cierre

| Archivo | Justificación |
|---|---|
| ASEISA.API/BD/Script.PostDeployment.sql | Inicialización conservadora de Comprador |
| scripts/SES008-InicializarComprador.sql | Actualización incremental manual con aprobación desactivada |
| tests/SeguridadSes008/semilla-comprador.cjs | Dieciocho verificaciones estáticas de seguridad/idempotencia del script |
| tests/Ejecutar-Regresiones.ps1 | Incorporación de la suite anterior |
| tests/SeguridadSes008/API/Program.cs | Matriz Vendedor+Comprador y expectativas independientes |
| tests/SeguridadSes008/API/PruebasDatos.cs | Respuestas reales de productos para la combinación de roles |
| tests/SeguridadSes008/Seguridad/Program.cs | Matriz multirrol en Seguridad.API |
| tests/SeguridadSes008/Web/Program.cs | Matriz multirrol y exportaciones denegadas |
| tests/RevalidacionIdentidad/Program.cs | Revocación con el mismo JWT en ambas API |
| SEGURIDAD-SES008.md | Evidencia y pendientes del cierre |

Los demás cambios ya presentes pertenecen a la revisión previa de integración; no deben confundirse con correcciones nuevas de este cierre.

### Pruebas automatizadas ejecutadas

Ejecución completa: tests/Ejecutar-Regresiones.ps1. Resultado: **6888 comprobaciones aprobadas en 25 suites; cero fallidas, omitidas o bloqueadas dentro de las suites ejecutadas**. Los casos SQL reales pendientes no están incluidos en ese total.

| Suite | Aprobadas |
|---|---:|
| SES008-API | 2514 |
| SES008-Web | 2361 |
| SES008-Seguridad | 249 |
| ASEISA | 526 |
| Seguridad | 124 |
| Dapper | 7 |
| FiltrosCxP | 16 |
| REP001-API | 458 |
| REP001-Web | 252 |
| semilla-comprador-JS | 18 |
| contratos-merge-JS | 40 |
| contratos-JS | 22 |
| fase2-JS | 29 |
| panel-JS | 27 |
| contabilidad-JS | 13 |
| compras-JS | 23 |
| aseisa-mensajes-JS | 9 |
| registro-campos-JS | 17 |
| moneda-JS | 8 |
| sql-contratos-JS | 17 |
| rep002-contratos-JS | 39 |
| rep003-contratos-JS | 22 |
| rep004-contratos-JS | 24 |
| rep005-contratos-JS | 30 |
| navegacion-reportes-JS | 43 |

Cobertura SES-008: 183 endpoints empresariales compilados, 95 páginas/rutas y 14 endpoints de Seguridad; anonimato, roles, unión, separación de plataforma y exportaciones. Las suites usan pipelines HTTP/Razor/autenticación reales con dobles de SQL y servicios externos. Se conservan comprobaciones de permisos, aislamiento, payloads sensibles, expiración/revocación y regresiones de Ventas, Compras, Inventario, CxP, Reportes y Contabilidad. No se eliminaron ni debilitaron pruebas.

Resultados y logs: %TEMP%/ASEISA-SES008-CierreTecnico/resultados.json y archivos por suite en esa carpeta. La prueba de semilla es estática: no sustituye ejecutar idempotencia/concurrencia en SQL aislado.

### Compilaciones y advertencias

Rebuild completo Release, no sólo compilación incremental:

| Proyecto | Errores | Advertencias |
|---|---:|---:|
| ASEISA.API | 0 | 84 |
| Seguridad.API | 0 | 56 |
| ASEISA.Web | 0 | 48 |
| BD con proveedor Sql160 | 0 | 0 en el log de SSDT |

Las advertencias .NET existentes incluyen nulabilidad y referencias de paquetes; los conteos son por compilación, no problemas únicos. Destaca NU1902 para Microsoft.AspNetCore.WebUtilities 2.3.10 (vulnerabilidad moderada): requiere revisión de dependencias antes de producción. No se actualizaron paquetes fuera de alcance ni se interpreta el build satisfactorio como ausencia de riesgo.

Logs .NET: %TEMP%/ASEISA-SES008-CierreTecnico-Compilacion/{API,Seguridad,Web}.log. SQL: %TEMP%/ASEISA-SES008-CierreTecnico-Sql160/compilacion.log y BD.dacpac. Proveedor pasado explícitamente a MSBuild: Microsoft.Data.Tools.Schema.Sql.Sql160DatabaseSchemaProvider; no se cambió la configuración permanente.

SHA256 del DACPAC: A7C312F9017038796DCFA5399AF36D60DAF8401D433A803141E9F77CBA3BDF18. Se inspeccionó el paquete: modelo Sql160 y nueva semilla incluida exactamente una vez en postdeploy.sql. Ambos scripts analizados con ScriptDom160 sin errores; git diff --check satisfactorio. Estas verificaciones adicionales no forman parte del total de 6888.

### Pendientes y limitaciones

- En un entorno autorizado: comprobar directamente las respuestas JSON de API, intentos de empresa ajena y endpoints no autorizados; no sólo navegación Web.
- Probar exportaciones reales Excel/PDF con A/C y rechazo con Auxiliar, Vendedor y Comprador, además de combinaciones multirrol.
- Completar pruebas integrales de revocación por empresa, aprobación, estado de rol/asignación y separación de Superadministrador. La evidencia manual aportada confirma revocación de permisos/inactivación, no todos estos subcasos.
- Ejecutar la semilla en una base sintética autorizada: rol ausente, segunda ejecución, rol existente, duplicado/inactivo, rollback y dos sesiones concurrentes. No usar producción para estas pruebas.
- Revisar las advertencias de dependencias/nulabilidad antes de despliegue; no hubo bloqueo de Smart App Control en las suites ejecutadas.

No se detectaron regresiones en las suites ejecutadas. El código y la documentación están listos para revisión y commit, con las limitaciones anteriores expresas. La decisión y ejecución del commit permanecen a cargo del usuario.

## Cierre de pendientes antes del despliegue

Los pendientes de SES-008 se consideran necesarios: la semilla de Comprador debe acompañar las instalaciones nuevas, y las pruebas de unión/revocación y payloads sensibles conservan las decisiones funcionales aprobadas. La semilla no reasigna roles, no reactiva registros y no depende de IDs fijos.

Consulta de sólo lectura en JACP-DESKTOP130 / ASEISA_BD, ID 5: existe un único estado Activo y un único Comprador canónico activo. No hace falta ejecutar la semilla sobre esa base por este cierre; se conserva para otros entornos. No se ejecutó el PostDeploy ni se modificaron registros.

Regresión final conjunta: 6989 comprobaciones aprobadas en 26 suites, sin fallidas. Incluye SES008 API/Web/Seguridad, revocación de identidad, restricciones de exportación, aislamiento y datos sensibles. Son pruebas aisladas con dobles SQL, no una certificación integral contra Azure. Logs: %TEMP%/ASEISA-Cierre-Azure-Pruebas-Final/.

La prueba del script combinado se corrigió para tolerar exclusivamente CRLF/LF: conserva la igualdad de contenido y añade una comprobación de que un cambio SQL real siga siendo distinto. No se eliminaron ni deshabilitaron pruebas. Todos los cambios previos quedaron respaldados antes de preparar los commits independientes.

## Confirmación manual posterior a publicación API/Web — 2026-12-14

Resultados informados por el usuario desde Azure: navegación satisfactoria de Administrador, Contador, Auxiliar, Vendedor y Cliente; conservación de Contabilidad; Auxiliar autorizado en Existencias; Vendedor y Cliente reciben HTTP 403 en el Centro de Reportes. El usuario confirmó mediante SQL las siete asignaciones activas de Reportes: tres de Administrador (consultar, existencias, exportar), tres de Contador (consultar, existencias, exportar) y una de Auxiliar (existencias). Ninguna corresponde a Vendedor o Cliente. Esto coincide con el Excel oficial y la matriz SES-008, presente ya en f096cc2; no es una regresión de Configuración General.

Comprobación manual completada en Azure para REP-005: el usuario con únicamente rol Auxiliar puede consultar el reporte, con resultados consistentes con Inventario y botones de exportación ocultos. Ambas solicitudes GET directas de exportación desde la sesión del navegador (Excel y PDF) devuelven HTTP 403 y muestran correctamente acceso denegado. Se validaron los handlers de Web; no se probaron directamente los endpoints de API. Reejecución local de autorización: Web 2.361 y API 2.514 comprobaciones aprobadas; 4.875 en total con servicios/datos simulados, sin acceso a Azure. No sumar esta repetición como cobertura única adicional a la regresión general.

Consulta corregida y conservada en scripts/Diagnostico-PermisosReportes-Azure.sql: las columnas de estado son ESTADO.nombre_estado (no ESTADO.nombre). Sólo contiene SELECT; no fue ejecutada por Codex. El catálogo ROL_PERMISO no sustituye la matriz de autorización por roles de Web/API.
