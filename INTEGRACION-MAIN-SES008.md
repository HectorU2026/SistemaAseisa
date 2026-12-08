# Integración de origin/main posterior a SES-008

## Referencias y alcance

Rama JoséCruz. Estado previo: f096cc24. Merge revisado: 10f2b79. El árbol estaba limpio al comenzar. Se revisaron los 39 archivos incorporados/modificados respecto de SES-008, especialmente CxC, los nueve exportadores, Tablas Dinámicas, Ad-Hoc y la clasificación de nuevos accesos. No se revirtió el merge ni se eliminaron las funcionalidades de los compañeros. No se consultó ni modificó ninguna base de datos; la evidencia SQL es estática/SSDT, no una comparación contra la instancia instalada.

## 1. Cuentas por Cobrar

### Causa y corrección

ObtenerCuentasPorCobrar y ObtenerReporteCuentasPorCobrar ejecutaban SincronizarCuentasPorCobrar al consultar. Esa sincronización:

- insertaba obligaciones sin el circuito de confirmación y reconocimiento contable;
- sobrescribía saldo, importe original y vencimiento desde FACTURA;
- no validaba actor ni aprobación de reparación, no abría transacción y no reutilizaba la conciliación existente;
- infería vencimientos a 30 días y elegía arbitrariamente un estado alternativo si faltaba Activo.

Se retiraron ambas llamadas. El listado conserva su evento de consulta en BITACORA, ahora validando primero al actor A/C; no se añadió otro evento ni se ejecutó ese procedimiento en esta revisión. Las lecturas ya no hacen inserciones ni actualizaciones financieras. Se retiró NOLOCK del listado y se usan lecturas comprometidas en las tablas financieras de ambas consultas. No se cambia la configuración de aislamiento de SQL Server ni se afirma tener una instantánea histórica o serializable de toda la base.

Ambas consultas detectan duplicidad de cuentas/facturas por venta y rechazan con error controlado 409 en lugar de multiplicar importes o deduplicar arbitrariamente. Se conservan moneda de la factura, vencimiento, días de atraso y aislamiento venta→cliente→factura→empresa.

### Estados y catálogo

CUENTA_POR_COBRAR.id_estado sigue referenciando dbo.ESTADO. Ningún escritor del circuito usa id_estado_cxc. ESTADO_CUENTA_POR_COBRAR sólo se utilizaba como diccionario de etiquetas de una expresión calculada; no tenía inicialización y su ausencia de filas devolvía Activo en vez de Pendiente/Vencida/Pagada Parcial.

Se conservó la tabla incorporada desde main para no descartar el objeto de los compañeros, pero se desacopló de la consulta. Las etiquetas se calculan con saldo y vencimiento: Vencida tiene precedencia sobre Pagada Parcial; EstadoMorosidad conserva Al día/Atrasado. No se requieren semillas en ese catálogo ni nuevos estados generales para que funcionen las lecturas. No se escriben estados como efecto de consultar. Si posteriormente se desea un catálogo persistido de estados de CxC, requerirá definir su relación y escritores; no se conectan dos catálogos mediante IDs supuestamente equivalentes.

| Factura / obligación | Tratamiento de consulta |
|---|---|
| Emitida, CxC activa y saldo positivo | Se muestra; admite abonos parciales sin cambiar artificialmente el estado de FACTURA. |
| Pagada Parcial heredada, CxC activa y saldo positivo | Se admite por compatibilidad con main; el escritor normal de abonos conserva Emitida hasta liquidar. No se crea ese estado de FACTURA. |
| Pagada con saldo cero | No se muestra como pendiente; se conserva su registro y pagos. |
| Borrador, Inactiva, Anulada u obligación inactiva | No se presenta como cartera efectiva; no se elimina ni reajusta. |
| Inconsistencia de saldos, cliente, empresa o estado | El script de diagnóstico la identifica; no se decide automáticamente cuál saldo es correcto. |

### Facturación, cobros, concurrencia y Contabilidad

ConfirmarFactura, AsegurarCuentaPorCobrarFactura, RegistrarPagoCliente y RegistrarPagoFactura no fueron modificados y coinciden con f096cc24. Se conserva:

- confirmación, reconocimiento contable y creación de CxC dentro de la misma transacción;
- validación de una única factura/cuenta por venta, importes, crédito, vencimiento y pertenencia empresarial;
- bloqueo de factura, venta y obligación, según el orden de los escritores existentes;
- comparación del saldo de factura y CxC antes de cobrar;
- actualización de FACTURA, CUENTA_POR_COBRAR, banco y movimiento/asiento dentro de la transacción del cobro;
- claves de idempotencia y rollback de la operación completa.

No se añade un segundo generador ni se recrean asientos durante lecturas/reparaciones. La comprobación estática y las pruebas con dobles no prueban el bloqueo/concurrencia de SQL en ejecución: ese recorrido debe repetirse en una copia autorizada.

### Reparación histórica explícita

Se conserva el nombre SincronizarCuentasPorCobrar por compatibilidad de esquema, con un contrato seguro: empresa, actor, factura opcional y @aprobar=0.

- Requiere actor A/C vigente, empresa y ámbito válidos, también para la previsualización.
- Sin aprobación sólo muestra datos de diagnóstico; no escribe.
- Con aprobación exige UNA factura revisada, sin transacción externa, y reutiliza AsegurarCuentaPorCobrarFactura dentro de una transacción propia.
- No sobrescribe cuentas existentes ni vencimientos. Si la cuenta coincide, devuelve la misma; si no coincide, falla.
- Una cuenta faltante sólo se crea cuando el helper confirma crédito, factura Emitida sin abonos/ajustes, fechas válidas y un único reconocimiento contable cuadrado. Los casos históricos ambiguos quedan pendientes de reparación específica aprobada.
- La creación conserva la auditoría del helper y es idempotente. No repite facturación, pagos, inventario ni asientos.

No quedan consumidores automáticos del sincronizador en el repositorio. Los eventuales jobs/scripts externos no inspeccionados deberán adaptarse: llamar sólo con empresa ya no autoriza una reparación. No se ejecutó la previsualización ni la reparación.

### Fecha de corte

Se mantiene la lógica existente: la fecha es una **referencia para vencimiento y días de atraso sobre saldos actuales**. No filtra históricamente pagos, no reconstruye saldo a esa fecha y no representa un balance retrospectivo. Web, Excel y PDF lo indican expresamente; se conserva el nombre FechaCorte del contrato para compatibilidad. Un reporte realmente histórico requerirá otra definición funcional y datos de movimientos/ajustes suficientes.

### Monedas — ampliación autorizada durante esta revisión

El usuario autorizó separar totales por moneda. El reporte heredado sumaba monedas y el nuevo PDF usaba siempre ₡. Se corrigió así:

- SQL devuelve f.moneda junto con cada obligación; no se infiere la moneda base ni se convierte.
- ConsolidacionCuentasPorCobrar, compartida entre Abstracciones API/Web, agrupa por cliente y moneda y produce TotalesPorMoneda.
- CRC, USD y cualquier otra moneda quedan separados. Valores vacíos permanecen SIN DOCUMENTAR, sin símbolo inventado.
- Web conserva las tarjetas/estilos y presenta tres indicadores por moneda; los acordeones del mismo cliente tienen IDs únicos por bloque.
- Excel mantiene importes numéricos y las hojas Reporte, Resumen y Filtros, con moneda explícita y criterios ajustados para su lectura.
- PDF conserva el diseño institucional y muestra indicadores, subtotales y totales independientes por moneda. No hay TOTAL GENERAL monetario entre monedas.
- Los antiguos campos escalares TotalPorCobrar/TotalVencido/TotalVigente son ahora nullable: valor cuando hay una sola moneda, cero sin resultados y null con varias. Los consumidores Web/Excel/PDF afectados se adaptaron; clientes externos deberán consumir TotalesPorMoneda. Rutas y parámetros de consulta permanecen iguales. Desplegar API y Web coordinadamente.

## 2. Reportes y SES-008

Los nuevos endpoints ya pasaban por el filtro central, pero varios atributos seguían incluyendo Auxiliar y dos exportaciones Ad-Hoc devolvían ex.Message de excepciones técnicas. Se armonizaron los atributos de ReportesController con Administrador/Contador y se clasificaron explícitamente todas las exportaciones como reportes.exportar. Las excepciones técnicas se entregan al filtro central; el servicio Web conserva 401/403/404/5xx y no las presenta como errores de configuración ni como páginas exitosas.

Las páginas Ad-Hoc/Tablas Dinámicas sólo manejan como validación configuraciones inválidas conocidas, sin absorber indisponibilidad o rechazo de identidad. Se conservan los filtros globales, revalidación de JWT/cookie, unión multirrol y prohibición de ámbito empresarial para Superadministrador, incluso combinado con Administrador. Auxiliar conserva REP005 de consulta, no exportación. No se tocaron cálculos ni procedimientos de REP001–005.

### Aislamiento de Ad-Hoc y Tablas Dinámicas

Se detectaron dos problemas en el SQL reutilizado por Tablas Dinámicas:

1. Sólo se exigía columna de empresa a la vista base; una vista unida sin esa columna podía quedar sin restricción.
2. VW_AdHoc_Ventas publica id_empresa, mientras el procedimiento esperaba IdEmpresa, impidiendo usar esa fuente correctamente.

Ahora todas las fuentes deben tener una de las dos columnas empresariales reconocidas; se resuelve el nombre real de cada fuente y se filtra cada join y la base con el parámetro de empresa. Se conserva QUOTENAME, parámetros de SQL dinámico y diccionario permitido. Se restringe la resolución de vistas al esquema dbo y se validan límites (1–10000 registros, hasta 64 columnas). No se cambia DICCIONARIO_DATOS ni sus registros.

Nueve vistas agregan igualdad de empresa en sus relaciones empresariales (cliente, proveedor, producto, bodega, venta, factura o usuario). No basta con filtrar el encabezado si una FK simple admite una referencia cruzada. Se conservaron sus columnas y lógica; no se inventa vendedor histórico ni se migra información.

La capa Flujo rechaza vistas/campos ajenos al diccionario, límites inválidos y operadores desconocidos. Un operador desconocido ya no se interpreta como filtro verdadero. Tablas Dinámicas reutiliza la misma consulta empresarial que Ad-Hoc, sin SQL alternativo suministrado por el navegador.

Las funciones de agrupación y los límites seleccionados de Tablas Dinámicas se conservan. Son herramientas de análisis configurables: al sumar medidas monetarias de sus fuentes, debe seleccionarse la moneda como dimensión/filtro cuando exista; no hacen conversión monetaria ni reinterpretan relaciones uno-a-muchos como ventas independientes. La separación automática aprobada en esta revisión corresponde específicamente al reporte de CxC.

## 3. Sincronización SQL manual

**No aplicar las cuatro diferencias antiguas desde una revisión anterior del proyecto.** Volver a comparar contra esta versión.

El esquema del merge contiene la tabla descriptiva nueva y SincronizarCuentasPorCobrar. La tabla se conserva, pero su creación/llenado no es requisito para las consultas corregidas; el script puntual no la crea ni la inicializa. No se añadieron tablas, columnas, índices ni restricciones a las estructuras financieras durante esta revisión.

`scripts/IntegracionMain-ActualizarCxCReportes.sql` actualiza trece definiciones, sin modificar datos:

| Tipo | Objetos |
|---|---|
| Procedimientos (4) | ObtenerCuentasPorCobrar, ObtenerReporteCuentasPorCobrar, SincronizarCuentasPorCobrar, ObtenerReporteAdHoc |
| Vistas (9) | VW_AdHoc_Asientos, VW_AdHoc_Compras, VW_AdHoc_CuentasPorCobrar, VW_AdHoc_CuentasPorPagar, VW_AdHoc_DetalleFacturas, VW_AdHoc_Facturas, VW_AdHoc_Inventario, VW_AdHoc_MovimientosInventario, VW_AdHoc_Ventas |

El script tiene @aprobar=0, valida JACP-DESKTOP130 / ASEISA_BD / ID5 y @@TRANCOUNT, y aplica CREATE OR ALTER en una transacción con rollback. Repetirlo conserva las mismas definiciones, sin siembra ni reparación financiera. Sus trece cuerpos se comparan automáticamente con los archivos autoritativos. No se ejecutó.

`scripts/IntegracionMain-VerificarCxC.sql` contiene únicamente consultas para diagnosticar obligaciones faltantes, duplicadas, diferencias de saldo, referencias cruzadas y estados contradictorios. Tampoco se ejecutó.

### Pasos recomendados

1. Revisar el diff respecto de f096cc24 y los trece objetos listados. Confirmar el destino y preparar respaldo según el procedimiento habitual antes de publicar.
2. Revisar una nueva comparación de esquemas de Visual Studio; no forzar pérdida de datos ni aceptar cambios ajenos. La tabla descriptiva opcional no necesita semillas. Como alternativa a publicar todo el DACPAC, revisar el script puntual manteniendo @aprobar=0 hasta decidir aplicarlo personalmente.
3. Validar primero en una copia aislada autorizada. El script preparado apunta deliberadamente a la base principal y NO debe reutilizarse contra una copia quitando protecciones a ciegas: preparar una variante con nombre/ID/instancia exactos de esa copia, revisada por una persona.
4. Sincronizar las definiciones y desplegar/reiniciar API y Web de forma coordinada; los consumidores del nuevo resumen multimoneda deben desplegarse juntos. Seguridad conserva su configuración y validación.
5. Ejecutar personalmente las consultas diagnósticas de sólo lectura y revisar resultados antes de plantear cualquier reparación. Una consulta no reparará registros antiguos.
6. Probar confirmación de crédito, listado/reporte/exportación repetidos, abono parcial y liquidación total. Verificar que sólo la operación comercial crea/actualiza obligación, pago, banco y asiento una vez.
7. Probar dos cobros concurrentes, reintento de la misma clave, saldo insuficiente, período cerrado y error de generación contable: no debe haber doble pago ni cambios parciales. Requiere SQL real en la copia autorizada.
8. Probar Borrador/Inactiva/Pagada, cuenta de otra empresa y facturas de CRC/USD; comprobar sumas separadas y fecha de referencia visible en los tres formatos.
9. Verificar Ad-Hoc/Tablas Dinámicas y las nuevas exportaciones con A, C, Auxiliar, Vendedor, Cliente, multirrol y Superadministrador; manipulaciones de empresa, fuente, columna, operador y límite deben rechazarse o mantenerse en la empresa autenticada.

## 4. Pruebas y límites de validación

Las suites HTTP usan identidades y dependencias simuladas; las pruebas de Flujo usan DA simulado y generan archivos reales de Excel/PDF. Los contratos SQL son estáticos, además de la compilación completa SSDT Sql160. No se ejecutaron procedimientos ni consultas contra bases reales y no se enviaron correos.

Las pruebas generales se adaptaron a dos cambios legítimos de main: Tablas Dinámicas ya está disponible (14 tarjetas únicas y tres pendientes), y la fixture que enlaza código fuente necesita sus nuevos contratos/exportadores. Se conservan las comprobaciones de seguridad y exportación; los atributos antiguos A/C/Auxiliar ahora deben declarar A/C según SES008. No se eliminaron ni deshabilitaron pruebas.

Se agregaron pruebas de:

- los 183 endpoints compilados, incluidas nuevas exportaciones, y acceso directo por rol;
- POST de Excel/PDF en los nueve reportes nuevos/extendidos y multirrol;
- consultas financieras sin sincronizador/NOLOCK ni DML financiero y reparación explícita/transaccional;
- correspondencia exacta de script y trece definiciones SQL;
- agrupaciones/filtros/funciones de Tablas Dinámicas, diccionario permitido y límites manipulados;
- paso de empresa autenticada a DA y errores técnicos hacia el filtro central;
- CxC con CRC, USD y moneda no documentada, sin total general, repetición de cliente por moneda, rechazo de duplicados y acordeones únicos;
- Excel/PDF reales y criterios de fecha/moneda visibles, incluyendo legibilidad de filtros.

Los resultados numéricos y de compilación se registran al cierre. La ejecución contra SQL, concurrencia y datos reales sigue pendiente.

### Limitaciones que no se ocultaron ni modificaron

- No se verificaron las definiciones instaladas en ASEISA_BD; el usuario indicó que las cuatro diferencias aún no estaban aplicadas.
- Datos históricos ambiguos no se reparan automáticamente: el helper rechaza cuentas faltantes con abonos/ajustes y cuentas existentes incompatibles.
- Restablecer/inactivar facturas conserva sus validaciones previas de pagos y estados. Una factura restablecida y modificada con una obligación antigua incompatible puede requerir una reparación específica: AsegurarCuentaPorCobrarFactura rechaza el desacuerdo en lugar de sobrescribirlo. No se rediseñó ese circuito de Facturación ni las notas de crédito (actualmente su registro no implica ajustar automáticamente saldos).
- Read committed evita lecturas sucias, pero no sustituye una prueba de concurrencia ni una instantánea global/histórica. No se cambiaron opciones de la base.
- Se conservan las advertencias de dependencias previas, incluida NU1902 en Seguridad.API; su actualización sigue siendo una revisión separada.
- No se hizo commit ni push y no se modificaron datos ni configuraciones permanentes.

## 5. Resultados de cierre

Se ejecutaron las 24 suites generales sin fallos (6462 comprobaciones). Después se ampliaron siete comprobaciones de exportadores PDF y se repitieron las suites afectadas de API/Web. El consolidado de la última ejecución de cada suite es **6469 comprobaciones aprobadas, 0 fallidas, 0 omitidas y 0 bloqueadas**; no suma dos veces las repeticiones. Las integraciones SQL no ejecutadas no forman parte de este conteo.

| Suite | Aprobadas | Resultado |
|---|---:|---|
| SES008-API | 2325 | Aprobada |
| SES008-Web | 2169 | Aprobada |
| SES008-Seguridad | 235 | Aprobada |
| ASEISA | 523 | Aprobada |
| Seguridad | 121 | Aprobada |
| Dapper | 7 | Aprobada |
| FiltrosCxP | 16 | Aprobada |
| REP001-API | 458 | Aprobada |
| REP001-Web | 252 | Aprobada |
| contratos-merge-JS | 40 | Aprobada |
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
| navegacion-reportes-JS | 43 | Aprobada |

Logs generales: `C:/Users/jacru/AppData/Local/Temp/ASEISA-IntegracionMain-Final/`. El archivo `resultados-consolidados.json` registra los logs de las repeticiones focalizadas. Las suites SES008 incluyen los accesos HTTP con actores simulados; no ejecutan las escrituras de negocio en SQL. No hubo bloqueo de Smart App Control en esta ejecución.

| Proyecto / comprobación | Resultado |
|---|---|
| ASEISA.API Release | 0 errores, 3 advertencias previas de paquetes/servicio en compilación incremental. |
| Seguridad.API Release | 0 errores, 2 advertencias transitivas NU1902 del paquete previo. |
| ASEISA.Web Release | 0 errores, 0 advertencias en compilación incremental final. |
| BD autoritativo, Rebuild Sql160 | DACPAC generado, sin errores ni advertencias SSDT en el log final. |
| Scripts preparados | ScriptDom160 sin errores de sintaxis; 40 contratos JS verifican reglas y correspondencia con trece fuentes. |
| Diff | git diff --check sin errores. |

Logs .NET: `C:/Users/jacru/AppData/Local/Temp/ASEISA-IntegracionMain-Compilacion/`. DACPAC y log final: `C:/Users/jacru/AppData/Local/Temp/ASEISA-IntegracionMain-Sql160/BD.dacpac` y `compilacion-final.log`. No se cambió permanentemente el proveedor del proyecto.

Se generaron archivos reales de CxC, Tablas Dinámicas y los siete PDF restantes incorporados por main (Balance General, Balance de Comprobación, Estado de Resultados, Libro Mayor, Flujo de Efectivo, CxP y Ad-Hoc). Artefactos ficticios: `C:/Users/jacru/AppData/Local/Temp/ASEISA-IntegracionMain-Artefactos/`. Se revisaron visualmente las dos páginas de CxC y la de Tabla Dinámica con Poppler; extracción de texto confirma monedas, ausencia de total monetario mixto y criterio de referencia. Los demás PDF cuentan con generación real y validación de cabecera, sin certificación visual exhaustiva de todos los casos.

Revisión Web con Chrome sobre API ficticia: escritorio 1440 px y móvil 390 px, seis tarjetas para CRC/USD y acordeones independientes del mismo cliente. Se corrigió un desbordamiento de los controles de ordenamiento, con estilos limitados a reporte-cxc. La anchura móvil final del documento es 390 px, sin desbordamiento de página; las tablas conservan su desplazamiento interno. Capturas/medidas temporales: `C:/Users/jacru/AppData/Local/Temp/ASEISA-IntegracionMain-Visual/`. Servidor y navegador de revisión cerrados.

## 6. Archivos modificados y nuevos

- `ASEISA.API/API/Controllers/CuentasPorPagarController.cs`
- `ASEISA.API/API/Controllers/ReportesController.cs`
- `ASEISA.API/Abstracciones/Abstracciones.csproj`
- `ASEISA.API/Abstracciones/Modelos/ReporteCuentaPorCobrarModels.cs`
- `ASEISA.API/BD/dbo/Stored Procedures/ObtenerCuentasPorCobrar.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/ObtenerReporteAdHoc.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/ObtenerReporteCuentasPorCobrar.sql`
- `ASEISA.API/BD/dbo/Stored Procedures/SincronizarCuentasPorCobrar.sql`
- `ASEISA.API/BD/dbo/Views/VW_AdHoc_Asientos.sql`
- `ASEISA.API/BD/dbo/Views/VW_AdHoc_Compras.sql`
- `ASEISA.API/BD/dbo/Views/VW_AdHoc_CuentasPorCobrar.sql`
- `ASEISA.API/BD/dbo/Views/VW_AdHoc_CuentasPorPagar.sql`
- `ASEISA.API/BD/dbo/Views/VW_AdHoc_DetalleFacturas.sql`
- `ASEISA.API/BD/dbo/Views/VW_AdHoc_Facturas.sql`
- `ASEISA.API/BD/dbo/Views/VW_AdHoc_Inventario.sql`
- `ASEISA.API/BD/dbo/Views/VW_AdHoc_MovimientosInventario.sql`
- `ASEISA.API/BD/dbo/Views/VW_AdHoc_Ventas.sql`
- `ASEISA.API/DA/ReportesDA.cs`
- `ASEISA.API/Flujo/ReportesFlujo.cs`
- `ASEISA.API/Servicio/ExportadorCuentasPorCobrar.cs`
- `ASEISA.API/Servicio/GenerarReporteXml.cs`
- `ASEISA.Web/Abstracciones/Abstracciones.csproj`
- `ASEISA.Web/Abstracciones/Modelos/ReporteCuentaPorCobrarModels.cs`
- `ASEISA.Web/Web/Pages/Reportes/ReporteAdHoc.cshtml.cs`
- `ASEISA.Web/Web/Pages/Reportes/ReporteCuentasPorCobrar.cshtml`
- `ASEISA.Web/Web/Pages/Reportes/TablasDinamicas.cshtml.cs`
- `ASEISA.Web/Web/Servicios/ReportesApiService.cs`
- `ASEISA.Web/Web/wwwroot/css/Reportes.css`
- `Compartido/Errores/ErroresSql.cs`
- `Compartido/Reportes/CuentasPorCobrar.cs`
- `Compartido/Seguridad/PermisosSistema.cs`
- `INTEGRACION-MAIN-SES008.md`
- `MODULO-REPORTES.md`
- `SEGURIDAD-SES008.md`
- `scripts/IntegracionMain-ActualizarCxCReportes.sql`
- `scripts/IntegracionMain-VerificarCxC.sql`
- `tests/Ejecutar-Regresiones.ps1`
- `tests/IntegracionMain/contratos-merge.cjs`
- `tests/ReportesVentas/Web/Program.cs`
- `tests/ReportesVentas/navegacion-reportes.cjs`
- `tests/RevalidacionIdentidad/ASEISA/RevalidacionIdentidad.ASEISA.csproj`
- `tests/RevalidacionIdentidad/PruebasCierreContabilidad.cs`
- `tests/SeguridadSes008/API/Program.cs`
- `tests/SeguridadSes008/API/PruebasIntegracionMain.cs`
- `tests/SeguridadSes008/Web/Program.cs`

SHA256 del DACPAC final: `B59252B1EBD5977F07D10DD62A95ABE8AF27773DB1D4F18F4EABDF5F424CD2D4`.

## Cierre técnico de pendientes y preparación de Azure

### Resultado de los pendientes

Se revisaron los 19 archivos pendientes y se respaldaron antes de intervenir. Las correcciones operativas de CxC son necesarias para que las consultas no inserten ni sobrescriban información financiera. Se conserva la reparación explícita con actor, empresa, una factura seleccionada, aprobación desactivada por defecto, transacción y reutilización de AsegurarCuentaPorCobrarFactura. Las lecturas conservan integridad empresarial y rechazan duplicados ambiguos; no se hacen correcciones automáticas de saldos.

Comparación de sólo lectura en JACP-DESKTOP130 / ASEISA_BD, ID 5: ObtenerCuentasPorCobrar y SincronizarCuentasPorCobrar coinciden con los archivos actuales, ignorando formato/comentarios y CREATE/ALTER. También coinciden ValidarActorContable, AsegurarCuentaPorCobrarFactura, ConfirmarFactura, RegistrarPagoCliente y RegistrarPagoFactura. Por estas diferencias no hace falta resincronizar la base local. No se ejecutaron procedimientos ni escrituras. Los scripts manuales quedan preparados para otros entornos y no deben ejecutarse por asumir que esta base está atrasada.

La prueba de igualdad entre el script de actualización y sus fuentes detectó sólo una diferencia CRLF/LF después de la restauración Git. Se normalizaron ambos operandos para esa diferencia de formato y se agregó una comprobación de que SELECT 1 y SELECT 2 sigan siendo distintos. Se conservan las comprobaciones del SQL y de las protecciones del script.

Suite final conjunta: 6989 comprobaciones aprobadas en 26 suites. Rebuild: Web 0 errores/53 advertencias, API 0/84, Seguridad 0/56 (advertencias existentes). Modelo SQL compilado sin errores para Sql160 y para SqlAzureV12DatabaseSchemaProvider, sin modificar el proveedor permanente Sql170 del proyecto. No hubo pruebas integrales con Azure ni operaciones sobre la base real.

### Diagnóstico accionable de despliegue

- Runtime de las tres aplicaciones: net10.0. SDK local de validación: 10.0.401. Publicar tres aplicaciones separadas: ASEISA.Web/Web/Web.csproj, ASEISA.API/API/API.csproj y Seguridad/Seguridad.API/API/API.csproj. Las dos API producen API.dll y deben estar en carpetas/App Services diferentes. Los proyectos Servicios/Helpers no constituyen una cuarta aplicación del ERP.
- Se generaron paquetes locales en %TEMP%/ASEISA-Cierre-Azure-y1lw0aeu/publicacion/{Web,API,Seguridad}; NO se desplegaron. Las dos API incluyen las plantillas RecuperarContrasena HTML/TXT. El paquete Web no contiene wwwroot/img/logo-aseisa.png: el proyecto lo quita de Content y lo declara None; revisar su inclusión en la publicación antes de entregar la interfaz. No se cambió el empaquetado en este cierre.
- Configurar ASPNETCORE_ENVIRONMENT=Production. En Web: ApiEndPoints__UrlBase y ApiEndPointsSeguridad__UrlBase deben apuntar a las respectivas URL HTTPS con /api. En ASEISA.API: Servicios__SeguridadUrl debe apuntar a Seguridad con /api. No usar localhost ni certificados de desarrollo.
- Ambas API: ConnectionStrings__BD debe apuntar a Azure SQL mediante identidad administrada con permisos de base configurados o credenciales SQL protegidas; no utilizar Integrated Security de Windows del archivo local. Usar TLS y validación del certificado. El Web tiene una conexión local en appsettings, pero el recorrido inspeccionado usa HTTP: no requiere dar acceso directo a SQL por esa presencia heredada.
- Ambas API: Token__Issuer, Token__Audience y Token__key deben ser coherentes entre sí; clave secreta de al menos 32 bytes. Seguridad además utiliza Token__Expires. No utilizar los valores locales/de ejemplo ni subir user-secrets; configurarlos en App Service/Key Vault.
- Correo: Seguridad requiere App__BaseUrl con la URL HTTPS completa de /Seguridad/Cambiar_Contrasena, CorreoEnlaces__ClaveCifrado (32 bytes en Base64), CorreoEnlaces__EnviosHabilitados y Email__Remitente, Email__Nombre, Email__Password. La API empresarial también utiliza Email para cotizaciones. El SMTP actual está fijado a Gmail:587 con STARTTLS; no existe una variable Host/Puerto implementada. Mantener envíos desactivados durante la migración inicial y no transportar trabajos de correo reales sin plan de claves y destinatarios de prueba.
- La cola de invitaciones es persistente en SQL y el BackgroundService está registrado; habilitar Always On según el plan y comprobar su ejecución. Si se migran tokens cifrados pendientes, necesitan la misma clave de cifrado original; de lo contrario no son recuperables por cambiar arbitrariamente esa clave.
- Azure App Service soporta .NET 10; confirmar la pila disponible del destino. La protección de cookies necesita persistencia de las claves Data Protection; revisar comportamiento de slots/reinicios. No se inspeccionó una suscripción Azure ni se configuró infraestructura.
- Program.cs no configura explícitamente ForwardedHeaders: comprobar HTTPS detrás del proxy para evitar bucles y cookies incorrectas, usando la configuración de confianza apropiada al hospedaje. La CORS fija de Seguridad contiene sólo orígenes localhost; las llamadas inspeccionadas Web→API son de servidor, por lo que CORS no las habilita ni protege. Si se agregan llamadas directas desde navegador, requieren revisión separada de orígenes.
- No se encontraron escrituras de archivos de negocio en disco en los recorridos inspeccionados. Los exportadores generan bytes y las plantillas usan AppContext.BaseDirectory; comprobar fuentes/dependencias nativas de PDF en el sistema operativo elegido. El logo anterior es la omisión de artefacto comprobada.
- Aseisa.Servicios 1.0.4 se restaura desde GitHub Packages; nuget.config tiene la fuente Aseisa.Servicios sin credenciales versionadas. Un agente de build limpio requiere acceso al feed (secreto de CI con read:packages) o publicar desde los artefactos generados. El código fuente de la biblioteca declara 1.0.5: publicar las API actuales usa el paquete 1.0.4, no reemplazarlo implícitamente ni desplegar la biblioteca como sitio.
- App Service y Azure SQL pueden usar UTC. DateTime.Today/GETDATE/SYSDATETIME no garantizan el día comercial costarricense cerca de medianoche; probarlo. Cambiar sólo la zona de Web no cambia el reloj de Azure SQL. No se modificó esa lógica en este diagnóstico.

### Esquema y datos de demostración: procedimiento recomendado, no ejecutado

1. Crear un destino de pruebas Azure separado y confirmar servidor/base/identidades. Tomar y verificar un respaldo local antes de cualquier migración autorizada posterior.
2. Para esquema, utilizar el DACPAC generado con proveedor Azure SQL, no forzar un DACPAC Sql160/Sql170 con AllowIncompatiblePlatform. Generar DeployReport y script contra el destino; conservar BlockOnPossibleDataLoss=True y DropObjectsNotInSource=False. Revisar PK/FK, rowversion, identidades, reconstrucciones y PostDeploy antes de publicar manualmente.
3. Revisar el PostDeploy completo: además de semillas contiene un UPDATE de vigencia histórica de asientos. No es un script de catálogo exclusivamente; no ejecutarlo ciegamente sobre una copia con datos. El build Azure prueba el modelo, no la migración de datos ni todos los SQL dinámicos.
4. Elegir una sola estrategia inicial: esquema más catálogos/datos sintéticos revisados, o importación BACPAC de una copia aislada y saneada para conservar IDs, relaciones y hashes. DACPAC no transporta por sí solo las operaciones comerciales ni todos los catálogos empresariales. No usar un .bak como importación directa de Azure SQL Database ni inicializar datos con ID fijos inventados.
5. Verificar roles empresariales, estados, tipos de identificación, métodos/términos de pago, empresa y configuración contable. El PostDeploy actual inicializa Comprador y algunos estados, pero no constituye un conjunto completo de datos de demostración. Usar el mecanismo existente de inicialización de Superadministrador únicamente si el destino está vacío y autorizado; nunca duplicar cuentas ni debilitar la inicialización.
6. Los scripts de scripts/ validan la instancia y la base locales: no sirven sin revisión para Azure. No desactivar sus protecciones para forzar su ejecución. Si se usa BACPAC, revisar el esquema importado contra el proyecto antes de volver a aplicar PostDeploy.
7. Publicar Seguridad, API y Web en aplicaciones distintas, configurar secretos y URL, mantener correo deshabilitado al inicio y probar login, sesiones/roles, compras, facturación/CxC/cobros, asientos y exportaciones con identidades de prueba. Habilitar correo sólo después de validar destinatarios/SMTP. Confirmar PDF, recursos estáticos, certificados, vencimientos y reinicios.

Fuentes oficiales de la revisión: https://learn.microsoft.com/en-us/azure/app-service/quickstart-dotnetcore ; https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/azure-apps/?view=aspnetcore-10.0 ; https://learn.microsoft.com/en-us/data-migration/sql-server/database/overview . No se ejecutaron tareas de Azure, publicación, migración ni correo real.
