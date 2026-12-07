# Reportes — REP-001: Análisis de ventas

Estado actual: revisión visual y de experiencia completada; consulte «Revisión visual y de experiencia de REP-001» al final.

## Alcance

Implementación de REP-001 basada en la pestaña Reportes del Excel oficial. No implementa REP-002 a REP-005 ni SES-008. Se conservan los permisos de los reportes anteriores.

Ruta Web: /Reportes/AnalisisVentas. La tarjeta sólo se habilita para Administrador y Contador.

## Arquitectura y seguridad

Web → ReportesApiService → AnalisisVentasController → IAnalisisVentasFlujo / AnalisisVentasFlujo → IAnalisisVentasDA / AnalisisVentasDA → dbo.ObtenerAnalisisVentas.

Los contratos tipados están en Compartido/Reportes/AnalisisVentas.cs, enlazados a las Abstracciones de API y Web. Las operaciones, resúmenes por moneda y el documento PDF permiten reutilización posterior sin crear los otros reportes.

Endpoints GET bajo /api/Reportes/AnalisisVentas:

- Raíz: consulta paginada.
- /Catalogos: estados dinámicos de los catálogos existentes.
- /Excel y /Pdf: todos los resultados filtrados y ordenados, sin paginación.

Todos los endpoints y la página restringen los roles a Administrador o Contador. La identidad sigue pasando por la revalidación central existente. El servidor obtiene la empresa mediante el identificador autenticado y ObtenerEmpresaUsuarioActivo; no recibe una empresa elegible desde el navegador. Las uniones comprueban la empresa de clientes y orígenes. Los resultados no se almacenan en caché HTTP.

Los catálogos distinguen C: identificador de ESTADO_COTIZACION, F: identificador de ESTADO_FACTURA y V: identificador de ESTADO de ventas independientes. Los prefijos evitan colisiones entre catálogos: no son estados numéricos fijos. Los estados de ventas independientes se ofrecen cuando son aplicables a registros de la empresa. Los estados de cotización se ofrecen aunque no haya operaciones asociadas. Los de factura se limitan a los vigentes para este reporte.

## Reglas de cálculo

1. Una cotización puede convertirse en orden sin generar aún VENTAS. El estado actual Orden de Venta o Facturado identifica la etapa de orden cuando no hay facturas vigentes.
2. Se consideran ventas efectivamente facturadas exclusivamente FACTURA con estado Emitida o Pagada, resuelto por nombre en ESTADO_FACTURA. Borrador, Inactiva, anulada o cualquier otro estado no incrementan el total vendido.
3. Hay una fila por factura vigente. Si una cotización tiene una o varias de esas facturas, se omite la fila de cotización/orden; no se suman dos veces las etapas. Si no tiene facturas vigentes, se muestra la etapa de origen y su importe documental, pero éste no incrementa el total vendido.
4. Se incluyen ventas sin cotización: factura vigente si existe; de lo contrario, documento de venta sin reconocimiento en el total vendido.
5. La cantidad de órdenes se obtiene por origen distinto entre los resultados filtrados: cotización que llegó al estado actual de orden/facturado, o venta independiente. Varias facturas del mismo origen no incrementan nuevamente esa cantidad. Una cotización cancelada no conserva la prueba de un estado anterior de orden; no se reconstruye ese historial.
6. Los importes son los encabezados históricos registrados: subtotal, descuento, impuesto y total. No se recalculan usando precios o impuestos actuales. El total vendido es bruto de facturas vigentes, después del descuento registrado e incluyendo impuestos; no es un ingreso contable neto ni deduce notas de crédito. Esta regla es visible en pantalla y exportaciones.
7. Se agrupa por moneda histórica normalizada con espacios retirados y mayúsculas. No se convierten monedas ni se utiliza la moneda base actual. El tipo de cambio histórico es informativo. Cuando falta moneda, se marca SIN DOCUMENTAR y sus importes no se consolidan en un total monetario; los valores individuales siguen visibles.
8. Los filtros temporales usan fecha_emision del documento representado. El último día se incluye completo: fecha >= Desde y fecha < Hasta + 1 día. Las órdenes aún no facturadas usan la fecha de la cotización, porque no existe fecha específica de transición. No se reconstruye el estado de la operación al cierre histórico de un período.
9. La sustitución por la etapa facturada se determina antes del filtro temporal: una cotización de enero facturada en febrero no reaparece como una segunda venta en enero. El reporte representa documentos según su etapa vigente, no un historial de transiciones.
10. No se unen líneas, pagos ni asignaciones de roles. Se materializan las facturas vigentes y el conjunto filtrado en tablas temporales; detalle, conteos y resúmenes usan ese mismo conjunto en cada consulta.
11. Los estados seleccionados se combinan con OR entre sí y con AND respecto a fechas y búsqueda. Una factura puede coincidir por su propio estado o por el estado de la cotización vinculada. Una selección vacía significa todos.
12. La búsqueda parcial abarca documento, referencia de cotización y cliente. El ordenamiento tiene una lista permitida y desempate por clave. Ordenar importes compara valores nominales sin conversión monetaria. La paginación se aplica después del filtro y del orden.

Los conteos por moneda no deben sumarse para reconstruir el total único de órdenes si un mismo origen tiene facturas en diferentes monedas.

## Presentación y exportaciones

Se reutilizan reportes.css, el layout, Bootstrap y los estilos de tarjetas de los reportes actuales. Se muestran conteos, resúmenes monetarios separados, indicadores de etapa, filtros múltiples y tabla adaptable.

Excel reutiliza ExcelHelper / ClosedXML y contiene Reporte, Resumen y Filtros. PDF usa QuestPDF con encabezado, empresa, período, generación, filtros, resumen, tabla, encabezados repetidos y numeración de páginas. No requiere nueva infraestructura ni configuración adicional de licencias respecto de la existente en API.

Los nombres tienen el patrón AnalisisVentas_Empresa_yyyyMMdd_HHmmss.xlsx o .pdf. Las descargas incluyen todos los resultados, en el mismo orden y con los mismos resúmenes. Entre consultas independientes pueden cambiar los datos si se registran operaciones concurrentes; no se promete una instantánea compartida entre distintas solicitudes.

Las exportaciones son GET de sólo lectura. Sus URLs conservan los filtros para permitir reintentos mediante el manejo de errores existente. No se generan archivos cuando no hay resultados.

## Cumplimiento de aceptación y validación

| Escenario | Implementación | Validación realizada / pendiente |
|---|---|---|
| E1: empresa, período, cantidad, monto y detalle | Consulta tipada, resumen por moneda y detalle | HTTP/API/Razor con DA simulada, exportación real Excel/PDF; pendiente contrastar el cálculo SQL con fixtures aisladas. |
| E2: sin operaciones | Mensaje informativo y exportación sin archivo | Cubierto por pruebas API y renderizado Razor. |
| E3: rango inválido | Validación compartida, ModelState, Flujo y SQL | HTTP comprueba rechazo antes del DA; SQL compilado, ejecución pendiente. |
| E4: uno o varios estados | Catálogo dinámico, selección múltiple y consulta parametrizada | Binding real y transmisión HTTP cubiertos; selección SQL pendiente de integración. |
| E5: roles denegados | Administrador/Contador en página, catálogo, consulta y exportaciones | Pruebas HTTP con roles permitidos y denegados; no sustituye JWT real/SQL. |

Pruebas nuevas:

- tests/ReportesVentas/API: controlador y Flujo reales alojados en loopback, identidad de prueba y DA simulada; ninguna conexión SQL. Incluye exportación real Excel/PDF y mapeo Dapper sobre DataTableReader.
- tests/ReportesVentas/Web: página Razor y servicio HTTP reales con transporte simulado; comprueba binding, filtros, permisos, mensajes y descargas.
- tests/ReportesVentas/sql-contratos.cjs: verificaciones estáticas complementarias del contrato SQL/Dapper. No ejecuta ni valida los resultados del procedimiento.

Ejecución repetible desde la raíz:

~~~powershell
dotnet restore tests/ReportesVentas/API/ReportesVentas.API.csproj
dotnet restore tests/ReportesVentas/Web/ReportesVentas.Web.csproj
./tests/Ejecutar-Regresiones.ps1
~~~

Estas suites no utilizan conexiones de aplicaciones ni ejecutan procedimientos de negocio. Las integraciones SQL existentes con escrituras quedan fuera de la ejecución automática.

## SQL pendiente de sincronizar

Únicamente el objeto nuevo dbo.ObtenerAnalisisVentas, incluido en ASEISA.API/BD/BD.sqlproj. No se agregan columnas, índices, tablas permanentes, estados ni cambios a procedimientos de Ventas. No hay cambios en PostDeploy.

La compilación SSDT usa una propiedad temporal DSP Sql160, sin cambiar la plataforma permanente del proyecto. El DACPAC temporal no debe publicarse completo sin revisar previamente las diferencias de otros módulos.

## Pasos manuales posteriores

1. Revisar y sincronizar exclusivamente el procedimiento nuevo en una copia de pruebas autorizada; revisar el script de Schema Compare antes de ejecutarlo. No hace falta cambiar conexiones ni publicar SQL durante esta implementación.
2. Iniciar API y Web en el entorno autorizado, apuntando a la misma empresa de prueba y base aislada.
3. Entrar como Administrador y Contador y abrir Reportes → Análisis de ventas.
4. Comprobar cotización sin factura, orden, factura Borrador, Emitida, Pagada y anulada. Sólo Emitida/Pagada deben sumar como vendido.
5. Comprobar varias líneas y pagos del mismo documento; no deben multiplicar importes. Probar más de una factura vigente por origen: se cuentan los documentos una vez y el origen de orden una sola vez.
6. Probar CRC, USD y moneda ausente; no debe haber un total combinado ni conversión implícita.
7. Probar fechas del primer y último día, filtros múltiples, búsqueda combinada, restablecimiento, orden y varias páginas.
8. Descargar Excel/PDF desde una página intermedia y contrastar todos los registros y resúmenes con el conjunto filtrado completo.
9. Probar Vendedor, Auxiliar y Cliente por URL directa y por endpoints de catálogo/exportación. Probar identificadores de otra empresa y permisos revocados.
10. Comprobar ausencia de resultados y API indisponible, conservando los filtros y el tratamiento central de errores.

No se realizó publicación ni prueba funcional contra ASEISA_BD. La integración SQL con datos reales/sintéticos autorizados y la revisión visual manual en navegador siguen pendientes.

## Resultados de esta implementación

- Compilación Release de ASEISA.API y ASEISA.Web: sin errores. Se conservan advertencias de nulabilidad y using duplicados en archivos existentes, ajenos a REP-001.
- SSDT / Rebuild / Sql160: sin errores ni advertencias; el modelo del DACPAC confirma Sql160 y dbo.ObtenerAnalisisVentas. No se ejecutó PostDeploy ni publicación.
- DACPAC temporal: %TEMP%/ASEISA-REP001-Sql160/BD.dacpac.
- SHA-256: 6B8EFE04CA9AEB8DEC1B73DDB71B373BA89C07730E8A580BE2B0180E5033022B.
- Resultados: %TEMP%/ASEISA-REP001-Validacion/resultados.json y logs por suite.

| Suite | Aprobadas | Fallidas |
|---|---:|---:|
| ASEISA | 521 | 0 |
| Seguridad | 121 | 0 |
| Dapper bancario | 7 | 0 |
| Filtros Cuentas por Pagar | 16 | 0 |
| REP-001 API, exportaciones y mapeo Dapper | 60 | 0 |
| REP-001 Razor y servicio HTTP | 22 | 0 |
| JavaScript Contabilidad | 13 | 0 |
| JavaScript Compras | 23 | 0 |
| JavaScript Mensajes | 9 | 0 |
| JavaScript Campos | 17 | 0 |
| JavaScript Moneda | 8 | 0 |
| Contratos estáticos REP-001 SQL/Dapper | 17 | 0 |
| **Total de comprobaciones** | **834** | **0** |

Las 17 comprobaciones SQL/Dapper son estáticas, no pruebas funcionales del procedimiento. Las suites HTTP utilizan identidad y datos simulados; no validan una conexión SQL real ni reemplazan las pruebas manuales con JWT emitidos por Seguridad.API. No hubo bloqueos de Windows en estas ejecuciones.

## Archivos incorporados o modificados

Nuevos:

- Compartido/Reportes/AnalisisVentas.cs.
- ASEISA.API/Abstracciones/Interfaces/DA/IAnalisisVentasDA.cs.
- ASEISA.API/Abstracciones/Interfaces/Flujo/IAnalisisVentasFlujo.cs.
- ASEISA.API/DA/AnalisisVentasDA.cs.
- ASEISA.API/Flujo/AnalisisVentasFlujo.cs.
- ASEISA.API/API/Controllers/AnalisisVentasController.cs.
- ASEISA.API/Servicio/ExportadorAnalisisVentas.cs.
- ASEISA.API/BD/dbo/Stored Procedures/ObtenerAnalisisVentas.sql.
- ASEISA.Web/Web/Servicios/ReportesApiService.AnalisisVentas.cs.
- ASEISA.Web/Web/Pages/Reportes/AnalisisVentas.cshtml y AnalisisVentas.cshtml.cs.
- tests/ReportesVentas/API/ReportesVentas.API.csproj y Program.cs.
- tests/ReportesVentas/Web/ReportesVentas.Web.csproj y Program.cs.
- tests/ReportesVentas/sql-contratos.cjs.
- MODULO-REPORTES.md.

Modificados:

- ASEISA.API/API/Program.cs: registro DI de DA y Flujo nuevos.
- ASEISA.API/Abstracciones/Abstracciones.csproj y ASEISA.Web/Abstracciones/Abstracciones.csproj: enlace al contrato compartido.
- ASEISA.API/BD/BD.sqlproj: inclusión del procedimiento nuevo.
- ASEISA.Web/Web/Servicios/ReportesApiService.cs: clase parcial para ampliar únicamente REP-001.
- ASEISA.Web/Web/Pages/Reportes/Index.cshtml: habilitar sólo REP-001, visibilidad por rol y retirar contador fijo desactualizado.
- ASEISA.Web/Web/wwwroot/css/Reportes.css: estilos acotados a REP-001.
- tests/Ejecutar-Regresiones.ps1: incorporar las suites nuevas.

No se modificaron procedimientos o lógica operativa de Ventas ni las restricciones de otros reportes. No se realizaron commits ni push.

## Revisión visual y de experiencia de REP-001

### Causas y correcciones

- El rango inválido se registraba como el mismo ValidationResult para Desde y Hasta; el resumen All de ModelState imprimía ambas entradas. Ahora es una única validación del modelo, compartida por Web y API. No se eliminan validaciones ni se ocultan errores; se conservan fechas, búsqueda y estados.
- C:6, C:2 y claves similares identifican internamente la operación de origen para agruparla y prevenir duplicados; no son consecutivos comerciales. Se retiró el fallback Referencia ?? Operacion de Web, Excel y PDF. OrigenComercial centraliza la presentación del consecutivo o «—». Operacion y Clave permanecen intactas.
- Para facturas sin cotización, el procedimiento ahora devuelve el numero_comprobante de VENTAS como referencia. Conserva prioridad del consecutivo de cotización cuando existe. Éste es el único cambio SQL de esta revisión; no cambia filas, condiciones, fechas, totales, agrupaciones ni ordenamiento.
- Los estados se presentan en Cotizaciones y órdenes / Facturas, conservando todas las opciones y la selección múltiple. Se evita repetir el catálogo por opción.
- Se ajustaron distribución de filtros, botones, tarjetas con iconos, nota informativa, encabezados de tabla, insignias de estado, alineación monetaria y navegación responsiva. El encabezado de empresa/período permanece con su comportamiento anterior.
- Se muestran ₡ para CRC y $ para USD, conservando el código de moneda. No se convierte ni combina moneda alguna.
- El PDF incorpora el logo original enlazado como recurso embebido: no requiere copiar imágenes en producción ni acceder a Web durante la solicitud. Incluye franja roja, tarjetas, bloques de filtros/criterios, filas alternadas, importes alineados, totales destacados, encabezados y paginación. Cada celda de fila se mantiene completa para evitar una fila partida entre páginas.
- Excel conserva Reporte, Resumen, Filtros, encabezados, filtros y filas inmovilizadas. Se ajustaron anchos, resumen, alineación y formatos por moneda, manteniendo fechas y números reales.

### Componentes optativos reutilizables

- PresentacionReportes: símbolos, formatos monetarios, estilos de estado y nota común de criterios.
- OperacionReporteVentas.OrigenComercial: presentación de referencia sin claves técnicas.
- _IndicadorReporte.cshtml / IndicadorReporteVista: tarjetas Razor para futuros reportes.
- Estilos .reporte-operativo: filtros, mensajes, tarjetas, tabla, estados, exportaciones y paginación. Requieren ese contenedor y no cambian los reportes de otros compañeros.
- DocumentoReportePdf, ColumnaReportePdf e IndicadorReportePdf: plantilla de exportación sin consultas ni reglas de negocio propias.
- FormatoReporteExcel: formato monetario y alineación sin convertir números a texto.

### Archivos de esta revisión

Modificados: Compartido/Reportes/AnalisisVentas.cs; ASEISA.Web/Web/Pages/Reportes/AnalisisVentas.cshtml; ASEISA.Web/Web/wwwroot/css/Reportes.css; ASEISA.API/Servicio/ExportadorAnalisisVentas.cs; ASEISA.API/Servicio/Servicio.csproj; ASEISA.API/BD/dbo/Stored Procedures/ObtenerAnalisisVentas.sql; tests/ReportesVentas/API/Program.cs; tests/ReportesVentas/Web/Program.cs; MODULO-REPORTES.md.

Nuevos: ASEISA.API/Servicio/DocumentoReportePdf.cs; ASEISA.Web/Web/Modelos/IndicadorReporteVista.cs; ASEISA.Web/Web/Pages/Reportes/_IndicadorReporte.cshtml.

Se conservó el trabajo local de la implementación anterior. No se modificaron el DA, Flujo, controlador, permisos, conexiones ni lógica comercial en esta revisión.

### Resultado de validaciones

- Suite completa: 850 comprobaciones aprobadas, 0 fallidas. API REP-001: 71; Web REP-001: 27; contratos estáticos SQL/Dapper: 17; otras suites existentes: 735.
- Pruebas HTTP con página Razor real y transporte simulado: mensaje único, conservación de filtros, referencias comerciales, símbolos, roles y descargas de todos los resultados.
- Exportaciones reales: 45 registros, CRC/USD, igualdad entre detalle vendido y resumen, tipos de celda, formatos, filtros, filas inmovilizadas, imagen del logo y paginación PDF. Se comprueba que exportar no altere el contrato original de operaciones/resúmenes.
- PDF normal: 5 páginas. PDF con nombres extensos: 10 páginas. Se renderizaron para revisar legibilidad, distribución, encabezados repetidos y filas completas.
- Revisión en navegador con datos ficticios, sin conexiones SQL: escritorio y tamaño móvil 390 × 844. Se verificaron agrupación de filtros, tarjetas, botones, tabla con desplazamiento horizontal y paginación. Se detuvo el servidor de vista previa al finalizar.
- API y Web se recompilaron en Release al ejecutar sus suites con las referencias de proyecto reales, sin errores. Permanecen advertencias existentes ajenas a este ajuste.
- SSDT Sql160: sin errores ni advertencias. Artefacto temporal: %TEMP%/ASEISA-REP001-Visual-Sql160/BD.dacpac. SHA-256: A5D1F4707B4E12D1E16EF6E7F9DB4A8E7B5124A491547E04A0E6C39ABC6917E4.
- Logs y resultados: %TEMP%/ASEISA-REP001-Visual-Regresiones. Archivos ficticios: %TEMP%/ASEISA-REP001-Visual/AnalisisVentas.xlsx, AnalisisVentas.pdf y AnalisisVentas-extenso.pdf.

### Sincronización y cierre manual

1. Actualizar exclusivamente dbo.ObtenerAnalisisVentas si ya se instaló la versión inicial. Revisar el cambio de columna Referencia: de c.numero_cotizacion a COALESCE(c.numero_cotizacion,v.numero_comprobante). No se requiere cambiar tablas, estados, índices ni publicar el DACPAC completo.
2. Recompilar/iniciar API y Web en el entorno habitual autorizado y abrir Análisis de ventas como Administrador o Contador.
3. Probar un rango inválido con estados y búsqueda: un solo mensaje, valores conservados.
4. Verificar cotización sin origen («—»), factura con cotización (consecutivo COT) y factura sin cotización (consecutivo de venta). Comparar Web/Excel/PDF y comprobar que no aparecen C:n o V:n como origen.
5. Revisar CRC y USD; comparar importes numéricos y totales con el resultado ya validado manualmente, incluyendo una descarga desde una página intermedia.
6. Abrir Excel en el cliente de escritorio para la revisión visual final de columnas/Resumen; inspeccionar PDF con varios resultados y probar una consulta sin datos.
7. Verificar selección múltiple, restablecimiento y tabla en escritorio/móvil, y conservar rechazo a los roles no autorizados.

No se consultó ni modificó ASEISA_BD, ni se publicaron objetos SQL. Las pruebas actuales son aisladas; la verificación contra el procedimiento instalado tras sincronizar Referencia queda pendiente. No se abrió Excel de escritorio: se validó el archivo real con ClosedXML, incluidos tipos, valores y formatos. No se realizaron commits ni push, ni se implementaron REP-002 a REP-005.
