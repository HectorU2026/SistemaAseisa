# Diagnóstico de Costo de Ventas — 2026-12-14

## Alcance y conclusión

Análisis de código y documentación, sin consultas a Azure ni cambios contables. El usuario confirmó que 5.01 Costo de Ventas tiene CRC 75.000 y aparece en Gastos, con Costos cero. Hay dos asuntos distintos: clasificación del Estado de Resultados y ausencia de un circuito completo de costo de mercadería vendida. La conciliación matemática validada en Azure no demuestra por sí sola que la valoración de existencias o el momento del reconocimiento del costo sean correctos.

## Evidencia del código

| Componente | Evidencia y consecuencia |
|---|---|
| ObtenerEstadoResultados.sql:21–34,119–120 | Clasifica exclusivamente por tipo_cuenta: INGRESO%→Ingresos, COSTO%→Costos, GASTO%→Gastos. No usa nombre ni código 5.01. Una cuenta denominada Costo de Ventas de tipo Gasto aparece en Gastos. |
| AgregarCuentaContableRaiz.sql:24 y Formulario_CuentaContable.cshtml.cs:79 | El mantenimiento sólo admite Activo, Pasivo, Patrimonio, Ingreso y Gasto. Las hijas heredan el tipo de la principal. No hay una clasificación de costo habilitada de extremo a extremo. CUENTA_CONTABLE.tipo_cuenta es VARCHAR, pero esa posibilidad física no equivale a soporte funcional. |
| MonedaContable.cs:5 y CuentaContableFlujo.cs:24 | La regla de naturaleza contempla los cinco tipos; Costo no tiene naturaleza admitida. Cambiar sólo la etiqueta o un registro SQL eludiría validaciones y crearía incompatibilidades. |
| ObtenerBalanceGeneralTotales.sql:72–86 | La utilidad integrada en Patrimonio considera exclusivamente Ingreso y Gasto. Introducir Costo sin revisar este cálculo podría excluirlo y romper la consistencia con Resultados. |
| GenerarAsientoOperacion.sql:15–20 | Para Compra, debita COALESCE(PRODUCTO.id_cuenta_gasto, CUENTA_GASTO_COMPRAS) por adquisición neta; IVA de compra separado si está configurado y crédito a CxP. No distingue bien inventariable de consumo/servicio para elegir activo de inventarios. |
| RegistrarFacturaCompraManual.sql:40–53 | Tras recepción completa y facturación a crédito crea CxP y llama al generador en su transacción; conserva factura y detalles con costo_unitario negociado. No genera una segunda valoración de inventario. |
| PRODUCTO.sql:9,21–22 | Tiene costo_promedio e id_cuenta_ingreso/id_cuenta_gasto; no una cuenta específica de Inventarios ni una clasificación funcional separada de Costo de Ventas. |
| RegistrarProducto.sql:63–74 | Verifica pertenencia empresarial de la cuenta de gasto; el nombre del campo no garantiza una clasificación de resultados. Apuntar esa referencia a otra cuenta sin un diseño de circuito no resuelve todos sus usos. |
| FacturarOrdenDeVenta.sql:197–221 | Genera débito a CxC, créditos a ingreso del producto/defecto e IVA. No genera el par Costo de Ventas contra Inventarios ni toma un costo histórico de salida. |
| ConfirmarFactura.sql | Controla reconocimiento de factura/CxC y estado del asiento; no contiene el reconocimiento adicional del costo de mercancía. |
| ConfirmarIngresoProducto.sql:181–301 y RegistrarIngresoProducto.sql | Inventario procesa recepción/entrega, cantidades y movimiento con costo_unitario. La confirmación de entrega resta existencia y registra el costo de EXISTENCIA; no llama al generador de un asiento de costo. La recepción toma costo de PRODUCTO para existencia nueva; al sumar a una existencia existente no calcula aquí un promedio ponderado a partir de la factura de compra. |
| IngresoProductoFlujo.ConfirmarIngresoProducto | Delega al DA/procedimiento de movimiento; no añade un asiento de costo de ventas. No se encontró trigger que complete ese reconocimiento. |

## Interpretación del caso

No se consultaron en Azure el tipo_cuenta efectivo de 5.01 ni las referencias de producto/configuración que originaron COM-1. La explicación del valor almacenado se infiere del resultado comunicado y del CASE del procedimiento local; una futura lectura autorizada puede confirmar esos IDs y atributos sin modificarlos. No se atribuye automáticamente un error de parametrización al usuario. La clasificación observada es coherente con el tipo Gasto que permite mantener el catálogo, aunque la cuenta se llame Costo de Ventas. Es una incompatibilidad entre la rama «Costos» del reporte y los tipos que el sistema admite configurar, no un error que deba resolverse deduciendo la clasificación por nombre o prefijo 5.01.

El débito de compra se comporta según la cuenta elegida para el producto/configuración. Si ésta apunta a Costo de Ventas, la compra se reconoce allí inmediatamente. Es una decisión permitida por el diseño actual, pero no sustituye un circuito de inventario permanente: para mercadería que permanece como activo, la adquisición y su costo al vender son eventos diferentes. Como referencia, IAS 2 indica reconocer como gasto el importe en libros de los inventarios vendidos en el período del ingreso relacionado. No se afirma aquí qué marco normativo exige la institución académica; debe acordarse antes de implementar. Fuente primaria: https://www.ifrs.org/issued-standards/list-of-standards/ias-2-inventories/ .

Un sistema periódico podría usar cuentas de compras y ajustes de inventario/cierre, pero ASEISA no demuestra en estos recorridos una regularización completa que permita considerar la compra directa a gasto como costo vendido correcto. No debe presentarse como implementación terminada de ese método sin evidencias de apertura, cierre y valoración.

CRC 95.000 menos CRC 75.000 produce CRC 20.000 y así concilian los reportes. Esto NO prueba que se haya vendido toda la mercadería adquirida ni que CRC 75.000 sea su costo histórico correcto. Sin inventario inicial/final, unidades entregadas, devoluciones y valoración acreditada no puede calcularse un costo correcto alternativo ni cuantificarse un ajuste de utilidad o activos. No se consultaron esos datos en Azure. No se infiere que la compra y la venta correspondan a las mismas unidades únicamente porque los importes cuadren.

## Alternativas, sin implementación

1. Clasificación de presentación explícita: mantener tipo Gasto (naturaleza deudora) y añadir una clasificación de resultado Costo/Gasto, heredable y validada, acordada con los requerimientos. Resultados utiliza esa clasificación; Balance General sigue descontando ambos como gasto total. Es preferible a reconocer nombres o códigos. Requiere decisión y eventual cambio estructural aprobado; no se ejecuta ahora.
2. Nuevo tipo Costo de extremo a extremo: ampliar Web, contratos, validaciones Flujo/SQL, herencia, naturaleza, reportes financieros, exportaciones y compatibilidad histórica. Tiene mayor impacto, en particular en el cálculo de Patrimonio. No basta un UPDATE de tipo_cuenta ni cambiar un CASE.
3. Contabilización de inventario permanente: separar cuenta de activo de inventario, costo de ventas y gastos de consumo/servicio; identificar explícitamente bienes inventariables. La adquisición reconoce el activo y la obligación/impuesto; la venta/entrega definida como evento contable reconoce costo contra inventario con costo histórico de salida. Definir política de promedio ponderado/FIFO u otra admitida, tratamiento de devoluciones, cantidades parciales y diferencia entre recepción y factura. Los datos actuales de costo_promedio no prueban que esa política ya esté implementada correctamente.
4. Método periódico explícito: alternativa sólo si se aprueba funcionalmente y se implementan apertura/cierre, valoración y ajustes trazables. No es un parche para reclasificar la cuenta existente.

Recomendación: primero acordar método de inventario, evento del costo (factura/entrega con vínculo verificable), valoración y clasificación de resultados. Después diseñar una fase independiente de clasificación y otra de integración de inventario-costo, con aprobación previa de cambios estructurales y de trabajo de otros compañeros. No cambiar ahora la parametrización de la empresa ni los asientos existentes.

## Impacto de una corrección futura

- Compras: distinguir mercadería, gastos y servicios; preservar recepción/factura/CxP y transacciones. Evitar reconocer dos veces el costo entre recepción y factura.
- Inventario: reconciliar cantidades y valoración por bodega/producto, costo histórico por salida, devoluciones y cierres; no usar precio de venta ni costo actual para reescribir historia.
- Ventas/Facturación: vincular la operación y sus entregas sin inventar asociaciones históricas; evitar duplicados ante reintentos, confirmar el momento del reconocimiento, mantener ingresos/IVA/CxC y atribución del vendedor.
- Contabilidad: conservar actor/empresa, períodos, rowversion, unicidad/idempotencia, auditoría, correcciones/reversiones y reemplazos. Guardar el par de costo como evento trazable, sin tocar cobros ni obligaciones legítimas.
- Reportes: conciliar Inventario–Mayor–Balance–Resultados; la reclasificación Costo/Gasto por sí sola puede conservar utilidad, mientras que capitalizar existencias y reconocer sólo las unidades vendidas puede cambiarla. Separar ambos efectos y monedas.
- Historia: una reparación requiere evidencia y autorización independiente, simulación, respaldo y propuesta de líneas. No borrar ni editar directamente COM-1/AST-FAC-1 ni repetir compras, facturas, recepciones o pagos.

## Pruebas propuestas

Mercadería no vendida permanece como activo; venta parcial reconoce únicamente costo de lo entregado; costo de varias compras/precios; recepción/factura en períodos diferentes; IVA recuperable/no recuperable; servicios/consumos; devoluciones y cancelaciones; bodega/empresa distinta; monedas incompatibles; costo desconocido bloqueado sin inventarlo; idempotencia, concurrencia y rollback; períodos cerrados; reconciliación con los siete reportes y Excel/PDF. Los importes históricos de la presentación no deben convertirse en valores forzados de esas pruebas nuevas.

Pendiente de aprobación funcional. No se implementó ningún cambio de Costo de Ventas, de reglas contables o de base de datos.
