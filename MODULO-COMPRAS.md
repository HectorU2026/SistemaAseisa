# Módulo de Compras — implementación y validación

Fecha: 1 de diciembre de 2026. Fuente: solicitud «ASEISA – Implementación integral del módulo de Compras» adjunta a esta tarea y código actual del repositorio.

## Alcance y estado de entrega

Se incorporó la interfaz empresarial de consulta, registro, edición, transiciones y anulación de compras, aprovechando CompraController, DA, Flujo, catálogos y cálculos SQL existentes. Los cambios están locales, sin commit ni push. No se conectaron bases, publicaron procedimientos, enviaron correos ni ejecutaron operaciones reales.

La recepción y la creación/consulta de una factura completa **no se declaran terminadas**: las integraciones existentes presentan incompatibilidades que afectan Inventario y Finanzas. Se conservó el endpoint existente y se muestra la relación disponible con Cuentas por pagar, sin presentar botones ficticios. El detalle explica la dependencia. COM-007 y COM-008 quedan parciales y requieren coordinación con los responsables de esos módulos.

La compilación y los ensayos JavaScript no constituyen validación integral contra SQL Server. Windows bloqueó el ejecutor .NET con 0x800711C7; se suspendió su ejecución sin alterar políticas ni intentar alternativas para eludirlo.

## 1. Estado inicial

- Ya existían CompraController, ICompraDA/ICompraFlujo, CompraDA/CompraFlujo y modelos equivalentes en API y Web.
- Los procedimientos AgregarCompra, EditarCompra, AnularCompra, ObtenerCompras, ObtenerCompra y ObtenerCatalogosCompra ya resolvían cabecera/detalle, descuento porcentual, IVA por producto, transacciones y auditoría.
- El consecutivo real se genera en SQL a partir del identificador; se conserva ese mecanismo y las fechas automáticas.
- Faltaban las páginas funcionales de Compras y su servicio HTTP; el acceso principal no llevaba a este flujo.
- Se admitía modificar el indicador de llegada desde registro/edición, sin registrar una recepción de inventario trazable.
- Faltaban la versión esperada para edición, un cambio de estado independiente y algunas restricciones contra transiciones inversas/repetidas y operaciones asociadas.
- La moneda y el historial no estaban disponibles en los resultados consumidos por la nueva interfaz.
- El controlador volvía a consultar la identidad en lugar de aprovechar los claims reconstruidos por la revalidación central.

### Dependencias y conflictos detectados

`CompraDA.FacturarOrdenCompra` llama al procedimiento existente `RegistrarFacturaCompraManual`. Este exige llegada confirmada, crea siempre una cuenta por pagar pendiente, realiza asientos y utiliza el estado Facturada. Sus consultas con bloqueo y comprobación de duplicados preceden al inicio de la transacción; no garantizan por sí solas exclusión concurrente durante la inserción. No se cambió ese procedimiento.

`RegistrarIngresoProducto` utiliza un documento de origen textual; no se encontró una relación estructurada y atómica suficiente para confirmar una orden y evitar entradas repetidas. Marcar una casilla no sustituye esa integración.

Antes de habilitar recepción/facturación deben acordarse: vínculo inventario–orden, unicidad/atomicidad de recepción y factura, contado frente a crédito, períodos contables cerrados (RNF-001), reversión y consulta real del documento de factura. No se añadió un método de valoración ni se modificaron asientos o pagos.

## 2. Interfaces y componentes

| Ruta | Funcionalidad |
|---|---|
| `/Compras/Listado` | Búsqueda por proveedor, estado, paginación, consecutivo, fecha, total, chips, acceso a detalle/edición y modal de anulación. |
| `/Compras/Crear` | Cabecera, productos dinámicos, descuento porcentual, resumen, borrador y cancelación del formulario. |
| `/Compras/Detalle/{id}` | Datos completos, líneas, importes, últimos 50 eventos de auditoría, transiciones, edición/anulación permitidas y relación con cuentas por pagar. |
| `/Compras/Editar/{id}` | Formulario compartido, valores históricos y control de versión. |

Se reutilizan layout empresarial, contactos.css, Bootstrap, iconos, cookie/session revalidation, HttpClientFactory y el lector central de mensajes de error. compras.css añade únicamente reglas específicas: separación de 7 px, hover de 180 ms, foco visible, chips, resumen y tabla adaptable. No se rediseñaron otros módulos.

`CulturaComprasAttribute` fija cultura invariante únicamente durante el ciclo de las páginas de Compras, para enlazar decimales HTML con punto sin ambigüedad. La presentación monetaria utiliza explícitamente es-CR. No cambia la cultura global del sitio.

### Contratos HTTP

Se conservan los existentes:

- GET `/api/Compra` con pagina, tamanoPagina, busqueda e idEstado.
- GET `/api/Compra/{id}`.
- GET `/api/Compra/catalogos`.
- POST `/api/Compra` y PUT `/api/Compra/{id}`.
- PUT `/api/Compra/{id}/anular`.
- POST `/api/Compra/FacturarOrdenCompra` (existente, sin interfaz nueva de facturación).

Se agrega PUT `/api/Compra/{id}/estado` con IdEstado y VersionEsperada. Editar requiere VersionEsperada; cualquier consumidor antiguo de esa operación deberá enviarla. Se conserva el contrato público de registro; ya no se admite fingir una recepción mediante ConfirmacionLlegada=true.

Los modelos incluyen moneda, IdCuentaPagar e historial de metadatos. No se exponen JSON íntegros de BITACORA. Se alinearon además NumeroFacturaProveedor y NumeroAsiento, que ya existían en API y faltaban en Web; las dos copias completas de Compra.cs quedaron iguales por SHA256.

## 3. Seguridad y errores

- Las páginas y CompraController requieren autenticación y reutilizan la identidad revalidada en cada solicitud. No se alteraron login, sesiones ni las API de Seguridad.
- Empresa y actor proceden de los claims reconstruidos por el servidor; no se aceptan desde el formulario. Los procedimientos filtran por empresa y usuario.
- Se excluyen Superadministrador y usuarios cuyo único rol vigente sea Cliente. Un usuario Cliente con otro rol empresarial conserva el acceso que corresponda a ese rol.
- Se conserva la restricción existente Administrador/Contador para anulación. No se implementa la matriz propuesta de SES-008 ni se crea Comprador. La existencia efectiva de ese rol requiere revisar el catálogo en un entorno autorizado; no se inventaron identificadores.
- Los demás accesos internos existentes no se restringen con la futura matriz (incluye la inconsistencia pendiente de Vendedor). SES-008 debe resolverla expresamente.
- La anulación y la transición se validan en backend, además de ocultarse cuando no proceden. No basta la UI.
- Las escrituras Razor usan antifalsificación; no hay reintentos HTTP automáticos de escritura. Se bloquea el doble clic mientras se procesa.
- 401/403/404 mantienen su significado; validación devuelve 400 y conflicto 409. Catálogos ausentes/contratos antiguos devuelven indisponibilidad, no una moneda supuesta ni listado vacío.
- Se conservan los datos y se informa del error. Ante respuesta incierta se pide verificar el resultado antes de repetir. No se garantiza idempotencia persistente para registro tras una pérdida de respuesta: falta una clave de operación acordada si se exige esa garantía.
- Se ajustó la interpretación de errores de factura sólo cuando proceden de RegistrarFacturaCompraManual; fallos técnicos no muestran detalles SQL.

## 4. Reglas funcionales

### Estados y acciones

| Estado | Consulta | Edición | Transición | Anulación |
|---|---|---|---|---|
| Solicitud de cotización | Sí | Sí | Enviada u Orden | Administrador/Contador |
| Solicitud enviada | Sí | Sí | Orden | Administrador/Contador |
| Orden de compra | Sí | Sin recepción ni cuenta por pagar | Ninguna | Sin operaciones asociadas, Administrador/Contador |
| Cancelada | Sí e historial | No | No | No |
| Facturada u otro histórico | Sí | No desde este flujo | No | No desde este flujo |

Se permite registro directo en los tres estados iniciales admitidos por el backend, nunca Cancelada. «Solicitud enviada» registra un cambio de estado; no envía correo.

Edición y transición comparan la fecha efectiva de modificación/creación/emisión leída previamente. SQL bloquea la cabecera dentro de la transacción; una versión obsoleta devuelve conflicto. Anulación comprueba el estado actual y las asociaciones bajo transacción; repetirla devuelve conflicto. Se conserva el registro cancelado y su historia.

Los indicadores de recepción y las cuentas por pagar bloquean cambios que podrían contradecir movimientos existentes. Movimientos históricos sin vínculo estructurado con la orden no pueden detectarse de forma fiable: revisarlos antes de integrar Inventario. No se borra ni revierte una recepción desmarcando una casilla.

### Catálogos y campos

Nuevas selecciones: proveedores/contactos habilitados, productos y términos de pago activos de la empresa. En edición se conserva el proveedor, producto y término histórico de la compra aunque estén inactivos. No se admiten productos ajenos a la empresa ni inactivos que no pertenecían a esa compra.

Identificador, consecutivo, fechas, empresa y actor son automáticos. El precio editable es el costo negociado de compra; la referencia inicial procede del costo de catálogo, nunca del precio de venta. No se cambia el precio de venta del producto.

De 1 a 500 líneas, sin duplicados; cantidad entera positiva, precio no negativo con hasta dos decimales y límites compatibles con DECIMAL(18,2). Descuento general entre 0 y 100 con hasta dos decimales. Se validan campos y límites en navegador, modelo/Flujo y SQL. Totales recibidos del navegador no son autoridad.

### Dinero, IVA y redondeo

1. Subtotal de línea = cantidad × precio de compra.
2. Descuento general = redondear(subtotal general × porcentaje / 100, 2).
3. Distribuir el descuento en centavos entre las líneas por mayor resto, con desempate por IdProducto; no aplicar todo a una única tasa de IVA.
4. IVA de línea = redondear((subtotal de línea − descuento asignado) × tasa / 100, 2).
5. Total = suma de bases netas + suma del IVA de las líneas.

C# usa decimal, SQL usa DECIMAL y el navegador BigInt en unidades escaladas. El catálogo serializa precios/tasas como texto para evitar pérdida previa en JSON/Number. Redondeo monetario AwayFromZero, equivalente a ROUND de SQL para importes no negativos. En edición se conserva la tasa histórica de la línea existente.

Ejemplo: dos unidades a 10.000 con IVA 13 %, una a 5.000 con IVA 4 %: subtotal 25.000, IVA 2.800, total 27.800. Con descuento 10 %: descuento 2.500, IVA 2.520, total 25.020. Los ensayos JavaScript comprueban estas reglas.

La moneda procede de EMPRESA.moneda_base; CRC y USD se presentan diferenciadas, sin convertir importes. ORDEN_COMPRA no conserva una instantánea histórica de moneda: cambiar la moneda base de una empresa con compras previas requiere resolver esa regla antes de hacerlo. No se agregó una columna ni una conversión implícita.

### Borradores

Sólo creación: sessionStorage, versión de formato, moneda y campos introducidos, sin token, contraseña ni datos de conexión. Clave opaca derivada de identidad, empresa y emisión de cookie; cambia al iniciar otra sesión. No reemplaza almacenamiento servidor y no sobrevive necesariamente al cierre de la pestaña.

Se conserva al navegar/recargar y ante errores; al volver se ofrece continuar o descartar. Se revisan catálogos actuales al recuperar y se advierte si cambió la moneda, sin convertir silenciosamente. Un formulario vacío no crea un borrador artificial. Se limpia después de registro confirmado, descarte/cancelación y salida/cambio de sesión. Cancelar edición no borra un borrador de creación separado. La renovación de la cookie puede cambiar el ámbito y descartar un borrador anterior. Sigue siendo información local visible al usuario del navegador; no es un almacén de secretos.

Cancelar registro, cancelar edición y anular compra son operaciones distintas. Los dos primeros abandonan el formulario con confirmación; sólo el último modifica el estado en SQL.

## 5. Matriz de trazabilidad: 24 comprobaciones

El documento recibido enumera siete escenarios de COM-001, cinco de COM-002 y tres de COM-007; no adjunta la enumeración oficial completa de los otros nueve. Para evitar inventar una atribución oficial, las filas restantes se identifican como **cobertura operativa propuesta**. Deben contrastarse con la matriz del curso. Una fila «pendiente manual» no equivale a HU validada integralmente.

| HU | Escenario | Implementación | Evidencia | Estado | Observaciones |
|---|---|---|---|---|---|
| COM-001 | 1 Registro exitoso | Crear, servicio y AgregarCompra | GET real Razor simulado pasó; POST pendiente | Implementado, pendiente de prueba manual | Confirmar persistencia/PRG/auditoría. |
| COM-001 | 2 Caracteres numéricos inválidos | Validadores por campo y servidor | compras.cjs valida entradas | Implementado, pendiente de prueba manual | DOM y POST no completados. |
| COM-001 | 3 Obligatorios vacíos | ModelState, HTML y SQL | Revisión estática | Implementado, pendiente de prueba manual | No guardar con catálogos incompletos. |
| COM-001 | 4 Borrador al salir | Scope y sessionStorage | Pruebas JS de aislamiento aprobadas | Implementado, pendiente de prueba manual | Probar navegación real y recuperación. |
| COM-001 | 5 Confirmar cancelación | Modal descarta creación/borrador | Revisión estática | Implementado, pendiente de prueba manual | Sin escritura API. |
| COM-001 | 6 Rechazar cancelación | Continuar cierra modal | Revisión estática | Implementado, pendiente de prueba manual | Mantener campos. |
| COM-001 | 7 Negativos | Cliente, modelo y SQL | Pruebas JS aprobadas | Implementado, pendiente de prueba manual | SQL pendiente. |
| COM-002 | 1 Edición exitosa | Formulario compartido y versión | Pruebas C# preparadas/compiladas | Implementado, pendiente de prueba manual | SQL pendiente de publicar. |
| COM-002 | 2 Caracteres inválidos | Mismas reglas que registro | Pruebas JS aprobadas | Implementado, pendiente de prueba manual | Integración pendiente. |
| COM-002 | 3 Obligatorios vacíos | ModelState y backend | Revisión estática | Implementado, pendiente de prueba manual | No altera original ante rechazo. |
| COM-002 | 4 Valores negativos | Validación común | Pruebas JS aprobadas | Implementado, pendiente de prueba manual | Integración pendiente. |
| COM-002 | 5 Valores negativos | Validación común | Pruebas JS aprobadas | Implementado, pendiente de prueba manual | Cantidad cero también se rechaza como comprobación adicional. |
| COM-003 | Confirmar anulación (propuesto) | Modal y cambio lógico por backend | Revisión estática | Implementado, pendiente de prueba manual | No borra registro ni historial. |
| COM-003 | Rechazar anulación (propuesto) | Volver cierra modal sin solicitud | Revisión estática | Implementado, pendiente de prueba manual | No confundir con cancelar formulario. |
| COM-004 | Consultar/buscar/filtrar/paginar (propuesto) | Listado y detalle | GET listado Razor simulado pasó | Implementado, pendiente de prueba manual | Verificar filtros y SQL real. |
| COM-004 | Vacío y sin coincidencias (propuesto) | Estados vacíos diferenciados | Revisión de vista | Implementado, pendiente de prueba manual | Fallos API nunca son vacío. |
| COM-005 | Acceder a edición (propuesto) | Acciones y guardas backend | Revisión estática | Implementado, pendiente de prueba manual | Recibida/facturada/cancelada bloquean. |
| COM-006 | Anulación válida (propuesto) | Modal, política y transacción | Revisión estática | Implementado, pendiente de prueba manual | Sin eliminación física. |
| COM-006 | Anulación inválida/repetida (propuesto) | Conflicto por estado/operaciones | Revisión estática | Implementado, pendiente de prueba manual | Concurrencia SQL pendiente. |
| COM-007 | Confirmación factura | Endpoint financiero existente | Revisado, no ejecutado | Parcialmente implementado | UI no habilitada por conflicto de integración. |
| COM-007 | Cancelación factura | No hay formulario paralelo | Sin nueva implementación | Pendiente por dependencia externa | Integrar con facturación legítima. |
| COM-007 | Estado incorrecto | Validación existente de factura | SQL revisado | Parcialmente implementado | Llegada/Facturada difieren de la propuesta. |
| COM-008 | Consultar factura asociada (propuesto) | IdCuentaPagar y acceso al módulo existente | Vista detalle | Parcialmente implementado | Cuenta por pagar no equivale a documento factura. |
| COM-008 | Evitar duplicados (propuesto) | Comprobación financiera existente | Revisión detectó riesgo de carrera | Pendiente por dependencia externa | Mover validación/bloqueo a transacción antes de habilitar UI. |

La recepción no se habilitó: depende del vínculo idempotente con Inventario. La cobertura monetaria exacta sí está implementada y verificada aisladamente en JavaScript; no certifica persistencia financiera.

## 6. Cambios SQL pendientes de publicación

Sólo en el proyecto autoritativo ASEISA.API/BD:

| Archivo | Cambio |
|---|---|
| AgregarCompra.sql | Impide simular recepción; límites de importe de línea/impuesto/total controlados. |
| EditarCompra.sql | VersionEsperada, transiciones hacia adelante, bloqueo por recepción, selección histórica y límites numéricos. |
| AnularCompra.sql | Rechaza repetición, estados ajenos y recepción existente. |
| ObtenerCompras.sql | Moneda y referencia de cuenta por pagar. |
| ObtenerCompra.sql | Moneda, referencia financiera y tercer resultado de historial limitado a metadatos. |
| ObtenerCatalogosCompra.sql | Quinto resultado con moneda de empresa. |
| CambiarEstadoCompra.sql (nuevo) | Transacción, versión esperada, transiciones, asociaciones y auditoría. |
| BD.sqlproj | Incluye CambiarEstadoCompra para compilación autoritativa. |

No se modificaron tablas, permisos SQL, proyectos secundarios, procedimientos de usuarios, Inventario ni Facturación. No se ejecutó SSDT ni se generó/publicó un DACPAC en esta tarea. ScriptDom es únicamente análisis sintáctico, no compilación del modelo de base de datos.

Publicar los procedimientos coordinadamente antes de activar esta versión de Web/API: el DA espera la moneda en el quinto resultado de catálogo y falla de forma controlada si aún está el procedimiento antiguo. ObtenerCompra admite el historial opcional, pero se recomienda desplegar las siete definiciones juntas. Editar exige el nuevo parámetro de versión.

## 7. Validaciones realizadas y límites

### Compilación

Compilaciones .NET con --no-restore, sin iniciar aplicaciones y con salidas separadas para las aplicaciones:

- ASEISA.Web: 0 errores; última compilación 48 advertencias al recompilar Abstracciones y sus consumidores.
- ASEISA.API: 0 errores; última compilación incremental 0 advertencias. La anterior más amplia reportó 81.
- Seguridad.API (compatibilidad, sin cambios funcionales): 0 errores; 2 advertencias NU1902 en la compilación incremental.
- Ejecutor RevalidacionIdentidad.ASEISA: 0 errores, 25 advertencias.

Los recuentos varían por recompilación incremental/dependencias. Permanecen avisos de nulabilidad y paquetes existentes; en particular Microsoft.AspNetCore.WebUtilities 2.3.10 tiene NU1902. No se actualizó una dependencia transversal como parte de Compras.

### Pruebas ejecutadas

- compras.cjs: **15 aprobadas** (IVA mixto, descuento, reparto por mayor resto, entradas inválidas, moneda y ámbito/limpieza del borrador); sin HTTP ni SQL.
- aseisa-mensajes.cjs: **9 aprobadas**; sin HTTP/SQL/correos.
- registro-campos.cjs: **17 aprobadas**; sin HTTP/SQL/correos.
- node --check: ambos scripts nuevos de Compras sin errores sintácticos.
- ScriptDom TSql160: los siete procedimientos nuevos/modificados sin errores de sintaxis.
- Comprobar-EsquemaSql.ps1: 38 enlaces válidos, fuente única y protección secundaria intacta.
- git diff --check: sin errores de espacios/conflictos.
- Se verificó por SHA256 que Login.cshtml.cs conserva exactamente el contenido local previo del usuario; no se revirtió ese cambio.

### Pruebas C# e integración simulada

Se ampliaron las pruebas del ejecutor existente con cálculo decimal, estados y Flujo, y con páginas Razor reales conectadas a una API simulada. En un primer intento permitido pasaron las comprobaciones anteriores y los GET de listado/registro de Compras. El POST de registro reveló un error de enlace de decimales bajo es-CR; se añadió el filtro de cultura acotado a Compras.

Al volver a ejecutar, Windows bloqueó la carga de RevalidacionIdentidad.ASEISA.dll con 0x800711C7. Se suspendió la ejecución. **La corrección posterior y el resto de las nuevas pruebas C# sólo están compiladas, no ejecutadas satisfactoriamente.** No se creó otro ejecutor ni se cambió optimización para sortear el bloqueo.

No se ejecutaron Web/API reales, navegador/DOM, SQL Server, concurrencia real, pruebas visuales ni pruebas integrales. Por tanto, ninguna HU queda certificada sólo por compilar.

## 8. Guía de pruebas manuales en entorno autorizado

1. Preparar un entorno sintético aislado. Verificar instancia/base y todas las conexiones de ambas API antes de iniciar. No utilizar la base original para pruebas automatizadas. Compilar el proyecto SQL autoritativo con herramientas SSDT autorizadas, revisar DeployReport/script y publicar únicamente después de una autorización independiente.
2. Incorporar las siete definiciones SQL coordinadas. Confirmar sus parámetros y resultados con el código actual; no publicar el proyecto secundario de Seguridad.
3. Datos: dos empresas ficticias; administrador, contador, auxiliar empresarial y Cliente; otro actor de la segunda empresa. Proveedor/contacto activo, otro inactivo, productos con IVA 13 %, 4 % y 0 %, producto inactivo y términos reales 0/8/15/30/60/90 días cuando existan. Resolver estados desde nombres de catálogo, nunca IDs supuestos.
4. Iniciar las aplicaciones normalmente sólo si Windows lo permite. Ingresar como usuario empresarial. Abrir Compras desde menú/panel y por URL. Cliente único y Superadministrador deben recibir rechazo; el acceso cruzado no debe revelar cabecera, líneas ni historial.
5. Abrir Nueva compra. Verificar catálogos, fechas automáticas y costos de adquisición. Crear el ejemplo 25.000/2.800/27.800; cambiar cantidades, tasas de productos y descuento 10 % para 25.020. Probar reparto de un centavo y descuento 100 %. Comparar navegador, API y detalle persistido, no sólo el resumen previo.
6. Intentar vacío, cantidades 0/negativas/fraccionarias, letras, precios negativos/con tres decimales, descuento >100 y productos duplicados. Debe rechazarse sin guardar. Repetir manipulando el POST/API: empresa/actor/totales ajenos no deben imponerse al servidor. Probar límites DECIMAL sin provocar 500.
7. Cambiar de módulo, recargar y regresar: ofrecer recuperar/descarte. Verificar formulario inicialmente vacío, retención ante fallo API, moneda cambiada y catálogos inactivos. Cerrar sesión y entrar con otro usuario/empresa: no ofrecer el borrador anterior. Guardar con éxito y cancelar registro deben limpiarlo.
8. Cancelar registro y rechazar confirmación: conservar formulario. Confirmar: volver con «Compra cancelada», sin nueva cabecera. Cancelar edición no modifica SQL ni borra un borrador de creación separado.
9. Buscar proveedor, filtrar estado, paginar y limpiar. Verificar orden descendente de fecha y que Volver conserva filtros locales. Probar cero registros y cero coincidencias. API desconectada debe mostrar error, nunca vacío.
10. Detalle: consecutivo real, proveedor, términos históricos, fechas, moneda, productos, descuento, IVA, total y últimos 50 eventos. Canceladas siguen consultables. No exponer JSON completo de auditoría.
11. Editar: cambiar precio/cantidad y guardar; verificar fecha de modificación y un evento EDITAR. Inactivar un catálogo en la fixture autorizada y comprobar conservación histórica sin permitir nuevos productos inactivos. Abrir dos pestañas y editar ambas: la segunda escritura obsoleta devuelve 409 y conserva datos para revisión.
12. Estados: cotización→enviada→orden y cotización→orden. Repetir, retroceder o manipular estado Cancelada por edición debe rechazarse. Comprobar exactamente un cambio/auditoría por éxito. Marcar enviada no debe enviar correo ni generar movimientos.
13. Anular con Administrador/Contador, aceptar/rechazar modal y repetir la solicitud. Debe cambiar estado una sola vez, sin borrar líneas. Otro rol no puede anular por URL/POST/API. No permitir edición/estado/anulación de recibidas o con cuenta por pagar. Verificar concurrencia con las operaciones reales asociadas sólo al resolver la integración financiera.
14. Simular 401/403/404/409/503/timeout desde servicios: sesión y permisos correctos, sin mensajes técnicos, sin éxito falso, sin reintentos de escritura. Si la respuesta de registro se pierde, verificar primero si se creó la orden; no repetir a ciegas.
15. Inspeccionar teclado/foco/hover, tablas móviles, modales, validación por campo, carga y retorno después de error. Confirmar POST-Redirect-GET y ausencia de dobles envíos en el navegador.
16. Facturación/recepción: coordinar primero la resolución del bloqueo descrito. Luego probar contado/crédito, períodos cerrados, duplicados concurrentes, una única recepción y contabilización, relación factura–orden y consulta del documento real. No usar la cuenta por pagar como sustituto de factura.

## 9. Decisiones y tareas pendientes

- Acordar integración de recepción y sus vínculos/idempotencia con Inventario.
- Resolver contado/crédito, cierre de períodos, atomicidad de duplicados y estado Facturada con Finanzas antes de habilitar facturación en Compras.
- Obtener la matriz oficial completa de 24 escenarios para confirmar la atribución de las nueve filas operativas propuestas.
- Ejecutar la suite C# y pruebas navegador/SQL en un entorno autorizado por Windows; no cambiar políticas para ejecutarlas.
- Evaluar idempotencia persistente para registro si debe impedirse también la repetición tras timeout/reinicio, no sólo doble clic.
- Acordar tratamiento histórico de cambios de moneda de empresa; no hay instantánea de moneda en la orden actual.
- Definir permisos finales en SES-008 posteriormente; no está implementada en esta tarea.

## 10. Archivos de la entrega

La lista siguiente excluye el cambio previo del usuario en Login.cshtml.cs, que permanece intacto.

- `ASEISA.API/Abstracciones/Interfaces/DA/ICompraDA.cs`
- `ASEISA.API/Abstracciones/Interfaces/Flujo/ICompraFlujo.cs`
- `ASEISA.API/Abstracciones/Modelos/Compra.cs`
- `ASEISA.API/API/Controllers/CompraController.cs`
- `ASEISA.API/BD/BD.sqlproj`
- `ASEISA.API/BD/dbo/Stored Procedures/AgregarCompra.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/AnularCompra.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/CambiarEstadoCompra.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/EditarCompra.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/ObtenerCatalogosCompra.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/ObtenerCompra.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/ObtenerCompras.sql`
- `ASEISA.API/DA/CompraDA.cs`
- `ASEISA.API/Flujo/CompraFlujo.cs`
- `ASEISA.Web/Abstracciones/Modelos/Compra.cs`
- `ASEISA.Web/Web/Modelos/ComprasVista.cs`
- `ASEISA.Web/Web/Pages/Compras/_Anular.cshtml`
- `ASEISA.Web/Web/Pages/Compras/_Formulario.cshtml`
- `ASEISA.Web/Web/Pages/Compras/CompraPageModel.cs`
- `ASEISA.Web/Web/Pages/Compras/Crear.cshtml`
- `ASEISA.Web/Web/Pages/Compras/Crear.cshtml.cs`
- `ASEISA.Web/Web/Pages/Compras/CulturaComprasAttribute.cs`
- `ASEISA.Web/Web/Pages/Compras/Detalle.cshtml`
- `ASEISA.Web/Web/Pages/Compras/Detalle.cshtml.cs`
- `ASEISA.Web/Web/Pages/Compras/Editar.cshtml`
- `ASEISA.Web/Web/Pages/Compras/Editar.cshtml.cs`
- `ASEISA.Web/Web/Pages/Compras/FormularioCompraModel.cs`
- `ASEISA.Web/Web/Pages/Compras/Listado.cshtml`
- `ASEISA.Web/Web/Pages/Compras/Listado.cshtml.cs`
- `ASEISA.Web/Web/Pages/Index.cshtml`
- `ASEISA.Web/Web/Pages/Seguridad/Login.cshtml`
- `ASEISA.Web/Web/Pages/Shared/_Layout.cshtml`
- `ASEISA.Web/Web/Program.cs`
- `ASEISA.Web/Web/Servicios/BorradorCompras.cs`
- `ASEISA.Web/Web/Servicios/ComprasApiService.cs`
- `ASEISA.Web/Web/wwwroot/css/compras.css`
- `ASEISA.Web/Web/wwwroot/js/compras-sesion.js`
- `ASEISA.Web/Web/wwwroot/js/compras.js`
- `MODULO-COMPRAS.md`
- `tests/RevalidacionIdentidad/ASEISA/RevalidacionIdentidad.ASEISA.csproj`
- `tests/RevalidacionIdentidad/compras.cjs`
- `tests/RevalidacionIdentidad/Program.cs`
- `tests/RevalidacionIdentidad/PruebasCompras.cs`
- `tests/RevalidacionIdentidad/PruebasFlujoLogin.cs`


## Segunda iteración: correcciones funcionales y visuales

### Diagnóstico y alcance

El usuario confirmó manualmente el funcionamiento de listado, detalle, registro, varias líneas, cálculos de sus ejemplos, estados iniciales y anulación. Esta iteración conserva esos flujos. No habilita las integraciones pendientes de Inventario/Facturación, no altera permisos ni implementa SES-008.

**Edición:** se detectó un defecto concreto en el contrato Dapper: VersionEsperada era parte de un objeto anónimo sin DbType explícito. DateTime se enviaba con el tipo SQL legado, mientras EditarCompra compara DATETIME2(7). Al convertir una fecha `2026-12-01T11:26:43.1234567` a SqlDateTime, queda `2026-12-01T11:26:43.1230000`: 4567 ticks de diferencia. Se reprodujo esa conversión localmente, sin conexión SQL. La comparación exacta podía devolver 51210/409 incluso sin otra edición, incluida una compra sin fecha de modificación, cuya versión procede de fecha_creacion. No se inspeccionó la fila real OC-0000000003 ni se declara confirmado su resultado en la base.

Solución: DynamicParameters y **DbType.DateTime2 explícito** para version_esperada en Editar y CambiarEstado. Se mantiene la serialización de ida/vuelta `O`, DateTime con siete decimales y la comparación exacta bajo bloqueo SQL. No se redondea ni tolera una diferencia artificial, no se sustituye la versión enviada por la recién consultada y no se elimina concurrencia. La fecha requerida y los campos comerciales conservan sus reglas. Debe verificarse el guardado real después de recompilar las aplicaciones.

El backend devuelve códigos seguros exclusivos de Compras para versión obsoleta, operaciones asociadas y estado no permitido. El servicio Web interpreta únicamente esos códigos y utiliza mensajes fijos; nunca presenta texto SQL arbitrario. Los demás errores siguen usando el manejo transversal existente. No hay reintentos de escrituras.

**Estado durante edición:** el campo permanece informativo. EditarCompra ahora rechaza cualquier IdEstado diferente del estado actual; los cambios legítimos se realizan mediante CambiarEstadoCompra desde el detalle. Se requiere actualizar posteriormente sólo ese procedimiento para incorporar esta defensa adicional. La corrección de precisión Dapper no necesita cambiar la base.

### Alerta vacía y validaciones

La caja roja vacía procedía de aplicar alert/alert-danger al validation-summary aun estando válido; no existía una regla local que lo ocultara. El resumen se renderiza sólo con ModelState inválido, y el estilo de Compras oculta contenedores de validación válidos. No cambia estilos globales.

Anteriormente calcular intentaba interpretar el IVA de un producto inexistente al agregar una fila: el error «sólo admite números» ocultaba la falta de selección. Se separaron validación de producto, campos obligatorios, cantidad positiva, precisión, negativos y descuento. Una fila nueva no muestra mensajes antes de la interacción o del intento de guardar. Se revisan todas las filas al enviar, se limpian los mensajes corregidos y quitar la fila elimina sus errores.

El resumen vacío muestra cero en la moneda correspondiente. Sólo las filas completas se calculan; ante filas pendientes se identifica el cálculo como provisional, sin permitir el envío incompleto. Continúan BigInt, descuento proporcional, tasas originales, redondeo y recálculo del servidor.

### Funcionamiento de borradores

- **Volver al listado:** si no hay datos relevantes, navega directamente. Si los hay, ofrece Guardar borrador y salir, Descartar y salir o Seguir editando. Si sessionStorage falla, no abandona la página afirmando que guardó.
- **Cancelar registro:** solicita confirmación de descarte; elimina el borrador únicamente al confirmar.
- **Cancelar edición/volver desde edición:** descarta sólo cambios no guardados de esa edición, sin modificar la compra ni un borrador de creación separado.
- **Listado:** tarjeta informativa sólo si existe un borrador del ámbito vigente; Continuar borrador abre Crear y recupera los campos, líneas y descuento. Descartar exige confirmación.
- **Nueva compra con borrador:** sigue ofreciendo continuar o descartar antes de permitir otro guardado; no sobrescribe el anterior silenciosamente.
- Navegación a otros módulos, recarga, historial y fallos conservan el borrador mediante los eventos existentes. Éxito confirmado, descarte, cierre de sesión o cambio de contexto lo limpian.
- sessionStorage continúa aislado por identidad, empresa y emisión de cookie; no contiene tokens/contraseñas ni crea filas SQL. No sincroniza dispositivos y puede desaparecer al cerrar la pestaña. Una renovación de cookie que cambie el ámbito también puede invalidarlo.

### Diseño

La clase contactos-panel representa la envoltura, pero el padding de Contactos está en panel-header/cuerpos internos. Compras la utilizaba con contenido directo, de ahí el contenido pegado al borde. Se añade padding **sólo bajo compras-page**, sin alterar Contactos ni otros mantenimientos.

Se mantienen contactos.css, Bootstrap, iconos y contacto-modal. Se ajustan títulos, tamaños de controles, proporciones de columnas, importes alineados, resumen compacto, acciones finales Cancelar/Guardar, foco/hover, tablas y pie de paginación. Se ocultan controles de paginación para una sola página. La pantalla de detalle incorpora cuadrícula de datos, fecha requerida y sección Gestión de la compra con indicador informativo; Cancelada/Facturada no se representan como un avance falso.

Los modales de anulación, descarte, salida, cancelación y transición reutilizan el círculo de icono, título centrado, texto y acciones de los mantenimientos. Las transiciones solicitan confirmación sin enviar correos. Los porcentajes y términos de pago dejan de mostrar ceros y días redundantes; los estados se presentan con acentos sin cambiar valores persistidos.

### Archivos de esta iteración

- `ASEISA.API/DA/CompraDA.cs`: tipo DateTime2 explícito para concurrencia.
- `ASEISA.API/API/Controllers/CompraController.cs`: códigos seguros de conflictos conocidos.
- `ASEISA.API/BD/dbo/Stored Procedures/EditarCompra.sql`: edición comercial no cambia estados.
- `ASEISA.Web/Web/Servicios/ComprasApiService.cs`: lectura de códigos locales seguros.
- `ASEISA.Web/Web/Pages/Compras/CompraPageModel.cs`: mensajes específicos locales.
- `ASEISA.Web/Web/Modelos/ComprasVista.cs`: presentación de estados y porcentajes.
- `ASEISA.Web/Web/Pages/Compras/_Formulario.cshtml`: validaciones, ayuda de estado y acciones diferenciadas.
- `ASEISA.Web/Web/Pages/Compras/Listado.cshtml`: tarjeta del borrador y paginación.
- `ASEISA.Web/Web/Pages/Compras/Detalle.cshtml`: cuadrícula, gestión y confirmación de estados.
- `ASEISA.Web/Web/Pages/Compras/_Anular.cshtml`: modal consistente.
- `ASEISA.Web/Web/Pages/Compras/_DescartarBorrador.cshtml` (nuevo): confirmación reutilizada por listado/formulario.
- `ASEISA.Web/Web/wwwroot/js/compras.js`: validaciones graduales, recuperación y salida.
- `ASEISA.Web/Web/wwwroot/css/compras.css`: estilos acotados al módulo.
- `tests/RevalidacionIdentidad/compras.cjs`: ocho casos adicionales de validación.
- `MODULO-COMPRAS.md`: este informe.

Se preservan los cambios anteriores de Compras y el cambio previo del usuario en Login.cshtml.cs. La matriz anterior ya identifica COM-002 escenario 4 como **Cancelación de edición** y escenario 5 como valores negativos. No se recibió Excel oficial; continúan señaladas como propuestas las atribuciones restantes que no estaban enumeradas en el documento original.

### Validaciones de esta iteración

- Web y ASEISA.API compilan con cero errores. La última compilación de Web reportó 8 advertencias existentes; API 0 en compilación incremental (la que recompiló DA reportó 4 de otros archivos). No son pruebas funcionales.
- 23 comprobaciones de Compras en Node aprobadas: ocho nuevas sobre validación progresiva, obligatorio/numérico, negativos, cero, descuento y precisión; se conservan cálculos y pruebas de ámbito de borradores.
- 9 pruebas de mensajes y 17 de campos existentes aprobadas; sin HTTP, SQL ni correo.
- JavaScript pasa node --check. Los siete procedimientos de Compras pasan ScriptDom TSql160. El control de esquema conserva 38 referencias y fuente única.
- Reproducción local SqlDateTime de la pérdida de precisión: diferencia 4567 ticks; sin acceso a bases.
- El proyecto de pruebas .NET compila con cero errores y 25 advertencias existentes; no se ejecutó. Se confirmó que Login.cshtml.cs conserva su hash inicial y git diff --check no reporta errores.
- No se reejecutó el ejecutor .NET bloqueado anteriormente por Windows. No se iniciaron aplicaciones ni se alteraron políticas para sortear el bloqueo. No se declara realizada una validación de navegador/DOM ni a 1366×768/1920×1080.
- No se abrió conexión SQL, ejecutaron procedimientos, enviaron correos, publicaron DACPAC ni hicieron commit/push.

### Guía breve de repetición manual

En un entorno de pruebas autorizado y aislado, con conexiones verificadas y sin escrituras automatizadas sobre la base original:

1. Recompilar Web/API; actualizar EditarCompra sólo mediante un despliegue posterior autorizado y revisado. Conservar el resto de los procedimientos de la primera entrega si aún están pendientes.
2. Abrir Nueva compra: sin alerta roja ni errores; resumen cero. Agregar una fila vacía: sin error numérico. Guardar incompleto: selección/obligatorios específicos. Probar cero, negativo, letras, más decimales y su corrección. Quitar la fila inválida debe limpiar su error. Comprobar el ejemplo 25.000/2.800/27.800 y descuento 10 % → 25.020.
3. Llenar proveedor, términos, fecha, líneas y descuento. Volver: Seguir editando conserva; Guardar borrador y salir muestra tarjeta; Continuar recupera todos los campos. Probar recarga, otra página y navegación del navegador. Descartar desde tarjeta exige confirmación. Cancelar registro no borra hasta confirmar. Un fallo de guardado conserva información.
4. Editar una compra sin modificación previa y otra previamente modificada: cambiar términos, fecha, cantidad, precio y líneas; guardar. Debe conservar consecutivo/fecha original, cambiar fecha_modificacion, auditar una vez y volver al listado. Probar dos pestañas: el segundo guardado debe producir mensaje específico de versión obsoleta, sin sobrescritura.
5. Manipular IdEstado en edición: debe rechazarse. Usar acciones del detalle para cotización→enviada→orden y cotización→orden, aceptando/rechazando sus modales. No debe enviarse correo. Probar anulación y sus restricciones existentes.
6. Verificar en ambas resoluciones solicitadas y móvil: tarjetas con padding, filtros alineados, columnas, resumen, foco, modales y ausencia de desbordamientos. Confirmar que Cancelada y Facturada no ofrecen un progreso engañoso.
7. Confirmar aislamiento por empresa/sesión, cierre de sesión y conservación ante 409/503/timeout. No repetir una escritura incierta sin verificar primero el resultado.

Estos pasos de navegador, persistencia, auditoría y concurrencia real permanecen pendientes; las pruebas aisladas no los sustituyen.

## Ajustes finales de presentación y costo unitario

- Listado: chips sin salto de línea; columnas de consecutivo, fecha, importe, estado y acciones reservan su ancho de contenido. Proveedor aprovecha el espacio restante. Acciones en una fila con separación de 8 px. La tabla mantiene su contenedor responsivo y permite desplazamiento horizontal cuando no cabe, en lugar de comprimir botones o partir estados.
- Detalle: se retiró el margen superior exclusivo de Anular y se agruparon ambas acciones con align-items:center y gap:10px. Comparten altura mínima de 42px, tipografía, grosor de borde, radio y padding; se conserva la señal destructiva de Anular. En espacios pequeños pueden reorganizarse sin superponerse.
- Registro, edición y detalle muestran «Costo unitario de compra». Se conserva PrecioUnitario como nombre interno del contrato para no introducir incompatibilidades.
- Revisión estática: ObtenerCatalogosCompra ya devuelve PRODUCTO.costo_promedio como CostoReferencia. Se mantiene como sugerencia editable al seleccionar un producto; no se usa el precio de venta. Sin referencia, el campo sigue permitiendo ingreso manual. FormularioCompraModel carga cada costo histórico desde Original.Productos y JavaScript sólo sugiere el de catálogo al cambiar explícitamente el producto, no al abrir la edición. No se modificó esa lógica ni se escriben costos de catálogo desde el formulario.
- Archivos de este ajuste: Listado.cshtml, Detalle.cshtml, _Formulario.cshtml, compras.css y este documento. No hubo cambios SQL, backend, permisos ni otros módulos.
- Validaciones: Web compila sin errores (8 advertencias existentes); las 23 comprobaciones JavaScript de Compras continúan aprobadas. Revisión estática del origen del costo, carga histórica y contratos; git diff --check sin errores. No se ejecutaron aplicaciones bloqueadas ni pruebas contra SQL.
- Pendiente manual: comprobar en 1920×1080, 1366×768 y móvil el estado más largo y las tres acciones; verificar alineación de botones del detalle. Seleccionar un producto, modificar su costo sugerido y abrir una compra cuyo costo histórico difiera del catálogo: debe conservarse el histórico. No se declara ejecutada una comprobación visual de navegador.

Estos ajustes no agregan cambios SQL pendientes; se mantienen únicamente los ya documentados de entregas anteriores. No se publicaron objetos ni se modificaron bases de datos; sin commit ni push.
## Actualización: integración de crédito implementada localmente

El bloqueo de recepción/facturación descrito en las iteraciones históricas queda sustituido, para el nuevo flujo de crédito, por la implementación documentada en INTEGRACION-COMPRAS-CONTABILIDAD.md. Incluye recepciones parciales verificables, factura estructurada, CxP y asiento Borrador atómicos; requiere publicar SQL y validar en copia aislada. Contado y reversión/cancelación coordinada de recepciones/facturas siguen fuera de este flujo. No se declara validación integral de COM-007/COM-008 ni se corrigen asociaciones históricas automáticamente.
