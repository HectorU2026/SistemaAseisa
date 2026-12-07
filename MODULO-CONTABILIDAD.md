# Módulo de Contabilidad — implementación local

Fecha: 1 de diciembre de 2026. Fuente: Excel oficial `G1_SC603_K_Requerimientos (5).xlsx`, hoja Contabilidad; CONTABILIDAD-ANALISIS.md; instrucciones de implementación integral aprobadas. Se conserva la arquitectura API → Flujo → DA → SQL y Web Razor → servicio HTTP.

## Estado de entrega y límites

Se implementaron los mantenimientos de impuestos y diarios, configuración, períodos y núcleo de asientos, se corrigieron los mantenimientos previos y se integró la generación en compras y ambas entradas de cobro. Hay código y esquema preparados localmente, **no desplegados ni validados integralmente contra una base**.

Dos dependencias impiden declarar terminado todo el alcance funcional:

1. **Facturación heredada:** su confirmación/inactivación/restablecimiento cambia el estado de su asiento ligado. La nueva gestión no permite editar, cancelar o revertir genéricamente asientos de origen Factura, para no desincronizar el documento comercial ni sustituir una reversión por el retorno del asiento a Borrador. Esas acciones permanecen bloqueadas desde la nueva interfaz y SQL. Se conserva el flujo heredado, ahora sujeto a períodos; requiere coordinación antes de unificar su ciclo con Contabilizado/Reversión. CON-008/009 son parciales para ese origen.
2. **Multimoneda:** los cobros cuyo documento no esté en la moneda base se rechazan transaccionalmente. Falta una convención persistida suficiente de moneda de cuenta bancaria y base histórica para convertir de forma segura usando la tasa y dirección correctas. No se inventa una tasa ni se asume CRC. Se muestra configuración pendiente. La conversión multimoneda completa queda pendiente; no se afirma implementada por almacenar un campo TipoCambio. Compras mantiene el modelo previo de importes en moneda base: las órdenes no guardan una instantánea histórica de moneda. Un cambio de moneda base de empresa requiere revisión previa.

No se ejecutaron SQL, migraciones, publicación, correos ni aplicaciones; no se modificaron bases de datos ni políticas de Windows. Sin commit/push y sin SES-008. El runner .NET previamente bloqueado no se volvió a ejecutar. Se conserva el documento de análisis previo sin modificaciones.

## 1. Correcciones CON-001 a CON-006

- El formulario de cuenta retorna a su listado real, no a ./Index inexistente.
- CategoriaFlujo se selecciona desde SQL, viaja en CuentaFila y se carga/envía en edición. Se agregó su selector. Un valor sin cambiar se conserva; seleccionar Sin clasificación permite limpiar el dato intencionalmente.
- EditarDistribucionAnalitica compara id_estado contra el catálogo, no una propiedad JSON activo inexistente.
- InhabilitarDistribucionAnalitica rechaza inexistentes antes de actualizar, auditar o devolver éxito.
- Los procedimientos intervenidos de cuentas/distribuciones resuelven Activo/Inactivo por catálogo. Formularios, selector de principal, resumen y filtros usan sus nombres/IDs reales, sin presuponer 1/2.
- Se incorporó rowversion en cuentas/distribuciones: la edición envía Version y rechaza una versión ausente u obsoleta. Los clientes de edición deben actualizar este contrato coordinadamente con el esquema; los formularios de cuentas y distribuciones ya lo envían.
- Los mantenimientos SQL verifican actor, empresa y rol vigente; habilitar/inhabilitar y crear raíz requieren Administrador/Contador. Se conservan las funciones adicionales existentes.
- Se preservan filtros de retorno mediante Volver local restringido al listado correspondiente; cancelación no escribe. Se normalizaron los textos encontrados con voseo.
- Se completó la clasificación local de 51411/51412 (habilitación de cuenta). La traducción central ya tenía esos casos; se conservó, sin duplicarlos.

## 2. Mantenimientos nuevos y contratos

Contratos compartidos: `Compartido/Contabilidad/ContratosContabilidad.cs`, enlazado a ambas Abstracciones. Contiene modelos tipados de impuestos, diarios, períodos, configuración, cabecera/líneas, filtros y acciones. Sin contratos públicos para crear un asiento arbitrario desde el navegador.

Capas: IContabilidadDA, IContabilidadFlujo, ContabilidadDA y ContabilidadFlujo. Dapper utiliza StoredProcedure explícito, datos de actor/empresa suministrados por servidor y versiones binarias. Las listas SQL se serializan como JSON estructurado y se deserializan en contratos tipados. No hay SQL dinámico ni nombres de procedimiento procedentes del cliente.

### Endpoints nuevos (`/api/Contabilidad`)

| Método/ruta | Contrato / protección |
|---|---|
| GET catalogos | Catálogos de la empresa y estados, roles Administrador/Contador/Auxiliar |
| GET asientos | FiltroAsientos: referencia/consecutivo, diario, estado, origen, fechas y página; 20 filas por página |
| GET asientos/{id} | Cabecera, líneas, origen y últimos 50 eventos de metadatos; 404 fuera de empresa |
| POST impuestos / PUT impuestos/{id} | Nombre, porcentaje 0–100, actividad y versión; SQL restringe cambio de actividad a Admin/Contador |
| POST diarios / PUT diarios/{id} | Tipo, nombre, prefijo, cuentas obligatorias y versión; actividad Admin/Contador |
| POST periodos/{anio} | Generar meses faltantes; Admin/Contador; no reabre existentes |
| PUT periodos/{id} | AccionContable cerrar/abrir y versión; Admin/Contador |
| PUT configuracion | Clave, cuenta, diario, distribución y versión; Admin/Contador |
| PUT asientos/{id} | Editar exclusivamente borrador autorizado, con versión |
| PUT asientos/{id}/estado | contabilizar/cancelar; revertir además requiere Admin/Contador y fecha de reversión |

Se reutilizan firma/emisor/audiencia/expiración JWT, revalidación SQL de identidad y cookies existentes. No se confía en empresa/actor enviados por navegador. Superadministrador conserva su ámbito separado. SQL vuelve a validar referencias/roles para llamadas directas a procedimientos.

Los errores de Contabilidad usan códigos 51500–51509 y mensajes fijos conocidos incorporados al traductor compartido: datos 400, empresa/permisos 403, inexistencia 404, versión/estado/período/duplicado 409 y dependencia/bloqueo técnico 503. La respuesta no contiene texto SQL arbitrario. Se conservan 401 y el manejo central existente; los servicios no reintentan escrituras.

### Interfaces

Acceso desde `/Contabilidad/Index_Contabilidad`, sin reorganizar el menú global:

- Cuentas y distribuciones: páginas anteriores conservadas.
- `/Contabilidad/Catalogos/impuestos`: búsqueda, actividad, paginación local de 20, detalle, creación, edición, habilitar/inhabilitar.
- `/Contabilidad/Catalogos/diarios`: mismas operaciones; cambios de tipo/prefijo bloqueados cuando el diario está utilizado.
- `/Contabilidad/Catalogos/periodos`: consulta por año, meses, generación explícita, cierre y reapertura confirmados.
- `/Contabilidad/Catalogos/configuracion`: claves y referencias; identifica configuraciones heredadas incompletas.
- `/Contabilidad/Asientos`: historial paginado y filtros.
- `/Contabilidad/Detalle_Asiento/{id}`: datos comerciales, moneda documentada, usuario/fechas, líneas, totales, diferencia, origen e historial de auditoría; edición de borradores y acciones compatibles.

Se reutilizan contactos.css, contabilidad.css, Bootstrap, iconos y contacto-modal. Modales comunes, gap de 7 px, foco visible y estilos acotados a conta-gestion. Importes en es-CR; enlace/binding numérico invariante limitado a las páginas nuevas, sin cambiar cultura global. Los cálculos de navegador usan BigInt; C# usa decimal y SQL DECIMAL. No se creó un formulario manual de generación de asientos al margen de los eventos autorizados.

## 3. Esquema SQL preparado (no publicado)

### Tablas

| Objeto | Cambio |
|---|---|
| IMPUESTO (nuevo) | Identidad, empresa, nombre único, porcentaje DECIMAL(8,4) 0–100, activo, fechas y rowversion; FK empresarial |
| DIARIO_CONTABLE (nuevo) | Tipo Compras/Ventas/Bancos/General, nombre/prefijo únicos por empresa, tres cuentas obligatorias con FK compuesta, secuencia, activo y rowversion |
| ASIENTO_CONTABLE | Diario, referencia, contacto, origen_id, vínculo de reversión, moneda/tasa documentada, modificación y rowversion; campos nuevos compatibles con historia NULL; unicidad filtrada de origen, reversión y número para nuevos diarios |
| DETALLE_ASIENTO | Identidad de línea como PK: permite misma cuenta varias veces. Conserva FKs a cabecera/cuenta/distribución; índice de cabecera para consultas |
| PERIODO_CONTABLE | Rowversion, unicidad empresa/año/mes y CHECK mensual de fechas; revisar datos previos antes de publicar |
| CONFIGURACION_CONTABLE | Conserva clave/cuenta; agrega diario, distribución y versión, sin inventar valores empresariales |
| CUENTA_CONTABLE / DISTRIBUCION_ANALITICA | Rowversion para evitar pérdida de cambios al editar desde dos sesiones |
| PRODUCTO | IDs de impuesto de venta/compra opcionales con FKs compuestas; se conservan tasas numéricas y contratos anteriores |
| PAGO_CLIENTE | Clave de operación opcional y único filtrado; los registros anteriores permanecen sin clave |

No se renombran ni recontabilizan estados/asientos históricos. Los reportes efectivos usan una whitelist de **Contabilizado, Activo y Emitida**; los dos últimos son compatibilidad histórica explícita, no estados permitidos de creación nueva. Borrador y Cancelado no suman saldos definitivos.

PostDeploy conserva su catálogo previo de factura y agrega por nombre Abierto/Cerrado/Borrador/Contabilizado/Cancelado si faltan. No agrega cuentas, tasas, diarios o períodos ficticios para empresas existentes.

### Procedimientos nuevos

ValidarActorContable, ValidarPeriodoContable, GuardarImpuesto, GuardarDiarioContable, GestionarPeriodoContable, GuardarConfiguracionContable, GuardarAsientoContable, CambiarEstadoAsientoContable, ObtenerCatalogosContabilidad, ObtenerAsientosContables, GenerarAsientoOperacion y ObtenerImpuestosProducto.

Se incorporan únicamente a BD.sqlproj autoritativo. Los 38 enlaces existentes del proyecto secundario se mantienen válidos y su publicación continúa bloqueada.

### Procedimientos/vistas adaptados

- Cuentas/distribuciones: los mantenimientos y consultas citados en fase 0.
- RegistrarFacturaCompraManual: sustituye la generación anterior por una llamada interna única, manteniendo CxP, contrato de respuesta y recepción.
- RegistrarPagoCliente/RegistrarPagoFactura: generación de cobro y clave de comando dentro de su transacción; actor autenticado en el segundo.
- FacturarOrdenDeVenta, ConfirmarFactura, InactivarFactura, ReactivarFactura, RestablecerFactura: barrera de período para las fechas contables involucradas; su ciclo comercial heredado no fue reemplazado por la nueva reversión.
- RegistrarProducto/EditarProducto/ObtenerProducto: referencias opcionales de impuestos y tasa resuelta por servidor.
- ObtenerLibroMayor, ObtenerBalanceGeneralTotales/Detalle, ObtenerFlujoEfectivo y VW_AdHoc_Asientos: estados efectivos y aislamiento de cabeceras/cuentas/bancos. La vista ad hoc de asientos ahora representa movimientos efectivos, no borradores.

## 4. Reglas de integridad

### Períodos y concurrencia

Las operaciones contables validan el período en su misma transacción. ValidarPeriodoContable exige transacción y obtiene un applock exclusivo por empresa; cierre/reapertura usa el mismo recurso. El cierre no se confirma si hay borradores. Crear/editar/contabilizar/cancelar requieren fecha abierta; edición valida fecha original y destino. Reversión conserva el original y utiliza una fecha nueva en período abierto, por lo que no altera el período cerrado original.

Generar año crea sólo meses faltantes, sin solapamientos ni reaperturas implícitas. Las escrituras/acciones nuevas llevan rowversion; un token obsoleto no reemplaza datos. No se declara verificada la carrera contra SQL hasta ejecutar las pruebas simultáneas preparadas.

### Líneas y estados

De 2 a 500 líneas, cuentas de la empresa activas y aptas para movimientos, distribuciones activas cuando se proporcionan, importes no negativos con dos decimales y un único lado positivo por línea. Total de débitos=créditos>0, dentro de DECIMAL(18,2). Se vuelve a comprobar al contabilizar.

Nuevo automático → Borrador. Editar sólo Borrador, con origen inmutable. Cancelar es lógico. Contabilizado no se edita ni se elimina por el nuevo núcleo. Revertir genera contrapartidas, mantiene original, impide segunda reversión y registra auditoría. Para referencias inactivas o diario histórico ausente, se rechaza la reversión hasta resolver la configuración; no se reactivan cuentas automáticamente.

Las ediciones guardan imagen anterior/nueva con líneas en BITACORA; la consulta de auditoría sólo expone fecha, actor y acción. No se registran tokens o credenciales.

### Generación y duplicados

Compras: el hecho contable es reconocer la factura mediante RegistrarFacturaCompraManual, nunca registrar/enviar cotización ni confirmar orden. Se conserva el requisito de recepción. Sigue el modelo previo de obligación CxP y días de crédito; no se registra un pago ficticio por ser contado. El ciclo de liquidación efectiva de contado debe coordinarse con Finanzas, no resolverse insertando un banco inventado.

Cobro: cada PAGO_CLIENTE genera un único CobroVenta. Debita banco real o CUENTA_EFECTIVO_COBRO si la entrada legítima no incluye banco, y acredita CxC. Requiere factura reconocida contablemente: no vuelve a reconocer ingreso/IVA. Ambas entradas convergen en el mismo generador.

La identidad estructurada (empresa,tipo_origen,origen_id) es única. Los diarios incrementan su secuencia bajo bloqueo y verifican colisiones históricas; no se regeneran números anteriores. Las compras con AST-CXP histórico no se reconocen de nuevo.

Los formularios de cobro envían ClaveOperacion (GUID), que viaja hasta SQL. Mismo comando y datos devuelve el pago confirmado sin nueva escritura; reutilizarlo para otros datos devuelve conflicto. Pagos parciales distintos usan GUIDs distintos. Los clientes antiguos pueden omitirlo por compatibilidad, por lo que **no se promete idempotencia HTTP para clientes antiguos sin clave**; sí unicidad del asiento por pago. Un formulario nuevo tras una respuesta incierta es un comando nuevo: verificar el resultado antes de enviarlo.

La configuración incompleta revierte toda la nueva transacción. No hay segundo paso HTTP ni cola en memoria para generar asientos. No se procesan retroactivamente pagos/asientos antiguos.

## 5. Integración de impuestos y compatibilidad

PRODUCTO conserva sus tasas numéricas. El formulario agrega selección opcional del catálogo activo, usando los roles existentes de Producto (Administrador/Contador/Comprador). El endpoint GET `/api/Producto/impuestos` devuelve sólo ese catálogo; no concede acceso general a Contabilidad al Comprador.

SQL valida empresa/actividad y obtiene el porcentaje elegido: no confía en una tasa arbitraria acompañada de un ID. En edición se conservan referencia y tasa histórica si no se cambia; un impuesto inactivo ya asociado sigue visible como histórico. Seleccionar explícitamente una tasa vigente permite actualizar la configuración del producto, pero no cambia líneas de compras/ventas/facturas existentes. CUENTA_CONTABLE.impuestos sigue siendo decimal, sin conversión a FK.

No se actualizan documentos anteriores al editar/inhabilitar impuestos. Las referencias antiguas sin ID siguen siendo tasas manuales. Los consumidores nuevos dependen de publicar conjuntamente estos campos y procedimientos; no activar la nueva Web sobre el esquema anterior.

### Cambios que deben conocer otros responsables

- Facturación: RegistrarPagoFactura requiere actor de servidor; se actualizó su interfaz DA, Flujo y consumidor. ClaveOperacion es opcional en HTTP/SQL para compatibilidad. Cierres ahora pueden impedir confirmación/inactivación comercial si afecta un período cerrado. Su reversión integral queda pendiente.
- Bancos: el endpoint de cobro requiere los roles oficiales contables; monto validado con precisión/límite SQL, estado Activo resuelto en servidor. Saldo, movimiento y asiento se confirman o revierten juntos.
- Inventario: selección opcional de impuestos, nuevas referencias y preservación de tasas; no se cambia valoración, precio de venta, existencias ni compras históricas al editar el catálogo.
- Compras: exige configuración contable y período abierto al reconocer factura; no se habilitó su integración visual de recepción/facturación pendiente ni se modificó su flujo de orden.
- Reportes: sólo movimientos efectivos; no rediseño visual. Revisar con los responsables cualquier consumidor que usara VW_AdHoc_Asientos para auditar borradores.

## 6. Configuración inicial necesaria

Después de un despliegue autorizado, y en una empresa de prueba:

1. Tener usuarios/roles y estados Activo/Inactivo correctos, sin IDs ni nombres duplicados.
2. Crear cuentas aptas para movimientos, con categoría de flujo correcta; crear distribuciones analíticas activas.
3. Crear impuestos (incluye 0 %) y diarios Compras/Ventas/Bancos/General según necesidades. Las tres cuentas oficiales del diario siguen siendo obligatorias.
4. Completar CONFIGURACION_CONTABLE desde su interfaz. Claves admitidas: CUENTA_CXP, CUENTA_IVA_COMPRAS, CUENTA_GASTO_COMPRAS, CUENTA_CXC, CUENTA_IVA_VENTAS, CUENTA_INGRESO_DEFECTO y CUENTA_EFECTIVO_COBRO. Cada fila gestionada requiere cuenta, diario y distribución válidos. Compra utiliza el diario/distribución de CUENTA_CXP; cobro los de CUENTA_CXC, con tipos Compras y Bancos respectivamente.
5. Generar períodos del año con la acción explícita; abrir sólo meses autorizados. Configuraciones heredadas sin diario/distribución se muestran incompletas y no se rellenan automáticamente.
6. No utilizar cuentas arbitrarias ni producir asientos para compras/pagos históricos. La moneda base debe ser coherente con las operaciones. Los cobros extranjeros están bloqueados hasta la integración de conversión descrita.

No hay nuevas cadenas de conexión ni secretos. Se reutiliza ApiEndPoints:UrlBase y las conexiones/JWT ya configurados; este trabajo no los modificó.

## 7. Matriz de los 52 escenarios oficiales

Fuente exacta: hoja Contabilidad, filas 3–68 del Excel. C64 sólo contiene el número 3 sin criterio: no se inventa un escenario 53. Los destinos tras guardar/cancelar se ajustan a **listados**, según la instrucción de implementación posterior al Excel. El ID de impuesto es inmutable aunque CON-012 lo mencione como editable. Edición/inhabilitación/habilitación de diarios, reversión, versiones y generación de año son ampliaciones autorizadas.

Ninguna fila está validada integralmente: no se ejecutaron bases ni API reales. «Automática parcial» sólo identifica una regla cliente probada, no certifica todo el escenario. Las diez comprobaciones C# nuevas están compiladas, no ejecutadas.

| HU | Escenario | Fila Excel | Criterio oficial | Implementación | Prueba automática | Prueba integral / dependencia |
| CON-001 | 1 | 3 | Creación de distribución analítica exitosa | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-001 | 2 | 4 | Creación de distribución analítica incorrecta | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-001 | 3 | 5 | Creación de distribución analítica en blanco | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-001 | 4 | 6 | Se pone palabras en campo importe | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-001 | 5 | 7 | Se cancela creación de distribución analítica | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-002 | 1 | 9 | Edición de distribución analítica exitosa | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-002 | 2 | 10 | Edición de distribución analítica incorrecta | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-002 | 3 | 11 | Edición de distribución analítica en blanco | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-002 | 4 | 12 | Se pone palabras en campo importe | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-002 | 5 | 13 | Se cancela edición de distribución analítica | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-003 | 1 | 15 | Inhabilitación de distribución analítica exitosa | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-003 | 2 | 16 | Cancelación de la inhabilitación | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-004 | 1 | 18 | Creación de cuenta contable exitosa | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-004 | 2 | 19 | Creación de cuenta contable incorrecta | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-004 | 3 | 20 | Creación de cuenta contable en blanco | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-004 | 4 | 21 | Se pone palabras en campo impuestos | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-004 | 5 | 22 | Se cancela creación de cuenta contable | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-005 | 1 | 24 | Edición de cuenta contable exitosa | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-005 | 2 | 25 | Edición de cuenta contable incorrecta | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-005 | 3 | 26 | Edición de cuenta contable en blanco | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-005 | 4 | 27 | Se pone palabras en campo impuestos | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-005 | 5 | 28 | Se cancela edición de cuenta contable | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-006 | 1 | 30 | Inhabilitación de cuenta contable exitosa | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-006 | 2 | 31 | Cancelación de la inhabilitación | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-007 | 1 | 33 | Generación automática de asiento exitosa | Generación transaccional en moneda base; parcial multimoneda | No ejecutada | Pendiente integral; conversión extranjera bloqueada |
| CON-007 | 2 | 34 | Generación automática fallida por falta de configuración de cuentas | Configuración incompleta revierte la transacción | No ejecutada | Pendiente integral; conversión extranjera bloqueada |
| CON-008 | 1 | 36 | Edición de asiento automático exitosa | Implementado para borradores nuevos; parcial en Factura | No ejecutada | Pendiente integral; origen Factura bloqueado por dependencia comercial |
| CON-008 | 2 | 37 | Edición de asiento automático incorrecta | Implementado para borradores nuevos; parcial en Factura | No ejecutada | Pendiente integral; origen Factura bloqueado por dependencia comercial |
| CON-008 | 3 | 38 | Edición de asiento automático en blanco | Implementado para borradores nuevos; parcial en Factura | No ejecutada | Pendiente integral; origen Factura bloqueado por dependencia comercial |
| CON-008 | 4 | 39 | Se pone palabras en campos numéricos | Implementado para borradores nuevos; parcial en Factura | Parcial: validación numérica JS | Pendiente integral; origen Factura bloqueado por dependencia comercial |
| CON-008 | 5 | 40 | Se cancela edición de asiento automático | Implementado para borradores nuevos; parcial en Factura | No ejecutada | Pendiente integral; origen Factura bloqueado por dependencia comercial |
| CON-009 | 1 | 42 | Inhabilitación de asiento automático exitosa | Implementado para borradores nuevos; parcial en Factura | No ejecutada | Pendiente integral; origen Factura bloqueado por dependencia comercial |
| CON-009 | 2 | 43 | Cancelación de la inhabilitación | Implementado para borradores nuevos; parcial en Factura | No ejecutada | Pendiente integral; origen Factura bloqueado por dependencia comercial |
| CON-010 | 1 | 45 | Cierre de período contable exitoso | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-010 | 2 | 46 | Apertura de período contable exitosa | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-010 | 3 | 47 | Cancelación del cambio de estado | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-010 | 4 | 48 | Bloqueo de alteraciones en período cerrado | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-011 | 1 | 50 | Creación de impuesto exitosa | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-011 | 2 | 51 | Creación de impuesto incorrecta | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-011 | 3 | 52 | Creación de impuesto en blanco | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-011 | 4 | 53 | Se pone palabras en campo importe | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-011 | 5 | 54 | Se cancela creación de impuesto | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-012 | 1 | 56 | Edición de impuesto exitosa | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-012 | 2 | 57 | Edición de impuesto incorrecta | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-012 | 3 | 58 | Edición de impuesto en blanco | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-012 | 4 | 59 | Se pone palabras en campo importe | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-012 | 5 | 60 | Se cancela edición de impuesto | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-013 | 1 | 62 | Inhabilitación de impuesto exitosa | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-013 | 2 | 63 | Cancelación de la inhabilitación | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-014 | 1 | 66 | Creación de diario exitosa | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-014 | 2 | 67 | Creación de diario incorrecta | Implementado | No ejecutada | Pendiente en entorno aislado |
| CON-014 | 3 | 68 | Se cancela la creación del diario | Implementado | No ejecutada | Pendiente en entorno aislado |

## 8. Resultados reales de validación

### Compilación

- ASEISA.API: 0 errores; 85 advertencias en la compilación amplia final. Se mantienen avisos existentes de nulabilidad/paquetes y un aviso de autorización de un servicio del proyecto; no equivalen a una petición a la base ni se corrigieron silenciosamente módulos ajenos.
- ASEISA.Web: 0 errores; compilación amplia 48 advertencias, última compilación 48. No se ejecutó Web/API para verificar pantallas o persistencia.
- Seguridad.API: 0 errores, 58 advertencias existentes. No cambia su autenticación; se compiló por compatibilidad de los mensajes compartidos.
- RevalidacionIdentidad.ASEISA: 0 errores; compilación amplia 25 advertencias, última compilación 25. Incluye diez casos nuevos de Contabilidad sobre impuesto cero, límites/obligatorios, cuenta repetida, balance decimal, exclusividad de lados, precisión/descuadre y versión antes de DA. **No se ejecutó** el runner .NET previamente bloqueado; no se cambió optimización, identidad del ejecutable ni política de Windows.
- BD autoritativo: compilación real con MSBuild de Visual Studio y SSDT, no sólo parser. Se sobreescribió DSP por línea de comando a Sql160; el archivo de proyecto conserva Sql170. Se produjo `BD.dacpac` en `%TEMP%/ASEISA-Contabilidad-Sql160`, con objetos del esquema completo. La salida final no reportó errores ni advertencias SQL (incluido sys.sp_getapplock). No se publicó ni se ejecutó PostDeploy.

Hash SHA256 del DACPAC temporal final:
`514964799C2D47555FD73EFC4A6BE4D9FD9FBDD00B8FD7886AD72586F57F72E4`.

No reutilizar ese artefacto después de cambios posteriores sin recompilar y verificar procedencia/hash. Las salidas de aplicaciones se separaron de las carpetas normales de ejecución.

### Pruebas ejecutadas

- `tests/RevalidacionIdentidad/contabilidad.cjs`: **13 aprobadas**, cálculo BigInt, cuenta repetida, centavos, negativos, caracteres, precisión, límites y balance. Son reglas aisladas de navegador, no SQL.
- Regresión: Compras **23**, mensajes **9**, campos de usuarios **17**, aprobadas: **49** adicionales. Total Node **62**, sin HTTP/SQL/correos.
- `node --check` para los dos scripts nuevos sin errores.
- `scripts/Comprobar-EsquemaSql.ps1`: **38** enlaces válidos, fuente única y bloqueo del proyecto secundario intactos.
- `git diff --check`: sin errores de espacios/conflictos. No se hicieron cambios a configuraciones de conexión o credenciales.
- Matriz verificada con exactamente **52** filas de escenarios, conservando referencias oficiales y excluyendo el marcador vacío de CON-013.

### No ejecutado y no certificado

Pruebas de API reales, SQL/Dapper con datos, concurrencia cierre/escritura y doble cobro, migración de datos, reversión real, pruebas visuales y navegación en navegador, ciclo Facturación completo, conversiones de moneda y los 52 escenarios integrales. No se declara una HU validada por compilar. Los procedimientos y restricciones preparados sólo se comprobaron en el modelo SSDT, no contra datos existentes.

## 9. Publicación, respaldo y reversión (sin ejecutar)

Consultar `scripts/CONTABILIDAD-DESPLIEGUE.md` y las consultas de lectura de `scripts/Contabilidad-VerificacionPrevia.sql`. Ambos son preparativos. No se ejecutaron contra ninguna base.

Antes de cualquier autorización de publicación:

1. Confirmar instancia/base/ID y que el entorno de prueba es aislado. Realizar respaldo y ensayo de restauración según un plan autorizado.
2. Inventariar períodos duplicados, no mensuales o solapados, estados duplicados, asientos descuadrados y referencias de otra empresa. No borrar/arreglar registros automáticamente para que compile el despliegue.
3. Generar DeployReport/Script del DACPAC correcto, con opciones de base desactivadas, protección de pérdida de datos y compatibilidad habilitadas. Verificar destino único y revisar todo el script.
4. Revisar especialmente la nueva identidad/PK de DETALLE_ASIENTO: puede necesitar reconstrucción con copia de datos. Preservar todas las filas y dependencias; si el plan lo bloquea, preparar una migración manual revisable, no desactivar protecciones. Revisar también rowversion, CHECK mensual y nuevas FKs.
5. Publicar esquema y aplicaciones coordinadamente sólo con autorización posterior. FacturaDA ahora envía @id_usuario a RegistrarPagoFactura; Inventario necesita los campos y consultas nuevos; las páginas de catálogo no deben usarse contra SQL anterior.
6. Conciliar conteos/importes y esquema; recién entonces cargar/configurar una fixture sintética y ejecutar las pruebas integrales. No regenerar asientos antiguos para «completar» información.

No se entrega un script destructivo de desinstalación. Si hubo escrituras nuevas, restaurar encima podría perder operaciones: respaldar el estado nuevo y diseñar recuperación que las conserve. Si no hubo actividad y se autoriza, se puede volver a la versión previa de aplicaciones y al respaldo restaurable. Los cambios de moneda/base y los asientos históricos requieren tratamiento específico, no una actualización masiva.

## 10. Guía manual en entorno autorizado

### Preparación

Dos empresas ficticias; Administrador, Contador, Auxiliar, Cliente y Comprador de prueba; cuentas efectivas/de ingreso/gasto/CxC/CxP/IVA con categorías; diarios y distribuciones de ambas empresas; producto 0 %, 4 % y 13 %; períodos del año. No usar datos reales ni direcciones de correo reales. No ejecutar correos de facturación durante estas pruebas.

### Regresión y catálogos

1. Crear/editar cuenta con CategoriaFlujo=Efectivo y cambiar sólo nombre: la categoría se mantiene. Probar limpieza explícita. Guardar/cancelar regresa al listado, sin 404. Verificar filtros locales y actividades con estados cuyos IDs no sean 1/2.
2. Crear/editar distribución; obligatorios/vacío/importe inválido. Inactivar y tratar de editar por API directa: rechazar. Inhabilitar un ID inexistente o de otra empresa: no éxito ni auditoría falsa. Confirmar/cancelar modal; habilitar conserva filtros.
3. Impuestos: crear 0 %, 4 %, 13 %, nombre duplicado, negativos/>100, vacíos y texto. Editar desde dos sesiones: la segunda versión obsoleta no sobrescribe. Inhabilitar/habilitar con Admin/Contador; Auxiliar no puede cambiar actividad.
4. Producto: seleccionar impuesto activo de catálogo, verificar tasa de servidor. Editar catálogo no cambia líneas anteriores. Conservar impuesto histórico inactivo de un producto sin nuevas selecciones de ese inactivo. Cambiar explícitamente impuesto/tasa vigente y verificar sólo configuración actual del producto. Un ID fiscal de otra empresa se rechaza.
5. Diarios: todos los campos oficiales obligatorios, cuentas activas con movimientos y de la misma empresa; prefijo/nombre duplicado rechazado. Repetir cuenta en distintos roles del diario sólo según la configuración permitida, no inferir naturaleza contable no especificada. Una vez utilizado, tipo/prefijo no se cambian; detalle y actividad conservan historia.
6. Configuración: filas heredadas sin diario/distribución se muestran incompletas. Completar cada clave legítima. Intentar cuenta/diario/distribución ajenos o inactivos: rechazar. No asignar valores por omisión.

### Períodos y asientos

7. Generar año explícitamente; repetir no duplica ni reabre. Consultar por año. Cerrar mes sin borradores y reabrir con confirmación; Auxiliar no puede hacerlo. Cancelar confirmación no escribe. Registros previos solapados impiden una publicación/configuración hasta resolverlos.
8. Reconocer una factura de compra con recepción real ya registrada en la fixture: crear un único borrador y obligación, sin otro asiento de adquisición. Registrar/enviar/confirmar orden no genera asiento. Configuración/período faltante debe revertir toda la operación, sin éxito falso.
9. Pagar venta ya reconocida: banco real contra CxC; no ingreso/IVA duplicado. Registrar pago parcial desde Bancos y otro legítimo desde Factura: orígenes diferentes y un asiento por cada pago. Sin banco en Factura, usar sólo cuenta de efectivo configurada, sin insertar banco ficticio.
10. Reenviar el mismo GUID y mismos datos: un solo pago/saldo/movimiento/asiento. Mismo GUID con otros datos: conflicto. Dos peticiones concurrentes iguales deben producir un resultado idempotente; clientes sin clave deben identificarse como no cubiertos por esa garantía.
11. Historial: filtros por referencia/diario/estado/origen/fechas, paginación y detalle. Ver usuario/fechas, moneda documentada, débito, crédito, diferencia y eventos de auditoría. No confundir metadata antigua ausente con datos inventados.
12. Editar borrador nuevo: varias líneas y cuenta repetida con distribuciones diferentes, rechazar negativos/ambos lados/descuadre. Cambiar fecha: validar período original y destino. Dos versiones concurrentes: rechazar obsoleta y conservar campos para revisión.
13. Contabilizar: validar otra vez cuentas/distribuciones/diario y balance. Cancelar sólo borrador. No editar/anular directamente un contabilizado. Revertir en fecha abierta conserva original y genera contrapartidas; rechazar segunda reversión y referencias inactivas sin reactivarlas automáticamente.
14. Factura de origen heredado: comprobar que la nueva gestión informa el bloqueo comercial y no permite editar/cancelar/revertir el asiento fuera de su flujo. Su unificación con reversión es una dependencia pendiente, no un error a «resolver» eliminando el bloqueo.
15. Cerrar mes con borradores: rechazar. Ejecutar cierre y escritura simultáneos en pruebas: no debe quedar movimiento confirmado después del cierre. Movimientos comerciales sin hecho contable no se bloquean sólo por la fecha de cotización.

### Reportes, seguridad y errores

16. Libro mayor, balance, flujo y ad hoc: borrador/cancelado no suman; contabilizado/reversión sí; Activo/Emitida históricos siguen incluidos de manera explícita. Conciliar cabecera/líneas y saldos, con categorías conservadas.
17. Intentar referencias de empresa B con actor A, identificadores manipulados, rol revocado y Cliente/plataforma: no lectura ni escritura ajenas. Verificar 401/403/404/409/503 y ausencia de detalles SQL en respuestas.
18. Simular caída/timeout en escritura: sin reintentos automáticos, sin éxito inventado. Conservar datos y verificar resultado antes de generar otro comando. Probar formulario/modales, teclado, foco y resoluciones 1366×768, 1920×1080 y móvil.
19. Moneda distinta de base: debe rechazar y revertir el cobro con dependencia de conversión, no multiplicar o dividir una tasa sin convención validada. No declarar esta prueba como conversión implementada.
20. Ejecutar finalmente los 52 escenarios oficiales de la matriz y registrar evidencia por cada uno. Los checks aislados anteriores no sustituyen este paso.

## 11. Pendientes y decisiones de coordinación

- Reconciliar el ciclo comercial de Factura con edición/cancelación/reversión contable sin romper su confirmación, notas y saldos. Hoy se conserva y protege por períodos, pero no se reemplaza su retorno heredado a Borrador por una reversión.
- Definir y persistir moneda de banco/base histórica y dirección/tasa aplicable para convertir cobros extranjeros con exactitud. Los cobros extranjeros están bloqueados, no silenciosamente interpretados como CRC.
- Revisar con Finanzas la liquidación de compras a contado; el reconocimiento actual crea CxP y no un pago ficticio. No se implementó un proceso paralelo de pago a proveedores.
- Migración y datos históricos: diarios/origen estructurado no se asignan automáticamente a asientos viejos. Reversión de un histórico sin diario o con referencias inactivas queda impedida hasta tratamiento autorizado.
- Los mensajes se normalizan a ustedeo y validaciones por campo; sus textos exactos y navegación requieren aceptación manual de los 52 escenarios. No hay aceptación integral aún.
- Catálogos se cargan completos y filtran/paginan localmente para mantener simplicidad; si crecen de forma importante, trasladar esa paginación al servidor con el mismo contrato. Asientos ya pagina en SQL.

## 12. Archivos de la entrega

Lista completa de nuevos y modificados. Se excluye CONTABILIDAD-ANALISIS.md, que estaba presente sin seguimiento antes de esta implementación y no fue alterado.
- `ASEISA.API/Abstracciones/Abstracciones.csproj`
- `ASEISA.API/Abstracciones/Interfaces/DA/IContabilidadDA.cs`
- `ASEISA.API/Abstracciones/Interfaces/DA/IFacturaDA.cs`
- `ASEISA.API/Abstracciones/Interfaces/DA/IProductoDA.cs`
- `ASEISA.API/Abstracciones/Interfaces/Flujo/IContabilidadFlujo.cs`
- `ASEISA.API/Abstracciones/Interfaces/Flujo/IFacturaFlujo.cs`
- `ASEISA.API/Abstracciones/Interfaces/Flujo/IProductoFlujo.cs`
- `ASEISA.API/Abstracciones/Modelos/CuentaContable.cs`
- `ASEISA.API/Abstracciones/Modelos/DistribucionAnalitica.cs`
- `ASEISA.API/Abstracciones/Modelos/Factura.cs`
- `ASEISA.API/Abstracciones/Modelos/PagoCliente.cs`
- `ASEISA.API/Abstracciones/Modelos/Producto.cs`
- `ASEISA.API/Abstracciones/Modelos/ProductoDetalle.cs`
- `ASEISA.API/API/Controllers/BancoController.cs`
- `ASEISA.API/API/Controllers/ContabilidadController.cs`
- `ASEISA.API/API/Controllers/CuentaContableController.cs`
- `ASEISA.API/API/Controllers/FacturaController.cs`
- `ASEISA.API/API/Controllers/ProductoController.cs`
- `ASEISA.API/API/Program.cs`
- `ASEISA.API/BD/BD.sqlproj`
- `ASEISA.API/BD/dbo/Stored Procedures/AgregarCuentaContable.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/AgregarCuentaContableRaiz.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/AgregarDistribucionAnalitica.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/CambiarEstadoAsientoContable.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/ConfirmarFactura.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/ConsultarCuentasContables.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/EditarCuentaContable.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/EditarDistribucionAnalitica.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/EditarProducto.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/FacturarOrdenDeVenta.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/GenerarAsientoOperacion.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/GestionarPeriodoContable.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/GuardarAsientoContable.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/GuardarConfiguracionContable.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/GuardarDiarioContable.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/GuardarImpuesto.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/HabilitarCuentaContable.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/HabilitarDistribucionAnalitica.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/InactivarFactura.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/InhabilitarCuentaContable.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/InhabilitarDistribucionAnalitica.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/ObtenerAsientosContables.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/ObtenerBalanceGeneralDetalle.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/ObtenerBalanceGeneralTotales.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/ObtenerCatalogosContabilidad.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/ObtenerDistribucionesAnaliticas.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/ObtenerFlujoEfectivo.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/ObtenerImpuestosProducto.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/ObtenerLibroMayor.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/ObtenerProducto.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/ReactivarFactura.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/RegistrarFacturaCompraManual.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/RegistrarPagoCliente.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/RegistrarPagoFactura.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/RegistrarProducto.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/RestablecerFactura.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/ValidarActorContable.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/ValidarPeriodoContable.sql`
- `ASEISA.API/BD/dbo/Tables/ASIENTO_CONTABLE.sql`
- `ASEISA.API/BD/dbo/Tables/CONFIGURACION_CONTABLE.sql`
- `ASEISA.API/BD/dbo/Tables/CUENTA_CONTABLE.sql`
- `ASEISA.API/BD/dbo/Tables/DETALLE_ASIENTO.sql`
- `ASEISA.API/BD/dbo/Tables/DIARIO_CONTABLE.sql`
- `ASEISA.API/BD/dbo/Tables/DISTRIBUCION_ANALITICA.sql`
- `ASEISA.API/BD/dbo/Tables/IMPUESTO.sql`
- `ASEISA.API/BD/dbo/Tables/PAGO_CLIENTE.sql`
- `ASEISA.API/BD/dbo/Tables/PERIODO_CONTABLE.sql`
- `ASEISA.API/BD/dbo/Tables/PRODUCTO.sql`
- `ASEISA.API/BD/dbo/Views/VW_AdHoc_Asientos.sql`
- `ASEISA.API/BD/Script.PostDeployment.sql`
- `ASEISA.API/DA/BancoDA.cs`
- `ASEISA.API/DA/ContabilidadDA.cs`
- `ASEISA.API/DA/CuentaContableDA.cs`
- `ASEISA.API/DA/DistribucionAnaliticaDA.cs`
- `ASEISA.API/DA/FacturaDA.cs`
- `ASEISA.API/DA/ProductoDA.cs`
- `ASEISA.API/Flujo/BancoFlujo.cs`
- `ASEISA.API/Flujo/ContabilidadFlujo.cs`
- `ASEISA.API/Flujo/FacturaFlujo.cs`
- `ASEISA.API/Flujo/ProductoFlujo.cs`
- `ASEISA.Web/Abstracciones/Abstracciones.csproj`
- `ASEISA.Web/Abstracciones/Modelos/CuentaContable.cs`
- `ASEISA.Web/Abstracciones/Modelos/DistribucionAnalitica.cs`
- `ASEISA.Web/Abstracciones/Modelos/Factura.cs`
- `ASEISA.Web/Abstracciones/Modelos/PagoCliente.cs`
- `ASEISA.Web/Abstracciones/Modelos/Producto.cs`
- `ASEISA.Web/Web/Pages/Banco/RegistrarPago.cshtml`
- `ASEISA.Web/Web/Pages/Contabilidad/_ConfirmacionContable.cshtml`
- `ASEISA.Web/Web/Pages/Contabilidad/Asientos.cshtml`
- `ASEISA.Web/Web/Pages/Contabilidad/Asientos.cshtml.cs`
- `ASEISA.Web/Web/Pages/Contabilidad/Catalogos.cshtml`
- `ASEISA.Web/Web/Pages/Contabilidad/Catalogos.cshtml.cs`
- `ASEISA.Web/Web/Pages/Contabilidad/ContabilidadPageModel.cs`
- `ASEISA.Web/Web/Pages/Contabilidad/Detalle_Asiento.cshtml`
- `ASEISA.Web/Web/Pages/Contabilidad/Detalle_Asiento.cshtml.cs`
- `ASEISA.Web/Web/Pages/Contabilidad/Formulario_CuentaContable.cshtml`
- `ASEISA.Web/Web/Pages/Contabilidad/Formulario_CuentaContable.cshtml.cs`
- `ASEISA.Web/Web/Pages/Contabilidad/Formulario_DistribucionAnalitica.cshtml`
- `ASEISA.Web/Web/Pages/Contabilidad/Formulario_DistribucionAnalitica.cshtml.cs`
- `ASEISA.Web/Web/Pages/Contabilidad/Index_Contabilidad.cshtml`
- `ASEISA.Web/Web/Pages/Contabilidad/Index_Contabilidad.cshtml.cs`
- `ASEISA.Web/Web/Pages/Contabilidad/Listado_CuentaContable.cshtml`
- `ASEISA.Web/Web/Pages/Contabilidad/Listado_CuentaContable.cshtml.cs`
- `ASEISA.Web/Web/Pages/Contabilidad/Listado_DistribucionAnalitica.cshtml`
- `ASEISA.Web/Web/Pages/Facturacion/Detalle.cshtml`
- `ASEISA.Web/Web/Pages/Facturacion/Detalle.cshtml.cs`
- `ASEISA.Web/Web/Pages/Inventario/_FormularioProducto.cshtml`
- `ASEISA.Web/Web/Pages/Inventario/Editar.cshtml.cs`
- `ASEISA.Web/Web/Pages/Inventario/ProductoEntrada.cs`
- `ASEISA.Web/Web/Pages/Inventario/Registrar.cshtml.cs`
- `ASEISA.Web/Web/Program.cs`
- `ASEISA.Web/Web/Servicios/ContabilidadApiService.cs`
- `ASEISA.Web/Web/Servicios/CuentaContableApiService.cs`
- `ASEISA.Web/Web/Servicios/FacturaApiService.cs`
- `ASEISA.Web/Web/Servicios/ProductoApiService.cs`
- `ASEISA.Web/Web/wwwroot/css/contabilidad.css`
- `ASEISA.Web/Web/wwwroot/js/contabilidad.js`
- `ASEISA.Web/Web/wwwroot/js/impuestos-producto.js`
- `Compartido/Contabilidad/ContratosContabilidad.cs`
- `Compartido/Errores/ErroresSql.cs`
- `Compartido/Errores/MensajesErrores.cs`
- `MODULO-CONTABILIDAD.md`
- `scripts/CONTABILIDAD-DESPLIEGUE.md`
- `scripts/Contabilidad-VerificacionPrevia.sql`
- `tests/RevalidacionIdentidad/ASEISA/RevalidacionIdentidad.ASEISA.csproj`
- `tests/RevalidacionIdentidad/contabilidad.cjs`
- `tests/RevalidacionIdentidad/Program.cs`
- `tests/RevalidacionIdentidad/PruebasContabilidad.cs`

## Corrección de validación de catálogos (CON-014)

Se reprodujo con Razor, antiforgery, cookie, filtros y transporte HTTP simulado el rechazo de un diario válido: HTTP 200, sin invocar el guardado de la API. Los modelos Impuesto/Diario/Configuracion enlazados en el mismo PageModel recurrían al prefijo vacío cuando el formulario no los incluía. La propiedad escalar Configuracion.Diario generaba una entrada ModelState `Diario` inválida, que el filtro por StartsWith conservaba al procesar el formulario de diarios. El saneamiento central sustituía el mensaje automático en inglés por el aviso genérico.

Se fijaron prefijos explícitos y límites de prefijo por formulario, HTTP 400 para datos inválidos y mensajes en español por campo (incluidos cuentas, tipo, configuración y año). Períodos conserva el formulario ante un año inválido. Los datos ingresados no se recargan sobre el formulario. La clave de operación de configuración contable se conserva al renderizar: no es una contraseña; el saneamiento de credenciales permanece activo para los demás modelos.

No cambian contratos JSON, parámetros Dapper, SQL, reglas de cuentas activas/con movimientos/de la empresa, auditoría ni autorización. Las cuentas 1101, 4102 y 5102 consultadas en ASEISA_BD pertenecen a empresa 1, están activas y permiten movimientos. No se realizaron escrituras SQL ni un guardado real. No se dispone de trazas persistidas de la solicitud manual original; la causa y el código HTTP se comprobaron mediante reproducción del flujo Razor, no mediante atribución de logs de producción.
Validación de esta corrección: ejecutor ASEISA 375/375 (incluye escenarios HTTP/Razor nuevos y 14 comprobaciones contables de contratos/Flujo), Seguridad 121/121 y JavaScript 62/62. Guardados HTTP simulados verifican el contrato de diario, PRG, mensajes por campo, conservación de datos y ausencia de llamada de guardado cuando falla la validación local. Compilación de Seguridad correcta; API y Web compilaron sin errores en salida temporal separada después de que la salida habitual quedara ocupada por Visual Studio/las aplicaciones activas (MSB3021/MSB3027). No se detuvieron procesos ni se repitieron ejecuciones bloqueadas por políticas. Persisten advertencias de paquetes y de compilación anteriores; no se actualizaron dependencias ajenas.

Archivos de esta corrección: Compartido/Contabilidad/ContratosContabilidad.cs; ASEISA.Web/Web/Pages/Contabilidad/Catalogos.cshtml y Catalogos.cshtml.cs; ASEISA.Web/Web/Errores/FiltroErroresPagina.cs; tests/RevalidacionIdentidad/PruebasFlujoLogin.cs y PruebasContabilidad.cs; tests/RevalidacionIdentidad/ASEISA/RevalidacionIdentidad.ASEISA.csproj; MODULO-CONTABILIDAD.md. Logs en la carpeta temporal ASEISA-Contabilidad-Prepublicacion, archivos formularios-*. No hay SQL nuevo pendiente de publicación por esta corrección. Falta confirmar el guardado real en una base aislada autorizada; las pruebas realizadas no establecen una validación integral con SQL Server.
## Actualización: evento Compra de CON-007

La implementación local de INTEGRACION-COMPRAS-CONTABILIDAD.md integra recepción verificable, factura de proveedor y obligación a crédito con el generador contable existente. El rol Comprador utiliza exclusivamente la generación interna del evento comercial, sin acceso general a Contabilidad. Se mantienen las limitaciones aceptadas de Facturación, multimoneda y liquidación de contado. El esquema nuevo está pendiente de publicación y pruebas SQL reales; no se publicaron cambios ni se modificaron datos habituales.

## Verificación preventiva del recorrido de Ventas (2026-12-01)

Cotización → Cotización Enviada → Orden de Venta → Facturado requiere completar los catálogos descritos en scripts/Ventas-CompletarCatalogos.sql. La aprobación de orden utiliza existencias de la bodega seleccionada actualmente por el procedimiento; no equivale a un cobro. FacturarOrdenDeVenta genera factura Borrador y el asiento de factura según configuración. Después debe ejecutarse la confirmación normal de factura, con su versión de concurrencia, para emitirla y crear Cuentas por Cobrar. Solo entonces corresponde registrar el cobro y su asiento automático en borrador, dentro de la transacción existente. No debe saltarse la confirmación.

La revisión de solo lectura encontró las configuraciones contables necesarias de empresa 1, cuentas activas con movimientos, períodos de 2026 abiertos y diez unidades disponibles del producto 1 en bodega 1. ESTADO_FACTURA ya contiene Borrador, Emitida, Inactiva y Pagada. Falta Emitida en ESTADO y cinco estados de cotización; no se insertaron. El registro existente de cotización 2 conserva importes cero y no fue reparado ni facturado.

Pendientes preventivos: Rechazar devuelve actualmente a Cotización mediante el flujo de retroceso, no al estado Rechazada; no se redefinió esta regla. La selección actual de bodega toma la primera de la empresa; el caso de varias bodegas y la reversión de existencias requieren validación integral. La rama de contado de facturación debe revisar adicionalmente la pertenencia/actividad del término de pago cuando se suministra; no se amplió esa funcionalidad en esta corrección. Se mantienen las limitaciones aceptadas de multimoneda y Facturación.

Próxima prueba autorizada en copia aislada: instalar únicamente los cambios pendientes revisados, crear una cotización nueva con 2 × 15000 e IVA 13, verificar detalle/cabecera 33900, avanzar y confirmar orden, facturar, confirmar factura, comprobar CxC, registrar cobro y verificar asiento equilibrado e idempotencia. Añadir edición y conflictos concurrentes, stock insuficiente, período cerrado y cruce de empresas. No se ejecutó este recorrido real ni ninguna escritura en ASEISA_BD durante esta revisión.

## Confirmación de factura y CxC: corrección del 2026-12-04

Diagnóstico de solo lectura: instancia JACP-DESKTOP130, ASEISA_BD ID 5. Antes de los cambios locales, ConfirmarFactura, RegistrarPagoFactura, RegistrarPagoCliente y GenerarAsientoOperacion coincidían con las definiciones instaladas, normalizando CREATE/ALTER y espacios; sus parámetros también corresponden al DA existente. No era una publicación atrasada. ConfirmarFactura no insertaba CxC: RegistrarPagoFactura la creaba de manera diferida en el primer cobro. La afirmación anterior de que la confirmación ya creaba CxC era incorrecta y queda sustituida por esta revisión.

FAC-000001 (factura 1, venta 1, empresa 1) está Emitida, por 33900, saldo 33900, condición Crédito y término 4 de 30 días. Emisión 2026-12-04 14:23:25, vencimiento 2027-01-03 14:23:25. No faltan estados. Hay un XML académico y no hay pagos ni notas de crédito. AST-FAC-1, asiento 4, está Emitida y cuadrado: débito CxC 33900, crédito ingreso 30000 e IVA 3900; las cuentas pertenecen a empresa 1. La configuración de cobro tiene cuentas activas, diario Bancos activo y período de diciembre abierto. Esto verifica reconocimiento y requisitos mediante consultas; no certifica el recorrido de cobro real.

Corrección: nuevo procedimiento interno AsegurarCuentaPorCobrarFactura, incluido en BD.sqlproj, exige una transacción, actor vigente y empresa coincidente. Bloquea factura/venta/CxC, identifica Crédito/02 por la condición persistida, toma importes y fechas históricos de FACTURA y crea una sola CxC Activa. Si ya existe, valida coincidencia y no inserta otra ni duplica auditoría. Rechaza reconocimiento ausente/duplicado/descuadrado y reconstrucciones con abonos o notas que requieran conciliación. No modifica el asiento, factura ni XML. ConfirmarFactura lo invoca antes del COMMIT: cualquier fallo revierte la confirmación completa. No cambian los contratos Dapper ni respuestas de éxito. La ruta de contado conserva su tratamiento previo.

Revisión preventiva: RegistrarPagoFactura ya sincroniza saldo de factura y CxC, controla monto, estado y clave de operación y genera CobroVenta dentro de la transacción. RegistrarPagoCliente (Bancos) no sincronizaba FACTURA: ahora bloquea primero la factura y mantiene ambos saldos y estado Emitida/Pagada junto con pago, banco, movimiento, asiento y auditoría. Las rutas conservan sus firmas. El listado CxC valida también empresa de factura y muestra únicamente facturas Emitida con saldo, para no presentar cuentas de facturas restablecidas a Borrador o inactivadas. No se rediseñan notas de crédito ni reversión de facturas.

Scripts NO ejecutados:
- scripts/Ventas-ActualizarConfirmacionYCobros.sql: instala el auxiliar y actualiza solo ConfirmarFactura, RegistrarPagoCliente y ObtenerCuentasPorCobrar, en una transacción con guardas de instancia/base/ID. No necesita DACPAC completo, no cambia tablas ni catálogos.
- scripts/Ventas-RepararCxC-FAC-000001.sql: reparación independiente e idempotente. Requiere indicar un actor autorizado para BITACORA; verifica la identidad y los valores exactos de FAC-000001, instala previamente el auxiliar y crea únicamente su CxC y auditoría si faltan. No vuelve a confirmar ni repite XML, asiento o venta. Si encuentra cambios o inconsistencias, aborta. Una repetición sin cambios devuelve la misma cuenta.
- tests/IntegracionVentas/ConfirmacionYCobros.sql: prueba preparada únicamente para ASEISA_Contabilidad_Pruebas, rechaza IDs 5/6 y revierte sus operaciones. Comprueba CxC idempotente, abono 10000 (saldo 23900), repetición de clave, asiento de cobro Borrador y pago final 23900 (saldo cero/Pagada); incluye bloque opcional para Bancos con cuenta de prueba explícita. NO fue ejecutada.

Validaciones ejecutadas: SSDT/Sql160 genera DACPAC sin errores; API y Web compilan sin errores en salidas temporales (9 y 48 advertencias previas respectivamente); suite ASEISA 434/434, Seguridad 121/121, sin SQL ni red. Se añadieron cuatro verificaciones de traducción controlada de errores 400/409/503. Comprobación de fuente SQL única y 38 enlaces correcta. ScriptDom Sql160 valida los scripts preparados. No se ejecutaron pruebas SQL con escrituras ni endpoints de negocio; siguen pendientes concurrencia real, rollback al fallar el generador, permisos/empresa ajena, catálogos ausentes, sobrepago y confirmación completa con XML/rowversion en entorno aislado. Artefactos y logs: carpeta temporal ASEISA-Factura-CxC.

Orden recomendado: respaldar mediante el procedimiento autorizado habitual, revisar/probar los scripts primero en una copia aislada autorizada, aplicar personalmente la actualización puntual, elegir el actor vigente y ejecutar personalmente la reparación específica. Verificar que se vea una única CxC por 33900 y que AST-FAC-1 continúe siendo único. Continuar con abono 10000 y pago final 23900 únicamente en el entorno de pruebas autorizado. No reconfirmar FAC-000001 como reparación. ASEISA_BD fue consultada exclusivamente mediante SELECT: no se publicaron objetos ni se modificaron registros; tampoco hubo commit/push.

Archivos de esta corrección: ASEISA.API/BD/BD.sqlproj; ASEISA.API/BD/dbo/Stored Procedures/AsegurarCuentaPorCobrarFactura.sql; ConfirmarFactura.sql; RegistrarPagoCliente.sql; ObtenerCuentasPorCobrar.sql; Compartido/Errores/ErroresSql.cs; tests/RevalidacionIdentidad/PruebasManejoErrores.cs; los dos scripts de actualización/reparación y la prueba SQL indicados; MODULO-CONTABILIDAD.md.

## Bancos: cierre del abono de FAC-000001 (2026-12-04)

Consultas exclusivamente de lectura confirmaron JACP-DESKTOP130 / ASEISA_BD ID 5, un pago de 10000, un movimiento Ingreso por 10000 con fecha 2026-12-04 y cuenta CRC, un único BAN-1 Borrador (origen CobroVenta, pago 1), saldos de FACTURA y CxC de 23900 y saldo bancario de 10000. No hay grupos duplicados por clave de pago ni por empresa/tipo/origen del asiento. No se modificó ninguno de esos registros.

Causa del listado: ObtenerMovimientosBancarios devolvía nombres con guiones bajos, incompatibles con las propiedades PascalCase de Dapper. FechaMovimiento quedaba DateTime.MinValue, NumeroCuenta/TipoMovimiento vacíos. La vista trataba cualquier valor distinto de Ingreso como egreso, produciendo el negativo rojo. Ahora el procedimiento tiene aliases explícitos, conserva filtro de empresa/cuenta y orden/paginación, añade Moneda de CUENTA_BANCARIA y normaliza límites de página. Se mantiene DATE como tipo histórico: el movimiento guarda fecha, no hora; no se inventa una hora original ni se modifica el esquema. Tanto resumen como listado completo muestran símbolos por moneda y distinguen Ingreso/Egreso; tipos desconocidos ya no reciben automáticamente signo negativo.

Los formularios tenían un icono fijo de dólar. MonedaBanco y bancos-moneda.js reutilizan el código de moneda seleccionado: CRC=₡, USD=$; sin selección no se supone USD. En pago prevalece la moneda de la factura y, sin factura elegida, la del banco. ObtenerCuentasPorCobrar y ambos contratos añaden Moneda; no se confía en un valor de moneda enviado por el navegador. RegistrarPagoCliente valida contra SQL que factura y banco activo pertenecen a la misma empresa y tienen la misma moneda. La conversión entre monedas sigue fuera de alcance, no se implementa mediante un simple cambio de símbolo.

Los dos tipos Cuenta corriente y Cuenta de ahorros ya estaban Activos con IDs 1/2. PostDeployment y scripts/Bancos-CompletarTiposCuenta.sql los incorporan idempotentemente por nombre, resolviendo Activo desde ESTADO, conservando IDs existentes. Duplicados o tipos iniciales inactivos detienen la carga para revisión; no se renombra ni reactiva nada silenciosamente. Con el catálogo actual no se esperan inserciones.

Reintentos: ambos procedimientos de cobro ahora rechazan clave_operacion NULL o vacía antes de escribir. Los formularios existentes la envían; integraciones directas deben suministrar una clave estable por operación y reutilizarla en el reintento. Se conservan el bloqueo transaccional de clave, índice único de pago y unicidad del asiento por origen. El reintento con la misma clave no repite pago, movimiento ni asiento; una clave distinta representa otra operación y no permite inferir que sea el mismo abono. RegistrarPagoFactura sincroniza factura/CxC; Bancos sincroniza además banco/movimiento y genera el asiento dentro de la misma transacción. Errores por clave inválida se traducen a 400 controlado. Las nuevas verificaciones y la atomicidad se revisaron en fuente; concurrencia y rollback SQL real permanecen pendientes.

CON-009: CambiarEstadoAsientoContable permite cancelar borradores Compra/CobroVenta y registra auditoría, pero solo cambia el asiento. No revierte pago, banco, CxC ni documento comercial. GenerarAsientoOperacion encuentra el origen existente incluso si está Cancelado y no genera un reemplazo; repetir un cobro tampoco es una reparación. Factura continúa protegida expresamente. Cancelar BAN-1 dejaría el cobro ejecutado sin ese borrador disponible para contabilizar; revertir un contabilizado genera contrapartidas, pero tampoco deshace la operación comercial. Esta incidencia requiere decidir si CON-009 permite descartar solo el borrador con un mecanismo de corrección/reemplazo auditado, o exige una reversión coordinada del origen. NO se modificó esta lógica, ni se deshabilitaron controles ni se eliminaron asientos. No utilizar la anulación como forma de corregir el pago mientras se define ese comportamiento.

Scripts preparados, no ejecutados:
1. scripts/Bancos-ActualizarMovimientos.sql actualiza exclusivamente ObtenerMovimientosBancarios, ObtenerCuentasPorCobrar, RegistrarPagoCliente y RegistrarPagoFactura, en una transacción y con guardas de instancia/base/ID. No cambia tablas, datos ni CambiarEstadoAsientoContable. Es la actualización puntual vigente de Bancos; no aplicar después scripts anteriores que contienen copias previas de estos procedimientos.
2. scripts/Bancos-CompletarTiposCuenta.sql incorpora solamente los tipos faltantes y, si corresponde, Activo. Con los registros actuales será una operación sin inserciones. No publicar todo el DACPAC para esta corrección.

Validaciones ejecutadas: API y Web compilan sin errores en salidas temporales; persisten advertencias de paquetes/nulabilidad (última API incremental: 3; Web: 48). SSDT/Sql160 genera DACPAC sin errores. ASEISA 441/441, Seguridad 121/121, Dapper real con lector de datos sintético 7/7 y JavaScript 8/8: 569 comprobaciones .NET y 8 JavaScript. Las pruebas Razor atraviesan páginas reales, cookie/revalidación y API simulada, verificando fecha/cuenta/ID/signos/símbolos en resumen y listado completo, alta CRC y clave de pago enviada. La prueba Dapper usa los modelos actuales de API y verifica también serialización HTTP y egreso USD. ScriptDom valida los scripts sin ejecutarlos. Logs y DACPAC en la carpeta temporal ASEISA-Bancos-Cierre.

Pendiente en entorno aislado autorizado: instalar los cuatro procedimientos, reiniciar API/Web actuales y verificar el movimiento existente sin registrarlo otra vez; repetir una solicitud con la misma clave y verificar un solo pago/movimiento/asiento; abono parcial y cancelación total de una fixture (saldos sincronizados y Pagada); moneda bancaria incompatible; fallos del generador con rollback de todos los módulos; simultaneidad de cobros desde ambas rutas. No se ejecutaron operaciones funcionales con escrituras ni se probó integralmente la cancelación/reversión. No hubo SQL ejecutado de modificación, publicaciones, commit ni push.

Archivos de esta revisión: ASEISA.API y ASEISA.Web/Abstracciones/Modelos/MovimientoBancario.cs y CuentaPorCobrar.cs; ASEISA.API/BD/dbo/Stored Procedures/ObtenerMovimientosBancarios.sql, ObtenerCuentasPorCobrar.sql, RegistrarPagoCliente.sql y RegistrarPagoFactura.sql; ASEISA.API/BD/Script.PostDeployment.sql; Compartido/Errores/ErroresSql.cs; ASEISA.Web/Web/Pages/Banco/Bancos.cshtml, Movimientos.cshtml, AgregarCuentaBancaria.cshtml, RegistrarPago.cshtml, RegistrarPago.cshtml.cs y MonedaBanco.cs; ASEISA.Web/Web/wwwroot/js/bancos-moneda.js; tests/RevalidacionIdentidad/ASEISA/RevalidacionIdentidad.ASEISA.csproj, PruebasFlujoLogin.cs y PruebasManejoErrores.cs; tests/MapeoBancos/MapeoBancos.csproj, Program.cs y moneda.cjs; los dos scripts puntuales y este documento.

### Corrección del script puntual de Bancos

El primer bloque de Bancos-ActualizarMovimientos.sql contenía una marca Unicode BOM (U+FEFF) heredada del archivo fuente dentro de la cadena enviada a sp_executesql, antes de ALTER. SQL Server la interpretaba como parte del comando y rechazaba su sintaxis. Se eliminó del script preparado. La comprobación previa del contenedor no analizaba el SQL dinámico: ahora se verificaron por separado los cuatro cuerpos internos con ScriptDom Sql160 y su correspondencia con los procedimientos fuente. No se volvió a ejecutar el script ni se modificó la base. Reabra el archivo corregido desde disco: la pestaña ya abierta de SSMS puede conservar la versión anterior.

## Corrección comercial, reemplazos y reparación COM-4/COM-5 (2026-12-05)

Implementación local, pendiente de publicación y de pruebas SQL integrales. No se ejecutó ninguno de los scripts preparados ni se escribieron datos de ASEISA_BD.

### Comportamiento implementado

- Compra y CobroVenta contabilizados se corrigen desde una pantalla de revisión de líneas. El usuario define cuentas de gasto/distribuciones/campos autorizados y fecha en período abierto; confirma expresamente. SQL genera reversión y correctivo Contabilizado juntos, conserva moneda/tipo de cambio y no modifica obligaciones, facturas, pagos, bancos, inventario ni documentos comerciales. Si falla cualquier fase, revierte todo.
- La reversión general no admite Compra/CobroVenta (requieren corregir), Factura (mantiene su flujo protegido), Reversion, asientos ya revertidos o históricos. Se conservan índice único y comprobación transaccional; no hay cadenas generales.
- Los borradores comerciales se cancelan lógicamente y obtienen un reemplazo Borrador vinculado, en la misma transacción. El original conserva sus líneas e historial. No se utiliza la cancelación para borrar una obligación válida. Un origen inconsistente se rechaza para revisión, sin cancelar parcialmente.
- Guardar y contabilizar validan conciliación con origen. Un asiento balanceado no basta: suma de débitos y créditos igual al total comercial, crédito íntegro en la cuenta de control, IVA en cuenta/importe correspondiente cuando está separado y débito íntegro en la cuenta bancaria/efectivo del cobro. Las cuentas de gasto y distribuciones siguen siendo corregibles, activas y de la empresa. Contabilizar valida sin borrar/recrear líneas.
- La conciliación se captura desde SQL (no desde el navegador) y se conserva en reemplazos/correctivos. Conserva cuentas de control históricas frente a cambios posteriores de configuración; el total/IVA se contrastan con el documento comercial. Los legados sin snapshot se derivan de su origen y configuración vigente bajo bloqueo: si no concilian se rechazan para revisión. El tratamiento previo de IVA incluido en costo cuando no existe cuenta separada se mantiene explícitamente; no se implementa multimoneda nueva.
- La consulta devuelve acciones disponibles, vigencia, reversión, sustituto y predecesor. Web usa esos datos y conserva vínculos navegables, mensajes y diseño; API valida contrato/rol y SQL revalida actor, empresa, versión, estado y origen. No se confía en los flags ni en las cuentas de control enviados por el cliente.
- Una clave estable por acción, huella de solicitud y recibo transaccional permiten devolver el mismo resultado ante el mismo reintento. Cambiar actor, datos o acción usando la misma clave genera conflicto. Las escrituras con versión obsoleta se rechazan. Las acciones de contabilización/reversión/corrección se auditan.

### Esquema y contratos

ASIENTO_CONTABLE incorpora es_vigente (bit con default), id_asiento_anterior (FK e índice único) y conciliacion_origen (JSON validado). UX_ASIENTO_ORIGEN exige unicidad solo para versiones vigentes; UX_ASIENTO_REVERSION se conserva. Nueva OPERACION_ASIENTO_CONTABLE guarda clave, empresa, actor, origen, acción, huella y resultado: evita perder la idempotencia al sustituir varias veces un asiento. No requiere infraestructura externa.

El PostDeploy normaliza como históricas las versiones Cancelado o que ya tienen reversión, sin excluir contabilizados de los reportes. La consulta de solo lectura previa encontró una fila afectada actualmente: COM-4. No reconstruye automáticamente operaciones históricas pendientes.

Se agregan campos compatibles de consulta al contrato compartido y clave/Correccion a AccionContable. La firma SQL de CambiarEstadoAsientoContable agrega parámetros opcionales de clave y propuesta; la clave es obligatoria funcionalmente. GuardarAsientoContable agrega parámetros internos de conciliación y validación sin escritura. Deben publicarse SQL, API y Web coordinadamente: no mezclar el nuevo formulario con procedimientos anteriores ni ejecutar después scripts antiguos que restablezcan versiones previas.

Los reportes deben sumar asientos Contabilizado/Activo/Emitida, incluyendo originales históricos y sus contrapartidas: NO deben filtrar es_vigente para sus importes. Libro Mayor, balances, flujo y VW_AdHoc ya utilizan estos estados; se conservaron sus definiciones. Un correctivo de otro período produce la reclasificación en la fecha autorizada, sin editar el período cerrado original.

ObtenerCompra y la respuesta de RegistrarFacturaCompraManual resuelven por lectura el asiento vigente del origen; conservan intacto FACTURA_PROVEEDOR.id_asiento como vínculo histórico. El detalle muestra Conciliación pendiente si el original quedó histórico y aún no hay sustituto. No cambian los datos comerciales ni el proceso de compra.

### Publicación preparada, no ejecutada

scripts/Contabilidad-ActualizarCorrecciones.sql incorpora las tres columnas, restricciones, registro de operaciones, índices y siete procedimientos: ValidarConciliacionAsiento (nuevo), GuardarAsientoContable, GenerarAsientoOperacion, CambiarEstadoAsientoContable, ObtenerAsientosContables, ObtenerCompra y RegistrarFacturaCompraManual. Todo queda dentro de una transacción con guardas JACP-DESKTOP130 / ASEISA_BD ID 5. La normalización cambia únicamente metadatos de vigencia de asientos históricos; requiere revisión/aprobación. No elimina tablas, líneas, obligaciones ni documentos. Lista al final los orígenes comerciales sin versión vigente para conciliación manual.

Procedimiento propuesto: respaldo/recuperación revisados, copia aislada dedicada, aplicar allí la actualización, ejecutar las pruebas SQL y HTTP, revisar diferencias/filas afectadas y obtener aprobación de publicación. En ventana coordinada actualizar SQL y aplicaciones; verificar acciones y vínculos antes de operar. No basta con regenerar el DACPAC, y no se ejecutó Publish. DACPAC temporal Sql160 y logs: carpeta temporal ASEISA-Correcciones-Contables.

### Reparación excepcional preparada

scripts/Contabilidad-Reparar-COM4-COM5.sql permanece en vista previa (@aprobar_lineas=0). Muestra las líneas propuestas, nombres de cuenta/distribución y versiones de COM-4/COM-5. La propuesta usa IDs de cuenta 2 (débito 100000), 1009 (débito IVA 13000) y 1010 (crédito obligación 113000), distribución 1004. NO supone que la cuenta 2 sea definitiva: se debe revisar y aprobar o modificar explícitamente la propuesta.

Después de aprobar líneas, actor empresarial autorizado, fecha abierta y rowversions esperadas, verifica exactamente IDs 7/8, empresa 1, números, origen 14, importes, líneas históricas y obligación 4 pendiente por 113000. Completa únicamente la metadata monetaria de COM-5 (CRC/1), conserva ambos contabilizados y crea un compensatorio excepcional Compra/14 vinculado a COM-5. Usa la misma validación comercial, clave fija y huella para no repetir el ajuste. No llama a recepción, facturación ni generación de obligaciones. No se ejecutó la vista previa ni la reparación. La consulta de lectura confirmó que COM-5 sigue con moneda/tipo de cambio nulos y la CxP conserva 113000.

### Validaciones y límites

API y Web compilan sin errores; SSDT genera DACPAC Sql160 sin errores. Las advertencias existentes de paquetes/nulabilidad permanecen. Suite ASEISA 456/456 y Seguridad 121/121; Dapper sintético 7/7 (584 comprobaciones .NET). JavaScript: Contabilidad 13, Compras 23, mensajes 9, campos 17, moneda 8 (70/70). Incluye 10 pruebas nuevas de validación de acciones antes de DA y cinco recorridos Razor nuevos (acciones, vínculo, URL directa, revisión y POST/antiforgery/contrato/PRG). Los HTTP de estas pruebas son simulados y no acreditan persistencia real. Comprobación de fuente SQL única y enlaces correcta. Se validan contenedores y SQL dinámico por separado, sin BOM internos.

Se implementó tests/CorreccionesContables/Integracion.ps1 para una base dedicada ya preparada ASEISA_Test_Correcciones_*, en la instancia esperada y excluyendo IDs 5/6. No crea ni publica bases. Requiere una fixture comercial válida sin asiento vigente y actor autorizado; la propuesta por defecto corresponde a Compra/14 por 113000 de una copia de prueba. Para CobroVenta se especifican Tipo, Operacion, Diario y Lineas de una fixture de cobro independiente. ActorAuxiliar habilita el caso de permiso de ese rol. Comprueba duplicados efectivos, reemplazo/idempotencia, corrección/moneda/neto, total/IVA incorrectos, empresa/actor inválidos, versión, clave, período cerrado con rollback, fallo posterior a la reversión y dos conexiones concurrentes. Limpia solo los asientos/eventos/recibos de sus fixtures; conserva los consecutivos consumidos del diario. NO se ejecutó: falta una base aislada dedicada aprobada con esas fixtures. No se deben presentar estos escenarios como aprobados contra SQL Server.

Pendientes antes de publicar: ejecutar ese programa para Compra y CobroVenta; probar correcciones reales HTTP con roles, revocación y empresa ajena; IVA y cuentas de control, solicitudes paralelas con claves iguales y diferentes, rollback, reportes por período, saldos comerciales intactos y reparación excepcional repetida en una copia. No hubo bloqueos nuevos de Smart App Control ni intentos de eludirlo.

Archivos modificados de esta entrega: Compartido/Contabilidad/ContratosContabilidad.cs; ASEISA.API/API/Controllers/ContabilidadController.cs; ASEISA.API/Flujo/ContabilidadFlujo.cs; ASEISA.API/DA/ContabilidadDA.cs; ASEISA.API/BD/BD.sqlproj; ASIENTO_CONTABLE.sql; OPERACION_ASIENTO_CONTABLE.sql (nuevo); los siete procedimientos anteriores; Script.PostDeployment.sql; ASEISA.Web/Web/Pages/Contabilidad/Detalle_Asiento.cshtml y .cshtml.cs; Asientos.cshtml; tests/RevalidacionIdentidad/PruebasContabilidad.cs, PruebasFlujoLogin.cs y ASEISA/RevalidacionIdentidad.ASEISA.csproj; tests/CorreccionesContables/Integracion.ps1 (nuevo); los dos scripts de actualización/reparación y este documento. Sin commit ni push.


## CON-009 — validación independiente del cambio de estado (2026-12-05)

Se reprodujo en el pipeline Razor real, con HTTP de API simulado, la contaminación del handler Estado por la validación del modelo de edición: al faltar Datos en el formulario, el binder utilizaba el prefijo vacío y generaba errores de Diario y Lineas. Se fijó explícitamente el prefijo Datos y se excluyen únicamente sus errores en Estado; edición y corrección conservan sus validaciones. Estado valida acción, versión de ocho bytes, clave y fecha de reversión antes de llamar a la API. Se conserva la clave de operación y el contrato existente.

Importante: el handler anterior ya podía llamar a la API aunque el editor fuera inválido. Por ello este defecto explica los mensajes ajenos al formulario, pero no acredita la causa técnica original de que BAN-4 no generara sustituto. No se encontró la traza de ese intento. El evento AccionContableFallida (1020) registra únicamente asiento, acción, código, tipo de excepción y referencia de solicitud para correlacionar una nueva ejecución con la API; no registra cuerpos, SQL, tokens ni credenciales.

Las consultas de solo lectura identificaron JACP-DESKTOP130 / ASEISA_BD (5), BAN-4 (15), vigente Borrador, CobroVenta/4, diario 3, importe 5000 y versión 0x00000000000623B3; sin sustituto ni recibo de operación. Las definiciones instaladas de CambiarEstadoAsientoContable, GuardarAsientoContable y ValidarConciliacionAsiento coinciden con el repositorio. La cancelación y sustitución están previstas en la misma transacción, sin escrituras comerciales. No se ejecutó esta operación contra SQL ni se acreditaron rollback, concurrencia o auditoría real en esta revisión. No hay cambio SQL preparado para este defecto Web.

Validación actual: Web y API compilan con cero errores (48 y 86 advertencias respectivamente). Suite ASEISA: 465/465, sin SQL ni red externa; incluye nueve regresiones del POST Razor para cancelar, contabilizar, revertir, conflicto, indisponibilidad, versión/clave/fecha inválidas y conservación de la validación del editor. Los resultados de persistencia SQL siguen pendientes; no representan validación integral. Logs temporales: ASEISA-CON009-Validacion.

Para repetir manualmente: actualizar y reiniciar Web, abrir nuevamente el detalle 15 para obtener su versión y clave vigentes, confirmar una sola vez Anular borrador y comprobar original Cancelado/no vigente, un solo sustituto Borrador/vigente y vínculo al original. Comparar los datos comerciales antes/después. Si falla, conservar la referencia y revisar AccionContableFallida y la traza API correspondiente antes de reintentar. No se modificó BAN-4, no se ejecutaron scripts, publicaciones, reparación, commit ni push.


## Revisión final CON-001 a CON-014 — 5 de diciembre de 2026

Esta sección describe el estado más reciente y prevalece sobre los diagnósticos históricos anteriores. Se preservaron los cambios locales previos de la rama JoséCruz. No se ejecutaron consultas de negocio, publicaciones, escrituras SQL, correos, reparación, commit ni push durante este cierre. Seguridad.API conserva su responsabilidad de identidad y sesiones; no se incorporó allí lógica contable. No se implementó SES-008.

### Fuente de aceptación y evidencias

Se volvió a leer, sin modificar, el Excel oficial G1_SC603_K_Requerimientos (5).xlsx, hoja Contabilidad, filas 3–68. Son 52 escenarios definidos, distribuidos 5/5/2/5/5/2/2/5/2/4/5/5/2/3. La fila 64 de CON-013 sigue siendo un marcador 3 sin criterio ni resultado; no se inventa un escenario adicional. CONTABILIDAD-ANALISIS.md conserva la matriz original por fila, como antecedente, no como diagnóstico vigente.

Se distinguen tres evidencias:

- **Implementación revisada:** código, contratos, autorización, Dapper y SQL inspeccionados. No acredita persistencia real por sí sola.
- **Automatización ejecutada:** pruebas aisladas con DA/HTTP simulados y pipeline Razor real; archivos Excel generados en memoria y reabiertos con ClosedXML; Dapper con lector sintético. No se conectan a SQL ni a las API reales.
- **Prueba manual comunicada por el usuario:** compras, recepción, factura de venta, CxC, cobros parciales/totales, generación, contabilización, cancelación/sustitución, reversión y reportes satisfactorios. No fueron repetidas por el agente en este cierre. BAN-4 Cancelado queda fuera del Mayor y BAN-5 contabilizado representa el cobro: esta confirmación posterior resuelve el pendiente funcional de la revisión anterior de CON-009 para ese recorrido, no todos sus casos negativos.

### Correcciones realizadas

1. Detalle de asientos: columnas de cuenta/distribución/descripción/importes dimensionadas, tabla con desplazamiento horizontal en pantallas pequeñas, textos completos con ajuste de línea en modo consulta e importes alineados y sin saltos. La edición conserva controles, balance decimal y límites existentes.
2. Auditoría: tabla más compacta, fecha sin cortes, alineación, ajuste de textos, altura desplazable y mensaje cuando no hay eventos. Se conserva el límite servidor de 50 eventos, actor y aislamiento empresarial.
3. Chips diferenciados Borrador/Contabilizado/Cancelado, conservando etiquetas textuales y colores ASEISA. Los estados históricos Activo/Emitida mantienen la representación de contabilizados sin modificar sus datos.
4. Un solo conjunto de tarjetas del panel, con descripciones concretas, enlaces uniformes y foco visible. Se conserva la restricción de configuración para Administrador/Contador.
5. Mayor y total de activos: color neutro para saldos finales, sin interpretar un saldo positivo como error. Los créditos, salidas y vencimientos conservan su semántica diferenciada; no se modifican signos, importes ni cálculos contables.
6. Condición de factura de compra: «30 días · 30 días» se presenta una sola vez. Si el término contiene una descripción distinta, se conserva. Cambio sólo de presentación.
7. Categoría de flujo: etiquetas Operación/Inversión con tildes, mismos valores persistidos Operacion/Inversion y ayuda sobre Efectivo, contrapartidas y Sin clasificar. No se reclasificaron cuentas ni movimientos.
8. Validaciones: se conserva el prefijo explícito Datos del editor y su separación del handler Estado ya corregidos. Las acciones de actividad de Impuestos/Diarios también excluyen validaciones de editores ajenos, pero exigen ID y versión válidos antes de escribir. La validación de líneas ahora ofrece mensajes específicos en español. Un resumen local elimina mensajes genéricos redundantes y repeticiones, conservando los específicos. No se ocultan fallos técnicos.
9. Reversión general: el formulario conserva explícitamente ClaveOperacion, igual que los demás formularios de acción. API y SQL siguen validando la clave; no se modificó el mecanismo transaccional.
10. Reporte CxP: usa FACTURA_PROVEEDOR.numero_factura con coincidencia de obligación, orden, proveedor y empresa. Para historia sin factura registrada muestra «Orden … (sin factura documentada)», sin presentar una orden como factura. LEFT JOIN conserva esos registros; la unicidad por orden evita multiplicarlos. Dapper declara StoredProcedure explícitamente.
11. Mayor: orden estable por fecha/asiento/id_linea en el acumulado y la salida. Es necesario cuando una misma cuenta se repite en varias líneas del mismo asiento. No modifica saldos totales ni agrega columnas persistidas o campos públicos.
12. Excel financiero: se reutilizan las consultas tipadas que consumen todos sus conjuntos de resultados. Antes el Mayor exportaba solamente su encabezado y Flujo/Balance podían omitir resúmenes. Ahora cada archivo contiene Reporte, Resumen y Filtros, con datos, fechas, totales y formato decimal numérico. Se propaga la ordenación de Mayor/CxP/Flujo y se conservan fechas, comparativos y opciones de pendientes/sin movimientos. CxP conserva su agrupación y orden entre proveedores. No se incrustan los saldos de las pruebas manuales.
13. Seguridad de exportación: lista cerrada de filtros por reporte; nunca se permite sobrescribir id_empresa ni enviar parámetros SQL arbitrarios. La empresa procede del contexto autenticado, las fechas se validan con formato ISO y las opciones con tipos explícitos. Los errores técnicos de exportación financiera llegan al manejo centralizado, sin devolver ex.Message al navegador.
14. Consultas financieras Mayor/Balance/Flujo/CxP: autorización explícita Administrador, Contador o Auxiliar en API y páginas. La exportación financiera exige los mismos roles. No cambia el menú global ni la política del resto de reportes Ad Hoc; su revisión exhaustiva pertenece a SES-008. La revalidación JWT/cookie existente continúa ejecutándose.

### Resultado individual y criterios de aceptación

«Implementado» en esta tabla NO significa que todos los escenarios hayan pasado contra SQL. Los escenarios E se numeran como en el Excel.

| HU / filas oficiales | Implementación y controles revisados | Evidencia actual | Criterios pendientes / diferencias frente al Excel |
|---|---|---|---|
| CON-001 / 3–7 (E1–E5) | Crear distribución: proveedor/producto activos de la empresa; importe decimal, opcionales, ID/fecha servidor, transacción y bitácora. | Fuente Web/API/Flujo/DA/SP revisada; compilación. | Probar E1 persistido, E2 faltantes, E3 blanco, E4 texto y E5 cancelar con los tres roles. La navegación actual vuelve al listado o retorno local, no siempre al Index literal. |
| CON-002 / 9–13 (E1–E5) | Editar distribución activa con versión, integridad de referencias y auditoría. | Revisión estática y compilación. | Repetir E1–E5 y conflicto concurrente en copia; confirmar aceptación del retorno al listado y mensajes específicos equivalentes. |
| CON-003 / 15–16 (E1–E2) | Inhabilitación lógica con confirmación, Administrador/Contador y validación SQL; no elimina historia. | Revisión estática y compilación. | E1/E2 manuales, URL/API de Auxiliar y empresa ajena, inexistente, conservación de historia. |
| CON-004 / 18–22 (E1–E5) | Crear cuenta hija/raíz con empresa, jerarquía, código, naturaleza, tipos, decimal, auditoría y referencias activas. | Fuente revisada; compilación. | Ejecutar E1–E5 de extremo a extremo. Decimal reemplaza double por precisión monetaria. Raíces y cambios de actividad tienen permisos más restrictivos. |
| CON-005 / 24–28 (E1–E5) | Edición con versión y categoría de flujo conservada; protección de jerarquía y auditoría. | Fuente revisada; ayuda de flujo corregida. | E1–E5 persistidos/concurrentes. El cambio de estado se hace mediante acciones separadas Administrador/Contador; no se amplía a Auxiliar por la redacción de E1. |
| CON-006 / 30–31 (E1–E2) | Inhabilitación lógica y confirmación; bloquea estructura incompatible, conserva historia; cancelar no escribe. | Revisión estática y compilación. | E1/E2 manuales y negativos de jerarquía, permisos y empresa. Retorno al catálogo en lugar del Index literal: diferencia de navegación conservada. |
| CON-007 / 33–34 (E1–E2) | Compra recibida y facturada a crédito genera CxP + borrador; cobro genera banco/saldos + borrador dentro de su transacción. Configuración y período obligatorios, origen único vigente. | Éxitos manuales comunicados; regresiones aisladas de compras/ventas/cobros; conciliación SQL revisada. | Probar E2 de falta de cada cuenta/diario/distribución y rollback concurrente en copia. Las compras de contado y multimoneda siguen con sus limitaciones aceptadas. No se reconoce una cotización como compra finalizada. |
| CON-008 / 36–40 (E1–E5) | Borrador vigente editable con líneas múltiples, balance, cuentas/IVA/control de origen, versión y períodos; no altera documentos comerciales. | Pruebas aisladas de balance, contrato, fecha, clave y conservación de validaciones de edición; manual general comunicado. | E2/E3/E4/E5 completos con SQL, cuentas ajenas/inactivas, cambios en origen y concurrencia. Mensajes específicos sustituyen el genérico literal. |
| CON-009 / 42–43 (E1–E2) | Cancelación lógica confirmada; sustituto vinculado cuando corresponde, recibo idempotente, auditoría y operación atómica. | BAN-4 excluido/BAN-5 contabilizado confirmado por usuario; pruebas Razor de POST/PRG, conflicto, 503, versión/clave; actividad de catálogos no arrastra diario. | E2 cancelar modal sin escritura, reintentos simultáneos, doble clave y fallo intermedio con rollback real en copia. La sustitución es la regla adicional aprobada que conserva el reconocimiento comercial. |
| CON-010 / 45–48 (E1–E4) | Apertura/cierre Administrador/Contador, versión, exclusión por empresa, bloqueo compartido con escrituras y prohibición de cerrar con borradores. | SQL y flujo revisados; formulario de año aislado probado. | Ejecutar E1/E2/E3/E4 contra copia y carrera cierre/escritura. No declarar bloqueo de todos los módulos por el solo hecho de compilar. |
| CON-011 / 50–54 (E1–E5) | Crear impuesto por empresa, nombre y tasa 0–100 hasta cuatro decimales, duplicados, auditoría, selección en productos y tasas históricas. | Contratos y POST Razor válido/inválido probados; SQL revisado. | E1 persistencia y E2/E3/E4/E5 con roles reales. «Importe» se implementó como porcentaje de impuesto, decisión previamente documentada; no se convierte a monto fijo. |
| CON-012 / 56–60 (E1–E5) | Editar impuesto con versión sin recalcular documentos históricos. | Revisión de SP, contrato y formulario reutilizado; pruebas de rango y mensajes. | E1–E5 persistidos; conflicto concurrente y comprobación de historia con productos/documentos ya registrados. |
| CON-013 / 62–63 (E1–E2) | Inhabilitación lógica Administrador/Contador; no se pierden porcentajes históricos. | Pruebas nuevas del POST de actividad en conflicto y versión omitida; SQL revisado. | E1/E2 reales, Auxiliar denegado y selección de inactivo en producto nuevo. Fila 64 carece de definición oficial. |
| CON-014 / 66–68 (E1–E3) | Diario empresarial con tipo/nombre/prefijo y tres cuentas activas; secuencia, duplicados, versión y auditoría. | Pruebas de contrato y Razor de creación válida, campos inválidos, prefijo y conflicto con datos conservados. | E1 persistido/E2/E3 con SQL real. Excel solicita volver a creación del asiento; la implementación retorna al catálogo y los asientos sólo nacen de eventos verificados. No se añadió creación manual para forzar esa navegación. |

No se certifican las 52 aceptaciones como ejecutadas. Las diferencias de navegación, mensajes literales, actividad separada y retorno de CON-014 quedan explícitas para aceptación funcional; no se alteraron flujos correctos para hacer coincidir artificialmente una frase del Excel.

### Integración, seguridad y límites de la revisión

- Compras/Inventario: recepción vinculada y completa antes de factura a crédito. RegistrarFacturaCompraManual no vuelve a recibir inventario. GenerarAsientoOperacion exige la transacción comercial. Se mantienen las obligaciones; cancelar/corregir un asiento no cancela una compra.
- Ventas/Facturación/CxC/Bancos: la factura reconoce la venta; el cobro parcial o total reconoce el ingreso bancario y cancela CxC por el monto del pago, sin volver a reconocer ingresos. ConfirmarFactura, AsegurarCuentaPorCobrarFactura y RegistrarPagoCliente/RegistrarPagoFactura conservan sus defensas de estado, empresa e idempotencia existentes.
- Contabilidad: ValidarConciliacionAsiento mantiene total, IVA, cuenta de obligación/CxC y cuenta bancaria histórica; GuardarAsientoContable no permite contabilizar un balance ajeno a su origen. Cancelación y sustitución, y reversión + correctivo, permanecen transaccionales. No se cambiaron estos procedimientos en este cierre.
- Reportes: cuentan estados Contabilizado/Activo/Emitida y excluyen Borrador/Cancelado. No filtran es_vigente para importes: originales y reversiones contabilizados deben compensarse, conservando historia. Las nuevas consultas no cambian esa regla.
- SQL conserva índices únicos por origen vigente, reversión y antecesor, rowversion, locks de período/diario, recibo de idempotencia y auditoría. La revisión de fuente no prueba por sí sola carreras, permisos de conexión, rollback o aislamiento real; se requiere ejecutar el programa de integración en copia autorizada.
- Las tablas tienen FKs simples en algunas relaciones entre empresas; las operaciones oficiales realizan la validación empresarial. No equivale a autorizar escrituras SQL directas por usuarios finales ni a una garantía de aislamiento ante DML ajeno a la aplicación.
- Se conserva el componente central de errores. La supresión de mensajes redundantes es local a Contabilidad y no cambia las pantallas 401/403/503 ni los formularios de otros módulos.
- No se midió rendimiento, accesibilidad con lector real, todos los anchos de pantalla ni respuesta a fallos de infraestructura. Los reportes compuestos pueden observar cambios concurrentes entre consultas de lectura; no se introdujo aislamiento snapshot ni se afirma una instantánea contable transaccional de todo el sistema.
- Continúan las limitaciones aceptadas: Facturación y sus acciones específicas, conversión histórica multimoneda y liquidación de compras de contado. Los Excel muestran importes en moneda base sin inventar un símbolo USD/CRC; Excel tiene sus límites nativos de precisión numérica para cifras extremas, distintos de decimal SQL.

### Referencias manuales de regresión

Valores suministrados por el usuario, no consultados de nuevo ni incrustados en código: Bancos 48.900; CxC 47.150; CxP 384.200; IVA soportado 44.200; IVA por pagar 11.050; activos 140.250; pasivos 395.250; patrimonio -255.000; operación en flujo 48.900, todos en CRC. Verificar nuevamente sólo si no se han registrado nuevas operaciones y se mantienen las mismas fechas/filtros/empresa. De lo contrario comparar diferencias justificadas, sin forzar esos valores.

### Cambios SQL preparados, no ejecutados

Únicamente dos definiciones adicionales necesitan actualizarse para estas correcciones de reportes:

- dbo.ObtenerReporteCuentasPorPagar: número real de factura y referencia histórica explícita.
- dbo.ObtenerLibroMayor: orden determinista por id_linea para cuentas repetidas.

Scripts puntuales scripts/Contabilidad-ActualizarReporteCxP.sql y scripts/Contabilidad-ActualizarLibroMayor.sql: guardas JACP-DESKTOP130, ASEISA_BD/ID 5, rechazo de transacción previa, XACT_ABORT, transacción y rollback. Sólo CREATE OR ALTER PROCEDURE; no DML de negocio, tablas nuevas, índices, catálogos, PostDeploy ni reparación. Ambos se analizaron con ScriptDom Sql160, incluyendo el SQL dinámico, sin BOM internos, y se compararon con sus fuentes autoritativas. Son reaplicables sin crear copias del procedimiento; no se ejecutaron ni se probó esa reaplicación contra SQL.

No se requiere publicar todo el DACPAC para aplicar estos dos ajustes. Revisar primero los scripts y probarlos en una copia aislada. Conservar respaldo y definiciones anteriores para revertir exclusivamente esas consultas si fuese necesario. No ejecutar los scripts de reparación COM-4/COM-5 ni el antiguo actualizador completo como parte de este cierre.

### Archivos de esta revisión

Los siguientes son los archivos tocados en este cierre, no todo el trabajo local pendiente de Git:

- ASEISA.Web/Web/Modelos/ContabilidadVista.cs (nuevo), ComprasVista.cs.
- ASEISA.Web/Web/Pages/Contabilidad/Detalle_Asiento.cshtml, Asientos.cshtml, Catalogos.cshtml, Catalogos.cshtml.cs, _ErroresContables.cshtml (nuevo), Index_Contabilidad.cshtml, Formulario_CuentaContable.cshtml.
- ASEISA.Web/Web/wwwroot/css/contabilidad.css.
- ASEISA.Web/Web/Pages/Compras/Detalle.cshtml.
- ASEISA.Web/Web/Pages/Reportes/ReporteLibroMayor.cshtml y .cshtml.cs; ReporteCuentasPorPagar.cshtml y .cshtml.cs; ReporteFlujoEfectivo.cshtml y .cshtml.cs; BalanceGeneral.cshtml y .cshtml.cs.
- ASEISA.API/API/Controllers/ReportesController.cs; ASEISA.API/DA/ReportesDA.cs; ASEISA.API/Flujo/ReportesFlujo.cs; ASEISA.API/Servicio/GenerarReporteXml.cs.
- Compartido/Contabilidad/ContratosContabilidad.cs.
- ASEISA.API/BD/dbo/Stored Procedures/ObtenerReporteCuentasPorPagar.sql y ObtenerLibroMayor.sql; los dos scripts puntuales anteriores.
- tests/RevalidacionIdentidad/PruebasCierreContabilidad.cs (nuevo), PruebasFlujoLogin.cs, Program.cs y ASEISA/RevalidacionIdentidad.ASEISA.csproj.
- MODULO-CONTABILIDAD.md.

No se modificó Seguridad.API ni las configuraciones permanentes. Su compilación y suite se ejecutaron para comprobar compatibilidad.

### Programa breve de aceptación final

1. Actualizar Web/API con estas fuentes y reiniciar ambas. Antes de tocar la principal, revisar y aplicar las dos consultas puntuales en copia autorizada, comprobando que el resto del esquema ya instalado no cambie.
2. Abrir panel, listado/detalle de borrador, contabilizado y cancelado con nombres largos. Revisar chips, auditoría, columnas, foco por teclado, móvil y escritorio. Editar y comprobar que se conservan campos tras error; cambiar estado sin exigir diario ni líneas del editor.
3. En copia, confirmar y cancelar el modal de una acción. Para una cancelación comercial efectiva, comprobar un único sustituto, enlace al anterior, original no vigente, auditoría e idempotencia. No reutilizar BAN-4 como borrador si ya fue cancelado; su estado correcto actual se conserva.
4. Revisar Mayor/Balance/Flujo/CxP con los mismos filtros de las pruebas previas. Confirmar el número de factura real, la indicación histórica, condición de pago no duplicada, saldos neutros y ausencia de BAN-4 en importes. Una corrección contabilizada conserva el neto comercial.
5. Exportar los cuatro reportes; abrir los XLSX en Excel y comparar filas, orden, fechas, filtros, totales y dos decimales con la pantalla, incluidas opciones comparativas y pendientes. Verificar hoja Resumen y que el Mayor contiene movimientos.
6. Con identidades de prueba, comprobar Administrador/Contador/Auxiliar y 403 para Cliente/Vendedor y plataforma en reportes financieros, URL directa y exportación; 401 sin sesión y 503 técnico sin escribir. No ampliar esta comprobación al menú global SES-008.
7. Ejecutar los E pendientes de la matriz en copia. Probar cierre de período con borradores, cierre concurrente con escritura, cuenta/empresa ajena, origen alterado, claves repetidas/distintas, doble reversión, fallo intermedio y rollback, confirmando saldos comerciales intactos. tests/CorreccionesContables/Integracion.ps1 contiene el programa de persistencia existente y exige una base dedicada autorizada; no se ejecutó en este cierre.

La aceptación integral sigue requiriendo esas comprobaciones de interfaz/persistencia y la aceptación explícita de las diferencias oficiales documentadas. Compilar y pasar dobles de HTTP/DA no las sustituye.


### Compilaciones y pruebas ejecutadas en este cierre

- ASEISA.Web/Web/Web.csproj, ASEISA.API/API/API.csproj y Seguridad/Seguridad.API/API/API.csproj: compilación Release con dependencias, cero errores. Permanecen advertencias previas de nulabilidad/paquetes; no se consideran fallos nuevos de negocio ni se eliminaron para aparentar una compilación limpia. Los últimos builds incrementales de Web/API mostraron 8/5 advertencias; el build de Seguridad mostró 58. Las compilaciones iniciales de Web/API recompilaron más dependencias y mostraron 48/86; no representan cambios de alcance entre mediciones.
- SQL autoritativo: Rebuild real MSBuild 18/SSDT, override temporal Sql160, cero errores y sin advertencias SQL observadas. Se verificó DspName dentro de model.xml. No se ejecutó PostDeploy ni Publish. Proyecto permanente continúa sin cambios de plataforma.
- DACPAC temporal: C:/Users/jacru/AppData/Local/Temp/ASEISA-Cierre-Contabilidad/sql160/BD.dacpac. SHA256: 9FCF3786F39EA9F886E91F2958ACD4ADE9914FD45D87B0DCEFAC2BBE721BFF6C. Es un artefacto de compilación; no una autorización de publicación completa.
- .NET: ASEISA 487/487, Seguridad 121/121, Dapper sintético bancario 7/7: **615 comprobaciones aprobadas**, sin SQL ni API real. Las 22 nuevas comprobaciones respecto a las 465 ASEISA anteriores cubren presentación de plazo/estados/errores, exportaciones reales en memoria con datos sintéticos, filtros/orden/totales/tipos, rechazo de parámetros no autorizados y rango inválido, atributos de roles financieros y dos recorridos Razor de actividad con conflicto/versión omitida.
- JavaScript: Contabilidad 13/13, Compras 23/23, mensajes 9/9, campos 17/17 y moneda bancaria 8/8: **70/70**. Comprobación de sintaxis de contabilidad.js satisfactoria.
- Comprobar-EsquemaSql.ps1: 38 referencias enlazadas correctas, fuente única y proyecto secundario bloqueado. No se añadieron copias de definiciones.
- ScriptDom Sql160: los dos scripts puntuales y sus definiciones dinámicas pasan análisis; definiciones iguales al proyecto autoritativo. No sustituye la prueba de ejecución SQL; ésta no se realizó.
- git diff --check de los archivos revisados: sin errores de espacios. No se hizo stage, commit ni push. Los logs se encuentran en C:/Users/jacru/AppData/Local/Temp/ASEISA-Cierre-Contabilidad/.
- No hubo bloqueos nuevos de Smart App Control en estas comprobaciones; no se cambiaron sus políticas ni se intentó ejecutar ensamblados previamente bloqueados para eludirlas. No se ejecutaron tests de persistencia, despliegues ni pruebas que escriban sobre ASEISA_BD o sus fixtures manuales.
