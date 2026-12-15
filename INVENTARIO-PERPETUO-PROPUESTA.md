# Inventario perpetuo y promedio ponderado móvil — propuesta

2026-12-15. Pendiente de aprobación definitiva. Sólo diseño/diagnóstico; no es migración ni desarrollo autorizado. Complementa INVENTARIO-CONTABILIDAD-DIAGNOSTICO.md. Conserva las correcciones financieras y Ad-Hoc.

## 1. Decisiones recomendadas

- Valoración por empresa/producto/bodega en moneda base; traslados llevan costo de origen y ponderan destino.
- Aceptar orden reserva; entregar con transferencia de control retira físicamente una sola vez.
- Recepción reconoce Inventario contra mercancía recibida pendiente de facturar (MRPF/GRNI); factura proveedor liquida MRPF, reconoce IVA/CxP y diferencias aprobadas, sin nuevo cargo completo de compra a gasto.
- Ingreso y costo se reconocen con transferencia de control documentada. Facturar/cobrar no prueba por sí solo ese evento. Entrega aceptada será evento de control por defecto sólo si se aprueba y coincide con el contrato.
- Mantener tipo Gasto y añadir clasificación explícita Costo/Gasto con herencia y vigencia. Nuevo tipo Costo es alternativa de mayor impacto.
- Apertura separada de crear producto; corte por empresa e historia conciliada aparte. No backfill automático de cantidades/costos/contrapartidas.
- Conservar borradores contables de preparación. La confirmación económica definitiva debe actualizar físico/valor y asientos reconocidos dentro de la misma transacción, con un flujo de aprobación que deberá autorizarse expresamente; no convertir todos los CON007 existentes en contabilizados.
- No stock negativo ni costo desconocido disfrazado de cero. Costo cero sólo con evidencia y aprobación de gratuidad.

Referencias técnicas, sin imponer marco legal/académico: IAS2 trata fórmulas de costo y gasto del inventario vendido; IFRS15 reconoce ingreso con satisfacción de obligación/transferencia de control, no por mera emisión de factura. Confirmar con responsable contable el marco, los contratos y el momento tributario del IVA. Fuentes oficiales consultadas: https://www.ifrs.org/issued-standards/list-of-standards/ias-2-inventories/ y https://www.ifrs.org/issued-standards/list-of-standards/ifrs-15-revenue-from-contracts-with-customers/ .

## 2. Modelo actual y alcance

EXISTENCIA tiene disponible/reservado/costo y UNIQUE(producto,bodega), sin físico explícito, fondo monetario, rowversion ni libro de reservas. Crear producto carga cantidad sin apertura, aceptar orden descuenta directamente, recepción no pondera y factura copia toda la cotización sin política entregada. Cambiar una cuenta o un CASE no convierte ese circuito parcial en perpetuo.

Las capturas confirman valores actuales, no todas las definiciones instaladas ni costos/aperturas históricos. CRC561000 no es un ajuste propuesto. Las políticas siguientes son decisiones nuevas, no requerimientos oficiales ya implementados.

## 3. Cantidades, reservas, bodegas y concurrencia

Por empresa/producto/bodega: Q=físico controlado en la ubicación, R=reservado vigente, D=disponible para nuevas reservas, V=valor en libros del Q. Invariantes:

1. Q>=0; 0<=R<=Q; D=Q-R>=0.
2. R=sumatoria de saldos de reservas activas, descontando consumos/liberaciones. No sumar cantidades originales.
3. Q=apertura aprobada+movimientos físicos firmados; V=apertura valorizada+movimientos monetarios, incluidas revaluaciones aprobadas.
4. Q=0 exige V=0 y promedio vigente NULL. Q>0 exige costo conocido para salida normal; NULL no equivale a gratuito.
5. Cantidad pedida neta de cancelaciones >= entregada neta. No reducir pedido por debajo de entrega/factura sin documento correctivo. Reserva pendiente <=cantidad aún por entregar.
6. Todo se aplica por ID de línea, no por nombre/producto como identidad comercial.

| Evento | Q | R | D | V |
|---|---:|---:|---:|---:|
| Reservar r | igual | +r | -r | igual |
| Liberar r | igual | -r | +r | igual |
| Entregar q reservadas | -q | -q | igual | -costo aplicado |
| Recibir q | +q | igual | +q | +costo reconocido |
| Devolución cliente q válida | +q | igual por defecto | +q | +costo histórico reintegrado |

Devolver no recrea reserva automáticamente. Ajustar físico por debajo de R exige resolver/reubicar reservas antes; no truncar R silenciosamente. Una salida excepcional sin reserva necesita autorización y D suficiente, no omite el pedido.

Bodega explícita por línea validada en Web/API/SQL; dos bodegas requieren dos asignaciones. No TOP1 ni cambio de id_bodega de un saldo para simular traslado. Una política de asignación automática futura deberá ser explícita y reproducible; no habilitarla por defecto.

Cada comando bloquea documento y saldos en orden canónico (empresa,producto,bodega). Transacción, UPDLOCK/HOLDLOCK, actualización condicional y verificación de filas; serializar también la clave única cuando aún no exista saldo. Rowversion protege edición, pero no sustituye bloqueos contra sobreventa. Cualquier falla revierte todas las líneas, reservas, movimientos, asientos y auditoría de éxito.

Clave_operacion única por empresa/tipo, firma de payload y resultado persistido: misma clave/contenido devuelve resultado sin repetir efecto; misma clave/otro contenido rechaza. Estado se revalida dentro de la transacción. Reintento conserva clave; no reintentos automáticos indiscriminados de escrituras. Liberación por vencimiento sólo con política aprobada y evento; no inventar un proceso de expiración que quite reservas de entregas en curso.

## 4. Esquema propuesto y compatibilidad

Nombres orientativos, no SQL implementado:

| Componente | Cambio |
|---|---|
| Configuración empresa | Legacy/Preparación/Perpetuo, corte, método, moneda base congelada por versión |
| EXISTENCIA | cantidad_fisica, valor_base, rowversion y ámbito empresarial; disponible derivado Q-R al activar modelo nuevo |
| PRODUCTO.costo_promedio | Referencia manual/comercial o resumen informativo; nunca autoridad para una salida |
| Libro de movimientos | Eventos/líneas inmutables: empresa/producto/bodega, origen/línea, cantidad/valor firmados, costo aplicado, saldo antes/después, secuencia, moneda/tasa, fecha económica/contable y reversión |
| RESERVA_INVENTARIO/eventos | Línea de pedido/bodega, cantidad creada/consumida/liberada/saldo, estados, rowversion y trazabilidad |
| ENTREGA/DETALLE_ENTREGA | Pedido/reserva/bodega, cantidad, evidencia y fecha de control, costo histórico, confirmación única |
| Aplicaciones facturadas | Factura-línea ↔ entrega-línea/cantidad; historial de borradores, créditos/anulaciones sin borrar aplicaciones |
| Apertura/ajustes | Evidencia, cantidad, valor, fecha, contrapartida justificada, preparador/aprobador y versión |
| Diferencias de valoración | Precio, costos atribuibles y cambio, aplicación a stock remanente/costo consumido, sin reescribir salidas |
| Contabilidad | Orígenes/unicidades de recepción, costo/ingreso por control, facturación-compensación, devolución y ajuste; snapshot de cuentas/diario/distribución |
| Cuentas | clasificación_resultado Costo/Gasto con herencia y vigencia |

Nuevas FK compuestas por empresa a producto/bodega/documento/línea; UQ técnicas de padres cuando sean necesarias. Validar inconsistencias existentes antes de confiar restricciones. Campos nuevos nullable para legacy, fuertes para versión nueva. No asignar empresa a filas ambiguas ni desactivar protección para publicar. No hay un backfill legítimo de Q/V sólo por conocer disponible.

Pedido: hoy VENTAS nace al facturar. Recomendación a aprobar: crear VENTAS como cabecera estable al aceptar, una por cotización para operaciones nuevas; copiar líneas y vendedor/política/precios históricos entonces. FACTURA será N:1 con esa cabecera; reportes de ventas facturadas siguen usando FACTURA reconocida. Es cambio operativo importante, no renombre. Alternativa: tabla ORDENVenta separada con puente a VENTAS; elegir una sola fuente, no ambas. Mantener filas legacy y versión de modelo.

DETALLE_VENTA ya tiene ID; agregar vínculo a la línea de cotización. DETALLE_FACTURA tiene PK(factura,producto), insuficiente para dos líneas comerciales del mismo producto: proponer ID de línea de factura y vínculo a línea de venta, conservando todas las filas y actualizando consumidores. Aplicaciones por ID, no agrupación de productos ni recreación destructiva de tabla.

FACTURA_PROVEEDOR es única por orden y CxP hoy se maneja por orden. Facturar parcialmente recepciones exige N facturas/orden, aplicaciones a recepción y obligación única por factura; conservar UQ empresa/proveedor/número. Cambiar contratos CxP y unicidad de orden coordinadamente, sin repartir saldos antiguos. Si se posterga ese soporte, bloquear el caso parcial con mensaje: MRPF por sí sola no lo implementa.

## 5. Facturación por cantidad entregada y ordenada

Causa local confirmada: CotizacionFlujo.Facturar usa importes completos de cotización; FacturarOrdenDeVenta copia todas sus líneas y no consulta política ni entregas; ConfirmarFactura tampoco la aplica. La evidencia Azure es consistente, pero las definiciones instaladas completas y la secuencia histórica aún no están acreditadas. No invalidar ni modificar automáticamente FAC-000001 pagada.

Congelar política por línea al aceptar. Cambiar catálogo no altera pedidos históricos. Para entregada: E=cantidad confirmada con control transferido, F=cantidad aplicada a facturas válidas o comprometida por borradores vigentes; cupo=E-F. Una factura nueva requiere 0<q<=cupo; SQL bloquea la misma aplicación frente a otra factura concurrente. El borrador consume cupo comercial, no ingreso/CxC definitiva. Anularlo libera cupo por evento; factura emitida se corrige con nota aprobada, sin borrar historia.

Pedido8/entrega3 permite factura3, no8; entregar otras5 habilita factura5. Importes, descuentos e IVA se calculan en servidor por cantidad aplicada, conservando condiciones de origen y redondeo global; nunca copiar el subtotal completo a cada parcial. La orden se cierra según cantidades/obligaciones, no con la primera factura.

Ordenada: cupo comercial por pedido neto aprobado; no prueba entrega ni habilita costo vendido. Factura anterior a control sólo genera CxC si existe derecho de cobro registrable; contrapartida neta diferida y tributo según criterio aprobado, no ingreso realizado. Sin ese derecho, usar proforma/anticipo autorizado, no fabricar CxC por emitir un número. Servicios/no inventariables requieren evidencia de prestación propia, no reserva de mercancía ficticia. Combos requieren definición de componentes/cumplimiento.

Devolución y nota crédito conservan la aplicación original; no reabrir cupo automáticamente para cobrar dos veces. Una entrega posterior de una venta legacy no puede repetir la rebaja directa histórica: se bloquea recorrido normal hasta conciliación, con regularización documental separada y evidencia, no una entrega ficticia.


## 6. Promedio ponderado móvil, costos y precisión

Fuente autorizada: fondo Q/V por empresa-producto-bodega, respaldado por el libro valorizado y conciliado con EXISTENCIA. PRODUCTO.costo_promedio no sustituye un costo faltante; separar ambos conceptos en nombres/contratos/edición.

Recepción q con costo capitalizable C en moneda base: Qnuevo=Qprevio+q; Vnuevo=Vprevio+C; promedio=Vnuevo/Qnuevo. Reservar no altera Q/V/promedio. Salida q usa el promedio previo al evento, no precio de venta ni catálogo actual: Csalida=redondeo monetario(q×Vprevio/Qprevio). Si sale todo Q, retirar exactamente Vprevio; Q/V quedan cero. Guardar costo unitario aplicado a alta precisión y costo total reconocido, ambos inmutables. Qposterior=Qprevio-q; Vposterior=Vprevio-Csalida. Una recepción posterior no revalúa automáticamente la salida histórica.

Propuesta inicial: cantidad DECIMAL(18,4), costo unitario al menos DECIMAL(18,8), importe base a precisión monetaria (CRC/USD dos decimales), tasa con precisión/fuente/fecha explícitas. Cálculos decimales de mayor precisión y CAST controlados, límites de magnitud para no exceder DECIMAL(18,2) del libro actual; no float/double. Monedas que exijan más de dos decimales deben bloquearse hasta ampliar el modelo, no redondearse silenciosamente.

V se mantiene a la precisión del libro para conciliar exactamente; costo teórico/unitario guarda mayor precisión. En varias líneas que retiran el mismo fondo, calcular costo total y distribuir centavos por regla determinista de restos/ID de línea; no dejar diferencias por redondear fragmentos aislados. Definir redondeo consistente SQL/servidor/archivos; recomendación a validar: mitad alejándose de cero. Al vaciar el fondo se liquida su valor exacto, no un residuo sin unidades.

Costo capitalizable: importe neto tras descuentos atribuibles + transporte/aranceles/costos necesarios aprobados + tributos no recuperables; IVA recuperable separado. Asignar costos de cabecera por base explícita (valor, cantidad, peso según concepto) y conservar evidencia/base/reparto; la suma coincide con el documento. No usar precio de venta para valoración.

Cada recepción conserva moneda original, importe/tasa/fecha de reconocimiento y valor base. Cambios posteriores en la obligación monetaria y diferencias de cambio son eventos separados según política contable; no toda diferencia factura/recepción aumenta el inventario. No recalcular historia con tasa o moneda actuales.

Recepción sin factura usa costo provisional documentado de la orden y aprobado. Sin costo/tasa fiables no se confirma. Factura con otro precio genera un evento diferencial aplicado, según evidencia, a stock remanente y costo de unidades ya consumidas; conserva el costo original y el ajuste vinculado. No llevar toda la diferencia al poco stock que queda ni reabrir períodos silenciosamente. Este tratamiento debe existir antes de admitir el caso, o debe bloquearse con explicación.

- Devolución cliente: máximo neto entregado no devuelto, al costo de la salida original; recalcula promedio de destino al reingresar. Si Q era cero, restaura el costo reintegrado. Daño exige evaluación/deterioro antes de disponibilidad, no entrada automática como vendible.
- Devolución proveedor: salida al valor en libros aplicable del fondo; crédito comercial ligado a factura/recepción. Diferencia entre costo retirado y crédito se trata en cuenta de variación aprobada o ajuste de valoración justificado, no retiro indiscriminado del precio original que deje V negativo.
- Ajuste negativo: costo del fondo contra merma autorizada. Positivo: costo/procedencia y contrapartida aprobados; no costo cero por ausencia de evidencia.
- Traslado interno: salida/entrada pareadas al valor de origen; ponderar destino, sin ingreso/costo de venta. Si hay distintas subcuentas, reclasificación; si existe tránsito, cuenta/bodega de tránsito y recepción separada. No tratar traslado entre empresas como interno.

Secuencia monotónica por fondo. Una operación retroactiva que altere valoración consolidada requiere proceso excepcional, no inserción libre de fecha anterior. Fecha económica y fecha contable separadas. Período cerrado bloquea el recorrido normal; una corrección se registra con autorización en período permitido conservando fecha/motivo original, sin sustituirla silenciosamente.

## 7. Compras y reconocimiento contable

Configuraciones explícitas propuestas por empresa/clase de producto:

| Uso | Semántica requerida |
|---|---|
| Inventarios | Activo, movimientos permitidos, empresa propia |
| MRPF/GRNI | Pasivo/transitoria para recepción no facturada |
| IVA recuperable / CxP | Activo tributario / Pasivo proveedor |
| Costo de Ventas | Tipo Gasto, clasificación Costo |
| Servicios/consumos | Gasto de prestación/consumo, sin mercancía ficticia |
| Merma/deterioro/variación | Cuentas explícitas aprobadas, no cuenta comodín |
| CxC/ingreso/IVA repercutido | Mantener circuito comercial y cuentas de control |
| Ingreso por facturar/diferido/reembolso | Sólo si se habilita el evento correspondiente |
| Inventario en tránsito | Sólo para traslado/propiedad en tránsito habilitados |

Validar cuenta activa/empresa/tipo/naturaleza/clasificación/movimientos, diario compatible, distribución, moneda y período antes de confirmar. Snapshot por evento para no representar una configuración actual como histórica. Inactivación posterior no borra historia y bloquea nuevos usos hasta sustitución autorizada. Web filtra y ayuda; API/SQL repiten. No trasladar todo el acoplamiento a id_cuenta_gasto.

Diario recomendado Inventario específico, con ampliación completa de catálogo/reglas, además de Compras/Ventas/Bancos. Alternativa: diarios existentes tipados compatibles por evento. Decidir antes de implementar; no reutilizar automáticamente CUENTA_CXC para inventario. Distribuciones analíticas autorizadas por evento/línea, conservadas históricamente y validadas por empresa.

| Evento | Debe | Haber | Regla |
|---|---|---|---|
| Recepción con control adquirido | Inventarios C | MRPF C | Una vez por línea recibida |
| Factura proveedor coincidente | MRPF base aplicada + IVA recuperable | CxP total | No vuelve a cargar adquisición completa a Inventario/Gasto |
| Diferencia aprobada | Stock remanente/costo consumido u otra cuenta según naturaleza | CxP/MRPF/variación según caso | Sólo diferencial vinculado, sin regenerar recepción |
| Pago proveedor | CxP | Banco | Reutiliza pago válido, no toca inventario |

En fechas diferentes MRPF permanece hasta conciliar. IVA según documento/criterio tributario aprobado, no por reserva. Factura anterior a recepción no aumenta Q: anticipo/tránsito/compra según derechos documentados, sin entrada ficticia. Servicios/gastos siguen prestación/devengo y su aprobación; no exigir recepción de mercancía para satisfacer CompraRecepcionCompleta.

Adaptar RegistrarFacturaCompraManual preservando actor/empresa, período, idempotencia, obligaciones y bitácora. Para versión nueva se retira la imputación actual de adquisición a gasto; no ejecutar simultáneamente el generador anterior y el de Inventario/MRPF. La operación legacy permanece identificada, sin recontabilización automática.

## 8. Ventas: entrega, ingreso y costo

Evento propuesto ConfirmarEntrega con evidencia de transferencia de control y fecha aprobada. Si expedir no transfiere control según contrato, usar salida logística/en tránsito y reconocer ingreso/costo al confirmar control. No toda salida de bodega es venta consumada.

- Factura simultánea con control: D CxC total / H Ventas neto e IVA repercutido según regla; D Costo de Ventas / H Inventarios por costo histórico. Ambos pares vinculados a evento/líneas; confirmar otra vez no los duplica.
- Entrega/control antes de factura: ingreso contra ingreso por facturar/activo contractual, o CxC si ya es incondicional, según contrato; costo contra Inventario en ese mismo evento. Factura posterior reclasifica puente a CxC y reconoce/regulariza IVA según evento tributario, sin repetir ingreso/costo. Si ese circuito no se aprueba, exigir entrega/factura simultáneas en primera puesta en marcha; no liberar una integración asincrónica incompleta.
- Factura cantidad ordenada antes de control: si procede registrar la CxC, contrapartida neta diferida y tributo según regla; no ingreso realizado. Entrega: D diferido / H Ventas y D Costo / H Inventarios. Cobro no libera diferido por sí solo.

Compatibilidad con CON007: preparación automática en Borrador y revisión de cuentas/distribuciones no equivalen a reconocimiento. Recomendación: aprobación contable previa y confirmación económica atómica del documento, movimiento y asientos contabilizados en período abierto. Esto requiere autorización expresa de los nuevos orígenes y el flujo de estados; no cambia todos los borradores existentes. Si se elige confirmar físico antes de contabilizar, debe mostrarse la diferencia pendiente y no prometer conciliación perpetua inmediata.

No conceder a Vendedor/Comprador una autorización contable general. Registrar preparador y aprobador; permisos específicos y/o aprobación Administrador/Contador de parámetros inmutables, revalidada al confirmar. La aprobación debe identificar qué autoriza (cantidades, método/cuentas, fecha, tolerancia de costo); si cambia una condición fuera de tolerancia se pide revisión. No confiar en rol/empresa/IDs del navegador. Respetar unión de roles y separación Superadministrador de SES008; Auxiliar en REP005 no implica gestión/exportación.

Unicidad sugerida (empresa,tipo_evento,id_documento,id_linea/secuencia), con clave idempotente de comando y payload. Separar EntregaCosto, EntregaIngreso/FacturaIngreso y CobroVenta. Extender conciliación de origen y sustitutos de borrador conservando historial. Una reversión contable aislada no puede dejar stock y libro económicamente inconsistentes: devolución/corrección coordinada por evento, sin borrar el original.

Devolución física y nota crédito son distintos eventos y pueden tener fechas diferentes. Aplicaciones concilian cantidad/valor/ingreso/impuesto/reembolso. No duplicar salida al reemitir factura ni borrar costo al anular un borrador que no entregó. Cobros válidos se mantienen; saldo a favor/reembolso explícito, no eliminación del pago.

## 9. Apertura y registros históricos

AperturaInventario por empresa/fecha con líneas producto-bodega-unidad-cantidad-costo/valor-base, moneda/tasa de origen, evidencia, justificación de contrapartida, preparador/aprobador y versiones. Separar físico, valor operativo y saldo contable previo para no duplicar un activo ya reconocido. La aprobación genera movimiento inicial y sólo el asiento diferencial justificado; si existe apertura contable acreditada, vincular/conciliar en lugar de repetirla. Crear producto sólo crea catálogo/saldo cero, no aporte contable.

1. Corte/ventana por empresa, respaldo y definiciones/libros/conteo de ambas bodegas. Identificar pedidos, reservas implícitas y entregas reales.
2. Clasificar evidencia completa reconstruible, cantidad conocida/costo incierto, evento incierto y período cerrado. No usar costo actual como histórico.
3. Proponer y aprobar Q/R/V por bodega; disponible legacy no se copia a físico porque pudo reducirse al aceptar sin entrega.
4. Marcar operaciones previas legacy/pendientes, sin nuevo ConfirmarEntrega normal que repita cantidades. Regularización histórica declara sus efectos (cero cantidad o corrección de valor autorizada, etc.) y evidencia; no fabricar entrega recibida por cliente.
5. Preservar COM-1, AST-FAC-1, BAN-1/BAN-2, factura y obligaciones. Cualquier corrección necesita líneas/documentos aprobados, no UPDATE silencioso, repetición de compras o cobros.
6. Activar modelo nuevo tras conciliar o aislar explícitamente excepciones. No declarar todo conciliado con productos sin costo fiable.

CRC561000 y residuos18/27 no identifican apertura ni contrapartida; no son un asiento automático. Cantidades20/30 siguen hipótesis. No recalcular utilidad a41000 ni reconocer costo54000 usando promedios actuales. Períodos cerrados requieren decisión contable y trazabilidad; no reabrirlos automáticamente. Contrapartida Capital no se deduce por descarte.

## 10. Costos, gastos e impacto en reportes

Recomendación: tipo Gasto conserva naturaleza Deudora y añade clasificación_resultado Costo/Gasto. Raíces de resultados la definen, hijas heredan; excepción sólo explícita/aprobada y coherente con jerarquía. Activo/Pasivo/Patrimonio/Ingreso no reciben esa clasificación. Validar Costo de Ventas como Gasto/Costo e Inventarios como Activo.

No migrar por texto, prefijo5.01 ni saldo. Presentar cuentas candidatas y vigencia para aprobación. Si se mantiene presentación histórica, almacenar versiones/clasificación por evento/período; cambiar propiedad actual no debe reexpresar silenciosamente el pasado. Cuenta y valor del asiento permanecen; nueva etiqueta no repara economía.

ObtenerEstadoResultados y Excel/PDF usan clasificación; Balance General incluye Costos+Gastos una sola vez en resultado/patrimonio. Mayor/Comprobación/Flujo conservan reconocimiento/moneda/signos validados. REP005 muestra Q/R/D y valora Q con V, no sólo disponible (mercancía reservada sigue siendo activo). REP001–003 distinguen venta facturada de ingreso reconocido: puentes/diferidos pueden producir diferencias temporales explicadas, no sumas de etapas. Ad-Hoc conserva granularidad y medidas no sumables de encabezado.

Tipo Costo nuevo es alternativa de mayor alcance: ampliar tipos, naturaleza, herencia, contratos, SQL, reportes y patrimonio. No adoptarlo sólo porque el CASE ya contempla COSTO%. Reclasificar75000 de Gastos a Costos por sí solo conserva utilidad20000; no crea inventario ni costo histórico de salida.


## 11. Plan por etapas, migración y reversión

Todas pendientes de aprobación. Desarrollar/probar en bases sintéticas; no activar parcialmente un circuito económico que dependa de una etapa no terminada. Migración aditiva, idempotente, con pre/postvalidación y transacción; no desactivar protección de pérdida de datos ni recrear tablas para simplificarla.

| Etapa | Componentes/esquema/SP/API/Web | Dependencia y aceptación | Migración, riesgo y reversión |
|---|---|---|---|
| 0 Política/corte | Decisiones, inventario de datos, roles y plan de conciliación; sin DDL | Aprobar método/bodega, control, IVA, puentes, estados, legado | No cambia datos; riesgo: decidir con historia incompleta |
| 1 Base/apertura | Q/V/versión, libro, configuraciones y apertura; SP propuestos Guardar/ConfirmarApertura, ValidarConfiguracionInventario; Web revisión/aprobación | Invariantes y aislamiento, apertura aprobada y sin unidades desde catálogo | Nuevos campos nullable legacy y UQ/FK verificadas. Revertir activación antes de operaciones; después conservar movimientos y compensar, no borrar apertura |
| 2 Reservas/pedido | Reservas/eventos, línea estable/rowversion; sustituir Avanzar/Retroceder por Reservar/Liberar; bodega por línea y contratos | Etapa1+corte; no cambia Q/V, no sobreventa, liberación exacta | Versión por empresa; SP antiguos rechazan/delegan al nuevo núcleo, nunca ambos efectos. No volver a descuento legacy sobre documentos convertidos |
| 3 Recepción/valoración | Costo móvil/movimientos y traslado/ajuste; adaptar Registrar/ConfirmarIngresoProducto; diarios MRPF/Inventario | Etapas1–2 y aprobación contable; precios distintos ponderan y el asiento concilia | Sólo prueba en sombra sin efecto económico fuera de producción. No activar sin cuentas. Reversión por documento compensatorio; no editar recepción confirmada |
| 4 Factura proveedor | Aplicación a recepciones, CxP por factura, adecuar unicidad/contratos; RegistrarFacturaCompraManual y consultas CxP | Etapa3; IVA/CxP/MRPF concilian, sin doble adquisición, parciales/variación controlados | Preservar obligaciones anteriores. No repartir saldos existentes sin evidencia. Ante reversión, bloquear nuevos eventos y compensar los ya ejecutados |
| 5 Entrega/costo/ingreso | Documento/aplicaciones, nuevos orígenes contables y aprobaciones; ConfirmarEntrega/generadores coordinados | Etapas1–3 y decisión de ingreso; Q/R/V, costo e ingreso/puente atómicos | Puede probarse antes de etapa6, pero no habilitar asincronía sin facturación/puente listos. No ejecutar entrega antigua y nueva; reversión física/contable coordinada |
| 6 Facturación parcial | ID línea factura, aplicaciones/cupos; FacturarOrdenDeVenta/ConfirmarFactura/Inactivar, contratos/páginas | Etapa5; entregada sólo factura lo entregado y disponible; ordenada sólo con diferido/tributo aprobados | Migración PK/consumidores conserva todas las filas. Revisar con equipo Ventas. No volver paquetes antiguos sin compatibilidad de esquema/operaciones |
| 7 Devoluciones | Documentos, nota crédito/reembolso y aplicaciones/costo/variación; API/Web autorizadas | Etapas3–6; no devolución excesiva, costos de origen y saldos explicables | Compensatorios vinculados; no reversión contable aislada ni borrado de pagos válidos |
| 8 Reportes/clasificación | Clasificación versionada y reportes/contratos/Excel/PDF/REP005/Ad-Hoc | Libro=V; Q/R/D visibles; resultado sin doble inclusión; puentes conciliables | Reversión de presentación separada de saldos; no alterar reconocimiento legacy ni deducir clasificación por texto |
| 9 Conciliación/activación | Herramientas históricas separadas, aprobaciones y scripts específicos posteriores | Evidencias firmadas, todos los casos críticos aprobados y respaldo recuperable | Mantenimiento y modo lectura ante incidente. Código anterior no revierte economía ni habilita rutas legacy automáticamente |

Objetos/capas existentes a revisar al desarrollar: ProductoController/Flujo/DA y Registrar/EditarProducto; IngresoProductoController/Flujo/DA y Registrar/ConfirmarIngresoProducto; InventarioFisico; CotizacionController/Flujo/DA y Ventas PageModels/contratos; FacturaController/Flujo/DA y FacturarOrdenDeVenta/ConfirmarFactura/InactivarFactura; CompraController/Flujo/DA y RegistrarFacturaCompraManual; GenerarAsientoOperacion/GuardarAsientoContable/ValidarConciliacionAsiento/CambiarEstadoAsientoContable; configuración/PermisosSistema; CxP/CxC/Bancos sólo para compatibilidad de claves/saldos, no para repetir cobros; todos los reportes/exportaciones involucrados. Registrar objetos nuevos en BD.sqlproj y semillas por nombre, sin IDs fijos. Nombres nuevos de SP/tablas de este documento son propuestas, no componentes ya existentes.

Primera activación recomendada: entrega/factura simultáneas para bienes, después de concluir etapas1–6 y los reportes/conciliación de etapa8; bloquear explícitamente variantes no implementadas. Entrega asincrónica, anticipos, devoluciones y diferencias tardías sólo se habilitan cuando todo su circuito está probado. No liberar una fase que retire mercancía sin poder reconocer/conciliar su evento financiero.

Cada migración necesita respaldo recuperable, informe de incompatibilidades y plan de reversión probado en copia. Cambios estructurales de PK/contratos requieren comparar esquema y preservar registros. Mientras convivan versiones, model_version se decide desde empresa/contexto en SQL, no por un parámetro manipulable del navegador. Endpoints antiguos no pueden seguir escribiendo sobre empresas activadas en nuevo modelo.

## 12. Pruebas y criterios de aceptación

| Área | Escenarios mínimos | Resultado esperado |
|---|---|---|
| Apertura | Evidencia válida/ausente, actor ajeno, contrapartida no justificada, apertura contable ya existente | Sin duplicar activo ni inventar Capital; rechazo antes de efectos si falta soporte |
| Promedio | Apertura y recepciones a100 y140, descuentos/costos atribuibles, tasa histórica, IVA recuperable/no recuperable | Q/V/costo exactos y asiento coherente; cuenta de IVA separada cuando procede |
| Bodegas | Dos promedios, reserva explícita, traslado/tránsito, bodega de otra empresa | No TOP1; valor de origen conservado, promedio destino correcto; aislamiento |
| Reserva | Q20/reserva8, cancelación parcial/total, dos usuarios reservan15 a la vez | Q20/R8/D12; no doble reserva ni sobreventa; libera sólo saldo no consumido |
| Entrega | Parciales3+5, solicitud repetida, misma clave con payload distinto | Retira8 una vez; histórico inmutable y rechazo de clave conflictiva |
| Facturación | Entregada sin documento, intento8 contra entrega3, dos facturas concurrentes/borradores, ordenada antes de control | Factura sólo cupo; no duplica aplicaciones, ingreso ni costo anticipado |
| Líneas | Mismo producto en dos líneas con condiciones distintas, varios documentos por pedido | IDs conservados; no agrupar con DISTINCT ni perder líneas |
| Valoración extrema | Costo NULL/0 autorizado, Q0, salida completa, fracciones y redondeo | Sin inventar cero; salida total deja V0; suma de líneas=asiento |
| Devolución | Cliente tras nueva compra a otro precio, mercancía dañada, proveedor con crédito distinto del promedio | Usa costo original cliente; ajustes/variaciones aprobados; no más de lo neto entregado/recibido |
| Configuración | Cuenta/diario/distribución inactivos, empresa ajena, configuración cambiada tras aprobación | Revalida y bloquea operación completa; snapshot histórico preservado |
| Transacción | Falla al guardar asiento, aplicación o factura; deadlock/reintento | Rollback de todos los efectos; reintento idempotente devuelve un único resultado |
| Períodos | Cerrado, fecha anterior a último evento, corrección aprobada | Sin reabrir ni backdate silencioso; documento correctivo trazable |
| Legado | FAC-000001 ya pagada, rebaja directa potencial, COM/BAN existentes | No nueva salida automática, no costo54000 ni apertura561000 inventados |
| Seguridad | Antiforgery, URL directa, multirrol, revocación, empresa/bodega/línea/rol manipulados | SES008 en Web/API/SQL; payload sin costos donde no corresponda; no ampliar exportación Auxiliar |
| Regresión | REP001–005, Mayor/Balance/Resultados/Comprobación/Flujo, CxC/CxP, MonedaEmpresa, fechas, PDF vacío y Ad-Hoc | Conserva correcciones; diferencias nuevas explicadas por eventos reales, no parches de reportes |
| Infraestructura | SQL Server sintético con autenticación SQL y Persist Security Info=false, más LocalDB y carga F1 | Pruebas reales de conexión/concurrencia; integrada no acredita autenticación SQL |

Además: cambio de política del producto no altera pedido ya aceptado; un borrador anulado libera cupo sin borrar aplicación; ajuste físico menor que R exige resolver reservas; no perder valor al trasladar ni duplicar asiento al reemitir factura. Pruebas de diferencias de precio con existencias parcialmente consumidas y períodos cerrados antes de habilitar ese caso.

## 13. Escenario sintético completo y resultados financieros

No representa Azure ni una reparación. Empresa ficticia CRC, período abierto, bodega A, producto P inventariable, promedio móvil. IVA13% íntegramente recuperable en compra y repercutido al facturar como supuesto del fixture, sin otros costos. Contrato transfiere control al confirmar entrega; entrega/factura parcial se confirman juntas. El Capital de este ejemplo se justifica por un aporte ficticio documentado, no se sugiere como contrapartida real de ASEISA.

Apertura: diez unidades a100 (=1000) y Banco9000, contra aporte10000. Recepción posterior: diez unidades a140 (=1400); factura proveedor con IVA182 y total1582.

| Paso | Q | R | D | V | Promedio | Asiento/evento |
|---|---:|---:|---:|---:|---:|---|
| Apertura aprobada | 10 | 0 | 10 | 1000 | 100 | D Inventario1000+Banco9000 / H Capital10000 |
| Recepción10 a140 | 20 | 0 | 20 | 2400 | 120 | D Inventario1400 / H MRPF1400 |
| Factura proveedor | 20 | 0 | 20 | 2400 | 120 | D MRPF1400+IVA182 / H CxP1582 |
| Reservar pedido8 | 20 | 8 | 12 | 2400 | 120 | Sin asiento |
| Entregar/facturar3 a200 | 17 | 5 | 12 | 2040 | 120 | D Costo360/H Inventario360; D CxC678/H Ventas600+IVA78 |
| Entregar/facturar5 a200 | 12 | 0 | 12 | 1440 | 120 | D Costo600/H Inventario600; D CxC1130/H Ventas1000+IVA130 |
| Cobrar500 y1308 | 12 | 0 | 12 | 1440 | 120 | Dos eventos: D Banco1808/H CxC1808 |

Resultados finales esperados:

- Ventas1600; Costo960; Gastos0; utilidad640.
- Banco10808; Inventario1440; IVA soportado182; CxC0 → Activos12430.
- CxP1582; IVA repercutido208; MRPF0 → Pasivos1790.
- Capital10000+resultado640 → Patrimonio10640. Activos=Pasivos+Patrimonio12430.
- Débitos y créditos de todos los asientos descritos:17558 cada uno. Sin asiento de cierre adicional ni compensación automática del IVA activo/pasivo.
- Al entregar/facturar sólo3: ingreso600/costo360/utilidad240, Q17/R5/D12. Intentar facturar las otras5 antes de entregarlas falla sin efectos.

Devolución de dos unidades de la segunda entrega, costo histórico120 y precio200: D Inventario240/H Costo240; nota crédito D Ventas400+IVA repercutido52/H Reembolso cliente452; reembolso D Reembolso452/H Banco452. Mercancía íntegra, evidencia y aprobación del evento; no recrea reserva ni borra cobros.

Después del reembolso: Q14/R0/D14, V1680, promedio120; ventas netas1200, costo neto720, utilidad480. Banco10356+Inventario1680+IVA soportado182 → Activos12218; CxP1582+IVA repercutido156 → Pasivos1738; Patrimonio10480. Débitos/créditos acumulados18702 cada uno. Los costos se conocen desde el inicio, no se reconstruyen con catálogo actual.

Variante ordenada: con términos ficticios que hacen incondicional el derecho de cobro y el supuesto tributario indicado, factura8 antes de entrega: D CxC1808/H Diferido1600+IVA208; ingreso/costo cero. Entrega3 reclasifica600 de diferido a ingreso y reconoce costo360; diferido restante1000. Entrega5 reconoce1000/costo600. Al cierre coincide con escenario base. Sin aprobación de esos términos y criterio tributario no usar esta variante como receta legal.

Variante entrega antes de factura: en la transferencia de3 registrar ingreso600 contra cuenta puente aprobada y costo360; la factura posterior mueve puente a CxC sin repetir ingreso. No anticipar aquí un importe de IVA: definir su evento con el responsable tributario antes de convertirlo en prueba contable completa o, en primera fase, exigir simultaneidad.

## 14. Aprobación, limitaciones y separación de despliegue

Aprobar expresamente: promedio por bodega; Q/R/D; evento/evidencia de control; diarios/cuentas puente; factura proveedor parcial y CxP por factura; anticipos/IVA y parciales; diferencia de precio/cambio; aprobación de nuevos eventos/asientos frente a CON007/SES008; clasificación versionada; IDs de línea; corte/historia y activación.

No iniciar desarrollo por interpretar este documento como autorización. No hay SQL de migración ni paquetes, despliegues, commits o push. El escenario sólo se valida aritméticamente, no mediante escrituras SQL. Preparación Ad-Hoc ya pendiente permanece independiente. Volver al código anterior sin conciliar eventos nuevos no es una reversión segura.


## Validación de la propuesta

Se verificó con aritmética decimal independiente cada asiento y la igualdad del Balance para el escenario sintético y su devolución: base17558 por lado/activos12430/pasivos1790/patrimonio10640/utilidad640; devolución18702 por lado/activos12218/pasivos1738/patrimonio10480/utilidad480. Es comprobación de diseño, no prueba de software implementado. No se ejecutó SQL, ni suites funcionales, ni compilación por tratarse de dos documentos.
