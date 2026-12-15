# Compras, Ventas, Inventario y Contabilidad — diagnóstico (2026-12-15)

## Conclusión y alcance

El repositorio muestra una implementación parcial/híbrida: inventario operativo actualizado continuamente, con altas iniciales y rebajas directas al aceptar una orden, entradas/entregas/ajustes documentados en otro circuito, y contabilidad de adquisición configurable sin reconocimiento automático del costo de salida. No se demuestra un inventario perpetuo contablemente integrado ni un método periódico completo con regularización de apertura/cierre. El nombre costo_promedio no prueba que exista una fórmula de promedio ponderado.

Diagnóstico exclusivamente: no se modifica código, configuraciones, datos locales/Azure, SQL de objetos, reportes ni asientos. Se conservan todos los cambios Ad-Hoc. Los únicos archivos nuevos de esta etapa son este informe y scripts/Diagnostico-Inventario-Contabilidad-Azure.sql (lectura, no ejecutado). No se generan paquetes, despliegues, commits o push.

Evidencia remota: los números y estados proceden del usuario, no de una conexión de Codex a Azure. Las causas de código están confirmadas contra el repositorio. Las definiciones instaladas, las cuentas vigentes al operar y el origen exacto de las cantidades requieren los resultados del script.

## Evidencia comunicada y separación de hechos

- Operativo: 23 teclados × 15000 = 345000, 27 mouse × 8000 = 216000; total nominal 561000, reserva cero. Cuenta 1.04 sin saldo informado.
- OC-0000000002: 5 teclados, base 75000, IVA 9750, total 84750; recepción física de 5 con movimiento nominal 75000.
- COM-1: compra debitada a Costo de Ventas 75000, IVA soportado 9750, crédito CxP 84750.
- FAC-000001 Pagada: 2 teclados y 3 mouse, ingreso 95000, IVA 12350, total 107350; asiento de ingreso/CxC/IVA, sin costo de salida observado.
- BAN-1/BAN-2: cobros de 50000 y 57350, correctos según pruebas previas. No participan en valorar ni retirar inventario.
- Reportes: Debe/Haber 299450 cada uno; ingresos 95000, gastos 75000, costos cero, utilidad 20000; activos 117100, pasivos 97100, patrimonio 20000. Son consistentes con esos asientos, no certifican integridad económica del circuito.

## Flujo operativo y contable actual

| Evento | Código principal | Inventario | Contabilidad |
|---|---|---|---|
| Crear producto | Inventario/Registrar PageModel → ProductoDA → RegistrarProducto | Inserta PRODUCTO y EXISTENCIA con cantidad inicial, reservada 0 y costo informado | No genera asiento ni MOVIMIENTO_INVENTARIO en este SP |
| Editar producto | EditarProducto | Cambia costo de PRODUCTO y puede mover el único registro EXISTENCIA a otra bodega; no cambia ahí su costo_promedio | No genera revaluación/movimiento por esos cambios |
| Cotizar/enviar | Ventas PageModels → CotizacionController/Flujo/DA | Validación de inventario; no reserva formal documentada | No reconocimiento contable |
| Cliente acepta | Ventas.OnPostAceptarAsync → PUT AvanzarCotizacionAOrdenDeVenta → SP homónimo | Resta cantidad_disponible y cambia estado; no aumenta cantidad_reservada ni inserta movimiento | No reconoce costo |
| Retroceder orden a enviada | RetrocederCotizacionAEnviada | Suma disponibilidad, sin movimiento y sin historia de reserva | No revierte costo porque no lo generó |
| Facturar venta | CotizacionFlujo.Facturar → FacturarOrdenDeVenta | Copia detalles a venta/factura; no inserta salida ni descuenta unidades | Genera AST-FAC: CxC/ingreso/IVA, metadatos y controles ya corregidos |
| Confirmar factura | FacturaFlujo/DA → ConfirmarFactura | Sin cambio de cantidades | Cambia estados y asegura CxC según circuito vigente; no genera costo |
| Recepción/entrega Listo | IngresoProductoController/Flujo/DA → RegistrarIngresoProducto; o ConfirmarIngresoProducto para Borrador | Recepción suma, entrega resta; registra MOVIMIENTO_INVENTARIO con signo y costo de existencia/catálogo | No crea asiento de inventario o costo |
| Ajuste físico | RegistrarInventarioFisico | Registra contado, diferencia y movimiento firmado; actualiza disponibilidad en transacción | No genera ajuste contable |
| Factura de compra crédito | CompraController.FacturarOrdenCompra → CompraDA.FacturarOrdenCompra → RegistrarFacturaCompraManual | Exige recepción completa verificada; no vuelve a aumentar unidades | CxP + factura proveedor + borrador Compra dentro de una transacción |
| Cobro | RegistrarPagoCliente → GenerarAsientoOperacion CobroVenta | No toca inventario | Bancos/CxC; preserva integración validada |

Cantidad disponible y cantidad reservada no son hoy una definición fiable de físico/disponible/reservado: el campo reservado se inicializa, pero no encontré escrituras de reserva/liberación en el SQL empresarial. La operación llamada aceptar orden se comporta como rebaja anticipada directa, no como una reserva reversible explícita.

## Hallazgos por gravedad

### Alta — rebaja de unidades sin movimiento de venta

Confirmado en AvanzarCotizacionAOrdenDeVenta.sql: el UPDATE descuenta detalles inventariables de la primera bodega de la empresa (`TOP 1` sin ORDER BY). No registra la bodega elegida como evento de salida, no mueve cantidad_reservada y no inserta MOVIMIENTO_INVENTARIO. RetrocederCotizacionAEnviada suma por la misma estrategia de búsqueda de bodega, que puede no identificar una bodega histórica única.

La API valida que la cotización pertenezca a la empresa antes de llamar; no es una autorización libre de empresa en el endpoint. No obstante, la selección de estado se hace antes de la transacción del SP y la actualización final no condiciona nuevamente al estado previo. Dos aceptaciones concurrentes pueden superar la comprobación inicial y descontar dos veces; requiere prueba aislada antes de corregir, no se afirma que ya haya sucedido en Azure.

Si después se registra una entrega Listo mediante el otro circuito, también resta disponibilidad. Sin un evento único que vincule orden, reserva y entrega puede descontarse dos veces. El vínculo id_cotizacion en INGRESO_PRODUCTO es opcional y no prueba por sí solo que se liberó una reserva. No se propone registrar ahora una entrega para completar trazabilidad: podría duplicar la rebaja.

### Alta — adquisición y costo vendido no son el mismo evento

GenerarAsientoOperacion para Compra exige compra facturada a crédito y recepción completa. La cuenta de adquisición se resuelve por COALESCE(PRODUCTO.id_cuenta_gasto, configuración CUENTA_GASTO_COMPRAS). La cuenta del producto tiene prioridad; en el esquema actual es obligatoria, por lo que cambiar el respaldo general normalmente no reemplaza la elección del producto.

No hay clave CUENTA_INVENTARIOS ni CUENTA_COSTO_VENTAS en las claves admitidas por GuardarConfiguracionContable. El rótulo Cuenta de gasto es ambiguo: RegistrarProducto comprueba pertenencia empresarial de la cuenta, no impone que sea Gasto, y el formulario recibe la misma lista para ingreso/gasto. Técnicamente una cuenta de activo podría ser seleccionable en ese campo si cumple los demás controles; eso no completa el circuito de costo vendido. No cambiar arbitrariamente las cuentas para esconder la limitación.

El origen observado de COM-1 es compatible con que el producto tuviera Costo de Ventas como cuenta de adquisición al generar el asiento. Se debe comprobar configuración y auditoría: la cuenta actual no prueba por sí sola la vigente históricamente. Se trata de una parametrización permitida por un diseño incompleto, no de una culpa confirmada del usuario. El generador no distingue mercadería inventariable de servicios para elegir automáticamente Inventario frente a Gasto: agrupa por esa cuenta.

RegistrarFacturaCompraManual conserva costo unitario y detalle histórico de factura del proveedor; protege idempotencia por orden/número y valida estados, recepción, período, actor y empresa. El asiento Compra se genera en borrador; reconocer definitivamente requiere contabilizarlo. Recepcionar por sí solo no genera COM-1. La factura y la recepción son procesos distintos: sólo la recepción cambia unidades; facturar no debe repetirse para ajustar inventario. El viejo FacturarOrdenCompra.sql sólo cambia estado y no es el SP que llama actualmente CompraDA; no confundirlo con el circuito utilizado.

### Alta — ausencia de costo histórico de salida y de su asiento

FacturarOrdenDeVenta.sql y ConfirmarFactura.sql no producen cargo Costo de Ventas/abono Inventario ni llaman un generador de costo. DETALLE_VENTA/DETALLE_FACTURA conservan precio de venta, cantidad, descuentos, impuestos y subtotal, pero no costo unitario histórico de adquisición ni bodega/lote de salida. No encontré un trigger que complete automáticamente este recorrido. Las configuraciones existentes no incluyen un circuito de costo de ventas que se resuelva sólo agregando una fila en Azure.

MOVIMIENTO_INVENTARIO sí conserva costo_unitario cuando se registra recepción/entrega/ajuste por el circuito de Inventario. Debe verificarse si existe una entrega histórica vinculada y válida para esta venta. Sin ella, el costo actual de PRODUCTO/EXISTENCIA no confirma el costo de salida de FAC-000001. El costo de la factura de proveedor tampoco prueba qué unidades se vendieron de existencias iniciales o de recepciones anteriores.

### Alta — apertura operativa sin apertura contable/traza de cantidad inicial

RegistrarProducto acepta Cantidad inicial en Web, la transmite por DA y crea EXISTENCIA. No registra una apertura en MOVIMIENTO_INVENTARIO ni en ASIENTO_CONTABLE y no conserva un campo inmutable de cantidad inicial en EXISTENCIA. No se encontró mecanismo contable específico de apertura/conciliación de inventarios. Un saldo inicial podría estar documentado externamente o en BITACORA; el script intenta recuperar sólo los campos de cantidad/costo si fueron auditados.

Es compatible, pero NO demostrado, que los saldos provengan de 20 teclados iniciales +5 recibidos −2 al aceptar la orden =23, y 30 mouse iniciales −3=27. También podrían intervenir ajustes, otras órdenes o cambios directos. No convertir esa igualdad en historia confirmada ni crear automáticamente una contrapartida por 561000.

### Alta — valoración llamada promedio sin promedio ponderado implementado

RegistrarIngresoProducto/ConfirmarIngresoProducto leen PRODUCTO.costo_promedio. Si no existe EXISTENCIA, lo usan para iniciar su costo; si existe, conservan el costo de la existencia y aumentan cantidad sin recalcularlo a partir del costo negociado de la orden/factura. El movimiento usa ese costo. No se implementa una fórmula ponderada por unidades/costos anteriores y recibidos. Si ambos precios coinciden (15000), el caso no revela el defecto; una compra a otro precio sí puede hacerlo.

EditarProducto cambia el costo del catálogo, no revalúa automáticamente todas las existencias. Pueden coexistir costos distintos entre catálogo y bodegas. El método actual es costo de referencia informado/conservado, no un promedio ponderado o FIFO completo demostrable.

### Media — Costo de Ventas clasificado como Gasto

ObtenerEstadoResultados clasifica por tipo_cuenta: COSTO% → Costos; GASTO% → Gastos. No utiliza el nombre ni el prefijo 5.01. La cuenta informada es Gasto, por lo que el reporte responde a sus datos. MonedaContable y los mantenimientos admiten Activo/Pasivo/Patrimonio/Ingreso/Gasto, sin soporte completo del tipo Costo. Es una limitación entre catálogo/validación y rama de reporte, no sólo un texto visual. Las hijas heredan tipo y naturaleza.

Una clasificación explícita de presentación Costo/Gasto sobre cuentas de resultado o un tipo Costo de extremo a extremo son alternativas que requieren diseño. Reclasificar solamente la presentación trasladaría 75000 de Gastos a Costos, pero conservaría utilidad 20000 y no crearía inventario ni costo de salida. No deducirlo de nombres/códigos.

### Media/alta — cancelaciones, devoluciones y reversiones no coordinadas

CancelarCotizacion sólo admite cotización/enviada; no ejecuta salida/reversa de orden. RetrocederCotizacionAEnviada modifica disponibilidad sin movimiento. InactivarFactura cambia estado de factura/asiento según reglas, pero no repone existencias ni revierte un costo de salida; eso es un circuito incompleto, no una orden para que el reporte simule una devolución.

Recepciones de compras vinculadas tienen clave_operacion/índice único, control de cantidades y TR_RecepcionCompraInmutable que impide editar/eliminar; AnularCompra bloquea recepciones vinculadas. No hay devolución coordinada completa demostrada para revertir inventario, IVA, obligación y asiento. Los procedimientos contables actuales de corrección/reemplazo preservan operaciones comerciales; no deben utilizarse como sustituto de devolución física.

Las transacciones locales de recepción, facturación y cobro protegen cada operación, pero no constituyen una transacción integral de entrega/costo de ventas. La ausencia de costo evita duplicar ese evento sólo porque no existe; no demuestra idempotencia de una futura implementación.

## Ad-Hoc y ausencia de salidas: cómo distinguir hipótesis

VW_AdHoc_MovimientosInventario selecciona MOVIMIENTO_INVENTARIO, une PRODUCTO y BODEGA de la misma empresa y hace LEFT JOIN a usuario/estado. No filtra por tipo, signo o estado; una entrega válida debería aparecer. No se debe atribuir al formato ni al nuevo constructor la falta de un movimiento que nunca se generó.

La vista sí puede excluir movimientos con producto/bodega incompatibles, ausentes u otra empresa. El script compara registros brutos, ámbito de bodega y conteo visible; presenta INGRESO_PRODUCTO/INVENTARIO_FISICO y posibles cruces por documento_origen. Ese campo es texto, compartido entre clases de documento y sin FK: sólo cruzar junto a tipo, producto y bodega y etiquetarlo como vínculo convencional. No usar una coincidencia de '1' como prueba de vínculo con factura.

## Script de Azure y lectura de resultados

Archivo: scripts/Diagnostico-Inventario-Contabilidad-Azure.sql. Un solo lote; no SQLCMD. Sólo variables locales, SELECT y guardas IF/THROW. Sin EXEC, DDL, DML, NOLOCK ni cambios de sesión/configuración. No se ejecutó contra ninguna base. Valida Azure/server/base y resuelve una empresa única mediante factura y orden; si no puede, se detiene para evitar mezclar empresas. Puede completarse @empresa manualmente sólo después de verificar su contexto.

29 secciones: contexto, productos/cuentas, existencias, movimientos brutos y comparación Ad-Hoc, recepciones/entregas, ajustes, residuo cuantitativo no equivalente a apertura, compra/factura proveedor, venta/factura/cotización, detalles, entregas, bodegas candidatas, configuración, asientos y reversiones, cuentas/saldos por moneda, comparación nominal con advertencias, auditoría limitada, metadatos, definiciones instaladas, estructuras de reserva/apertura y cobros. Exportar definiciones desde SSMS si el grid trunca texto. VIEW DEFINITION puede ser necesario; NULL no demuestra objeto inexistente. No usar las definiciones devueltas como script de ejecución.

No presupone claves nuevas AdHocId1/Id2 de la fase local aún no desplegada. La comparación de inventario nominal con cuenta 1.04 no incluye cuentas de activo bajo otros códigos y no autoriza ajuste. No suma monedas diferentes ni convierte costos actuales en históricos. Los resultsets no son una instantánea conjunta: ejecutar en una ventana sin operaciones concurrentes para conciliación. Si faltan objetos/columnas frente al proyecto, detener interpretación y contrastar las definiciones antes de adaptar consultas.

## Propuesta por etapas — sin implementación

1. Evidencia: ejecutar diagnóstico manual, obtener definiciones y trazabilidad de apertura, aceptación, recepciones, entregas, compras/cuentas y fechas; separar registros nuevos e históricos. Confirmar marco contable académico y método elegido. El patrón actual no demuestra un método periódico completado.
2. Diseño físico: acordar físico/disponible/reservado y evento de salida. Reserva explícita por orden/producto/bodega, liberación y entrega únicas; una sola rebaja física con documento y costo histórico. Revisar concurrencia/rowversion y elección de bodega. No agregar una nueva rebaja sobre el recorrido antiguo sin desactivar/coordenar el anterior.
3. Valoración y apertura: elegir/promedio ponderado, FIFO u otro método aprobado; conservar cantidad/costo/moneda y tipo de cambio por movimiento y salida. Aperturas documentadas con valoración y contrapartida verificadas, nunca residuo matemático convertido en capital/pasivo inventado. Definir costos nulos, servicios/no inventariables, gastos y diferencias entre bodegas.
4. Integración financiera prospectiva: separar cuentas de Inventario, Costo de Ventas y gasto de servicio/consumo, con validaciones semánticas Web/API/SQL. Definir si recepción reconoce inventario contra tránsito/recepción no facturada o si reconocimiento financiero ocurre con factura; conciliar ambos eventos para no duplicar activo/costo. Costo de venta contra inventario en el evento aprobado con mismo origen único, transacción y rollback; preservar ingreso/IVA/CxC/cobros.
5. Clasificación de reporte: clasificación explícita Costo/Gasto con herencia/naturaleza/reportes/exportaciones y compatibilidad. No parche por nombre ni UPDATE de tipo sin ampliar validaciones. Independiente de corregir costos económicos.
6. Historia: conciliación y propuesta de líneas/documentos excepcional por fecha/período, con evidencia, respaldo, autorización y auditoría. Períodos cerrados requieren política acordada; no modificar silenciosamente fechas ni regenerar operaciones. Preservar asientos originales, obligaciones y cobros; no repetir factura/recepción para reparar.
7. Regresión y despliegue separado: fixtures de compras/ventas parciales, recepciones/facturas en períodos distintos, devoluciones, IVA, costo desconocido, multimoneda, empresa/bodega ajenas, concurrencia, idempotencia, fallo/rollback y períodos cerrados; conciliación stock/movimientos/Mayor/Balance/Resultados y formatos. No mezclar esta fase con la publicación Ad-Hoc sin autorización.

## Impacto contable y límites de importes estimados

54000 (2×15000 +3×8000) y margen 41000 son sólo estimaciones con costos actuales. No se conocen el costo histórico de las unidades vendidas, la apertura contable, el método de valoración ni movimientos completos. No se propone contabilizar esos valores ni cambiar la utilidad reportada a 41000. Añadir un cargo a costo manteniendo toda la compra de 75000 en gasto podría duplicar reconocimiento. Capitalizar mercadería y reconocer salidas, si se aprueba el método y se acredita la historia, cambia activos/resultado; reclasificar Gasto a Costo por sí solo no los cambia.

Como referencia técnica, IAS 2 trata el importe en libros de inventarios vendidos como gasto del período del ingreso asociado y contempla fórmulas de costo como FIFO/promedio ponderado. Esto no determina por sí solo el marco exigido por el proyecto académico: https://www.ifrs.org/issued-standards/list-of-standards/ias-2-inventories/ (consultado 2026-12-15). No se afirma que el reporte deba alterar datos para cumplir un valor teórico.

## Evidencia pendiente de Azure

- Que las definiciones instaladas coincidan con los SP revisados, especialmente aceptar/retroceder, facturar, movimientos y generador Compra.
- Cuenta de producto/configuración al generar COM-1 y si coincide con la actual; sólo el asiento y la auditoría ayudan a reconstruirlo.
- Cantidades iniciales 20/30 u otras y su contrapartida; el campo actual no conserva necesariamente esa historia.
- Si hubo entregas, reservas externas, ajustes o cambios de bodega no reflejados en el Ad-Hoc; posibles filas excluidas por ámbito.
- Costo documentado de cada salida, si existe; los detalles de venta no lo guardan.
- Conciliación monetaria y temporal del nominal 561000 con cuentas contables completas y apertura. No atribuir de antemano esa diferencia a un único asiento faltante.

Diagnóstico a la espera de aprobación. No se ejecutaron pruebas con escrituras ni se levantó LocalDB en esta etapa. No se requiere recompilar aplicaciones por crear sólo estos dos entregables; no hay correcciones implementadas ni artefactos de despliegue.


## Validación de los entregables (sin ejecutar SQL)

Se revisó también la hoja Inventario de G1_SC603_K_Requerimientos (5).xlsx: contempla catálogo, inventario físico, ingresos y política de facturación por cantidad ordenada/entregada; no encontré allí una definición explícita de FIFO, promedio ponderado o un circuito completo de reserva/costo vendido. El diagnóstico de modelo se fundamenta en el comportamiento de los procedimientos, no en asumir una política contable implícita por el nombre de un campo.

ScriptDom Sql160 aceptó el script sin errores: tres declaraciones de variables, cinco guardas IF y 33 SELECT (incluye asignaciones locales), sin DML/DDL/EXEC. Esto valida sintaxis, no certifica que las definiciones instaladas de Azure coincidan; no se abrió conexión SQL. Se verificaron por SHA256 los 51 archivos pendientes preexistentes: todos permanecen idénticos. `git diff --check` satisfactorio. No se ejecutaron pruebas de aplicación ni compilaciones por ser únicamente diagnóstico y dos entregables nuevos. El código de reportes/Ad-Hoc no fue modificado.

SHA256 del script de lectura: A91E1DB24E374C2B1C47696EB5C0DADC90DB5477D07C0ADFC330D37A82264BCC.


## Evidencia adicional confirmada por el usuario en Azure — 2026-12-15

Fuente: resultados comunicados por el usuario; Codex no consultó Azure. Empresa 1, factura 1, venta 1, cotización 1, compra 2, moneda base actual CRC.

| Evidencia confirmada | Interpretación y límite |
|---|---|
| PROD-001: disponible23/reservado0, costo actual15000, valor345000; PROD-002: 27/0, costo8000, valor216000 | Ambos bienes inventariables; no acredita apertura ni costo histórico |
| Ambos cantidad entregada; dos bodegas activas | TOP1 no identifica una bodega autorizada ni histórica |
| Sólo recepción de5 teclados/75000; mouse sin movimientos; bruto coincide con Ad-Hoc | En el alcance consultado no hay salidas excluidas por la vista; no demuestra que físicamente no se entregó |
| Sin documentos de entrega asociados ni ajustes físicos observados | Falta soporte observado del evento exigido por la política |
| Residuos18/27 | No son existencias iniciales confirmadas |
| OC-0000000002: cinco solicitados/recibidos, proveedor FAC-001, 75000+9750=84750, pendiente84750; COM-1 | Documenta compra/obligación, no promedio ponderado ni imputación correcta a activo |
| VEN-COT-20261208-2329 Emitida; FAC-000001 Pagada; cotización/venta/factura con2 teclados+3 mouse; 95000+12350=107350, pendiente0 | Pago y estado no sustituyen entrega; ciclos de venta/factura distintos |
| 1.04 Inventarios Activo/Deudora saldo0; 5.01 Costo de Ventas Gasto/Deudora saldo75000 | Confirma brecha de reconocimiento, no sólo de presentación |
| Configuración actual de gasto de compra apunta a Costo de Ventas | No prueba por sí sola la configuración histórica al generar COM-1 |
| Nominal operativo561000 y diferencia nominal561000 | No autoriza apertura ni contrapartida Capital |
| TRF-00250000 y TRF-00357350 asociados a la CxC | Conservar cobros válidos; no repetirlos |

### Omisión de la política cantidad entregada

En CotizacionFlujo.Facturar, FacturarOrdenDeVenta.sql y ConfirmarFactura.sql no se encontró validación de politica_facturacion, vínculo a INGRESO_PRODUCTO ni cálculo de cantidad entregada/facturada por línea. Flujo exige Orden de Venta y copia importes completos de la cotización; el SP copia todas las líneas a DETALLE_VENTA/DETALLE_FACTURA y marca la cotización Facturado. Sus validaciones de empresa/actor/período/cuentas no sustituyen la entrega. La política se guarda en catálogo, pero no se aplica en esta ruta ni se ofrece facturación parcial por línea.

La evidencia remota es consistente con esa omisión; las capturas no certifican todas las definiciones instaladas ni la secuencia exacta de solicitudes históricas. No se invalida automáticamente la factura pagada. No se ha probado apertura20/30, bodega histórica ni costo de salida; no crear una entrega normal que vuelva a descontar unidades potencialmente rebajadas al aceptar. Diseño independiente: INVENTARIO-PERPETUO-PROPUESTA.md, pendiente de aprobación y sin implementación.
