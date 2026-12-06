# Integración de Compras, Inventario, Finanzas y Contabilidad

Implementación local de COM-007/COM-008 y del evento Compra de CON-007. No se publicó SQL ni se ejecutaron recepciones, facturas, pagos o asientos reales. No se enviaron correos, modificaron conexiones, hicieron commit/push ni implementó SES-008.

## Resultado y alcance

- El ingreso existente de Inventario admite un vínculo opcional verificable a orden/producto y una clave de operación. Admite recepciones parciales; solo los registros efectivos en Listo acumulan cantidad recibida.
- La llegada se calcula desde esas recepciones. Los registros históricos permanecen sin vínculo: no se buscaron coincidencias por textos ni se rellenaron IDs.
- El detalle de Compras muestra cantidades solicitadas/recibidas/pendientes, motivos de bloqueo y acceso al formulario real de Inventario. La confirmación previa de Inventario se conserva; después del registro vuelve a la compra.
- El endpoint existente factura exclusivamente crédito. Crea factura estructurada del proveedor y líneas históricas, obligación en Cuentas por Pagar, estado Facturada, asiento automático Borrador y auditoría dentro de la misma transacción.
- Consulta de COM-008 integrada en el detalle: factura del proveedor con número/fechas/importes/líneas, obligación con saldo/estado y asiento con número/estado. No se confunden los tres registros.
- Contado permanece bloqueado en SQL y en la interfaz. No se implementan su liquidación, conversión multimoneda ni cambios adicionales de Facturación de ventas.

La implementación está compilada y probada de forma aislada. No se declara validada integralmente con SQL Server y API reales: el esquema nuevo todavía requiere publicación autorizada y ensayo en copia aislada.

## Recepción: integridad e idempotencia

RegistrarIngresoProducto conserva su actualización existente de EXISTENCIA y MOVIMIENTO_INVENTARIO; no hay un segundo ingreso de stock al facturar.

Los parámetros nuevos `id_orden_compra` y `clave_operacion` son opcionales para consumidores antiguos. En recepción vinculada se exige cantidad positiva con hasta cuatro decimales, clave no vacía, operación recepción, empresa/actor vigentes, producto de la línea y referencias de la empresa. La FK compuesta orden/producto y el índice único empresa/clave refuerzan la integridad. La clave se genera al abrir el formulario y se conserva durante validación, confirmación y reintentos; no se regenera silenciosamente al reenviar un POST.

La orden se bloquea con UPDLOCK/HOLDLOCK dentro de la transacción antes de consultar cantidades. Un reintento con la misma clave y los mismos datos retorna éxito sin nuevo stock ni auditoría; la misma clave con datos distintos se rechaza. Una recepción nueva que exceda el pendiente se rechaza. Borrador no suma recibido ni crea movimiento. Los borradores no reservan cantidades.

VW_RecepcionCompra agrega las cantidades efectivas por orden/producto/empresa; CompraRecepcionCompleta exige todas las líneas completas y ninguna diferencia. Tras una recepción Listo se actualiza confirmacion_llegada desde esa función, junto con la fecha de modificación y el evento RECIBIR_PRODUCTO.

Con cualquier ingreso vinculado, incluso Borrador, se congelan edición/anulación/cambios de estado comerciales de la orden. El bloqueo se aplica en SQL después de bloquear la orden y en listado/detalle. La FK de líneas se conserva; no se eliminan/recrean líneas bajo una recepción. TR_RecepcionCompraInmutable impide actualizar/eliminar ingresos vinculados. No se implementa una reversión de recepción improvisada: requiere coordinar stock y documentos financieros en otra intervención. Esto también significa que un borrador vinculado no tiene promoción/edición en esta entrega: registrar la recepción efectiva utiliza una nueva clave; el borrador permanece como antecedente sin efecto de stock.

Una llegada histórica confirmada sin ingresos vinculados bloquea nuevas recepciones automáticas para evitar duplicar stock. Ingresos históricos genéricos sin marca de llegada no pueden asociarse con fiabilidad: deben conciliarse antes de reutilizar esas órdenes; no se infieren relaciones. Para pruebas, usar órdenes ficticias nuevas.

## Factura a crédito: transacción y concurrencia

Se reutiliza POST `/api/Compra/FacturarOrdenCompra`. El controlador obtiene actor/empresa del JWT revalidado y proveedor/término desde la orden. El navegador aporta únicamente orden, número y fecha; importes, aprobación de recepción y días históricos no se toman del formulario.

RegistrarFacturaCompraManual valida dentro de la transacción:

1. Orden de la empresa, proveedor/término coincidentes y permisos vigentes.
2. Estado Orden de compra, crédito histórico mayor que cero, total válido y recepción completa calculada.
3. Ausencia de obligación anterior y unicidad del número para empresa/proveedor.
4. Catálogos Facturada/Pendiente sin duplicados y período abierto para la fecha indicada.
5. Generación contable mediante la configuración existente, con diario Compras, cuentas/distribución válidas, balance y origen único.

Se crea CxP, se actualiza la orden, se genera el asiento, se guarda factura/líneas y se audita; el COMMIT ocurre después. Cualquier fallo revierte todas esas escrituras. La recepción previa es una operación independiente ya completada y no se genera ni revierte stock durante la factura.

La orden bloqueada serializa intentos concurrentes. Un reintento con la misma orden, número y fecha devuelve el mismo documento y sus vínculos sin generar más registros. Otro número/fecha para una orden facturada se rechaza. La tabla tiene unicidad por orden y por empresa/proveedor/número (sin excepción por año); no se reconstruyen números de facturas históricas desde la bitácora.

Los importes de encabezado y líneas se copian de ORDEN_COMPRA/DETALLE_ORDEN_COMPRA. Las tarifas actuales de IMPUESTO/PRODUCTO no recalculan esos importes. Se conserva la asignación contable existente por cuenta del producto/configuración y su tratamiento del IVA configurado; no se añade una política fiscal nueva. No cambia el precio de venta, costo del catálogo ni método de valoración de inventario.

Se conserva el evento financiero CREAR_FACTURA_COMPRA_MANUAL sobre CUENTA_POR_PAGAR; se añade el cambio comercial FACTURAR_COMPRA_CREDITO sobre la orden y se mantiene GENERAR_BORRADOR sobre el asiento. Son entidades/eventos distintos. Los reintentos no repiten eventos de creación; las consultas mantienen su auditoría previa.

## Roles y aislamiento

| Operación | Roles |
|---|---|
| Recepción vinculada y facturación comercial | Administrador, Contador, Comprador |
| Administración general de asientos | Sin ampliación: conserva sus controles actuales |
| Listado general de Cuentas por Pagar | Administrador, Contador, Auxiliar |
| Consulta comercial de los tres vínculos | Dentro de Compras, con sus controles empresariales existentes |

ValidarActorCompra revalida identidad/empresa y asignaciones/catálogo activos. GenerarAsientoOperacion distingue Compra del cobro de ventas. GuardarAsientoContable añade un parámetro SQL interno opcional, generacion_compra, que solo admite creación de origen Compra verificado en una transacción activa y con obligación/recepción completa. El DA público de administración de asientos no lo envía ni existe un endpoint público de creación comercial arbitraria. Comprador no recibe autorización de los controladores/páginas generales de Contabilidad.

Se cerró una dependencia necesaria: ObtenerCuentasPorPagar era accesible sin Authorize y aceptaba cualquier idEmpresa. Ahora exige roles financieros y toma la empresa de los claims reconstruidos; una empresa distinta enviada por el cliente se rechaza. Web ya enviaba Bearer; se conserva la ruta y se añade el control por roles y manejo de respuestas fallidas. El join al proveedor también verifica empresa y Dapper declara StoredProcedure. No se modifica el módulo de pagos ni su lógica.

## Cambios SQL pendientes de publicar

Nuevos: FACTURA_PROVEEDOR, DETALLE_FACTURA_PROVEEDOR, VW_RecepcionCompra, CompraRecepcionCompleta, ValidarActorCompra, TR_RecepcionCompraInmutable.

INGRESO_PRODUCTO añade orden nullable, clave nullable, FK orden/producto, CHECK de recepción vinculada e índices de idempotencia/consulta. Ninguna fila histórica recibe asociaciones inventadas.

Procedimientos modificados: RegistrarIngresoProducto, RegistrarFacturaCompraManual, ObtenerCompra, ObtenerCompras, EditarCompra, AnularCompra, CambiarEstadoCompra, GenerarAsientoOperacion, GuardarAsientoContable y ObtenerCuentasPorPagar. Los nuevos parámetros de ingreso y guardado contable son opcionales; el contrato HTTP de facturación y sus aliases anteriores se conservan, con IDs adicionales. ObtenerCompra mantiene cabecera/detalle/historial y añade un cuarto resultado JSON de factura que procesa CompraDA. API/Web añaden propiedades sin retirar las existentes.

BD.sqlproj sigue siendo autoritativo; no se crean copias SQL en Seguridad. PostDeploy incorpora Facturada, Pendiente y Listo por nombre si faltan. La consulta de solo lectura realizada contra JACP-DESKTOP130 / ASEISA_BD / ID 5 encontró los tres ausentes; Abierto y Borrador tenían una coincidencia cada uno. No se insertó ninguno.

`scripts/Compras-CompletarCatalogos.sql` contiene únicamente esa incorporación transaccional e idempotente, con guardas para ASEISA_Contabilidad_Pruebas. Está preparado, no ejecutado. No sustituye los cambios estructurales. La comparación de esquemas de Visual Studio no garantiza ejecutar PostDeploy: comprobar los catálogos explícitamente.

## Archivos de esta intervención

Rutas relativas a la raíz del repositorio:

- ASEISA.API/BD/BD.sqlproj y Script.PostDeployment.sql.
- ASEISA.API/BD/dbo/Tables/INGRESO_PRODUCTO.sql, FACTURA_PROVEEDOR.sql, DETALLE_FACTURA_PROVEEDOR.sql.
- ASEISA.API/BD/dbo/Views/VW_RecepcionCompra.sql; dbo/Functions/CompraRecepcionCompleta.sql; dbo/Triggers/TR_RecepcionCompraInmutable.sql.
- Los diez procedimientos enumerados arriba y dbo/Stored Procedures/ValidarActorCompra.sql.
- ASEISA.API/Abstracciones/Modelos/Compra.cs e IngresoProducto.cs.
- ASEISA.API/DA/CompraDA.cs, IngresoProductoDA.cs y CuentasPorPagarDA.cs.
- ASEISA.API/Flujo/CompraFlujo.cs e IngresoProductoFlujo.cs.
- ASEISA.API/API/Controllers/CompraController.cs, IngresoProductoController.cs y CuentasPorPagarController.cs.
- Compartido/Errores/ErroresSql.cs: traducción segura de denegación del actor comercial.
- ASEISA.Web/Abstracciones/Modelos/Compra.cs y Producto.cs.
- ASEISA.Web/Web/Servicios/ComprasApiService.cs; Modelos/ComprasVista.cs.
- ASEISA.Web/Web/Pages/Compras/Detalle.cshtml y Detalle.cshtml.cs.
- ASEISA.Web/Web/Pages/Inventario/IngresoProducto.cshtml y su PageModel.
- ASEISA.Web/Web/Pages/CuentasPorPagar/CuentasPorPagar.cshtml.cs.
- ASEISA.Web/Web/wwwroot/js/compras.js: vencimiento informativo, sin cálculo monetario nuevo.
- tests/RevalidacionIdentidad/Program.cs, PruebasFlujoLogin.cs, PruebasRecepcionCompra.cs, PruebasCuentasPorPagar.cs y ASEISA/RevalidacionIdentidad.ASEISA.csproj.
- tests/IntegracionCompras/Verificar.ps1 y fixture.ejemplo.json.
- scripts/Compras-CompletarCatalogos.sql; este informe y notas de continuidad en MODULO-COMPRAS.md/MODULO-CONTABILIDAD.md.

No se modificaron archivos de configuración ni autenticación/sesiones, ni se ejecutaron cambios sobre datos habituales.

## Validaciones realizadas

- MSBuild/SSDT real, Sql160 temporal: compilación correcta, sin errores SQL observados. No se cambió permanentemente la plataforma Sql170 del proyecto. Build solo empaqueta PostDeploy; no lo ejecuta.
- API/Web/Seguridad: compilaciones sin errores. Salidas temporales separadas para no sobrescribir ensamblados de las aplicaciones abiertas. No se iniciaron ni detuvieron servicios reales.
- Ejecutores .NET actuales: ASEISA 407/407; Seguridad 121/121. Total 528 comprobaciones aisladas, sin SQL ni red. No hubo bloqueos de Smart App Control en esos intentos.
- JavaScript: Compras 23, Contabilidad 13, mensajes 9 y campos de registro 17: 62/62.
- Parser PowerShell: sin errores sintácticos. **No se ejecutó el runner SQL**.
- Se conservan advertencias de dependencias/nullabilidad del repositorio. No se actualizaron paquetes ajenos para silenciarlas. Los conteos dependen de la recompilación incremental; los logs guardan el detalle.

Pruebas nuevas ejecutadas: contratos de vínculo/clave/cantidad; preservación del ingreso genérico; navegación a la página real de Inventario; confirmación Listo antes del envío; POST de recepción con contexto y retorno; parcial sin botón de factura; factura válida con PRG; formulario inválido sin llamada de escritura; HTTP 409 conservando datos; contado oculto y rechazo por POST directo; consulta de los tres registros; Comprador sin acceso general contable/financiero; empresa manipulada y actor de plataforma rechazados en CxP.

Los transportes API de esos flujos Razor son dobles de prueba. No prueban SQL, persistencia, locks ni una factura real de ₡113.000.

## Pruebas SQL preparadas, todavía pendientes

`tests/IntegracionCompras/Verificar.ps1` exige switch de autorización, manifiesto y nombre exacto ASEISA_Contabilidad_Pruebas en JACP-DESKTOP130, con ID distinto de 5 y 6. Rechaza destinos habituales. Los IDs de ejemplo son cero y no constituyen una fixture utilizable. Primero deben prepararse datos ficticios autorizados; no se crean ni deducen desde producción.

| Escenario | Preparación/resultado esperado |
|---|---|
| Recepción parcial y completa | Orden nueva de una línea con al menos dos unidades; parcial mantiene llegada incompleta; resto completa. |
| Borrador | No suma recibido ni genera movimiento. |
| Duplicada | Misma clave/datos: un registro. Misma clave con datos distintos: código 15. |
| Exceso | Código 16; sin nuevo stock. |
| Factura incompleta | Error 51225. |
| Crédito correcto | Un documento, una CxP y un asiento equilibrado en Borrador; vencimiento histórico. |
| Contado | Error 51224 incluso con recepción completa. |
| Factura repetida | Mismos datos devuelven el mismo documento. |
| Facturación concurrente | Dos conexiones ejecutan en paralelo: mismo ID y un documento. Requiere switch adicional. |
| Período cerrado | Error 51505, sin obligación parcial. |
| Configuración incompleta/fallo contable | Error 51508 y rollback de obligación/asiento/documento. |
| Empresa distinta | Recepción 14; factura 51209; sin cruce empresarial. |
| Consulta e históricos | IDs de documento/CxP/asiento coherentes; costos e impuestos iguales a las líneas originales. |

La mayoría de casos usa una transacción externa de prueba y la revierte. Si un procedimiento hace rollback por error, también deshace la preparación del caso; esto no simula una recepción ya confirmada en otra transacción. El caso concurrente sí confirma operaciones en su orden ficticia reservada y las conserva identificadas: requiere autorización específica y un plan de limpieza posterior. El runner no elimina registros para ocultar resultados.

La fixture debe contener cinco órdenes nuevas distintas, de una sola línea: Credito, Contado, Cerrado, SinConfiguracion y Concurrente; proporcionar empresa, actor, orden, producto, bodega, contacto, proveedor, término, fecha y número. Crédito/concurrencia necesitan período/configuración completos; Cerrado necesita una fecha en período cerrado; SinConfiguracion necesita otra empresa vigente, período abierto y configuración incompleta. Actor/proveedor deben usar correos example.invalid. Desactivar trabajadores de correo antes de levantar servicios contra una copia restaurada.

No se verificó todavía la ejecución de ese runner contra SQL. También quedan pendientes: dos recepciones simultáneas sobre el mismo pendiente, bloqueos reales de edición/anulación bajo recepción concurrente, trigger de inmutabilidad, ventanas de error HTTP después del commit y reintento posterior, claves duplicadas entre órdenes y pruebas manuales con Comprador/Administrador/Contador.

## Pasos para validar desde la interfaz

1. Autorizar y preparar una copia aislada con respaldo/restauración y archivos independientes, sin sobrescribir ASEISA_BD ni Aseisa_Pruebas. Comprobar instancia/nombre/ID y permisos antes de cualquier escritura.
2. Generar un nuevo DeployReport/Script del DACPAC actual **contra esa copia**. Los informes anteriores de Contabilidad no describen estos nuevos objetos. Mantener ScriptDatabaseOptions=False, BlockOnPossibleDataLoss=True y compatibilidad de plataforma; revisar la incorporación de columnas nullable, FK, índices, nuevas tablas y trigger. Publicar solo con autorización posterior.
3. Confirmar PostDeploy/catálogos. Si se usa comparación de esquemas, revisar e incorporar explícitamente los estados faltantes en la copia bajo autorización. No crear datos de empresa/configuración artificiales en la base habitual.
4. Preparar fixture ficticia y cuentas activas, diario Compras, distribución, configuración y períodos. Conservar el mecanismo criptográfico existente para usuarios; no registrar contraseñas/hashes en manifiestos. La prueba de IVA separado requiere configurar su cuenta. No activar correos.
5. Compilar/iniciar las aplicaciones con variables de proceso dirigidas únicamente a la copia; no cambiar secretos/appsettings permanentes. Verificar las conexiones efectivas antes de usar endpoints.
6. Crear orden ficticia de ₡113.000 con crédito de 30 días. Recibir parcialmente desde su detalle: confirmar que stock cambia una vez y Facturar permanece bloqueado. Completar las cantidades con otra recepción; probar reintentos con la misma clave sin duplicar stock.
7. Facturar indicando número/fecha de proveedor en período abierto. Verificar un documento con líneas históricas, CxP por ₡113.000 y vencimiento fecha+30, orden Facturada y asiento equilibrado Borrador. No debe cambiar el stock al facturar. Consultar cada entidad desde el detalle.
8. Probar contado, datos/empresa manipulados, período cerrado y configuración faltante. La recepción ya confirmada debe permanecer; el reconocimiento financiero fallido no debe dejar artefactos parciales. Repetir la misma factura después de una respuesta perdida y comprobar idempotencia.
9. Ejecutar el runner preparado solo tras completar/revisar el manifiesto y autorizar sus escrituras. Para concurrencia, usar una orden exclusiva que pueda conservarse y documentar los IDs creados. No ejecutar la muestra de IDs cero.
10. Revisar roles y auditorías con los responsables de Inventario/Finanzas. Acordar por separado devoluciones, cancelación de facturas y reversión de recepciones; no desmarcar llegada ni borrar movimientos como solución.

## Artefactos y conclusión

Logs y DACPAC temporal Sql160: C:\Users\jacru\AppData\Local\Temp\ASEISA-Integracion-Compras\ (sql.log, api.log, web.log, seguridad.log, tests*.log, node-*.log y sql160\BD.dacpac). Hash final indicado al cierre de este documento.

La integración solicitada quedó implementada localmente, con crédito, trazabilidad y separación de permisos. La publicación y validación integral siguen pendientes. Ningún resultado aislado sustituye el ensayo transaccional/concurrente contra SQL y el recorrido completo con las tres aplicaciones reales. No se ejecutó el runner de escrituras ni se generaron recepciones artificiales en la base habitual.

SHA256 del DACPAC Sql160 final: 2C1977A1B6E445037D2B5C89593CE72FF87EFBE1FB63B83339D7303DE832CAE5.

