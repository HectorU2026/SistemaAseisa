# Reportes — REP-001: Análisis de ventas

Estado actual: REP-001 conservado y REP-002 implementado localmente. REP-002 requiere sincronización estructural y prueba integral de una venta nueva; consulte su sección al final.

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


## REP-002 — Antecedente del análisis previo

Antecedente histórico: este diagnóstico motivó la autorización posterior de los cambios estructurales. La implementación vigente se describe en «REP-002 — Implementación autorizada» al final; sus decisiones sustituyen la propuesta inicial, especialmente respecto de la edición del responsable.

### Escenarios oficiales

Fuente: G1_SC603_K_Requerimientos (5).xlsx, pestaña Reportes, filas 9 a 13.

| Escenario | Resultado requerido | Preparación / dependencia |
|---|---|---|
| 1. Consulta consolidada | Agrupar por vendedor, cantidad de operaciones y monto vendido del período | Requiere atribución comercial persistida; no puede deducirse de quien factura. |
| 2. Vendedor específico | Sólo ventas del vendedor activo seleccionado | Catálogo de vendedores de la empresa y filtro por identificador persistido. |
| 3. Sin ventas | Valores cero o mensaje de ausencia de ventas | Se propone mensaje informativo, conservando filtros y sin generar archivos vacíos. |
| 4. Inactivos | Incluir sus ventas históricas sin permitir nuevas asignaciones | La atribución histórica debe sobrevivir a la desactivación o pérdida posterior de un rol. |
| 5. Ordenamiento | Ascendente/descendente por monto o cantidad | Agregar antes de paginar; montos separados por moneda, nunca convertir implícitamente. |

### Evidencia y limitación detectada

- COTIZACION.sql: no existe columna de vendedor ni de responsable comercial. La orden de venta se representa mediante sus estados actuales.
- RegistrarCotizacion.sql: recibe id_usuario para registrar el autor en BITACORA. No persiste al vendedor responsable en la cabecera. Autoría de una acción no demuestra responsabilidad comercial, especialmente cuando interviene un Administrador.
- CotizacionFlujo.FacturarCotizacion y FacturarOrdenDeVenta.sql: IdUsuario corresponde al actor de facturación y se inserta en VENTAS.id_usuario y FACTURA.id_usuario. No se debe reutilizar como vendedor.
- CONTACTO.id_vendedor y CLIENTE.id_contacto permiten conocer la asignación actual de un cliente. EditarContacto.sql permite modificar id_vendedor. No existe una versión de esa asignación guardada por operación; utilizarla en el reporte reasignaría ventas antiguas cuando se cambie el contacto.
- VW_AdHoc_Ventas llama Vendedor al usuario de VENTAS.id_usuario. Es una denominación que no demuestra la atribución requerida por REP-002. No se modifica esa vista ni los reportes de otros compañeros.
- No se encontraron otras referencias IdVendedor/id_vendedor en los procesos de cotización, orden y facturación que conserven la responsabilidad histórica.

Conclusión: actualmente no hay una relación confiable que permita satisfacer REP-002. No se utilizará el facturador, el creador en BITACORA ni la asignación actual del contacto para inventar responsables históricos.

### Propuesta concreta, pendiente de autorización

1. Incorporar id_vendedor_responsable nullable a COTIZACION y VENTAS. Mantener NULL en registros existentes; no preparar actualizaciones masivas ni atribuciones inferidas. Validar pertenencia empresarial mediante restricciones y validaciones apropiadas al esquema vigente.
2. Para cotizaciones nuevas, capturar explícitamente al vendedor responsable: Administrador selecciona un Vendedor activo, aprobado y de su empresa; un actor con sólo rol Vendedor se asigna a sí mismo, validado en el servidor. Un Administrador que también sea Vendedor conserva la capacidad administrativa de selección. No ampliar los roles autorizados para crear cotizaciones.
3. Validar actividad, aprobación, empresa y asignación/catálogo de rol mediante los mecanismos actuales y sin IDs fijos. La selección del navegador no sustituye la autorización de API/SQL.
4. Conservar la atribución al editar o cambiar de estado la cotización. No introducir por ahora una operación nueva de reasignación comercial. Una vez facturada, el responsable histórico no cambia por editar un contacto, por facturar con otro usuario o por cambios de roles.
5. Copiar el responsable de la cotización a VENTAS durante FacturarOrdenDeVenta, dentro de su transacción. IdUsuario continúa siendo el actor de facturación para conservar la auditoría y contratos existentes. FACTURA obtiene al vendedor por su VENTAS vinculada; no necesita otra columna redundante.
6. Las cotizaciones históricas que ya existan sin responsable podrán continuar su recorrido sin que el facturador sea convertido automáticamente en vendedor. Las ventas independientes sin atribución persistida también permanecerán sin responsable.
7. Presentar esos históricos en un grupo explícito «Sin vendedor identificado», separado de vendedores reales y por moneda. Incluirlo en el consolidado y exportaciones para reconciliar con REP-001, sin asignarlo a personas ni incluirlo al filtrar un vendedor concreto.
8. Conservar ventas de responsables inactivos o que hayan perdido el rol, usando el vínculo histórico. La opción de incluir inactivos afectará la consulta; no habilitará asignaciones nuevas a usuarios inactivos/no autorizados.

Estos puntos son propuesta, no comportamiento ya implementado. En particular, deben aprobarse los campos nuevos, la captura en Ventas y el tratamiento explícito de históricos sin atribución.

### Plan posterior a la autorización

- Añadir las columnas y validaciones al proyecto SQL autoritativo, sin publicar.
- Adaptar únicamente contratos/DA/Flujo/API y páginas Crear/Editar de Ventas necesarios para capturar y conservar al responsable. Registrar las asignaciones dentro de la auditoría existente sin duplicar eventos.
- Crear ObtenerVentasPorVendedor y sus contratos tipados, DA/Flujo/controlador de reporte con Administrador/Contador y empresa obtenida del contexto autenticado.
- Reutilizar de REP-001 fechas inclusivas, facturas Emitida/Pagada, importes históricos brutos, monedas separadas, prevención de multiplicación por detalles/pagos y tratamiento de moneda desconocida. No alterar sus reglas ni consulta.
- Definir una operación vendida como factura vigente, según la etapa facturada de REP-001, conservando una clave de origen para no duplicar etapas. Mostrar conteos por vendedor/moneda y un total vendido por moneda.
- Implementar búsqueda, filtro de vendedor/inactivos, ordenamiento previo a paginar y descarga de todos los resultados filtrados. Ordenar importes dentro de cada moneda para evitar un ranking monetario entre monedas incompatibles.
- Crear /Reportes/VentasVendedor usando reportes.css, .reporte-operativo, _IndicadorReporte, PresentacionReportes, FormatoReporteExcel y DocumentoReportePdf. Habilitar sólo su tarjeta con los roles pertinentes.
- Probar los cinco escenarios oficiales, vendedor diferente del facturador, modificación posterior del contacto, históricos NULL, múltiples roles, inactivos, empresa ajena, facturas no vigentes, duplicación por relaciones, monedas, exportaciones y regresión de REP-001.

Archivos operativos previsiblemente afectados: COTIZACION.sql, VENTAS.sql, RegistrarCotizacion.sql, EditarCotizacion.sql, ObtenerCotizacionPorId.sql y los listados que necesiten devolver la nueva propiedad; FacturarOrdenDeVenta.sql; modelos Cotizacion.cs de API/Web, interfaces y capas CotizacionDA/CotizacionFlujo/CotizacionController según sus contratos; Pages/Ventas/Crear y Editar y sus PageModel. Los cambios de lectura de atribución y edición conservadora se limitarán a ese campo. Además, objetos y archivos nuevos propios de REP-002, registro DI y BD.sqlproj.

### Resultado de esta revisión

Se revisaron el Excel y el código de manera estática. Sólo se actualizó este documento: no se modificó código funcional, SQL, datos ni configuraciones; no se ejecutaron consultas contra la base, publicaciones, commits o push. No se repitieron compilaciones ni pruebas porque todavía no hay una implementación nueva. El permiso solicitado corresponde a la condición expresa de consultar antes de cambiar la estructura o los procesos de Ventas.

## REP-002 — Implementación autorizada

### Estado y alcance

Implementado localmente el reporte y la dependencia de atribución comercial. No se publicó esquema ni se modificó ASEISA_BD. Es necesario sincronizar cambios estructurales y ejecutar una venta nueva completa antes de declarar validación integral.

Ruta: /Reportes/VentasVendedor. Endpoints de reporte: GET /api/Reportes/VentasVendedor, /Catalogos, /Excel y /Pdf. Acceso exclusivo Administrador/Contador, sin cambiar permisos de REP-001 ni de otros reportes. El catálogo operativo GET /api/Cotizacion/Responsables está restringido a Administrador/Vendedor: ser Contador del reporte no concede permiso para registrar operaciones.

### Decisiones de atribución

- Se añadieron id_vendedor_responsable INT NULL a COTIZACION y VENTAS. No hay valor predeterminado ni relleno de históricos. Las columnas se declaran al final de las columnas existentes para coincidir con ALTER TABLE ADD y evitar una reconstrucción por orden de columnas.
- Se añadió UQ_USUARIO_ID_EMPRESA, única no agrupada sobre id_usuario/id_empresa, para respaldar las dos FK compuestas. El usuario ya tenía PK por id_usuario: no se alteran sus identificadores, empresas ni datos. Las FK impiden asociar un responsable de otra empresa, incluso fuera de la interfaz.
- Un Administrador elige explícitamente un vendedor habilitado de su empresa o su propia cuenta si realiza la gestión comercial. La gestión propia se admite por su rol Administrador vigente: no se le agrega el rol Vendedor ni se lo infiere del acto de facturar. No se ofrecen otros administradores sin rol Vendedor como asignaciones nuevas.
- Un usuario con sólo rol Vendedor se asigna a sí mismo al crear. La API rechaza un identificador de otra persona y SQL vuelve a comprobar la autorización. Un Administrador que además sea Vendedor conserva su facultad administrativa de selección.
- En SQL se comprueban identidad empresarial, aprobación, actividad, rol y asignación activos. No se utilizan IDs fijos para estas validaciones.
- Mientras la cotización sea editable en el estado ya permitido por Ventas, puede cambiarse el responsable. La auditoría EDITAR existente guarda el JSON anterior y posterior con la nueva columna; no se duplica el evento.
- CambiarVendedor identifica una solicitud explícita de edición. Solicitudes antiguas o selección vacía conservan la atribución actual. Una reasignación efectiva vuelve a validar al candidato; conservar sin cambios a un responsable que posteriormente quedó inactivo no constituye una asignación nueva.
- EditarCotizacion bloquea una operación con VENTAS vinculada aun si alguien retrocediera su estado. Los triggers de COTIZACION y VENTAS impiden modificaciones ordinarias de la atribución posterior a facturación. No se incluye un flujo de reparación histórica excepcional.
- FacturarOrdenDeVenta copia el responsable de COTIZACION a VENTAS bajo el bloqueo transaccional existente. Conserva NULL en operaciones históricas sin evidencia. FACTURA obtiene la atribución a través de su VENTAS; no requiere otra columna redundante.
- VENTAS.id_usuario y FACTURA.id_usuario siguen identificando al actor que factura. No se usan para atribuir desempeño. Tampoco se utiliza el vendedor actual de CONTACTO ni el autor de BITACORA para completar responsables.
- Se revisaron los puntos de inserción del código activo: RegistrarCotizacion crea la cotización y FacturarOrdenDeVenta crea venta/factura. Los cambios de estado conservan la columna; confirmación, cobros y anulación no escriben el responsable. No se encontraron otros INSERT de COTIZACION o VENTAS en las aplicaciones/proyecto SQL activos.

La FK también impedirá trasladar de empresa a un usuario que conserve operaciones vinculadas. No se implementa un traslado automático ni se mueve documentación comercial.

### Reglas del reporte

- Fuente: una fila por FACTURA Emitida o Pagada vinculada a VENTAS de la misma empresa y a un cliente de esa empresa. No se unen detalles, pagos o asignaciones de rol que puedan multiplicar facturas.
- Operación vendida = una factura vigente. No se suman cotizaciones u órdenes a las facturas. Se conservan los importes históricos de subtotal, descuento, impuesto y total, sin recalcular ni deducir notas de crédito: criterio bruto de REP-001.
- Rango por fecha_emision de factura, con último día completo. Fechas inválidas se rechazan en Web, API/Flujo y SQL; no borran los filtros.
- Agrupación por responsable histórico y moneda. Los importes sin moneda se muestran como no consolidables; no se convierten monedas ni se combinan montos CRC/USD.
- El grupo «Sin vendedor identificado» conserva operaciones sin evidencia de responsable. No se atribuye a una persona, no incrementa el número de responsables identificados y no se mezcla con la selección de un responsable concreto.
- El catálogo ofrece responsables comerciales vigentes y permite consultar propietarios históricos con la opción Incluir inactivos. Usuarios desactivados o que ya no tienen un rol comercial vigente conservan sus ventas al activar esa opción. El reporte jamás reactiva usuarios ni habilita nuevas asignaciones.
- Por defecto se excluyen responsables inactivos, conforme al escenario oficial. Para conciliar el consolidado completo con REP-001 hay que incluirlos y usar el mismo período/filtros equivalentes.
- Búsqueda parcial por nombre del responsable, orden por monto/cantidad/nombre y paginación de grupos. El ranking se aplica dentro de cada moneda; no compara poder adquisitivo entre monedas.
- Excel/PDF consultan todos los grupos filtrados en el orden seleccionado, no sólo la página visible. La pantalla y las exportaciones comparten consulta/contratos y resúmenes.
- Se reutilizan reportes.css, .reporte-operativo, _IndicadorReporte, PresentacionReportes, FormatoReporteExcel, ExcelHelper y DocumentoReportePdf. No se crean plantillas visuales ni infraestructura externa duplicadas.

### Escenarios de aceptación y cobertura

| Escenario oficial | Implementación | Validación realizada y pendiente |
|---|---|---|
| E1 Consolidado por vendedor | Grupos, cantidad de facturas y total por moneda | Contratos HTTP, resúmenes y exportaciones reales; SQL compilado y revisado. Pendiente ejecución con fixture SQL. |
| E2 Vendedor específico activo | Catálogo empresarial y filtro por responsable persistido | Binding Web/API, parámetros tipados y aislamiento de contexto; SQL/FK revisados. Pendiente filtro contra datos instalados. |
| E3 Vendedor sin ventas | Mensaje informativo, conserva filtros y no genera archivo vacío | Cubierto en API y Razor con respuestas simuladas. |
| E4 Incluir inactivos | Catálogo e históricos opcionales, sin nuevas asignaciones | Transmisión del filtro y restricciones SQL verificadas estáticamente; pendiente probar inactivación real en copia aislada. |
| E5 Ordenar monto/cantidad | Ascendente/descendente antes de paginar, dentro de cada moneda | Binding, contratos y orden de salida/exportaciones; pendiente verificar el resultado SQL completo con fixtures. |

También se probaron por HTTP real del host aislado: denegación de roles, elección del responsable propia del Administrador, bloqueo de creación/reasignación manipuladas de un Vendedor y rechazo de identificadores inválidos. La normalización real de CotizacionFlujo conserva al responsable y los cálculos 2 × 15.000 + IVA 13 % = 33.900.

Los hosts de prueba usan transporte/DA simulados y no conectan a SQL Server. Las 39 comprobaciones de SQL/script son estáticas; no demuestran por sí mismas rollback, idempotencia ejecutada, concurrencia o auditoría instalada.

### Resultados y artefactos

- Suite completa de cierre: 964 comprobaciones aprobadas y 0 fallidas. ASEISA: 521; Seguridad: 121; Dapper bancario: 7; CxP: 16; API Reportes/Ventas: 135 (71 previas + 64 nuevas); Razor Reportes: 38 (27 previas + 11 nuevas); JavaScript existente: 70; contratos REP-001: 17; contratos REP-002/script: 39.
- Se adaptó la fixture de creación administrativa para seleccionar explícitamente un responsable. No se eliminaron ni debilitaron los escenarios previos.
- Compilación Release de API/Web, incluidas sus dependencias y páginas Razor: sin errores. Persisten advertencias previas de nulabilidad/using duplicados ajenas a la funcionalidad.
- Compilación real SSDT Sql160: sin errores ni advertencias. Artefacto: %TEMP%/ASEISA-REP002-Sql160/BD.dacpac. SHA-256 final: DA6F3BC0658FE73C7FE986D2F7D9B48557001D8C1180F56EAB45175CBFA5725B. Log: %TEMP%/REP002-sql-build-final.log.
- Script completo validado adicionalmente con ScriptDom SQL160: 0 errores de análisis. Su contenido de módulos se contrasta con el proyecto autoritativo mediante la suite estática para detectar divergencias.
- Se comparó FacturarOrdenDeVenta con HEAD, retirando únicamente la captura/persistencia del responsable: el resto del procedimiento coincide. No se cambian cálculos, estados, inventario, CxC ni asientos.
- Excel real con 25 grupos, hojas Reporte/Resumen/Filtros, monedas separadas, valores numéricos y conciliación del resumen. PDF real de tres páginas renderizado y revisado completo, incluido un responsable inactivo y el grupo sin identificación.
- Se revisó la página en navegador con datos ficticios y ancho de escritorio/reducido, reutilizando el diseño de REP-001. Se cerró el host temporal al finalizar.
- Resultados: %TEMP%/ASEISA-REP002-Cierre/resultados.json. Exportaciones ficticias: %TEMP%/ASEISA-REP002/VentasVendedor.xlsx y VentasVendedor.pdf.

### Script e instrucciones de sincronización

Script preparado y NO ejecutado: scripts/Reportes-ActualizarREP002.sql.

Sí hay cambios estructurales: dos columnas NULL, una clave única auxiliar en USUARIO, dos FK compuestas, dos triggers, una función, procedimientos nuevos y cuatro procedimientos operativos actualizados. No basta con sincronizar sólo ObtenerVentasPorVendedor.

El script valida instancia, base e identificador esperados; requiere confirmar el respaldo (confirmar_respaldo comienza en 0), rechaza una transacción externa y toma un bloqueo de sincronización. Verifica tipos/nullable, reutiliza restricciones equivalentes compatibles y se detiene ante metadatos incompatibles, FK no confiables o datos que incumplan las relaciones. Usa una transacción con rollback y CREATE OR ALTER; no contiene relleno de responsables ni ejecuciones de operaciones comerciales.

La idempotencia está revisada en el código, no ejecutada contra SQL. Debe ensayarse dos veces en una copia aislada antes de usarlo en la base habitual. Si hay restricciones equivalentes con otros nombres, se preservan; revisar esa diferencia de nombres antes de una posterior comparación de esquemas.

Orden recomendado:

1. Revisar las diferencias y respaldar/verificar la base antes de una actualización. Ensayar primero en una copia aislada con conexiones verificadas.
2. Revisar que Schema Compare proponga sólo los objetos esperados. Las columnas nuevas admiten NULL y se agregan al final; no se requiere rellenar históricos ni cambiar PK/tipos existentes. Revisar explícitamente cualquier propuesta de reconstrucción o eliminación inesperada.
3. Elegir una vía controlada: comparación de esquemas revisada o el script preparado. No ejecutar ambas a ciegas. Si se usa el script en una copia, cambiar expresamente nombre/ID/instancia esperados; sus valores por defecto corresponden al destino habitual conocido y deben reconfirmarse.
4. Detener escrituras de las API durante la sincronización. Verificar que no se alteren recuentos de COTIZACION, VENTAS y USUARIO y que las restricciones queden habilitadas/confiables.
5. Reiniciar API/Web con los binarios actualizados. No desplegar sólo la Web antes de los contratos y esquema: el registro administrativo nuevo exige una elección explícita.
6. No utilizar una publicación completa del DACPAC sin revisar diferencias de otros módulos. Este agente no ejecutó ni el script ni Schema Compare ni una publicación.

### Prueba manual imprescindible: venta nueva de principio a fin

Usar usuarios/productos/clientes ficticios en una copia autorizada, con al menos un Administrador y dos Vendedores activos, aprobados y de la misma empresa, y un usuario de otra empresa.

1. Como Administrador, crear una cotización asignada al Vendedor A. Comprobar que el catálogo contiene a los vendedores habilitados y a la propia cuenta del Administrador.
2. Mientras sea editable, cambiarla al Vendedor B. Consultar BITACORA para comprobar un evento EDITAR con el identificador anterior y nuevo, sin duplicación del evento.
3. Como Vendedor, intentar enviar por API un responsable de otra persona y de otra empresa: debe ser rechazado sin escritura. Confirmar una creación propia autorizada. Probar selección de usuario inactivo/no aprobado/asignación o rol desactivados: SQL debe rechazar una asignación nueva.
4. Avanzar por las transiciones existentes hasta Orden de Venta y facturar con un usuario distinto de B. Confirmar la factura mediante el flujo existente.
5. Comprobar que COTIZACION.id_vendedor_responsable y VENTAS.id_vendedor_responsable conservan B; FACTURA referencia esa VENTAS. El id_usuario de facturación sigue siendo el otro actor. REP-002 debe atribuir la factura a B, no al facturador.
6. Comprobar que factura Borrador/anulada no suma y Emitida/Pagada sí. Contrastar moneda, descuento, impuesto y total con REP-001 y con los efectos comerciales/contables existentes, sin repetir operaciones para corregir resultados.
7. Intentar modificar al responsable de la operación facturada: debe rechazarse. Comprobar que no se modificaron facturas, obligaciones, pagos, inventario o asientos por esa solicitud.
8. Probar gestión comercial propia del Administrador mediante selección explícita de su cuenta. Debe aparecer como responsable identificado sin que se agreguen roles ni se use una inferencia del facturador.
9. Inactivar a un responsable ficticio por un flujo autorizado: sus ventas deben aparecer con Incluir inactivos y no debe poder recibir asignaciones nuevas. Cambiar el vendedor actual del contacto no debe mover ventas anteriores.
10. Comprobar históricos NULL en el grupo Sin vendedor identificado; no completarlos automáticamente. Seleccionar un vendedor sin ventas y comprobar el mensaje.
11. Probar rangos, búsqueda, orden ascendente/descendente, monedas, paginación y exportaciones desde una página intermedia; deben incluir todos los grupos filtrados. Probar acceso como Administrador/Contador y denegación al resto.
12. En la copia aislada, comprobar además rollback ante error, concurrencia edición/facturación y aplicación doble del script sin duplicados. Estas pruebas SQL no se ejecutaron en esta entrega.

### Limitaciones y pendientes expresos

- La venta nueva integral, restricciones en ejecución, auditoría, concurrencia y aplicación real del script requieren el esquema sincronizado en un entorno autorizado; no se declaran validadas integralmente.
- Los históricos existentes seguirán sin responsable identificado, incluso si su contacto o autor actual permiten una suposición. Es el comportamiento esperado.
- No se habilita edición ordinaria del histórico facturado ni una reparación masiva. Las ventas independientes antiguas sin cotización también conservan NULL.
- VW_AdHoc_Ventas conserva su implementación previa, cuyo alias Vendedor usa el actor de facturación. REP-002 no utiliza esa vista; no se alteraron reportes ajenos.
- No se implementaron REP-003 a REP-005, no se modificó ASEISA_BD y no se realizaron commits ni push.

### Inventario de archivos de la entrega REP-002

Modificados:

- ASEISA.API/API/Controllers/CotizacionController.cs
- ASEISA.API/API/Program.cs
- ASEISA.API/Abstracciones/Abstracciones.csproj
- ASEISA.API/Abstracciones/Modelos/Cotizacion.cs
- ASEISA.API/BD/BD.sqlproj
- ASEISA.API/BD/dbo/Stored Procedures/EditarCotizacion.sql
- ASEISA.API/BD/dbo/Stored Procedures/FacturarOrdenDeVenta.sql
- ASEISA.API/BD/dbo/Stored Procedures/ObtenerCotizacionPorId.sql
- ASEISA.API/BD/dbo/Stored Procedures/RegistrarCotizacion.sql
- ASEISA.API/BD/dbo/Tables/COTIZACION.sql
- ASEISA.API/BD/dbo/Tables/USUARIO.sql
- ASEISA.API/BD/dbo/Tables/VENTAS.sql
- ASEISA.API/DA/CotizacionDA.cs
- ASEISA.API/Flujo/CotizacionFlujo.cs
- ASEISA.Web/Abstracciones/Abstracciones.csproj
- ASEISA.Web/Abstracciones/Modelos/Cotizacion.cs
- ASEISA.Web/Web/Pages/Reportes/Index.cshtml
- ASEISA.Web/Web/Pages/Ventas/Crear.cshtml
- ASEISA.Web/Web/Pages/Ventas/Crear.cshtml.cs
- ASEISA.Web/Web/Pages/Ventas/Editar.cshtml
- ASEISA.Web/Web/Pages/Ventas/Editar.cshtml.cs
- Compartido/Errores/ErroresSql.cs
- MODULO-REPORTES.md
- tests/Ejecutar-Regresiones.ps1
- tests/ReportesVentas/API/Program.cs
- tests/ReportesVentas/Web/Program.cs
- tests/RevalidacionIdentidad/ASEISA/RevalidacionIdentidad.ASEISA.csproj
- tests/RevalidacionIdentidad/PruebasFlujoLogin.cs

Nuevos:

- ASEISA.API/API/Controllers/VentasVendedorController.cs
- ASEISA.API/Abstracciones/Interfaces/DA/IVentasVendedorDA.cs
- ASEISA.API/Abstracciones/Interfaces/Flujo/IVentasVendedorFlujo.cs
- ASEISA.API/BD/dbo/Functions/EsResponsableComercialVigente.sql
- ASEISA.API/BD/dbo/Stored Procedures/ObtenerResponsablesVenta.sql
- ASEISA.API/BD/dbo/Stored Procedures/ObtenerVentasPorVendedor.sql
- ASEISA.API/BD/dbo/Stored Procedures/ValidarResponsableVenta.sql
- ASEISA.API/BD/dbo/Triggers/ProtegerResponsableCotizacion.sql
- ASEISA.API/BD/dbo/Triggers/ProtegerResponsableVenta.sql
- ASEISA.API/DA/VentasVendedorDA.cs
- ASEISA.API/Flujo/VentasVendedorFlujo.cs
- ASEISA.API/Servicio/ExportadorVentasVendedor.cs
- ASEISA.Web/Web/Modelos/ResponsableVentaVista.cs
- ASEISA.Web/Web/Pages/Reportes/VentasVendedor.cshtml
- ASEISA.Web/Web/Pages/Reportes/VentasVendedor.cshtml.cs
- ASEISA.Web/Web/Pages/Ventas/_ResponsableVenta.cshtml
- ASEISA.Web/Web/Servicios/CatalogoResponsablesVenta.cs
- ASEISA.Web/Web/Servicios/ReportesApiService.VentasVendedor.cs
- Compartido/Reportes/VentasVendedor.cs
- scripts/Reportes-ActualizarREP002.sql
- tests/ReportesVentas/API/PruebasVentasVendedor.cs
- tests/ReportesVentas/rep002-contratos.cjs


### Incidencia de aceptación de COT-20261206-2139 (2026-12-06)

- Verificación de solo lectura: JACP-DESKTOP130 / ASEISA_BD, ID 5. Cotización ID 7, empresa 1, responsable 2, total CRC 15 600, estado Cotización Enviada. Requiere 2 unidades del producto inventariable ID 2 (Producto de prueba B); no hay ninguna fila de EXISTENCIA para este producto. La empresa tiene la bodega ID 1. La validación existente interpreta la ausencia como disponibilidad cero y rechaza antes de ejecutar la transición. No se omitió ni modificó esta validación.
- Defecto corregido: el handler Aceptar de Ventas reemplazaba cualquier respuesta no exitosa por «Error al aceptar la cotización». Ahora utiliza MensajesErrores.Leer para mostrar el mensaje funcional centralizado y sanitizado. Flujo informa que debe verificarse disponibilidad en la bodega de la empresa, sin exponer errores técnicos. Se conservan POST-Redirect-GET y el tratamiento global de autenticación, autorización y errores técnicos.
- Comparación de definiciones instaladas con el proyecto, normalizando espacios y CREATE/CREATE OR ALTER: coinciden AvanzarCotizacionAOrdenDeVenta, ValidarInventarioCotizacion, FacturarOrdenDeVenta, RegistrarCotizacion, EditarCotizacion, ObtenerCotizacionPorId, ValidarResponsableVenta, EsResponsableComercialVigente y ambos triggers ProtegerResponsableCotizacion/ProtegerResponsableVenta. Las columnas id_vendedor_responsable son INT NULL y ambas FK empresariales están habilitadas y confiables. No se necesita Schema Compare ni script SQL por esta corrección.
- El cambio de estado no modifica al responsable. FacturarOrdenDeVenta toma al responsable de COTIZACION y lo copia a VENTAS dentro de la transacción; el actor que factura se conserva separadamente en id_usuario. Los triggers instalados únicamente impiden cambios de atribución histórica. No se agregó una restricción de que el actor sea el responsable.
- No se encontraron archivos persistidos con las trazas de la ejecución manual en las carpetas de las aplicaciones. La causa se determinó contrastando datos y flujo instalado, sin volver a aceptar ni facturar la cotización. No se atribuye a una excepción SQL capturada.
- Validaciones: regresiones aisladas finales en %TEMP%/ASEISA-REP002-Aceptacion-Final/resultados.json: 981 aprobadas, cero fallidas. Incluyen 2 nuevas pruebas Razor con antiforgery, POST y lectura del mensaje tras redirección; 15 pruebas adicionales API/Flujo con DA simulado para inventario insuficiente/suficiente, actor distinto del responsable, roles y aislamiento en aceptación y facturación. Compilación Release de API y Web: cero errores (API: 3 advertencias de paquetes/analizador; Web: cero en compilación incremental). No se ejecutaron integraciones SQL ni escrituras sobre las bases.
- Archivos de esta corrección: ASEISA.Web/Web/Pages/Ventas/Ventas.cshtml.cs; ASEISA.API/Flujo/CotizacionFlujo.cs; tests/RevalidacionIdentidad/PruebasFlujoLogin.cs; tests/ReportesVentas/API/PruebasVentasVendedor.cs; MODULO-REPORTES.md. Se conserva el trabajo previo de REP-002.
- Prueba manual pendiente: reiniciar las aplicaciones con la compilación actual; repetir la aceptación y comprobar el aviso de inventario. En un entorno de prueba autorizado, registrar disponibilidad por el flujo legítimo de Inventario y repetir aceptación y facturación con otro actor autorizado; comparar responsable en cotización, VENTAS y REP-002. No insertar existencias ni cambiar la cotización manualmente para eludir el control. La persistencia real de la atribución durante estas transiciones sigue pendiente de esta prueba integral.


## REP-003 — Ventas por cliente (2026-12-06)

### Fuente oficial y cumplimiento

Fuente: G1_SC603_K_Requerimientos (5).xlsx, hoja Reportes, filas 15–19 (REP-003). Actores: Administrador y Contador. El menú ya contenía una tarjeta deshabilitada, pero no se encontró una implementación operativa de este reporte que pudiera habilitarse directamente. Se reutilizan el servicio HTTP de reportes, su tratamiento de errores, reportes.css, las tarjetas _IndicadorReporte, formatos monetarios, ExcelHelper y DocumentoReportePdf.

| Escenario oficial | Implementación | Validación disponible |
|---|---|---|
| 1. Agrupación por cliente, cantidad de compras y monto acumulado | ObtenerVentasPorCliente agrupa facturas vigentes por id_cliente y moneda; tarjetas globales y por moneda | API/Flujo con DA simulado, contratos SQL y compilación SSDT; integración SQL pendiente |
| 2. Consulta de cliente específico | Catálogo empresarial, IdCliente validado y filtro SQL | Solicitudes HTTP API y Razor reales con dependencias simuladas |
| 3. Cliente sin compras | Catálogo independiente de las facturas; colección vacía y mensaje informativo; sin exportación vacía | Pruebas API y Razor |
| 4. Clasificación por monto descendente | Orden estable dentro de cada moneda; también nombre y número de operaciones; paginación | Pruebas API/contratos y exportación completa |
| 5. Cliente inactivo con historial | Se incluyen inactivos por defecto y se muestra su vigencia actual; exclusión opcional | Pruebas API, catálogo y Razor |

### Reglas y decisiones

- Una compra del cliente equivale a una factura Emitida o Pagada. Se usa FACTURA.fecha_emision, incluyendo ambos extremos del rango por día. Se excluyen Borrador y anuladas, sin volver a sumar cotizaciones, órdenes, detalles ni cobros. No se descuentan notas de crédito: se conserva el criterio bruto de REP-001/REP-002.
- Cliente: VENTAS.id_cliente, unido por empresa a CLIENTE y FACTURA. El actor que factura y el vendedor no determinan al cliente. Se agrupa por identidad, no sólo por nombre.
- Se usan subtotal, descuento, impuesto y total de la factura. Importes DECIMAL, sin recalcular con precios/impuestos actuales. Las monedas se separan, sin conversión ni suma general entre ellas. Moneda vacía se identifica como SIN DOCUMENTAR y sus importes consolidados quedan NULL, sin inventar una moneda.
- Nombre y vigencia de cliente son datos actuales del catálogo y se informa expresamente en Web y exportaciones; el modelo existente no guarda una instantánea de esos datos en FACTURA. No se agregaron columnas ni se modificaron registros históricos o procesos comerciales.
- El catálogo incluye clientes sin ventas; su vigencia se obtiene mediante ESTADO.nombre_estado = Activo, sin IDs fijos. El parámetro de cliente se valida contra el catálogo empresarial en SQL, incluso en exportación. Cliente de otra empresa produce validación, nunca resultados ajenos.
- Acceso exclusivo Administrador/Contador en página, controlador, catálogo y exportaciones. Empresa obtenida del usuario activo; se conserva la revalidación central de identidad existente y no se agregan nuevos permisos.
- SQL toma una sola base temporal de facturas por solicitud; conteos, grupos y resúmenes proceden de ella. Exportar no usa el límite de página, conserva filtros y orden. No se requiere cambiar tablas, triggers, catálogos ni procesos de Ventas.

### Ajustes menores compartidos

FormatoReporteExcel centraliza la creación de hojas y la presentación de Filtros: ajuste de texto, alineación superior y altura calculada después de establecer los anchos. Se aplica a REP-001, REP-002 y REP-003; no cambia datos ni cálculos. CantidadReporte centraliza la concordancia (1 responsable / 2 responsables, 1 operación / 2 operaciones, etc.). REP-002 usa esa concordancia en tarjetas y PDF. DocumentoReportePdf recibe un encabezado de resultados opcional: REP-002 muestra Resultados por responsable y moneda; REP-001 mantiene su encabezado anterior y REP-003 utiliza Resultados por cliente y moneda.

### Archivos nuevos

- Compartido/Reportes/VentasCliente.cs y CantidadReporte.cs (referencias enlazadas en ambas Abstracciones).
- ASEISA.API/Abstracciones/Interfaces/DA/IVentasClienteDA.cs e Interfaces/Flujo/IVentasClienteFlujo.cs.
- ASEISA.API/DA/VentasClienteDA.cs; Flujo/VentasClienteFlujo.cs; API/Controllers/VentasClienteController.cs; Servicio/ExportadorVentasCliente.cs.
- ASEISA.API/BD/dbo/Stored Procedures/ObtenerVentasPorCliente.sql.
- ASEISA.Web/Web/Servicios/ReportesApiService.VentasCliente.cs; Pages/Reportes/VentasCliente.cshtml y .cshtml.cs.
- scripts/Reportes-ActualizarREP003.sql; tests/ReportesVentas/API/PruebasVentasCliente.cs; tests/ReportesVentas/rep003-contratos.cjs.

### Archivos existentes modificados

- ASEISA.API/API/Program.cs: registro DA/Flujo.
- ASEISA.API/Abstracciones/Abstracciones.csproj y ASEISA.Web/Abstracciones/Abstracciones.csproj: contratos compartidos.
- ASEISA.API/BD/BD.sqlproj: inclusión del nuevo procedimiento.
- Compartido/Errores/ErroresSql.cs: traducción controlada de 51701/51702 del nuevo procedimiento.
- ASEISA.API/Servicio/ExportadorAnalisisVentas.cs, ExportadorVentasVendedor.cs y DocumentoReportePdf.cs: utilidades compartidas y ajustes visuales pedidos.
- ASEISA.Web/Web/Pages/Reportes/Index.cshtml: habilita exclusivamente REP-003 y restringe su tarjeta a los roles autorizados; REP-004/REP-005 permanecen fuera del alcance.
- ASEISA.Web/Web/Pages/Reportes/VentasVendedor.cshtml: concordancia en tarjetas.
- tests/ReportesVentas/API/Program.cs; tests/ReportesVentas/Web/Program.cs; tests/Ejecutar-Regresiones.ps1: ejecución de los casos nuevos junto a las regresiones anteriores.
- MODULO-REPORTES.md: esta documentación.

### Compilación y comprobaciones

- API y Web Release: compilación correcta, cero errores. En la recompilación inicial se registraron 89 y 48 advertencias respectivamente, en archivos existentes de otros componentes (nulabilidad, usings y paquetes). No se ocultan ni se corrigen fuera del alcance.
- SSDT/MSBuild de Visual Studio, plataforma temporal Sql160: compilación correcta, sin errores ni advertencias. El proyecto permanente conserva su plataforma original. DACPAC temporal: %TEMP%/ASEISA-REP003-Sql160/BD.dacpac; model.xml confirma Sql160 e inclusión de ObtenerVentasPorCliente. No se publicó.
- ScriptDom Sql160 valida sintaxis del procedimiento y del actualizador (cero errores). El test de contratos comprueba que el script contiene exactamente la definición canónica, sin DML sobre tablas de negocio ni cambios estructurales.
- Suites finales: ver %TEMP%/ASEISA-REP003-Cierre/resultados.json y logs por suite. Las pruebas de reportes alojan controladores/Flujo y Razor reales con dependencias remotas/DA simuladas: no constituyen una prueba integral contra SQL. Los contratos SQL son comprobaciones estáticas complementarias, no ejecución de consultas ni sustituto de la integración.
- Artefactos reales sintéticos: %TEMP%/ASEISA-REP003/VentasCliente.xlsx y VentasCliente.pdf; REP001-Filtros.xlsx; REP002-Filtros.xlsx; REP002-Singular.pdf; VentasCliente-extenso.pdf. No contienen datos extraídos de ASEISA_BD. Se inspeccionó visualmente el PDF estándar, singular de REP-002 y el caso de nombres extensos (8 páginas). Excel abrió las tres muestras en sólo lectura y exportó sus hojas Filtros a PDF sin guardar modificaciones, comprobando que las reglas se leen completas. No se enviaron correos ni se ejecutaron operaciones comerciales.

### Sincronización manual (no ejecutada por Codex)

1. Revise y respalde el destino habitual conforme a su procedimiento. Único objeto SQL nuevo: dbo.ObtenerVentasPorCliente. No hay cambios de columnas, índices, restricciones ni PostDeploy por REP-003.
2. Elija un método: Schema Compare desde ASEISA.API/BD, revisando y seleccionando únicamente el nuevo procedimiento; o scripts/Reportes-ActualizarREP003.sql desde una sesión seleccionada en JACP-DESKTOP130 / ASEISA_BD, ID 5. El script no cambia de base por USE, comprueba instancia/nombre/ID y rechaza transacciones externas. Mantiene @aprobar=0 hasta que usted revise el destino y el respaldo; cambie ese valor a 1 sólo al autorizar su ejecución personal. CREATE OR ALTER dentro de transacción permite repetir la instalación sin duplicar objetos ni tocar datos.
3. No publique todo el DACPAC por este reporte sin revisar diferencias ajenas. No necesita ejecutar el actualizador de REP-002 otra vez.
4. Compile/reinicie API y Web con las fuentes actuales. Ingrese como Administrador o Contador y abra Reportes → Ventas por Cliente (/Reportes/VentasCliente).
5. Seleccione un período con facturas Emitidas/Pagadas. Compare conteos y sumas por moneda con REP-001 usando idénticas fechas y las etapas facturadas; con REP-002 incluya todos los responsables, también inactivos y sin atribución. El total de clientes no se suma entre monedas, pues un cliente puede estar en varias.
6. Pruebe un cliente con varias facturas, uno sin compras, uno inactivo con historial y dos clientes distintos con nombres iguales si dispone de una fixture aislada. Pruebe fechas inválidas, búsquedas, orden ascendente/descendente, paginación y Restablecer. No complete históricos ni cree operaciones en la base habitual sólo para estas pruebas.
7. Exporte Excel y PDF desde una página intermedia; coteje todos los grupos, resúmenes y filtros. Compruebe CRC/USD por separado, texto completo en Filtros, singular/plural y encabezado de REP-002. Compruebe Web en escritorio y móvil.
8. Con identidades y datos de prueba de una copia aislada, intente acceso con roles no autorizados y un IdCliente de otra empresa en API/exportaciones. Deben rechazarse sin revelar datos. Verifique también indisponibilidad de API y moneda histórica no documentada.

Pendiente: ejecutar el procedimiento real y probar el recorrido Web → API → Dapper → SQL después de su sincronización autorizada, además del comportamiento/rendimiento con el volumen real. No se modificó ASEISA_BD, no se publicaron objetos, no se hicieron commits ni push y no se desarrolló REP-004/REP-005.


### Resultados finales de las suites (versión de cierre)

| Suite | Aprobadas | Fallidas |
|---|---:|---:|
| ASEISA (regresiones aisladas) | 523 | 0 |
| Seguridad | 121 | 0 |
| Dapper / Bancos | 7 | 0 |
| Filtros Cuentas por Pagar | 16 | 0 |
| API Reportes REP-001/002/003 | 211 | 0 |
| Razor Reportes REP-001/002/003 | 60 | 0 |
| JavaScript Contabilidad / Compras / Mensajes / Registro / Moneda | 70 | 0 |
| Contratos SQL REP-001 / REP-002 / REP-003 | 17 / 39 / 22 | 0 |
| **Total** | **1086** | **0** |

No hubo pruebas bloqueadas por Windows en este cierre. Las integraciones contra SQL no se ejecutaron, conforme a la restricción de no publicar ni modificar la base. No equivalen a pruebas omitidas de una suite ejecutada: requieren una siguiente validación integral autorizada. Hash SHA256 del DACPAC temporal Sql160: 4B85AD6E929F43C4CA10934F963E6B84DBA0F92349A4A8DD62F315ADD1460D4F.


## REP-004 — Análisis de compras (2026-12-06)

### Fuente y escenarios

Fuente oficial: G1_SC603_K_Requerimientos (5).xlsx, hoja Reportes, filas 21–25. Roles: Administrador y Contador. Se habilita la tarjeta Análisis de Compras del Centro de Reportes, ruta /Reportes/AnalisisCompras. REP-005 permanece deshabilitado y fuera del alcance.

| Escenario oficial | Implementación | Comprobación |
|---|---|---|
| 1. Consulta por empresa y período, cantidad de órdenes, monto comprado y proveedor | Empresa autenticada; detalle por documento, cantidad de órdenes efectivas y monto comprado facturado por moneda | Pruebas HTTP API/Flujo con DA simulado, contratos SQL y SSDT |
| 2. Filtro por proveedor | Catálogo empresarial independiente de las operaciones; validación SQL de pertenencia | API y Razor con filtro individual y combinado |
| 3. Filtro por estados (solicitud, enviada, orden y cancelada) | Selección múltiple, catálogo dinámico por nombre semántico del flujo e IDs obtenidos de ESTADO; incluye Facturada y estados históricos usados en la empresa | API, Razor y contratos SQL; no requiere filas asociadas para mostrar un estado válido |
| 4. Período sin órdenes | Colección vacía, mensaje informativo, sin exportación de archivos vacíos | API y Razor |
| 5. Fechas inconsistentes | ModelState, contrato tipado, Flujo y SQL rechazan rangos inválidos | API y Razor; validación antes de consultar datos |

### Fuentes, compatibilidad y reglas

- Revisión de solo lectura: localhost → JACP-DESKTOP130 / ASEISA_BD, ID 5. Se encontraron 14 documentos en ORDEN_COMPRA: 6 Cancelada, 5 Facturada, 1 Orden de compra, 1 Solicitud de cotizacion y 1 Solicitud enviada. FACTURA_PROVEEDOR contiene 5 facturas con moneda documentada. UQ_FACTURA_PROVEEDOR_ORDEN está habilitada, por lo que cada orden tiene como máximo una factura vinculada. Estas consultas no ejecutaron procedimientos ni generaron auditoría de negocio.
- La tarjeta anterior estaba deshabilitada. ObtenerCompras y ObtenerCompra aportan referencias de estados y relaciones, pero muestran EMPRESA.moneda_base actual; además ObtenerCompras registra auditoría de consulta. No se reutilizan como fuente del nuevo reporte: se crea un procedimiento de lectura para evitar inferir moneda histórica y evitar consultas operativas con efectos laterales.
- El período se aplica a ORDEN_COMPRA.fecha_emision, con ambos días incluidos. Es un análisis de las órdenes emitidas en ese período, no un libro contable ni un informe por fecha de recepción, pago o factura.
- Una fila por ORDEN_COMPRA. La relación con FACTURA_PROVEEDOR es 0..1, validada por orden, empresa y proveedor. No se unen detalles, recepciones, obligaciones ni pagos, de modo que no se multiplican importes. El proveedor también se restringe a la misma empresa.
- TotalRegistros cuenta todos los documentos filtrados (incluye solicitudes y cancelaciones). TotalOrdenes cuenta los estados Orden de compra y Facturada; no presenta solicitudes ni cancelaciones como órdenes efectivas. Ambos conceptos se mantienen separados.
- Monto comprado (facturado) suma exclusivamente las facturas de proveedor vinculadas a documentos no cancelados. Se toman subtotal, descuento, impuesto, total y moneda de FACTURA_PROVEEDOR; no se recalculan con precios o impuestos actuales. Sin factura se muestran los valores guardados en la orden únicamente como importes del documento. No se considera llegada confirmada, una obligación o el nombre del estado como sustituto de una factura documentada.
- ORDEN_COMPRA no almacena moneda histórica. No se agregan columnas ni se modifica el proceso de Compras: sin una factura que documente la moneda, se muestra SIN DOCUMENTAR. Sus valores individuales siguen visibles, sin símbolo atribuido, pero los consolidados de esa categoría son NULL. El reporte indica cuántos documentos tienen esta limitación. No existe un total global que sume monedas incompatibles. No se utiliza el tipo de cambio actual ni se inventa uno histórico.
- Las monedas documentadas se consolidan por separado. Ordenar por importe agrupa primero por moneda para evitar un ranking que compare CRC con USD. Los otros órdenes son fecha, número, proveedor, estado y moneda; IdOrden resuelve empates. El nombre del proveedor es el actual del catálogo y esta limitación se declara en Web, Excel y PDF.
- Estados: se obtienen de ESTADO por los nombres del flujo existente (Solicitud de cotizacion, Solicitud enviada, Orden de compra, Cancelada, Facturada), incluso sin documentos, y se conservan además los estados históricos usados en órdenes de la empresa. No se crean catálogos ni se codifican sus IDs. Los proveedores sin compras y los inactivos también son seleccionables para no ocultar historial.
- Las limitaciones heredadas de facturación manual/contado no se resuelven ni se modifican aquí: una compra sin factura vinculada no se incorpora al monto facturado por inferencia. Si se desea reconstruir moneda histórica o medir compromisos en una moneda común, requerirá una decisión y un cambio independiente previamente autorizado.

### Arquitectura, presentación y seguridad

Se conserva Web → API → Flujo → DA → dbo.ObtenerAnalisisCompras. GET /api/Reportes/AnalisisCompras y sus rutas /Catalogos, /Excel y /Pdf requieren Administrador o Contador, sin caché. La empresa procede del usuario activo, no de un parámetro del navegador; se conserva la revalidación central existente. SQL valida proveedor y estados antes de devolver filas.

Se reutilizan ReportesApiService, ValidarRespuestaAnalisis, reportes.css, _IndicadorReporte, PresentacionReportes, CantidadReporte, ExcelHelper, FormatoReporteExcel y DocumentoReportePdf. No se cambian los cálculos, SQL ni exportadores de REP-001/002/003. La búsqueda es literal por orden, factura y nombre de proveedor; no construye SQL dinámico. Los errores de validación se presentan con el manejo existente y los técnicos conservan su tratamiento centralizado (no se muestran como resultados vacíos).

Excel tiene Reporte, Resumen y Filtros, importes numéricos y símbolos sólo cuando la moneda está documentada. Se ajustan texto y alturas; cada fila identifica su moneda. PDF conserva logo, empresa, indicadores, filtros, reglas, tabla con encabezados repetidos y paginación. Ambas exportaciones solicitan todos los resultados, ignorando únicamente el límite de página y manteniendo filtros y orden. Los nombres contienen reporte, empresa y fecha.

### Archivos nuevos

- Compartido/Reportes/AnalisisCompras.cs: filtros, catálogos, operaciones, resúmenes y presentación específica.
- ASEISA.API/Abstracciones/Interfaces/DA/IAnalisisComprasDA.cs e Interfaces/Flujo/IAnalisisComprasFlujo.cs.
- ASEISA.API/API/Controllers/AnalisisComprasController.cs; DA/AnalisisComprasDA.cs; Flujo/AnalisisComprasFlujo.cs; Servicio/ExportadorAnalisisCompras.cs.
- ASEISA.API/BD/dbo/Stored Procedures/ObtenerAnalisisCompras.sql.
- ASEISA.Web/Web/Servicios/ReportesApiService.AnalisisCompras.cs; Pages/Reportes/AnalisisCompras.cshtml y .cshtml.cs.
- scripts/Reportes-ActualizarREP004.sql.
- tests/ReportesVentas/API/PruebasAnalisisCompras.cs; tests/ReportesVentas/rep004-contratos.cjs.

### Archivos existentes modificados

- ASEISA.API/API/Program.cs: registro de DA y Flujo.
- ASEISA.API/Abstracciones/Abstracciones.csproj y ASEISA.Web/Abstracciones/Abstracciones.csproj: enlace al contrato compartido.
- ASEISA.API/BD/BD.sqlproj: inclusión del procedimiento nuevo.
- Compartido/Errores/ErroresSql.cs: traducción controlada del error de validación 51801.
- ASEISA.Web/Web/Pages/Reportes/Index.cshtml: habilitación y restricción de la tarjeta.
- tests/ReportesVentas/API/Program.cs; tests/ReportesVentas/Web/Program.cs; tests/Ejecutar-Regresiones.ps1: pruebas nuevas junto a las anteriores.
- tests/ReportesVentas/rep002-contratos.cjs: normaliza exclusivamente CRLF/LF al comparar la definición canónica con el script. La suite detectó una diferencia de fin de línea tras el checkout; se comprobó que instrucciones, comentarios y contenido eran idénticos. Se conserva la comparación íntegra de las definiciones y no se modifican los objetos de REP-002 ni se debilitan sus comprobaciones.
- MODULO-REPORTES.md: documentación del cierre.

### Validaciones y artefactos

- API/Web Release compilan sin errores. Última compilación incremental: API 3 advertencias de paquetes/analizador existentes, Web 0 advertencias. La compilación completa inicial de API conserva 89 advertencias preexistentes; no se corrigen módulos ajenos para ocultarlas.
- SSDT/MSBuild de Visual Studio: compilación temporal Sql160 correcta, sin errores ni advertencias. DACPAC: %TEMP%/ASEISA-REP004-Sql160/BD.dacpac. model.xml confirma Sql160 e inclusión del procedimiento; el proyecto permanente no cambia de plataforma. SHA256: B51995A9174DFCE7467397E44AB7980375B2982E8845A1E412522D24A5BA2D79.
- ScriptDom Sql160: cero errores de sintaxis en procedimiento y actualizador. Los contratos verifican que el script incluye la definición autoritativa exacta, sin DML sobre datos de negocio ni cambios estructurales.
- Pruebas API/Flujo y Razor usan aplicaciones reales alojadas con DA/servicios remotos simulados; los controles de cálculo del procedimiento también tienen comprobaciones estáticas. Esto no sustituye ejecutar Dapper/SQL reales. No se publicó ni se ejecutó el procedimiento nuevo en ASEISA_BD.
- Archivos reales sintéticos: %TEMP%/ASEISA-REP004/AnalisisCompras.xlsx y AnalisisCompras.pdf. Se inspeccionaron visualmente las dos páginas del PDF. Excel abrió el XLSX en sólo lectura y exportó sus hojas Reporte y Filtros a PDF sin guardar modificaciones; las reglas extensas se leen completas y los importes conservan su moneda o la advertencia de moneda no documentada. No contienen datos extraídos de la base habitual.

### Sincronización y prueba manual (no ejecutadas)

1. Revise el destino y disponga de respaldo según su procedimiento habitual. Sólo se incorpora dbo.ObtenerAnalisisCompras: no hay nuevas columnas, tablas, índices, restricciones, triggers ni datos de PostDeploy.
2. Elija Schema Compare seleccionando exclusivamente este procedimiento, o scripts/Reportes-ActualizarREP004.sql. El script exige JACP-DESKTOP130 / ASEISA_BD / ID 5, rechaza transacciones externas y mantiene @aprobar=0. Sólo después de revisar destino, contenido y respaldo, cambie personalmente @aprobar a 1 para aplicarlo. Usa CREATE OR ALTER en transacción, por lo que es idempotente y no duplica objetos ni modifica datos.
3. No publique todo el DACPAC ni vuelva a ejecutar actualizadores anteriores sin revisar diferencias ajenas. Compile/reinicie API y Web.
4. Ingrese como Administrador o Contador y abra Reportes → Análisis de Compras. Seleccione un rango por fecha de emisión de órdenes que contenga las compras de prueba.
5. Coteje el detalle con ORDEN_COMPRA y el monto facturado con FACTURA_PROVEEDOR por empresa y moneda. Verifique que las solicitudes y cancelaciones permanezcan visibles según el filtro, pero no incrementen el monto facturado; las órdenes sin factura no deben adquirir la moneda actual de la empresa.
6. Pruebe proveedor individual, proveedor sin operaciones, múltiples estados, estado sin documentos, período vacío, fechas inválidas y búsqueda combinada. Revise ordenamiento, empates, paginación y Restablecer. Compruebe que Exportar desde una página intermedia incluya todos los resultados filtrados, con idénticos importes, resumen y orden en Web/Excel/PDF.
7. Con identidades/fixtures autorizadas en una copia aislada, pruebe roles distintos de Administrador/Contador, proveedor de otra empresa, estados no válidos, empresa manipulada y caída de API. No deben devolver información ajena ni mostrar una falla técnica como reporte vacío. Revise la presentación en escritorio y móvil y el rendimiento con el volumen real.
8. No cree operaciones ni complete moneda histórica manualmente sólo para validar este reporte. Las pruebas integrales Web → API → Dapper → SQL quedan pendientes de la sincronización autorizada; no se declararon ejecutadas.

No se modificaron datos de ASEISA_BD, no se ejecutó el actualizador, no se publicaron cambios, no se realizaron commits/push y no se avanzó con REP-005.


### Resultados finales de REP-004

| Suite | Aprobadas | Fallidas |
|---|---:|---:|
| ASEISA | 523 | 0 |
| Seguridad | 121 | 0 |
| Dapper/Bancos | 7 | 0 |
| Filtros Cuentas por Pagar | 16 | 0 |
| API Reportes REP-001 a REP-004 | 269 | 0 |
| Razor Reportes REP-001 a REP-004 | 82 | 0 |
| JavaScript Contabilidad/Compras/Mensajes/Registro/Moneda | 70 | 0 |
| Contratos SQL REP-001/REP-002/REP-003/REP-004 | 17 / 39 / 22 / 24 | 0 |
| **Total** | **1190** | **0** |

Evidencia: %TEMP%/ASEISA-REP004-Cierre-Final/resultados.json, con logs por suite. No hubo comprobaciones bloqueadas por Smart App Control; las integraciones SQL no se ejecutaron conforme al alcance autorizado. La interrupción temporal por límite de revisión automática de permisos se resolvió antes del cierre y no dejó operaciones pendientes.


## REP-004 — Ajustes exclusivamente visuales (2026-12-07)

- Web y PDF muestran los importes sin moneda histórica únicamente con formato numérico es-CR, sin símbolos ni el texto repetido entre paréntesis. La columna Moneda muestra «Sin documentar»; los criterios originales se conservan sin cambios.
- Sólo se omite la tarjeta de monto facturado SIN DOCUMENTAR cuando su conteo de facturas es cero. Se conserva el indicador de documentos sin moneda histórica. Si existe al menos una factura sin moneda, la tarjeta sigue visible. No se filtran operaciones ni se modifica Resumen; Excel conserva todas sus filas y valores.
- Web reutiliza rep-documento para impedir que el consecutivo se divida. El espaciado y los anchos de las columnas se compactan con reglas CSS limitadas a reporte-compras: proveedor admite ajuste de texto y los importes/consecutivos conservan su integridad. Se mantiene el desplazamiento horizontal de seguridad en pantallas pequeñas.
- Estados: Facturada verde, Cancelada rojo, Orden de compra azul, Solicitud enviada ámbar y Solicitud de cotización gris. Web reutiliza las clases existentes con una variante ámbar exclusiva de REP-004; PDF aplica esos colores al texto de Estado. DocumentoReportePdf incorpora una opción de color por columna, desactivada por defecto: los otros reportes conservan su apariencia.

Archivos de este ajuste: Compartido/Reportes/AnalisisCompras.cs; ASEISA.Web/Web/Pages/Reportes/AnalisisCompras.cshtml; ASEISA.Web/Web/wwwroot/css/reportes.css; ASEISA.API/Servicio/ExportadorAnalisisCompras.cs; ASEISA.API/Servicio/DocumentoReportePdf.cs; tests/ReportesVentas/API/PruebasAnalisisCompras.cs; tests/ReportesVentas/Web/Program.cs; MODULO-REPORTES.md.

Validaciones: 1196 comprobaciones aprobadas, cero fallidas. API Reportes: 273; Razor Reportes: 84; restantes suites: 839. Se conservaron todas las pruebas de cálculo, filtros, permisos, exportación y aislamiento; se añadieron comprobaciones de presentación, tarjeta con cero/una factura, colores y consecutivos. Evidencia en %TEMP%/ASEISA-REP004-Visual-Final/resultados.json y logs. API y Web Release compilan sin errores (última compilación incremental: API 3 advertencias existentes de paquetes/analizador, Web 0).

Se regeneraron Excel y PDF sintéticos en %TEMP%/ASEISA-REP004. Se inspeccionaron visualmente ambas páginas del PDF, comprobando el nuevo texto, la ausencia de la tarjeta vacía, los colores y la alineación. Las verificaciones del XLSX mantienen sus tres hojas, importes numéricos, símbolos por moneda, conciliación y ajuste de Filtros. La Web se verificó mediante Razor real con API simulada y revisión de los estilos; queda la revisión manual en navegador con la resolución de trabajo habitual, especialmente los consecutivos largos y el comportamiento móvil.

No se modificaron cálculos, filtros, reglas, permisos, datos ni objetos SQL. No se requiere sincronización SQL adicional ni ejecutar actualizadores por este ajuste. No se consultó ni modificó la base, no se hicieron commits/push y no se avanzó con REP-005.


## REP-005 — Reporte de existencias (2026-12-07)

### Fuente oficial y cobertura

Fuente: G1_SC603_K_Requerimientos (5).xlsx, hoja Reportes, filas 27–31, y las instrucciones adjuntas de REP-005. Actores: Administrador, Contador y Auxiliar. Se habilita Centro de Reportes → Reporte de existencias, /Reportes/Existencias.

| Escenario | Implementación | Validación ejecutada |
|---|---|---|
| E1. Disponibilidad actual y costo registrado | Consulta de PRODUCTO, EXISTENCIA y BODEGA; una fila por producto/bodega, costo y origen explícitos | API/Flujo con DA simulado, mapeo Dapper aislado, contratos SQL y SSDT |
| E2. Producto específico | Catálogo empresarial e IdProducto validado en SQL | HTTP API y Razor; pruebas de selección ajena |
| E3. Productos sin existencias | Incluye inventariables sin registros, saldo cero y negativo; identifica Sin existencias | API, Razor y contratos SQL |
| E4. Bienes, servicios y combos | Filtro de los tipos del CHECK actual; inventariable determina si corresponde stock | API y Razor; combo con registro directo y combo no inventariable |
| E5. Actualizar tras recepción/entrega/ajuste | Sin caché; cada consulta vuelve a leer la disponibilidad registrada | Consultas HTTP repetidas con cambios sólo en el doble de datos; movimientos reales pendientes en una copia aislada |

### Modelo y decisiones

- Se revisaron PRODUCTO, EXISTENCIA y BODEGA y los procedimientos ObtenerExistencia, RegistrarProducto, RegistrarIngresoProducto, ConfirmarIngresoProducto, RegistrarInventarioFisico y las transiciones de cotización que actualizan disponibilidad. El reporte no llama a procedimientos operativos ni crea movimientos o auditorías con efectos laterales.
- EXISTENCIA dispone de cantidad_disponible y cantidad_reservada. Se muestran ambas directamente, con precisión de hasta cuatro decimales: no se vuelve a restar reservas, órdenes o entregas. No existe una columna independiente de stock físico total que permita afirmarlo como disponible + reservado; no se inventa esa magnitud.
- Por defecto se muestran las bodegas con registros de cada producto, sin generar un producto cartesiano. Un inventariable sin ningún registro válido se incluye con Disponible=0, Reservada=0, TieneRegistro=false y Sin registro de bodega. Al seleccionar una bodega, se incluyen los inventariables sin registro allí con cero y la bodega seleccionada, identificando que no hay registro. Esto no inserta ni materializa filas de EXISTENCIA.
- Los no inventariables tienen Disponible y Reservada NULL, bodega No aplica y estado No aplica. Se muestran una sola vez por producto; un filtro por bodega los excluye porque no están asignados a ninguna. No se confunde No aplica con saldo cero.
- No se encontró una estructura de componentes de combos en el modelo SQL. Los combos inventariables usan exclusivamente su registro directo en EXISTENCIA; los no inventariables muestran No aplica. No se calcula disponibilidad por componentes, ni se modifica el tratamiento operativo de combos.
- Costo registrado: cuando existe una fila de EXISTENCIA, se muestra exclusivamente su costo_promedio (incluido NULL). No se rellena un costo desconocido de bodega con el costo global ni con precio_venta. Sin registro, se puede mostrar PRODUCTO.costo_promedio, identificado expresamente como Catálogo, nunca como costo de una bodega. El costo cero guardado es válido y se distingue de NULL (Sin costo registrado).
- Ni PRODUCTO ni EXISTENCIA documentan moneda del costo. Los costos se presentan con cuatro decimales, sin símbolos monetarios atribuidos. No hay promedio de bodegas, suma de costos, conversión monetaria ni valoración total. Excel conserva los costos como números y declara MonedaCosto=Sin documentar. El nombre, unidad, tipo e inventariable son datos actuales del catálogo: no se simula información histórica.
- Sin existencias significa que el producto inventariable no tiene disponibilidad positiva en ninguna bodega del alcance. Sin filtro de bodega, un producto con saldo positivo en una y cero en otra no se incluye al marcar Sólo sin existencias. Al seleccionar una bodega, se evalúa únicamente esa bodega. Los saldos negativos reales se conservan y se identifican como Sin existencias, sin convertirlos en cero.
- Indicadores de productos distintos: Con existencias, Sin existencias y No aplica son excluyentes dentro del alcance. TotalFilas cuenta combinaciones producto/bodega, no productos. No se suman cantidades de productos con unidades distintas. No existe alerta de stock bajo porque el modelo no registra un umbral.
- Se incluyen productos y bodegas inactivos: el reporte no oculta cantidades registradas por su vigencia actual. La búsqueda usa código o nombre (CHARINDEX literal), sin SQL dinámico. No existen filtros de fechas ni se reconstruyen saldos pasados. El orden se aplica antes de paginar, con desempate por IdProducto/IdBodega.

### Arquitectura, seguridad y componentes reutilizados

Web → ReportesApiService.Existencias → ExistenciasController → ExistenciasFlujo → ExistenciasDA → dbo.ObtenerReporteExistencias. GET /api/Reportes/Existencias y /Catalogos, /Excel, /Pdf requieren exactamente Administrador, Contador o Auxiliar. La empresa se obtiene del usuario activo; se conserva la revalidación central de identidad. Los IDs de producto y bodega se validan contra la empresa antes de consultar. El JOIN también restringe la bodega de cada existencia a esa misma empresa, incluso ante datos inconsistentes.

No se amplían los permisos de Inventario ni de REP-001 a REP-004. Auxiliar puede consultar esta página y sus exportaciones, pero continúa recibiendo 403 en los reportes de ventas/compras reservados a Administrador/Contador.

Se reutilizan contratos enlazados de Abstracciones, ReportesApiService, manejo centralizado de errores, Reportes.css, _IndicadorReporte, ExcelHelper, FormatoReporteExcel y DocumentoReportePdf (incluidos colores por columna y distribución completa de tarjetas). Verde: Con existencias; rojo: Sin existencias; gris: No aplica. Códigos sin saltos y estilos limitados a reporte-existencias. Los nulos se conservan como texto No aplica / Sin costo registrado, nunca como ceros numéricos en exportación.

### Archivos nuevos

- Compartido/Reportes/ExistenciasReporte.cs.
- ASEISA.API/Abstracciones/Interfaces/DA/IExistenciasDA.cs e Interfaces/Flujo/IExistenciasFlujo.cs.
- ASEISA.API/API/Controllers/ExistenciasController.cs; Flujo/ExistenciasFlujo.cs; DA/ExistenciasDA.cs; Servicio/ExportadorExistencias.cs.
- ASEISA.API/BD/dbo/Stored Procedures/ObtenerReporteExistencias.sql.
- ASEISA.Web/Web/Servicios/ReportesApiService.Existencias.cs; Pages/Reportes/Existencias.cshtml y .cshtml.cs.
- scripts/Reportes-ActualizarREP005.sql.
- tests/ReportesVentas/API/PruebasExistencias.cs; tests/ReportesVentas/rep005-contratos.cjs.

### Archivos existentes modificados

- ASEISA.API/API/Program.cs: registro DA/Flujo.
- ASEISA.API/Abstracciones/Abstracciones.csproj y ASEISA.Web/Abstracciones/Abstracciones.csproj: enlace al contrato compartido.
- ASEISA.API/BD/BD.sqlproj: inclusión del nuevo procedimiento.
- Compartido/Errores/ErroresSql.cs: traducción controlada de 51901.
- ASEISA.Web/Web/Pages/Reportes/Index.cshtml: tarjeta y roles de REP-005, conservando restricciones anteriores.
- ASEISA.Web/Web/wwwroot/css/Reportes.css: ajustes específicos de ancho/códigos de REP-005.
- tests/ReportesVentas/API/Program.cs, tests/ReportesVentas/Web/Program.cs y tests/Ejecutar-Regresiones.ps1: incorporación de pruebas a las suites existentes.
- MODULO-REPORTES.md: documentación.

### Validaciones y límites de la evidencia

- API y Web Release compilan con cero errores. Compilación incremental final: API 3 advertencias existentes de paquetes/analizador; Web 0. Las compilaciones completas conservan 89/48 advertencias preexistentes, sin modificar módulos ajenos para ocultarlas.
- SSDT/MSBuild de Visual Studio, plataforma temporal Sql160: cero errores/advertencias, sin cambiar la plataforma permanente. Artefacto: %TEMP%/ASEISA-REP005-Sql160/BD.dacpac; model.xml confirma Sql160 y ObtenerReporteExistencias. SHA256: F433BD87BC7E41D711DA8E38B7F3E9D915F33C37A6B0037EF572BEA8B4994F9F.
- Procedimiento y actualizador pasan ScriptDom Sql160 sin errores. Los contratos verifican definición canónica exacta, seguridad, conservación de nulos, costos y cantidades, ausencia de DML y de cambios estructurales.
- Las pruebas de API/Flujo y Razor usan aplicaciones reales alojadas con DA/servicios simulados. El test Dapper usa un lector en memoria para conservar nulos. Los cambios de disponibilidad de E5 sólo ocurren en el doble de datos. No se ejecutó el procedimiento ni se conectaron estas suites a SQL. Los contratos SQL son pruebas estáticas complementarias, no sustituyen la integración real.
- Artefactos sintéticos reales: %TEMP%/ASEISA-REP005/Existencias.xlsx, Existencias.pdf y Existencias-extenso.pdf. Se inspeccionaron ambas páginas del PDF estándar y el final del caso extenso (9 páginas, 45 filas, sin corte de las últimas filas). Excel abrió Reporte y Filtros en sólo lectura y los exportó a PDF sin guardar cambios; texto de reglas completo, costos numéricos sin símbolo inventado y No aplica / Sin costo registrado preservados. No se extrajeron datos personales ni de ASEISA_BD para esas muestras.
- Las comprobaciones aisladas de REP-004 verifican además su exportador PDF actual y el caso de dos tarjetas, conservando los cambios ya confirmados por el usuario tras reiniciar la API. No se reimplementó ni modificó REP-004 durante esta etapa.

| Suite | Aprobadas | Fallidas |
|---|---:|---:|
| ASEISA | 523 | 0 |
| Seguridad | 121 | 0 |
| Dapper/Bancos | 7 | 0 |
| Filtros Cuentas por Pagar | 16 | 0 |
| API Reportes REP-001 a REP-005 | 364 | 0 |
| Razor Reportes REP-001 a REP-005 | 107 | 0 |
| JavaScript Contabilidad/Compras/Mensajes/Registro/Moneda | 70 | 0 |
| Contratos SQL REP-001/REP-002/REP-003/REP-004/REP-005 | 17 / 39 / 22 / 24 / 30 | 0 |
| **Total** | **1340** | **0** |

Evidencia final: %TEMP%/ASEISA-REP005-Cierre/resultados.json y logs. No hubo bloqueos de Smart App Control. Quedan pendientes las integraciones contra SQL real, la prueba visual Web en el navegador/resoluciones del usuario y la evaluación de rendimiento con el volumen habitual.

### Sincronización manual (no ejecutada)

1. Revise destino y respaldo conforme al procedimiento habitual. No hay cambios de tablas, índices, restricciones, catálogos ni movimientos. Único objeto nuevo: dbo.ObtenerReporteExistencias.
2. Elija Schema Compare seleccionando exclusivamente ese procedimiento, o scripts/Reportes-ActualizarREP005.sql. El script mantiene @aprobar=0, valida JACP-DESKTOP130 / ASEISA_BD / ID 5 y rechaza transacciones externas. Sólo después de revisar contenido, destino y respaldo, cambie personalmente @aprobar a 1. CREATE OR ALTER en transacción permite repetir la instalación sin duplicar objetos ni modificar existencias.
3. No publique todo el DACPAC ni vuelva a ejecutar actualizadores de reportes anteriores por REP-005. Detenga y compile/reinicie ASEISA.API y ASEISA.Web en la configuración que utilice Visual Studio; las compilaciones de validación de Codex son Release y no sustituyen reiniciar una API Debug que siga cargada.
4. Con Administrador, Contador y Auxiliar, abra Reportes → Reporte de existencias. Compare Disponible, Reservada y Costo contra el registro de EXISTENCIA de la misma empresa/producto/bodega. Si no hay fila, verifique el cero de disponibilidad y el origen Catálogo del costo, cuando exista.
5. Pruebe producto específico, los tres tipos, bodega individual, Sólo sin existencias y búsqueda combinada. Compruebe un producto con dos bodegas/costos diferentes, uno con cantidad cero, uno sin registros, un costo NULL y un costo cero guardado. Los servicios no inventariables y combos no inventariables deben mostrar No aplica; un combo inventariable sólo usa su stock directo.
6. Ordene y pagine; exporte desde una página intermedia. Excel debe contener Reporte/Resumen/Filtros y todos los resultados en el mismo orden; PDF debe mantener logo, indicadores, criterios, colores y encabezados repetidos. No compare cantidades o costos sumados entre productos de unidades/monedas desconocidas.
7. En una copia sintética aislada previamente autorizada, registre una recepción, entrega y ajuste por los flujos normales de Inventario y actualice el reporte. Debe leer el saldo resultante, sin ejecutar movimientos propios ni aplicar descuentos adicionales. No realice movimientos artificiales en ASEISA_BD para validar E5.
8. En esa copia, pruebe selección de producto/bodega de otra empresa, IDs inválidos y roles Vendedor/Cliente/Superadministrador en consulta, catálogo y exportaciones. Deben rechazarse sin datos ajenos. Auxiliar debe seguir sin acceso a los reportes restringidos ni adquirir permisos operativos de Inventario. Revise también indisponibilidad de API y comportamiento en escritorio/móvil.

No se modificó ASEISA_BD ni Aseisa_Pruebas, no se ejecutaron actualizadores, publicaciones o movimientos, no se crearon tablas ni dependencias externas y no se hicieron commits/push. No se avanzó con otras historias.


## Revisión del Centro de Reportes y navegación (2026-12-07)

### Hallazgos y correcciones

- El catálogo visual tenía tarjetas repetidas de Estado de Resultados, Balance de Comprobación y Cuentas por Cobrar: aparecían tanto disponibles como pendientes. Se eliminaron únicamente las entradas duplicadas desactualizadas, conservando las páginas y accesos disponibles existentes.
- Finanzas y Contabilidad: Balance General, Estado de Resultados, Balance de Comprobación, Libro Mayor, Flujo de Efectivo y Reporte Fiscal (pendiente).
- Ventas y Cuentas por Cobrar: REP-001, REP-002, REP-003 y Cuentas por Cobrar. Se retiró Cuentas por Pagar de esta categoría.
- Compras e Inventario: REP-004, Cuentas por Pagar, REP-005, Movimientos de Inventario (pendiente) y Trazabilidad de Producto (pendiente).
- Herramientas Avanzadas: Reportes Ad-Hoc y Tablas Dinámicas (pendiente).
- Resultado: 17 tarjetas únicas, 13 disponibles y 4 pendientes, cada una en una sola categoría. Reporte Fiscal, Movimientos de Inventario, Trazabilidad de Producto y Tablas Dinámicas conservan Próximamente y no generan enlaces activos. No se implementaron funcionalidades pendientes del compañero.
- Cinco páginas carecían de regreso al centro: Balance General, Libro Mayor, Flujo de Efectivo, Cuentas por Pagar y Reportes Ad-Hoc. Se agregó el control común y se unificaron los regresos existentes en las otras ocho páginas.
- Las 13 páginas de reportes existentes utilizan una única instancia de _VolverCentroReportes. El botón es un enlace local generado por Razor hacia /Reportes/Index (ruta canónica /Reportes), independiente del historial del navegador y sin JavaScript. Mantiene foco visible, separación entre icono/texto y estilo secundario consistente.
- Se mantienen roles, rutas, servicios, cálculos, exportaciones y criterios de disponibilidad monetaria. Los enlaces de REP-001 a REP-004 continúan limitados en el centro a Administrador/Contador y REP-005 a Administrador/Contador/Auxiliar. No se añaden políticas globales ni se aborda SES-008.
- Ajuste responsivo exclusivo del encabezado del centro: permite que la etiqueta Reportes disponibles pase a otra línea sin desbordar el texto en pantallas estrechas. No se rediseña el layout global.

### Archivos de esta revisión

- ASEISA.Web/Web/Pages/Reportes/Index.cshtml: catálogo sin duplicados, ubicación y orden; secciones identificables por categoría.
- ASEISA.Web/Web/Pages/Shared/_VolverCentroReportes.cshtml (nuevo): navegación reutilizable.
- ASEISA.Web/Web/Pages/Reportes/AnalisisVentas.cshtml, VentasVendedor.cshtml, VentasCliente.cshtml, AnalisisCompras.cshtml y Existencias.cshtml: regreso mediante el componente compartido.
- ASEISA.Web/Web/Pages/Reportes/BalanceGeneral.cshtml, EstadoResultados.cshtml, BalanceComprobacion.cshtml, ReporteLibroMayor.cshtml, ReporteFlujoEfectivo.cshtml, ReporteCuentasPorCobrar.cshtml, ReporteCuentasPorPagar.cshtml y ReporteAdHoc.cshtml: mismo componente, sin cambios de modelos o negocio.
- ASEISA.Web/Web/wwwroot/css/Reportes.css: estilos del botón común y encabezado del centro.
- tests/ReportesVentas/Web/Program.cs: comprobaciones HTTP/Razor de tarjetas, categorías, pendientes, regresos y permisos existentes.
- tests/ReportesVentas/navegacion-reportes.cjs (nuevo) y tests/Ejecutar-Regresiones.ps1: verificación de unicidad, categorías, páginas disponibles, presencia única del componente y opciones pendientes.
- MODULO-REPORTES.md: esta documentación.

### Validaciones

- Suite general: 1391 comprobaciones aprobadas, cero fallidas. Incluye las regresiones previas (API 364, Razor 117), 41 comprobaciones nuevas de catálogo/navegación y las restantes suites de seguridad, cálculos y contratos. Evidencia: %TEMP%/ASEISA-Reportes-Navegacion-Cierre/resultados.json y logs. Tras el último ajuste CSS del encabezado se repitió la suite Razor (117 aprobadas).
- Web Release compila sin errores; compilación incremental final sin advertencias. No se modificó SQL y no fue necesario recompilar/publicar la base de datos por esta revisión.
- Se verificó que los trece enlaces disponibles apunten a páginas Razor existentes; todas tienen exactamente un regreso. Los nuevos tests HTTP alojan Razor real con servicios ficticios para REP-001 a REP-005; no conectan a las API habituales ni a SQL.
- Revisión visual en Chrome headless con un perfil temporal y servidor loopback de prueba, usando sólo datos simulados: centro de reportes en escritorio y ancho reducido, y botón de regreso en REP-004. Capturas en %TEMP%/ASEISA-Reportes-Vista-b5dc01e33b4c409a82aa27bab88f12a6/. Se conservó el diseño y la distribución de tarjetas.
- Los otros ocho reportes tienen revisión estática de ruta/control y compilación de sus vistas; no se volvieron a validar sus cálculos o consultas reales de los compañeros. Se recomienda recorrer los trece reportes con las sesiones habituales y comprobar el regreso al centro, especialmente páginas sin resultados o con filtros aplicados.

No hay cambios SQL que sincronizar por este trabajo. Basta recompilar/reiniciar ASEISA.Web y recargar el navegador. Para futuros reportes, reutilice _VolverCentroReportes, registre una sola tarjeta en la categoría correspondiente y cambie su disponibilidad sólo después de implementar y validar la funcionalidad, actualizando las comprobaciones del catálogo.

No se modificaron bases, configuraciones permanentes, API, permisos ni procesos operativos; no se hicieron commits ni push y se conservó el trabajo local previo de REP-005.


### Botones de exportación uniformes (2026-12-07)

REP-001 a REP-005 utilizan fondo sólido verde para «Exportar a Excel» y rojo ASEISA para «Exportar a PDF», con texto/iconos claros, separación y peso de letra consistentes. La barra admite ajuste a otra fila en espacios estrechos. Los otros reportes ya tenían Excel sólido; en Ad-Hoc se cambia «Exportar Reporte» por «Exportar a Excel». No cambian rutas, handlers, filtros, permisos ni archivos exportados.

Archivos: Pages/Reportes/AnalisisVentas.cshtml, VentasVendedor.cshtml, VentasCliente.cshtml, AnalisisCompras.cshtml, Existencias.cshtml y ReporteAdHoc.cshtml; wwwroot/css/Reportes.css; MODULO-REPORTES.md (dentro de ASEISA.Web/Web salvo este documento). Validación: 117 pruebas Razor aprobadas y compilación Web Release correcta, cero advertencias/errores. Logs: %TEMP%/ASEISA-Reportes-Botones-Web.log y ASEISA-Reportes-Botones-build.log. Sin cambios SQL, datos, commits o push.

## Integración del panel principal y Configuración general — 7 de diciembre de 2026

Se integró el panel empresarial reutilizando los criterios de REP-001 y REP-004. No se modificaron los cálculos, procedimientos ni exportaciones de los reportes, ni se implementó SES-008.

### Navegación y configuración

- Se retiró el enlace independiente de Compras del menú lateral; continúa en Operaciones.
- Configuración general centraliza los accesos existentes. Usuarios lleva a /Usuarios/Index únicamente para Administrador.
- El centro incorpora términos y métodos de pago para Administrador; impuestos, diarios, períodos, cuentas y distribuciones para Administrador/Contador/Auxiliar; parámetros para Administrador/Contador. Los destinos mantienen sus validaciones y autorizaciones propias.
- Datos de la empresa se informa como ámbito exclusivo de plataforma: no se habilitó un enlace empresarial ni un CRUD nuevo. La superadministración conserva su navegación.
- Se retiraron el contador estático y los mensajes de integración del panel. La etiqueta de desarrollo sólo se renderiza en Development. Las tarjetas restringidas no se presentan como funcionalidades futuras.

### Consulta y criterios

GET /api/PanelPrincipal y GET /?handler=Datos usan identidades revalidadas. La API resuelve empresa desde el actor y permisos desde sus roles; no acepta empresa ni banderas de acceso del navegador. No hay caché entre solicitudes ni cambios en conexiones/configuración. Web usa el servicio HTTP y los errores centralizados; una consulta fallida elimina los valores anteriores y permite reintentar.

- Ventas del mes: una fila por FACTURA, estados nombrados Emitida/Pagada, fecha de emisión dentro del mes calendario. Incluye impuestos en el total del documento; no suma cotizaciones, órdenes, líneas ni pagos como ventas adicionales.
- Compras del mes: FACTURA_PROVEEDOR vinculada a ORDEN_COMPRA de la misma empresa y proveedor, orden no cancelada, fecha de emisión de la orden dentro del mes, siguiendo REP-004. No representa la fecha del pago ni de recepción. La unicidad existente por orden evita multiplicación.
- Los importes se separan por moneda histórica del documento. SIN DOCUMENTAR conserva la cantidad de documentos y un total nulo; no toma la moneda actual de la empresa ni mezcla sus importes.
- Pendientes: facturas Emitidas/Pagadas con saldo pendiente mayor que cero, de cualquier antigüedad. Productos: estado nombrado Activo.
- Gráfico SVG sin nuevas dependencias: seis meses calendario incluido el actual, ceros explícitos entre meses sin operaciones, escala independiente y desglose accesible por moneda. Sin ventas, se informa ausencia de datos. El mes se determina con la fecha local del servidor API, como los filtros actuales.
- Actividad: últimos diez eventos persistidos en BITACORA de la empresa, restringidos mediante listas de tablas/acciones. Devuelve sólo módulo, acción predefinida, referencia numérica y fecha. No devuelve valores anteriores/nuevos, JSON, actor, correos, tokens ni descripciones libres. Si una operación histórica no tiene evento compatible no se fabrica actividad.
- Se usan permisos conservadores: indicadores financieros y actividad financiera sólo Administrador/Contador; productos para los roles existentes del endpoint de consulta de productos; actividad de inventario sólo Administrador/Contador/Comprador. Se acumulan roles sin ampliar los permisos de módulos ni establecer una política SES-008.

### Archivos de esta integración

| Área | Archivos creados o modificados |
|---|---|
| Contratos | Compartido/PanelPrincipal.cs; Compartido/Errores/ErroresSql.cs; Abstracciones.csproj de API y Web |
| API | API/Controllers/PanelPrincipalController.cs; API/Program.cs |
| Capas | Abstracciones/Interfaces/DA/IPanelPrincipalDA.cs; Abstracciones/Interfaces/Flujo/IPanelPrincipalFlujo.cs; DA/PanelPrincipalDA.cs; Flujo/PanelPrincipalFlujo.cs (en ASEISA.API) |
| SQL | ASEISA.API/BD/dbo/Stored Procedures/ObtenerPanelPrincipal.sql; ASEISA.API/BD/BD.sqlproj; scripts/Panel-Actualizar.sql |
| Web | Pages/Index.cshtml y .cshtml.cs; Pages/Shared/_Layout.cshtml; Pages/Configuracion/Index.cshtml y .cshtml.cs; Modelos/CentroConfiguracion.cs; Servicios/PanelPrincipalApiService.cs; Program.cs (en ASEISA.Web/Web) |
| Presentación | ASEISA.Web/Web/wwwroot/js/panel-principal.js; ASEISA.Web/Web/wwwroot/css/dashboard-inicio.css |
| Pruebas | tests/ReportesVentas/API/PruebasPanelPrincipal.cs y Program.cs; tests/ReportesVentas/Web/Program.cs; tests/PanelPrincipal/panel.cjs; tests/RevalidacionIdentidad/ASEISA/RevalidacionIdentidad.ASEISA.csproj; tests/Ejecutar-Regresiones.ps1 |
| Documentación | MODULO-REPORTES.md |

### Validación realizada

- API y Web Release: compilación correcta, cero errores; permanecen advertencias previas del repositorio (89 API y 48 Web en la compilación inicial). Ninguna advertencia nueva atribuida al panel.
- SSDT: reconstrucción Sql160 correcta y DACPAC generado en %TEMP%/ASEISA-Panel-Sql160/BD.dacpac. No se cambió permanentemente el proveedor del proyecto ni se publicó el artefacto.
- Suite aislada completa: 18 suites, 1.508 comprobaciones aprobadas, cero fallidas. Incluye 44 comprobaciones nuevas de API, 50 de Web y 23 de JavaScript/contratos SQL. Los resultados están en %TEMP%/ASEISA-Panel-Cierre/resultados.json.
- Pruebas HTTP con controladores y páginas Razor reales, DA/API simuladas: empresa no manipulable, permisos por rol/multirrol, ausencia de datos, contratos por moneda, 401/403/503, no caché y navegación de plataforma. No constituyen integración SQL real.
- JavaScript con DOM simulado: carga, gráficos, información vacía, fallo y reintento, eliminación de datos anteriores y renderizado seguro como texto. Los contratos SQL se revisan estáticamente; no prueban la ejecución del procedimiento.
- Revisión visual en Chrome de escritorio y móvil (390 px), con respuestas sintéticas locales: panel y centro sin desbordamiento horizontal. Capturas en %TEMP%/ASEISA-Panel-Visual. No se usaron datos ni credenciales reales.
- Comprobador del esquema: 38 enlaces, fuente SQL única, destinos protegidos. No se ejecutaron pruebas SQL con escrituras ni se alteraron bases.

### Sincronización y pruebas manuales pendientes

1. Revisar scripts/Panel-Actualizar.sql: sólo contiene CREATE OR ALTER de dbo.ObtenerPanelPrincipal; confirma instancia JACP-DESKTOP130, ASEISA_BD, ID 5; @aprobar permanece en 0. No incluye tablas, catálogos ni modificaciones de datos. Puede sincronizar exclusivamente ese procedimiento mediante comparación de esquemas en lugar del script; no es necesario publicar todo el DACPAC.
2. Aplicar personalmente el mecanismo revisado en el entorno autorizado. El script es transaccional e idempotente. No se ejecutó durante esta implementación.
3. Reiniciar API y Web con las compilaciones nuevas. No basta con recargar el navegador si sigue ejecutándose un proceso anterior.
4. Comparar ventas del mes con REP-001 para Emitida/Pagada y el mismo rango, y compras con REP-004 por fecha de emisión de orden, considerando sólo filas con factura y excluyendo canceladas; verificar cada moneda por separado. Confirmar documentos sin moneda sin consolidación ficticia.
5. Contrastar pendientes con facturas vigentes con saldo (incluyendo antiguas) y productos con el catálogo Activo de la empresa.
6. Comprobar seis meses y ceros, empresa sin movimientos, meses previos/diciembre-enero y más de una moneda. Confirmar que una segunda empresa no vea datos ni eventos de la primera.
7. Probar Administrador, Contador, Auxiliar, Comprador, Vendedor, Cliente y multirrol; revisar permisos existentes de cada destino. Verificar que Superadministrador siga en Plataforma.
8. Detener temporalmente la API sólo en el entorno de pruebas: el panel debe informar indisponibilidad y limpiar indicadores, sin bloquear enlaces a módulos ni mostrar valores previos. Reanudar y pulsar Reintentar. Probar también sesión revocada y acceso denegado.
9. Verificar navegación de Usuarios y todos los accesos del centro, presentación móvil, teclado y etiqueta de entorno en Development frente a Production.

Limitación: la coincidencia cuantitativa con las bases y auditorías reales está pendiente de estas pruebas; no se consultó ni modificó ASEISA_BD. No hay cambios estructurales ni cambios en procesos comerciales, autenticación o sesiones. No se realizó commit ni push.

## Panel y bitácora empresarial: segunda fase — 7 de diciembre de 2026

Esta sección sustituye las reglas de presentación y actividad de la primera fase donde difieran. No modifica las reglas de REP-001 a REP-005 ni implementa SES-008.

### Cambios y decisiones

- Una sola entrada Usuarios y accesos, en Sistema, hacia /Usuarios/Index para Administrador. Se elimina Administración del menú y el duplicado de Usuarios en General; se conserva Configuración general. Cada destino aparece una sola vez en el menú; las tarjetas siguen siendo accesos del panel, no un segundo menú lateral.
- Nueva Bitácora de operaciones en Sistema y ruta /Sistema/Bitacora, sólo Administrador/Contador. Plataforma mantiene su bitácora independiente. No hay acciones de escritura ni endpoints POST/PUT/DELETE empresariales nuevos.
- El resaltado selecciona como máximo un enlace, normaliza /Index y /, contempla subrutas y actualiza anclas. Las categorías conservan sus identificadores. Tras la primera consulta asíncrona, una ancla inicial se vuelve a alinear para evitar desplazamientos incorrectos al crecer los gráficos; los reintentos posteriores no provocan saltos.
- Se retira el chip del contenido. La única indicación del entorno queda en el pie del menú mediante Environment Development.
- Actividad: hasta cinco eventos, diseño compacto, referencias comerciales verificadas y enlace Ver más sólo para quienes pueden abrir la bitácora. Administrador recibe los eventos admitidos de su empresa; Contador sólo los financieros/contables, como la consulta completa; Comprador puede ver actividad de inventario autorizada sin acceso directo a la bitácora. Auxiliar puede consultar la dona de REP-005, sin recibir actividad operativa ni acceso a la bitácora. Se conserva el resto de visibilidad existente sin extender permisos.
- Los gráficos reutilizan SVG locales: no había una librería gráfica establecida. No se incorpora Chart.js, CDN ni dependencia adicional. Incluyen leyendas, cantidades/porcentajes, ayudas nativas SVG y desglose textual accesible. El gráfico comercial permite seleccionar moneda para no acumular gráficos verticalmente.

### Fuentes y reglas de los gráficos

- Se mantienen los cuatro indicadores de la primera fase, su grano, aislamiento y criterios de importes. Ventas: una fila por factura Emitida/Pagada. Compras: una fila por factura de proveedor y orden no cancelada, fecha de emisión de la orden, igual a REP-004. Ahora se consulta también el semestre de compras.
- Líneas: seis meses calendario incluido el actual; unión de monedas de ventas y compras, con ceros para meses o una serie sin operaciones dentro de la misma moneda. Escala compartida entre ambas series de una moneda, nunca entre monedas. Documentos sin moneda histórica no se convierten ni consolidan. Las ayudas y el detalle indican mes y año.
- Facturación: documentos vigentes Emitida/Pagada emitidos en el mes consultado. Categorías excluyentes por saldo: Pagadas (sin saldo), Pendientes de cobro (saldo positivo). Un saldo negativo se presenta excepcionalmente como Por revisar; esa categoría no se muestra cuando es cero. No se confunde la cantidad mensual con el indicador de pendientes de cualquier antigüedad. Se muestran cantidades, no importes de monedas mezcladas.
- Inventario: alcance del catálogo completo de REP-005, no sólo productos activos. Cada producto cuenta una vez: inventariable con saldo disponible positivo en alguna bodega propia; inventariable sin saldos positivos; no inventariable. No se restan reservas otra vez ni se compensan saldos de bodegas para alterar el criterio de REP-005. El indicador Productos activos continúa usando el estado Activo; ambos alcances se explican en pantalla.
- Se pospone la comparación monetaria CxC/CxP: esas tablas no almacenan moneda propia y CxC se relaciona con venta, no con factura; una venta puede tener varias facturas. No se infiere una relación histórica única ni se utiliza la moneda actual de la empresa. No se modificaron estructuras ni procesos para forzar ese gráfico opcional.

### Seguridad y alcance de la bitácora

Recorrido: Razor → BitacoraOperacionesApiService → GET /api/BitacoraOperaciones → Flujo → DA → dbo.ObtenerBitacoraOperaciones. El endpoint utiliza la revalidación vigente, resuelve la empresa desde el actor y decide en servidor si el alcance es exclusivamente financiero. Los parámetros del navegador no pueden cambiar empresa ni ese alcance.

La vista dbo.VW_BitacoraEmpresarialSegura es compartida por la bitácora y los últimos eventos. Requiere empresa explícita, usuario empresarial de esa misma empresa y ausencia de ámbito objetivo de plataforma. Excluye actores de plataforma, registros sin empresa, tablas/acciones no reconocidas y lecturas/consultas. Si el actor cambió de empresa o no puede comprobarse su atribución actual, el evento se excluye conservadoramente. No se inventan actores ni eventos.

Se proyectan exclusivamente fecha, nombre de cuenta actual del responsable, módulo, operación con etiqueta predefinida, descripción segura y referencia comercial cuando existe una relación verificable dentro de la empresa. Nunca se leen ni se devuelven valor_anterior/valor_nuevo, JSON de auditoría, credenciales, tokens, correos, SQL o descripciones libres. Los identificadores internos de eventos no salen de la consulta pública. El identificador del usuario sólo se usa en el catálogo autorizado del filtro. No se presenta el nombre de cuenta actual como una instantánea histórica.

Se reconocieron también los eventos reales de registro/edición de usuarios, cobro de factura, facturación a crédito de compras, apertura/cierre de períodos y corrección/reversión contable. Las recepciones auditadas bajo ORDEN_COMPRA se clasifican como Inventario. Las referencias se enlazan a facturas, órdenes, cotizaciones, ventas y números de asientos con condición de empresa; no se extraen referencias desde JSON privado.

Filtros por período, usuario, módulo, operación y búsqueda; ordenamiento permitido por fecha, usuario, módulo, operación o referencia; paginación estable con desempate interno por evento. Catálogos y filas usan el mismo alcance autorizado. La consulta no genera auditorías adicionales. Errores y fallos de transporte mantienen los mecanismos centralizados; no se presentan como ausencia de datos.

Limitaciones: la vista es una proyección segura de eventos admitidos, no un visor exhaustivo de toda BITACORA. No crea eventos para operaciones que antes no se auditaban. Puede haber dos eventos legítimos de distintas entidades para una operación comercial; se conservan los registros originales. El seguimiento histórico de nombres de usuarios y la política definitiva de permisos quedan fuera del alcance. Con volúmenes altos será necesario medir el plan real antes de proponer índices; no se añadieron índices sin evidencia.

### Archivos de la segunda fase

| Área | Archivos nuevos o modificados |
|---|---|
| Contratos | Compartido/BitacoraOperaciones.cs; Compartido/PanelPrincipal.cs; Compartido/Errores/ErroresSql.cs; Abstracciones.csproj de API y Web |
| API | API/Controllers/BitacoraOperacionesController.cs; API/Program.cs (ASEISA.API) |
| Flujo y DA | Abstracciones/Interfaces/DA/IBitacoraOperacionesDA.cs; Abstracciones/Interfaces/Flujo/IBitacoraOperacionesFlujo.cs; DA/BitacoraOperacionesDA.cs; Flujo/BitacoraOperacionesFlujo.cs; DA/PanelPrincipalDA.cs; Flujo/PanelPrincipalFlujo.cs (ASEISA.API) |
| SQL | BD/dbo/Views/VW_BitacoraEmpresarialSegura.sql; BD/dbo/Stored Procedures/ObtenerBitacoraOperaciones.sql; BD/dbo/Stored Procedures/ObtenerPanelPrincipal.sql; BD/BD.sqlproj (ASEISA.API); scripts/Panel-Actualizar.sql |
| Web | Pages/Sistema/Bitacora.cshtml y .cshtml.cs; Servicios/BitacoraOperacionesApiService.cs; Pages/Shared/_Layout.cshtml; Pages/Index.cshtml; Program.cs; wwwroot/js/aseisa-layout.js; wwwroot/js/panel-principal.js; wwwroot/css/dashboard-inicio.css (ASEISA.Web/Web) |
| Pruebas | tests/ReportesVentas/API/PruebasBitacoraOperaciones.cs, PruebasPanelPrincipal.cs y Program.cs; tests/ReportesVentas/Web/Program.cs; tests/PanelPrincipal/fase2.cjs y panel.cjs; tests/Ejecutar-Regresiones.ps1 |
| Documentación | MODULO-REPORTES.md |

### Validaciones y publicación manual

- API y Web Release: cero errores; se mantienen las advertencias previas del repositorio (89 API y 48 Web en las compilaciones iniciales). Los proyectos se recompilaron también durante las suites.
- SSDT Sql160: compilación del modelo completa, DACPAC actualizado en %TEMP%/ASEISA-Panel2-Sql160/BD.dacpac, sin cambio permanente del proveedor del proyecto. Se comprobó la presencia de los tres objetos en el modelo.
- Ejecución final: 19 suites, 1.621 comprobaciones aprobadas y cero fallidas. Resultados y logs: %TEMP%/ASEISA-Panel2-Entrega/resultados.json. Incluye Seguridad, identidad, regresiones de los reportes anteriores, controles HTTP de la bitácora, Web real con API simulada y pruebas JavaScript/contratos SQL. No son integraciones con SQL real.
- Pruebas nuevas: roles autorizados/no autorizados, empresa/alcance no manipulables, filtros y ModelState, fechas inválidas, paginación, 401/403/503, denegación de métodos de escritura, cinco actividades, contratos sin campos sensibles, monedas, ceros, donas, ausencia de datos, limpieza ante fallos, reintentos y anclas tras carga asíncrona.
- Navegador Chrome con API sintética local: panel y bitácora en escritorio y 390 px; sin desbordamiento horizontal del documento. Se comprobó una sola selección activa y navegación real a #operaciones con desplazamiento a la categoría; se verificaron títulos informativos SVG. Capturas en %TEMP%/ASEISA-Panel2-Visual. Se cerró el servidor visual al finalizar.
- Script preparado: cero errores de ScriptDom 160; las definiciones canónicas fueron además compiladas por SSDT. Comprobador SQL: 38 enlaces, fuente autoritativa única, destinos protegidos.
- Pendiente: ejecución de los procedimientos y conciliación cuantitativa contra datos reales, cobertura de los eventos existentes, planes/rendimiento con volumen y pruebas funcionales entre empresas. No se declara validación integral.

El primer recorrido completo encontró una DLL ocupada por el servidor de revisión visual local. Se cerró ese servidor y se repitió la ejecución; no se alteró ninguna política de Windows ni se modificaron pruebas para ocultar el bloqueo de archivos.

1. Revisar scripts/Panel-Actualizar.sql: ahora incluye tres objetos, en orden de dependencia: vista segura, ObtenerBitacoraOperaciones y ObtenerPanelPrincipal. Sigue con @aprobar=0, destino JACP-DESKTOP130 / ASEISA_BD / ID 5, transacción e idempotencia CREATE OR ALTER. No modifica tablas, catálogos ni datos. No se ejecutó. Puede sincronizar únicamente esos tres objetos mediante Schema Compare como alternativa, sin republicar todo el DACPAC.
2. Revisar/aplicar personalmente el mecanismo elegido en el entorno autorizado y reiniciar API y Web con las versiones nuevas. Se conservaron los primeros cinco conjuntos de resultados del panel y se añadieron los nuevos al final, evitando alterar innecesariamente el orden del contrato anterior; la segunda fase requiere igualmente sus tres objetos y aplicaciones actualizadas.
3. Contrastar los cuatro indicadores y las seis mensualidades contra REP-001 y REP-004 con los mismos estados y fechas de cada reporte. Probar cambio de año, meses en cero, compras sin ventas, ventas sin compras, monedas distintas y documentos sin moneda.
4. Comprobar la dona de facturas con documentos saldados, abonos parciales, pendientes, borradores y anuladas. No contar dos veces una factura; comprobar que se usa el mes de emisión y no el del último pago.
5. Comparar la dona de inventario con el resumen de REP-005, incluyendo productos en varias bodegas, sin registro, servicios y combinaciones no inventariables. Revisar que productos inactivos puedan pertenecer al catálogo completo aunque no al KPI Activos.
6. Probar bitácora como Administrador y Contador, filtros individuales/combinados, búsqueda, ordenamiento, paginación, fechas inválidas y período sin resultados. Verificar referencias y usuario actual sin abrir valores privados de la auditoría.
7. Con una segunda empresa y usuarios autorizados de prueba, verificar aislamiento de filas y catálogos. Confirmar 401 sin sesión, 403 para otros roles/plataforma y denegación de POST/PUT/DELETE. Manipular parámetros de empresa/alcance no debe ampliar resultados.
8. Verificar hasta cinco eventos, Ver más según perfil, anclas desde otra página y después de la carga asíncrona, una sola opción activa, móvil/teclado y pie de desarrollo únicamente en Development. Simular indisponibilidad sólo en el entorno de pruebas: limpiar indicadores, informar error y permitir reintentar sin reutilizar valores previos.

No se consultó ni modificó ASEISA_BD durante esta fase; no se publicaron los objetos, no se ejecutaron escrituras en ninguna base, no se realizó commit ni push. La validación integral con SQL real queda pendiente de la sincronización y pruebas manuales autorizadas.

## Integración de main posterior a SES008

Se preservaron los PDF y Tablas Dinámicas incorporados por main y las funciones de REP001–005. Las exportaciones quedan restringidas a Administrador/Contador. Ad-Hoc filtra empresa en cada fuente y los errores técnicos conservan el manejo centralizado. Por autorización expresa, el reporte de CxC ahora separa totales por moneda en Web/Excel/PDF y aclara que muestra saldos actuales con fecha de referencia de vencimiento, no saldos históricos. La sincronización financiera dejó de ejecutarse durante consultas. Detalles, scripts, cambios de contrato y pruebas en INTEGRACION-MAIN-SES008.md.

## Corrección de referencia de vencimiento CxC/CxP

### Causa y decisión funcional

El formulario CxC enviaba automáticamente cada cambio de fecha y no comprobaba ModelState antes de consultar/exportar. Flujo rechazaba exactamente DateTime.MinValue, pero admitía otros años anteriores a 1753. DA no declaraba DATE explícitamente, pese al parámetro DATE del procedimiento, permitiendo el desbordamiento de SqlDateTime durante el transporte.

Se adopta el rango de fechas 01/01/1753–31/12/9999, compartido entre Web y Flujo. CxC y CxP admiten referencias futuras para anticipar vencimientos; son saldos actuales, no históricos ni una proyección de cobros/pagos. Se conservan las reglas de futuro de los demás reportes (en particular Balance General). La ausencia de fecha conserva el valor predeterminado actual; una fecha suministrada vacía, incompleta o inválida se rechaza, no se reemplaza silenciosamente.

### Cambios de esta incidencia

| Archivo | Cambio |
|---|---|
| Compartido/Reportes/FechasReporte.cs | Límite inferior y mensaje de validación compartidos |
| ASEISA.API/Abstracciones/Abstracciones.csproj | Enlace de la regla compartida |
| ASEISA.Web/Abstracciones/Abstracciones.csproj | Mismo enlace para Web |
| ASEISA.Web/Web/Pages/Reportes/ReporteCuentasPorCobrar.cshtml | Botón Aplicar filtros; sin onchange; mínimo, obligatoriedad, error de campo y resumen |
| ASEISA.Web/Web/Pages/Reportes/ReporteCuentasPorCobrar.cshtml.cs | ModelState y rango antes de GET/Excel/PDF; mensaje de fecha en español |
| ASEISA.API/API/Controllers/ReportesController.cs | Rechazo de referencia vacía explícita en consultas/PDF CxC y CxP |
| ASEISA.API/Flujo/ReportesFlujo.cs | Rango mínimo, futuros sólo según reglas existentes de cada reporte y rechazo de fecha de referencia vacía en Excel |
| ASEISA.API/DA/ReportesDA.cs | DbType.Date explícito para fechas de CxC, CxP, Balance General, Libro Mayor, Flujo de Efectivo, Estado de Resultados y Balance de Comprobación; conserva demás parámetros |
| Compartido/Errores/ErroresApi.cs | Evitar escritura si cliente canceló y controlar cancelación durante la escritura |
| tests/FechasReportes/FechasReportes.csproj y Program.cs | Pruebas de Flujo, HTTP API, Dapper/SqlCommand sin conexión, Excel/PDF y cancelaciones |
| tests/ReportesVentas/Web/Program.cs | GET/POST reales Razor con fechas inválidas, futuro y filtros combinados |
| tests/RevalidacionIdentidad/ASEISA/RevalidacionIdentidad.ASEISA.csproj | Enlace de nueva regla para fuentes compiladas por esta suite |
| tests/Ejecutar-Regresiones.ps1 | Incorporación de FechasReportes |
| MODULO-REPORTES.md y MANEJO-ERRORES.md | Documentación de la incidencia y verificaciones |

Los cambios anteriores pendientes en estos mismos archivos pertenecen a la integración ya existente y se conservaron. No se modificaron procedimientos, modelos financieros, cálculos SQL, saldos, monedas, permisos ni resolución de empresa. No se agregó un nuevo selector de fecha en CxP; su API y sus exportaciones admiten la referencia futura que reciban.

### Verificaciones y pruebas manuales necesarias

Las pruebas nuevas cubren valores omitidos, mínimo admitido, años 0002/1752, fechas incompletas/vacías, futuros, rechazo antes de DA, filtros combinados, empresa manipulada, roles, exportación Excel real y generación PDF real. Se verifica con Dapper/SqlCommand real que fecha y fecha nullable se materializan como SqlDbType.Date, sin abrir conexión. Razor se ejecuta mediante HTTP y API simulada; la API mediante HTTP, contexto y DA simulados. Las pruebas de error verifican no escribir tras cancelación, cancelación durante escritura con registro original, 500 real y propagación de cancelaciones ajenas a RequestAborted.

No se ejecutaron procedimientos contra SQL real. La clasificación y DATEDIFF de vencimientos permanecen en el procedimiento sin cambios; sus valores integrales deben verificarse manualmente. Generar XLSX/PDF con datos sintéticos verifica la ejecución del exportador, no constituye una revisión visual de todos los documentos reales.

Después de compilar, reiniciar ASEISA.API y ASEISA.Web (y Seguridad.API por el middleware compartido). No se necesita sincronización SQL por esta incidencia. Repetir:

1. Abrir CxC sin fecha: usa hoy. Editar la fecha por teclado y calendario: no debe consultar hasta Aplicar filtros.
2. Probar fecha actual, pasada y futura, combinada con cliente/vencidas; comprobar fecha de vencimiento igual a referencia (cero atraso) y anterior a referencia (diferencia de días).
3. Conservar los mismos filtros al ordenar y al exportar; comprobar saldos/monedas equivalentes en pantalla, Excel y PDF. La referencia futura no debe reconstruir saldos pasados ni descontar cobros futuros hipotéticos.
4. Probar fecha incompleta, vacía, año anterior a 1753 y URL manipulada: mensaje de validación, sin error 500 ni sustitución por hoy. Limpiar filtros debe volver al estado predeterminado.
5. Navegar fuera durante una consulta o interrumpirla: sin segunda excepción por intentar escribir al cliente desconectado. Un error real no cancelado debe conservar su respuesta y referencia.
6. Verificar CxP con referencia futura por API/exportación y regresión de Balance General/otros reportes. Confirmar roles, empresa y exportaciones SES-008 con sus identidades de prueba.

No se ejecutaron scripts, conexiones o escrituras contra bases reales; no hubo publicación, commit ni push.

### Resultado final de ejecución de esta corrección

- Suite completa: **6961 comprobaciones aprobadas en 26 suites**, cero fallidas, omitidas o bloqueadas entre las ejecutadas. FechasReportes: 62; Reportes Web: 263; Reportes API: 458; SES008 API/Web/Seguridad: 2514/2361/249. El resto corresponde a las regresiones existentes de identidad, negocio y JavaScript. No se eliminaron ni debilitaron pruebas.
- La primera ejecución general detectó una referencia de compilación faltante en la suite que enlaza ReportesFlujo directamente. Se agregó FechasReporte a su proyecto y se repitió toda la suite; el resultado anterior corresponde a la ejecución final posterior a esa corrección.
- Resultados/logs: %TEMP%/ASEISA-Fechas-Regresiones-Final/resultados.json y un log por suite. Las integraciones contra SQL real no se ejecutaron y están fuera del total.
- Rebuild completo Release: ASEISA.API 0 errores/84 advertencias; ASEISA.Web 0/48; Seguridad.API 0/56. Persisten advertencias de nulabilidad, API obsoletas y referencias de paquetes existentes; los conteos son por compilación y no equivalen a problemas únicos. Logs: %TEMP%/ASEISA-Fechas-Compilacion/{API,Web,Seguridad}.log.
- git diff --check satisfactorio. No se modificó el proyecto SQL ni se recompiló SSDT por esta incidencia: no hay nuevos objetos que sincronizar. Los cambios SQL ya pendientes en el árbol pertenecen a trabajos anteriores y se preservaron.
- No se ejecutó una prueba integral navegador → API real → SQL real. La revisión visual final, el cálculo efectivo de días de atraso en SQL y la cancelación con el navegador real deben repetirse conforme a la lista anterior.

## Selector de fecha de corte en Cuentas por Pagar

Se incorporó FechaCorte al filtro Web, con hoy como valor predeterminado, fechas pasadas/futuras y mínimo 01/01/1753. El formulario utiliza Aplicar filtros, como CxC, para evitar envíos mientras se edita. ModelState y FechasReporte se comprueban antes de consultar o exportar; los errores se muestran junto al campo y no se reemplaza una entrada inválida por hoy.

La fecha se conserva en consultas, filtro de vencidas, los tres enlaces de ordenamiento, campos ocultos de Excel/PDF y redirecciones por errores de exportación. Limpiar filtros navega sin parámetros y restablece los valores predeterminados. El encabezado muestra la referencia efectiva devuelta por el backend; cuando falla la validación indica Sin aplicar.

El procedimiento ObtenerReporteCuentasPorPagar trabaja con saldo_pendiente actual y compara fecha_vencimiento con @fecha_corte; calcula DATEDIFF(DAY, fecha_vencimiento, @fecha_corte). No reconstruye pagos ni saldos históricos. Una factura con vencimiento igual a la referencia no se considera vencida. Se agregó una aclaración visible de esta semántica; una fecha pasada no es un balance histórico y una fecha futura no proyecta pagos hipotéticos.

### Archivos de esta funcionalidad

- ASEISA.Web/Web/Pages/Reportes/ReporteCuentasPorPagar.cshtml: selector, Aplicar filtros, validación, aclaración y conservación de fecha en orden/exportaciones.
- ASEISA.Web/Web/Pages/Reportes/ReporteCuentasPorPagar.cshtml.cs: enlace GET/POST, validación previa, fecha en consulta/Excel/PDF y redirecciones completas.
- ASEISA.Web/Web/Servicios/ReportesApiService.cs: parámetro opcional compatible con consumidores anteriores para consulta/PDF; serialización ISO invariante y fecha del nombre de archivo alternativo.
- tests/ReportesVentas/Web/Program.cs: pruebas HTTP Razor y transporte simulado de CxP, filtros, orden, fechas inválidas, exportaciones y limpieza.
- tests/FechasReportes/Program.cs: pruebas de consulta y exportación real Excel/PDF con DA sintético, referencia seleccionada y documentos sin registros.
- MODULO-REPORTES.md: documentación y pendientes.

No fue necesario modificar el controlador API, Flujo, DA, contratos ni SQL: ya recibían fecha_corte/FechaCorte en los recorridos de consulta/Excel/PDF. El exportador CxP y DocumentoReportePdf conservan exactamente las modificaciones previas de exportación vacía y modo compacto. No se cambiaron permisos ni otros reportes; el árbol previo de trabajo se preservó.

### Validación manual pendiente

Reiniciar ASEISA.Web después de compilar. En Cuentas por Pagar seleccionar 01/02/2027, activar Solo mostrar facturas vencidas y presionar Aplicar filtros. Si los datos existentes no cambiaron, comprobar deuda total/vencida de ₡390.302,00, por vencer ₡0,00, cinco facturas y dos proveedores. Repetir orden ascendente/descendente y exportaciones, verificando la misma referencia e importes en Web, Excel y PDF. Probar desactivar vencidas sin perder fecha y Limpiar filtros para volver a hoy. Comprobar fechas pasadas, vacías, incompletas y anteriores a 1753, además de PDF compacto/exportación vacía y adaptación móvil.

No se consultó ASEISA_BD ni se alteró ninguna base. Los valores del criterio de aceptación se reprodujeron con fixtures sintéticas, no se certifican como datos actuales de ASEISA_BD. La evaluación de vencimientos de SQL con datos reales y la revisión visual final en navegador quedan pendientes. No hay objetos SQL nuevos que sincronizar por esta funcionalidad.

### Resultados del selector CxP

- Suite general: **6988 comprobaciones aprobadas en 26 suites**, cero fallidas, omitidas o bloqueadas entre las ejecutadas. Reportes Web: 281; FechasReportes: 71. Se agregaron 27 comprobaciones respecto de la ejecución previa de 6961. Se conservan las suites SES-008, identidad, Compras, Ventas, Contabilidad y Reportes.
- Rebuild Release de ASEISA.Web/ASEISA.Web.slnx: **0 errores y 53 advertencias** existentes de nulabilidad en la solución (incluye Reglas). No hay errores de compilación de la nueva funcionalidad. No se recompiló SSDT porque no se modificó SQL.
- Logs/resultados: %TEMP%/ASEISA-CxP-Fecha-Regresiones/resultados.json y un log por suite; compilación en %TEMP%/ASEISA-CxP-Fecha-Compilacion.log.
- Las pruebas HTTP Razor verifican transmisión de referencia, futuro/pasado, filtros combinados, tres criterios de orden, fechas inválidas sin llamada a API, POST de exportación y limpieza. Las pruebas API/exportadores generan XLSX/PDF reales en memoria usando DA sintético; comprueban referencia/filtros, totales de fixture y exportación sin registros. No constituyen una validación SQL real ni una revisión visual de los archivos de producción.
- No se modificaron bases, configuraciones, permisos ni generadores PDF. No se realizó publicación, commit ni push.

## Revisión final previa al commit de Reportes

### Pruebas manuales completadas

El usuario confirmó resultados satisfactorios desde la aplicación para el Reporte de Cuentas por Pagar en: selector de fecha de corte, ordenamientos, cálculo de vencimientos, exportaciones Excel/PDF, limpieza de filtros y accesos por roles. Esta confirmación actualiza el estado pendiente de la sección anterior para esos recorridos. Las operaciones fueron realizadas por el usuario; no se repitieron por Codex contra ASEISA_BD. No se atribuyen a esta confirmación pruebas adicionales de concurrencia, recuperación o publicación SQL.

### Validación final repetida

- tests/Ejecutar-Regresiones.ps1: **6988 comprobaciones aprobadas en 26 suites**, sin fallidas, omitidas o bloqueadas entre las suites ejecutadas. Integraciones SQL reales fuera del total, no ejecutadas.
- Rebuild Release de ASEISA.Web/ASEISA.Web.slnx: 0 errores, 53 advertencias. ASEISA.API/API/API.csproj: 0 errores, 84 advertencias. Seguridad/Seguridad.API/API/API.csproj: 0 errores, 56 advertencias. Persisten advertencias existentes de nulabilidad/referencias/API obsoletas; son conteos por compilación, no problemas únicos.
- Rebuild del BD autoritativo con Microsoft.Data.Tools.Schema.Sql.Sql160DatabaseSchemaProvider: DACPAC generado; sin errores ni advertencias detectadas en el log. Únicamente compilación, sin conexión o publicación a una base.
- Logs de pruebas: %TEMP%/ASEISA-Reportes-PreCommit/resultados.json y archivos por suite. Compilaciones .NET: %TEMP%/ASEISA-Reportes-PreCommit-{Web,API,Seguridad}.log. DACPAC/log SQL: %TEMP%/ASEISA-Reportes-PreCommit-Sql160/.
- git diff --check satisfactorio. No se cambiaron fuentes funcionales en esta revisión: sólo se actualizó esta documentación.

### Auditoría del árbol y alcance del commit

Se revisaron git status, git diff y el índice: **50 archivos modificados y 11 nuevos; cero archivos staged**. No se agregaron archivos al índice. Los nuevos archivos son fuentes compartidas, scripts preparados, documentación y pruebas; no aparecieron temporales, logs, bin/obj, DACPAC, PDF/XLSX, certificados o secretos entre los cambios visibles de Git. Los artefactos de esta revisión se guardaron fuera del repositorio, en TEMP.

El examen de líneas añadidas y archivos nuevos no detectó valores de credenciales, claves privadas, tokens GitHub o JWT literales. No hay cambios de appsettings, secrets ni configuración de conexión en el diff. Es una revisión de los cambios pendientes, no una certificación de todo el historial del repositorio.

**El árbol no contiene exclusivamente cambios de Reportes.** Conserva trabajos previos autorizados: integración de CxC operativas (procedimientos de consulta/reparación), limpieza de using de CuentasPorPagarController, inicialización de Comprador/PostDeploy, revalidación multirrol, pruebas de Seguridad y SEGURIDAD-SES008.md. No se eliminaron, revirtieron ni prepararon para commit esos cambios.

La funcionalidad Reportes está validada para su integración, pero no se recomienda incluir automáticamente los 61 archivos en un commit rotulado sólo como selector CxP. Hay archivos compartidos que combinan modificaciones de distintas tareas (ReportesController, ReportesFlujo, ReportesDA, proyectos Abstracciones, servicios y suites). Al preparar el commit debe revisarse el alcance y conservar las dependencias: el selector utiliza FechasReporte y sus enlaces de proyecto; no basta seleccionar únicamente los tres archivos Web si esa dependencia todavía no está versionada. La separación de cambios se debe revisar por archivo/bloque, sin descartar los trabajos anteriores.

### Sincronización de base de datos

El selector CxP, la validación de fechas y sus exportaciones no requieren nuevos objetos SQL ni cambios de datos. No se generó un nuevo script por esta revisión.

El árbol conserva **14 archivos SQL modificados previamente**, que no deben confundirse con nuevas necesidades del selector:

- Cuatro procedimientos: ObtenerCuentasPorCobrar, ObtenerReporteCuentasPorCobrar, SincronizarCuentasPorCobrar y ObtenerReporteAdHoc.
- Nueve vistas VW_AdHoc: Asientos, Compras, CuentasPorCobrar, CuentasPorPagar, DetalleFacturas, Facturas, Inventario, MovimientosInventario y Ventas.
- Script.PostDeployment.sql: inicialización del rol Comprador.

Consulte INTEGRACION-MAIN-SES008.md y los scripts preparados de IntegracionMain/SES008. Sin consultar las definiciones instaladas no es posible confirmar si esas diferencias anteriores ya están sincronizadas; no se recomienda ejecutarlas nuevamente por asumir que siguen pendientes. El éxito de la prueba manual CxP no demuestra la instalación de todos los objetos de CxC/Ad-Hoc/Comprador.

No se modificaron bases, no se publicaron cambios, no hubo escrituras, commit, push ni merge. El cierre funcional de CxP es satisfactorio; la preparación del commit debe delimitar los trabajos previos que todavía comparten el árbol.

## Cierre de los pendientes posteriores al commit de Reportes

Los cambios operativos de CxC y el cierre de SES-008 se revisaron separadamente para su incorporación por funcionalidad; no son nuevas funciones de Reportes. Suite conjunta final: 6989 comprobaciones aprobadas en 26 suites. Los procedimientos pendientes coinciden con ASEISA_BD mediante lectura de definiciones; Comprador ya existe activo y no requiere reinserción local. El diagnóstico de Azure, los paquetes locales, las limitaciones de configuración/recursos y el procedimiento de migración no ejecutado están en INTEGRACION-MAIN-SES008.md. No se modificaron bases ni se desplegó el sistema.

## CxC PDF vacío y retornos ISO — 2026-12-14
Se permite PDF válido sin pendientes, compacto de una página y moneda base empresarial sólo cuando está documentada. Fechas de retorno invariables y filtros conservados en CxC/CxP/Balance General/Resultados/Comprobación. MonedaEmpresa se conserva sin reconstruir conexiones. No hay cambios SQL ni nuevos paquetes de Seguridad. Informe y publicación/reversión: deploy/azure/CXC-PDF-FECHAS-ISO.md.

## Cierre de validación

- Suite general: 34 suites, 7586 comprobaciones aprobadas y 0 fallidas.
- FechasReportes: 75 (incluidas en la suite general); también repetidas con API/Servicio/contratos exactos extraídos del ZIP, con DA simulada y datos con/sin pendientes.
- Razor: 349 (incluidas en la suite general); también repetidas en Production con Web.dll exacto del ZIP, antiforgery, es-CR y en-US. El primer intento del ejecutor copiado no encontró sus recursos; se parametrizó sólo su raíz y se repitió satisfactoriamente. No fue un fallo del ERP.
- Procesos API/Web desde ZIP: 25 aprobadas (incluye PDF/Excel anónimo 401 y Auxiliar 403), fixture existente de cartera pagada, Seguridad simulada local y errores 503 inducidos por proxy sólo de pruebas.
- MonedaEmpresa: 144 aprobadas sobre el nuevo ZIP de API, consultas consecutivas y exportaciones de los reportes afectados; dos guardas se repiten en la suite general. Sin cambios en la huella financiera.
- PDF vacío con CRC, sin moneda y final desde Web: una página, mensaje, filtros y fecha comprobados mediante lectura del PDF. Excel vacío válido conservando el comportamiento existente (Reporte/Filtros; no se impone una hoja Resumen inexistente cuando no hay filas).
- Release API/Web sin errores; advertencias previas NU1510/nulabilidad permanecen sin suprimir. Auditorías NuGet de ambas aplicaciones sin dependencias vulnerables informadas; riesgo residual del runtime 10.0.15 aceptado temporalmente, sin afirmar su corrección.
- No se ejecutó el antiguo integrador que instala/repara esquema o fixtures SQL; se usaron sólo consultas sobre la fixture ya existente. No hay cambios SQL para publicar.

## Cierre manual financiero Azure — registrado 2026-12-14
El usuario confirmó regresión satisfactoria de Balance de Comprobación, Resultados, General, Mayor, Efectivo, CxC y CxP, con filtros, Excel/PDF, CRC, ausencia de registros y fechas. MonedaEmpresa/503 y PDF de CxC vacío corregidos. Débitos/créditos CRC 299.450; Bancos 107.350; CxC 0; CxP 84.750; ingresos 95.000; utilidad reportada 20.000; activos 117.100; pasivos 97.100; patrimonio 20.000. Evidencia comunicada por el usuario, no ejecución remota de Codex. Informe: deploy/azure/CIERRE-FINANCIERO-AZURE.md. Diagnóstico separado de Costo de Ventas: CONTABILIDAD-COSTO-VENTAS-DIAGNOSTICO.md; no implementado ni corregido contablemente. Paquetes persistentes: C:\Users\jacru\ASEISA-Respaldos\2026-12-14-Cierre-Financiero. Runtime 10.0.15 conserva deuda temporal. Sin nuevos despliegues, escrituras SQL ni commits.

Comprobación local de cierre: 34 suites y 7586 comprobaciones aprobadas, sin escrituras SQL. Estado Git/inventario y propuesta por responsabilidad: deploy/azure/CIERRE-FINANCIERO-GIT.md. Se verificaron seis copias persistentes con SHA256, sin ZIP en el repositorio. Sin commit/push.

## REP-005 — cierre manual de permisos Auxiliar en Azure (2026-12-14)

Resultados confirmados por el usuario con una sesión que posee únicamente el rol Auxiliar:

| Comprobación manual en Web | Resultado |
|---|---|
| Acceso y consulta de Existencias | Permitidos; resultados consistentes con Inventario |
| Botones de exportación Excel y PDF | Ocultos |
| GET /Reportes/Existencias?handler=Exportar&formato=Excel | HTTP 403 |
| GET /Reportes/Existencias?handler=Exportar&formato=Pdf | HTTP 403 |
| Página de acceso denegado | Visualización correcta |

Las solicitudes GET se realizaron desde la sesión actual del navegador y no requieren token antifalsificación. Queda completada la comprobación manual pendiente de ambas exportaciones en Web. No se probaron directamente los endpoints de API en Azure; su cobertura automatizada y la matriz SES-008 permanecen como evidencia separada, no como prueba manual remota. Fuente: resultados informados por el usuario; Codex no accedió a Azure. Sólo actualización documental, sin cambios funcionales, SQL, despliegues, commits ni push.

## Ad-Hoc — estabilización local autorizada (2026-12-15)

Interfaz conserva módulo/columnas y distingue cinco estados; elimina Excel duplicado y resultados obsoletos. Presentación compartida y exportador Ad-Hoc exclusivo preservan columnas, IdentificacionCliente, tipos Excel, empresa y vacíos. PDF divide columnas en bloques legibles. Validaciones de duplicados/alias/módulo y códigos funcionales seguros; SES008 intacta. No cambian helpers genéricos ni cálculos financieros. Moneda sólo documentada de la propia fuente seleccionada; sin conversión horaria.

Informe y archivos: ADHOC-ESTABILIZACION.md. Relaciones Facturas/Detalle/Ventas, claves, cardinalidades y semántica contable quedan propuestas, sin implementar SQL. Las exportaciones reconsultan; no se garantiza instantánea ni subconjunto TOP estable. scripts/Diagnostico-AdHoc-Relaciones.sql es sólo lectura y no se ejecutó. Sin bases modificadas, Azure, paquetes, commit o push. Se preservan las pruebas manuales de REP005 documentadas previamente.

Validación final Ad-Hoc: 37 suites/7776 comprobaciones aprobadas, cero fallidas; API/Web Release sin errores. 99 específicas, 10 JS y 402 Razor incluidas en ese total. No hubo pruebas contra Azure ni autenticación SQL real; relaciones nuevas e instantánea exacta pendientes de decisión. Evidencias, advertencias previas y guía manual en ADHOC-ESTABILIZACION.md. No hay cambios SQL de publicación ni paquetes definitivos.

## Ad-Hoc — relaciones e instantáneas (fase 2 local, 2026-12-15)

Sustituye los pendientes de relaciones, TOP e instantánea descritos en la fase anterior: implementados los pares Facturas–Detalle por id_factura (fila física) y Facturas–Ventas por id_venta (factura base), con aislamiento por empresa y sin DISTINCT. Las nueve vistas tienen orden físico verificable antes del límite; sonda de una fila adicional determina truncamiento sin falsos positivos. Claves técnicas ocultas del diccionario/semilla y no seleccionables. Medidas de encabezado repetidas se etiquetan no sumables por línea.

API conserva instantáneas privadas de cinco minutos, hasta 2 MiB por consulta/8 MiB globales/cuatro por usuario-empresa y dos exportaciones simultáneas. ID opaco ligado a contexto y selección; caducidad/reinicio pide regenerar, sin reconsulta silenciosa. Web/Excel/PDF usan los mismos registros capturados, incluido vacío. Semántica histórica de vendedor y reconocimiento contable sigue sin modificar.

Actualización y reversión: scripts/AdHoc-ActualizarRelaciones.sql y scripts/AdHoc-RevertirRelaciones.sql; aprobación desactivada y guardas Azure, no ejecutados remotamente. Definiciones de proyecto y semilla de instalaciones nuevas sincronizadas. No hay cambios de tablas ni registros comerciales. Detalle, advertencias de compatibilidad, pruebas y mantenimiento en ADHOC-ESTABILIZACION.md. No hay paquetes definitivos, despliegue, commit ni push.

Cierre fase 2: **37 suites/7797 comprobaciones aprobadas**, más **26 SQL reales sintéticas y 7 de actualización/reversión**. Release API/Web, Sql160 y Azure SQL correctos; 24 bloques ScriptDom sin errores. Autenticación SQL real sigue pendiente (LocalDB integrada no la acredita). Instancia sintética nueva detenida y conservada. No hubo Azure, bases reales, paquetes definitivos, commit ni push. Actualización SQL y API/Web deben coordinarse en mantenimiento después de autorización; exportar requiere ConsultaId, no hay fallback silencioso a reconsulta. Evidencias y reversión en ADHOC-ESTABILIZACION.md.

### Preparación consolidada del 15/12/2026

Entrega local y guía: `deploy/azure/REPORTES-CONSOLIDADO.md`. API/Web Release en `C:\Users\jacru\ASEISA-Respaldos\2026-12-15-Reportes-Consolidado-112940`; hashes SHA256 en SHA256.json. Seguridad compilada pero no empaquetada. Regresión repetida: 37 suites/7797 comprobaciones, cero fallos; pruebas adicionales sobre ensamblados de los ZIP: AdHoc 117 y Razor Production 403. Migración/reversión repetida en LocalDB sintética: 7/7; integración SQL previa sin cambios funcionales: 26/26. Modelos Sql160 y AzureV12 compilados; cuatro scripts completos validados con ScriptDom. No se probó autenticación SQL real ni se accedió a Azure.

Se agregaron consultas exclusivamente de lectura `AdHoc-RespaldarDefiniciones.sql` y `AdHoc-VerificarActualizacion.sql`. La guía exige respaldo de once definiciones instaladas y contraste antes de usar la reversión del repositorio. No ejecutar inicializadores ni publicar DACPAC completo. Inventario perpetuo permanece sólo como documentación. Las correcciones financieras y de inhabilitación se conservaron.

Advertencia pendiente: Seguridad resuelve Microsoft.AspNetCore.Mvc.Core 2.3.12 (NU1903, GHSA-c35g-x539-955v/CVE-2026-133298); el mismo aviso afecta ASP.NET Core 10.0.15. No se cambió la dependencia ni el mínimo temporal autorizado. Requiere revisión/aceptación explícita antes del despliegue; no se declara ausencia de vulnerabilidades. No hubo publicación, cambios remotos, commit ni push.


## Cierre manual confirmado en Azure — 15/12/2026

Estado actual: despliegue consolidado completado por el usuario. Las secciones de implementación local y preparación siguientes se conservan como historial; las referencias antiguas a «sin despliegue» o a propuestas de relaciones/instantáneas no describen este cierre.

El usuario confirmó actualización de nueve vistas y dos procedimientos, publicación de los paquetes API y Web y resultado satisfactorio de las once pruebas principales PA-01 a PA-11. Confirmó relaciones Facturas–Detalle y Facturas–Ventas, rechazo controlado de combinaciones no autorizadas, columnas/registros de Excel y PDF, conservación de configuración, cambio de módulo, limpieza y caducidad de la instantánea. Los reportes financieros/comerciales conservaron sus resultados esperados. Los logs descargados de API/Web fueron revisados por el usuario sin coincidencias con los patrones SQL, HTTP y errores inesperados buscados. Esa búsqueda no demuestra ausencia absoluta de errores ni constituye inspección remota realizada por Codex.

Evidencia automatizada independiente: 37 suites y 7797 comprobaciones satisfactorias en la preparación local; no confundirlas con las once pruebas manuales ni sumar nuevamente las 117 AdHoc/403 Razor incluidas. Los logs originales y las pruebas sobre ZIP se conservan fuera de Git en las rutas de preparación documentadas. El resumen de la última repetición previa al commit se registra en el cierre de validación local.

Pendientes expresos: inventario perpetuo (sin iniciar ninguna etapa); reconocimiento y clasificación de Costo de Ventas (sin alterar el tratamiento validado); dependencias/runtime vulnerables pospuestos temporalmente; diferencias de zona horaria (sin conversión histórica implementada); comprobaciones manuales complementarias de aislamiento entre empresas/usuarios e inmutabilidad del snapshot en Azure. No se acredita prueba manual específica de cada exportación financiera, de cada origen individual ni de cada celda de exportación cuando no exista registro detallado de ese recorrido. Las validaciones de rondas anteriores conservan su fecha y alcance, sin extenderlas a este despliegue.

## Regresión tras el lote visual Web A-01 a A-06 — 15/12/2026

El usuario confirmó regresión manual general satisfactoria de Reportes después de publicar únicamente aseisa-web (21:43:10 UTC / 15:43:10 Costa Rica). Libro Mayor presenta BAN-1 50 000,00 y BAN-2 57 350,00, saldo final 107 350,00 CRC, con formato es-CR y sin cambiar importes. No se modificaron API, Seguridad, BD, consultas ni exportaciones por este lote. No se acredita una nueva prueba individual de todas las exportaciones/roles: los alcances manuales previos conservan su registro original.

Suite local de estas mismas fuentes: 37 suites/8075 comprobaciones, incluyendo 669 Razor y 22 de modales JavaScript; 152 comprobaciones de navegador adicionales. Las búsquedas de patrones de error en logs descargados no dieron coincidencias; los registros recientes correspondían al despliegue, por lo que no prueban ausencia completa de errores de ejecución. Paquete publicado, SHA256, rollback y pendientes manuales/técnicos en [WEB-VISUALES-A01-A06.md](deploy/azure/WEB-VISUALES-A01-A06.md). Se conservan los pendientes de Ad-Hoc y seguridad, y se posponen inventario perpetuo/Costo de Ventas sin implementar cambios.
