# Reportes contables y metadatos de facturación — revisión local 2026-12-13

> Estado 2026-12-14: excepción temporal de runtime 10.0.15 autorizada por el usuario. Utilizar exclusivamente la entrega Contabilidad-Temporal-net10.0.15 tras validar respaldo y pruebas. Riesgo residual documentado en SEGURIDAD-CVE-2026-128145.md; no es un runtime corregido.

## Decisiones y alcance

Se conserva el trabajo pendiente del circuito de cobros, administradores y configuración de publicación. No se accedió a Azure, no se modificaron bases reales ni se realizaron commits/push/merge. La evidencia de Azure fue proporcionada por el usuario. Las escrituras de prueba se limitaron a bases nuevas ASEISA_Cobros_Pruebas_yyyyMMddHHmmss en la instancia privada LocalDB.

### Reconocimiento común

VW_AsientosReconocidos es la fuente común de Balance de Comprobación, Estado de Resultados, Balance General (detalle/totales), Libro Mayor y Flujo de Efectivo.

- Incluye Contabilizado y Activo heredado; Emitida sólo para origen Factura.
- Excluye Borrador, Cancelado, Inactivo y Aprobado. No se encontró transición contable que genere Aprobado ni escenario oficial que lo defina como reconocimiento definitivo. No se confunde aprobación de usuarios con contabilización.
- Una fila vigente reconocida se incluye. Un original ya revertido y no vigente también permanece cuando existe su reversión reconocida: ambos deben sumar, para conservar el efecto neto. No se aplica es_vigente=1 indiscriminadamente.
- Borradores cancelados y sustitutos no contabilizados quedan excluidos; un sustituto contabilizado se reconoce una sola vez por sus líneas. Se conserva el orden por fecha/asiento/línea en Mayor.
- No se cambian estados, fechas ni importes de los asientos. Los filtros de fechas/períodos y los controles de las operaciones siguen vigentes; consultar un período cerrado no equivale a permitirle escrituras.

Se corrigió además una multiplicación en Flujo de Efectivo: una misma cuenta contable podía estar asociada a varios bancos y el JOIN repetía sus líneas. Ahora se consulta la existencia bancaria sin multiplicar movimientos. Se corrigió la utilidad comparativa de Patrimonio en Balance General, que anteriormente fijaba el período anterior en cero.

### Moneda

Los contratos de los cinco reportes llevan Moneda explícita. Web y PDF muestran código monetario con formato numérico es-CR; no dependen de la cultura del servidor ni fijan símbolos ₡/$. Excel conserva números y documenta la moneda base verificada en Resumen y Filtros.

ValidarMonedaReporteContable verifica la moneda base y los asientos reconocidos hasta la fecha final antes de consolidarlos. No convierte importes nominales ni mezcla documentos extranjeros. Si falta moneda verificable o difiere de la base, detiene la consulta/exportación con mensaje funcional seguro (51528/409).

Para facturas heredadas AST-FAC-ID, la vista puede verificar moneda y tipo de cambio contra la FACTURA de la misma empresa e identificador exacto. Son datos del documento de origen, no la moneda actual del cliente ni una atribución por defecto. Esto no rellena los NULL históricos de ASIENTO_CONTABLE. Otros orígenes sin evidencia quedan pendientes de revisión y no se suman como si fueran CRC.

CxC ya conserva totales por moneda y no se modificó su cálculo. En CxP se eliminó también la presunción de CRC: utiliza la moneda documentada en FACTURA_PROVEEDOR. Si falta o difiere de la base, no consolida saldos incompatibles. Las obligaciones heredadas sin factura documentada pueden quedar bloqueadas para este reporte hasta revisar su evidencia; no se reparan automáticamente. Los reportes comerciales REP-001 a REP-005 mantienen sus reglas.

### Naturaleza

Los requerimientos oficiales CON-004/005 revisados no definen una modalidad de contracuenta o excepción a la naturaleza ordinaria. Se aplica Activo/Gasto→Deudora y Pasivo/Patrimonio/Ingreso→Acreedora en Web, Flujo y SQL. La interfaz filtra opciones y explica la regla; el servidor rechaza peticiones manipuladas. Las hijas siguen heredando tipo/naturaleza de la principal y no se permite heredar una combinación incompatible. Editar una cuenta inconsistente requiere revisión previa; no se corrige silenciosamente.

Una futura cuenta compensatoria legítima requerirá clasificación explícita y aprobación funcional, no deducción por nombre ni evasión de la validación. No se agregó un CHECK global que impidiera actualizar el esquema sobre las tres filas antiguas conocidas.

### Nuevas facturas e historial

FacturarOrdenDeVenta conserva sus transacciones, importes, vendedor y prevención de facturación duplicada. Cuando genera asiento, exige CUENTA_CXC con diario activo de Ventas y distribución activa de la misma empresa. Guarda diario, moneda, tipo de cambio, contacto del cliente empresarial, referencia de factura y origen_id=id_factura; las líneas conservan la distribución configurada. CIRCUITO_COBROS sigue independiente y exige Bancos.

No se implementó conversión multimoneda: nuevas facturas con generación contable requieren moneda base y tipo de cambio 1. Configuración incompatible o datos de moneda no soportados revierten la transacción completa. No se modifica AST-FAC-1: la pantalla muestra el diario, referencia, contacto, moneda, cambio e identificador de origen como no documentados cuando son NULL, en lugar de seleccionar el primer diario. Diario es nullable en el contrato de lectura y obligatorio al guardar mediante validación explícita.

Una eventual reparación de metadatos de AST-FAC-1 debe aprobarse por separado: contrastar factura/cliente y configuración histórica acreditada, especialmente el diario/distribución que no pueden deducirse del catálogo actual. No se preparó una asignación arbitraria ni una recreación del asiento.

## Archivos principales

- SQL: VW_AsientosReconocidos, ValidarMonedaReporteContable; ObtenerBalanceComprobacion, ObtenerEstadoResultados, ObtenerBalanceGeneralDetalle/Totales, ObtenerLibroMayor, ObtenerFlujoEfectivo, ObtenerReporteCuentasPorPagar; AgregarCuentaContableRaiz, AgregarCuentaContable, EditarCuentaContable, GuardarConfiguracionContable, FacturarOrdenDeVenta; BD.sqlproj.
- Contratos: modelos financieros de API/Web; Compartido/Contabilidad/MonedaContable.cs y ContratosContabilidad.cs; inclusión compartida en ambos Abstracciones.csproj.
- Capas: ReportesDA.cs, ReportesFlujo.cs, CuentaContableFlujo.cs y traducción centralizada de errores.
- Web: páginas de los cinco reportes y CxP, Detalle_Asiento y Formulario_CuentaContable; naturaleza-cuenta.js.
- PDF: ExportadorBalanceComprobacion, BalanceGeneral, EstadoResultados, LibroMayor, FlujoEfectivo y CuentasPorPagar.
- Pruebas: tests/ReportesContables, Ejecutar-Regresiones.ps1 y dependencia enlazada del ejecutor RevalidacionIdentidad.ASEISA. La prueba REP-002 compara FacturarOrdenDeVenta con el script de actualización vigente, manteniendo la comparación exacta y las verificaciones de vendedor; no se reescribió el script histórico REP-002.

## Scripts independientes para revisión

1. scripts/Contabilidad-ActualizarReportesFinancieros.sql: vista nueva y procedimiento de validación nuevos; actualización puntual de procedimientos enumerados. Sin DML de datos empresariales, sin cambios a columnas/índices ni PostDeploy. Destino Azure exacto, aprobación desactivada y transacción/rollback. Las definiciones dinámicas deben coincidir con el proyecto autoritativo; no ejecutar el DACPAC completo para esta corrección.
2. scripts/Contabilidad-RepararNaturalezasEmpresaPrueba.sql: exclusivamente empresa 1, cuentas 2/11/12 con códigos/nombres/tipo/jerarquía aprobados. Requiere completar cédula empresarial esperada y actor autorizado, revisar respaldo y cambiar @aprobar a 1. Bloquea destino inesperado, transacciones abiertas y datos diferentes. Corrige sólo Deudora→Acreedora, audita cada fila y verifica las tres después. Repetirlo no duplica auditoría. No cambia asientos, facturas, pagos ni saldos nominales.

Ambos scripts se entregan con @aprobar=0; **no ejecutados en Azure**. Las adaptaciones de destino e IDs para los ensayos existen sólo en memoria del test. La reparación sintética usa una raíz distinta porque los IDs 2/11/12 del escenario de prueba no representan las cuentas reales; el archivo de producción conserva exactamente los IDs aprobados por el usuario.

## Procedimiento posterior en Azure (pendiente de aprobación)

1. Revisar diff, resultados y scripts. Conservar versiones desplegadas y exportar definiciones SQL actuales. Verificar retención y punto recuperable de Azure SQL; ensayar PITR en otra base. No considerar un BACPAC sustituto del respaldo administrado. Referencia: https://learn.microsoft.com/en-us/azure/azure-sql/database/recovery-using-backups?view=azuresql .
2. Consultar en modo lectura la empresa, sus cuentas/jerarquía y el actor. Revisar configuraciones de CUENTA_CXC (Ventas/distribución), CIRCUITO_COBROS (Bancos/distribución) y moneda. Identificar cualquier Aprobado utilizado en asientos o moneda no respaldada antes de aplicar la regla.
3. Coordinar mantenimiento y detener Web/API. Ejecutar el script de esquema entero primero con aprobación 0 y luego, sólo tras aprobación, con 1. No usar el script anterior del circuito para sobrescribir las nuevas definiciones después de esta actualización.
4. Aprobar la reparación de naturalezas separadamente. Completar su cédula y actor exactos, revisar la vista previa y ejecutar el lote completo. Si los datos no coinciden, detenerse; no retirar comprobaciones. No incluir AST-FAC-1 en esta reparación.
5. Recompilar/empaquetar API y Web desde este estado revisado, conservando catálogos y variables de entorno según el preparador existente; probar los ZIP nuevos antes de publicar. Los ZIP preparados para el circuito en la fase anterior **no contienen estas correcciones**. Seguridad.API no requiere un cambio funcional para este alcance.
6. Publicar manualmente sólo después de aprobación. Iniciar API y Web y verificar login/roles, consultas y exportaciones. Mantener correo/configuración existente; no ejecutar nuevos cobros ni rehacer facturas para corregir los reportes.
7. Con el mismo período y sin otras operaciones, comprobar Balance de Comprobación 299.450/299.450, siete cuentas, CxC cero, Bancos 107.350, Ingresos 95.000, IVA repercutido 12.350 y naturalezas Acreedoras de los tres pasivos. Contrastar Mayor, Resultado, Balance General, Flujo, Excel y PDF.
8. AST-FAC-1 debe continuar con NULL documentados en detalle y reconocerse una sola vez por sus líneas. Probar una factura nueva con datos sintéticos autorizados: diario Ventas, metadatos completos, confirmación/CxC sin duplicados. No reutilizar FAC-000001 para una nueva facturación.

Ante fallo del lote, su transacción revierte los cambios. Tras COMMIT, mantener mantenimiento y evaluar recuperación coordinada desde copia/PITR en otra base y paquetes anteriores. No revertir estados ni insertar asientos para compensar un error de consulta. La corrección de naturaleza puede modificar saldos orientados por naturaleza en informes históricos: conservar auditoría y evidencia antes/después; no cambia débitos/créditos registrados.

## Límites

No se conoce el estado actual de Azure más allá de los resultados aportados. Permanecen pendientes la actualización manual, configuración del entorno y prueba visual final en Azure. El soporte de conversión histórica multimoneda y de contracuentas explícitas no se inventó ni se implementó. Los archivos exactos y resultados finales de pruebas quedan registrados en MODULO-CONTABILIDAD.md y en la carpeta temporal de validación.
## Preparación controlada de Azure — 2026-12-13

**BLOQUEO DE SEGURIDAD: los ZIP de esta preparación están generados y probados funcionalmente, pero NO están aprobados para despliegue.** La auditoría pública actual detecta Microsoft.Bcl.Cryptography 10.0.2 transitivo de IdentityModel/JWT en Web y API, con CVE-2026-128145 / GHSA-jhxf-6qff-p2jg (alta, denegación de servicio). El aviso señala 10.0.16 como corrección de la rama 10. También afecta runtimes .NET 10 hasta 10.0.15; el equipo local tiene 10.0.12. No se consultó la versión de Azure. No se cambiaron dependencias ni instalaciones del equipo en esta preparación.

El paquete vulnerable ya estaba en los ZIP Web/API originales v2, no fue introducido por las correcciones de reportes. Seguridad no contiene Microsoft.Bcl.Cryptography en sus dependencias auditadas; no requiere nuevo ZIP por estos cambios contables. Todas las aplicaciones requieren comprobar runtime parcheado en App Service. No suponer que seleccionar «.NET 10» confirma su parche exacto. El operador puede consultar `dotnet --list-runtimes` desde la consola Kudu de cada aplicación, sin cambiar configuración. No se recomienda un paquete self-contained o cambio de arquitectura sin revisar previamente Windows F1 y sus límites.

Antes de declarar listos nuevos ZIP: actualizar de forma controlada la dependencia vulnerable de Web/API dentro de la rama compatible, usar runtime parcheado, repetir auditoría y pruebas desde artefactos nuevos. La corrección de seguridad se deja expresamente pendiente: esta solicitud era de preparación y diagnóstico. No actualizar automáticamente a .NET 11.

Aviso oficial: https://github.com/advisories/GHSA-jhxf-6qff-p2jg . La primera consulta de auditoría de API/Seguridad encontró 401 del feed GitHub Packages; se completó la consulta con los activos restaurados y el origen público NuGet, sin modificar credenciales. Antes de futuras restauraciones comprobar privadamente la autenticación del feed; no pegar PAT en documentación o chat. La auditoría pública no certifica ausencia de defectos en código privado.

### Etapa 1 — Respaldo recuperable, sin actualizar todavía

1. En Azure Portal seleccione la suscripción **Azure for Students** correcta y el recurso rg-aseisa → aseisa-sql-server → ASEISA_BD. Revise estado de la suscripción y crédito disponible en Microsoft Azure Sponsorships. No presuponga que el servicio de SQL usa una oferta gratuita porque los App Services sean F1; F1 sólo describe el plan web.
2. En ASEISA_BD → Compute + storage / Proceso y almacenamiento anote el nivel real (Basic, General Purpose/serverless, oferta gratuita, etc.). No cambie nivel, suscripción ni límites de gasto para esta comprobación. Revise el coste previsto de una segunda base.
3. En el servidor SQL → Backups / Copias de seguridad → Retention policies / Directivas de retención seleccione ASEISA_BD. Anote la retención PITR actual. Basic y la oferta gratuita pueden limitarla a siete días. No reduzca retención. Esta revisión no exige configurar LTR ni ampliar el servicio.
4. Abra ASEISA_BD → Restore / Restaurar y compruebe el intervalo recuperable disponible. Azure SQL mantiene respaldos automáticamente; no hay un BACKUP DATABASE manual a .bak para esta modalidad. Tener acceso SQL desde SSMS no basta para restaurar desde Portal: se requiere autorización Azure de propietario/colaborador o rol apropiado sobre el servidor/grupo.
5. Cuando decida comenzar la ventana de mantenimiento, detenga manualmente Web y API; para una referencia sin escrituras de autenticación, detenga también Seguridad temporalmente (no se vuelve a publicar). Evite ediciones desde SSMS u otros clientes y confirme que no haya escrituras en curso. No se ha realizado ninguna de estas acciones por Codex.
6. Registre la hora UTC de referencia T0 después de detener las escrituras. Puede usar una consulta `SELECT SYSUTCDATETIME();` desde SSMS; es sólo lectura. Espere hasta que el Portal ofrezca un punto recuperable T igual o posterior a T0, todavía anterior a cualquier actualización. Compruebe la zona horaria indicada en el selector; no confunda la hora local con UTC.
7. En Restaurar seleccione ese punto y un **nombre nuevo**, por ejemplo ASEISA_BD_PreReportes_20261213_UTC. Mantenga el servidor lógico correcto y confirme que el nombre no sea ASEISA_BD ni otra base existente. La restauración PITR crea otra base; no sobrescribe el origen.
8. Revise nivel, cuota y precio de la base restaurada antes de Crear. Una restauración no pasa a ser una base de oferta gratuita; puede consumir crédito de Students. Si faltan crédito/cuota/permisos o el Portal impide la acción por la oferta, deténgase y conserve el error. No convierta ASEISA_BD a pago ni elimine recursos para forzar la prueba.
9. Cree la restauración sólo cuando acepte su coste y espere hasta Online/En línea y operación completada. Esto verifica una recuperación real; una captura del menú Restaurar no la sustituye.
10. Conéctese desde SSMS a la **copia nueva**, confirme `DB_NAME()` y servidor. Ejecute scripts/Contabilidad-PrevalidacionAzureReportes.sql, exclusivamente SELECT. Contraste con el origen antes de tocarlo: asientos COM-1/AST-FAC-1/BAN-1/BAN-2 con sus importes; factura Pagada/saldo cero; banco 107.350 si no hubo operaciones nuevas; naturalezas antiguas Deudoras de IDs 2/11/12 y metadatos NULL de AST-FAC-1. Compare también objetos y configuraciones. Si los datos actuales cambiaron, use la comparación actual, no estos valores como cifras forzadas.
11. Conserve evidencia: nombre y estado de copia, T0/T en UTC, retención, resultados de validación, paquetes previos y definiciones SQL actuales exportadas. No cambie las conexiones de las aplicaciones a la copia ni la arranque con envíos de correo. No elimine la copia hasta finalizar y aprobar las comprobaciones de la actualización; vigile su consumo de crédito y cierre conexiones cuando termine.
12. Deténgase aquí para revisar el resultado de la etapa 1. No ejecutar los scripts de actualización/reparación ni subir ZIP hasta resolver el bloqueo de seguridad y aprobar la siguiente etapa. Un BACPAC puede servir como exportación adicional, pero no sustituye PITR/recuperación verificada.

Fuentes oficiales consultadas:
- Recuperación: https://learn.microsoft.com/en-us/azure/azure-sql/database/recovery-using-backups?view=azuresql .
- Retención: https://learn.microsoft.com/en-us/azure/azure-sql/database/automated-backups-change-settings?view=azuresql .
- Oferta gratuita y restauración: https://learn.microsoft.com/en-us/azure/azure-sql/database/free-offer-faq .
- Crédito Students: https://learn.microsoft.com/en-us/azure/education-hub/azure-dev-tools-teaching/azure-students-program .

### Revisión de scripts y requisitos para la etapa siguiente

Ambos scripts son compatibles por sintaxis y objetos utilizados con Azure SQL Database, sin BACKUP/RESTORE tradicionales, SQL Agent, archivos físicos o USE entre bases. No requieren SQLCMD ni contienen GO; ejecutar siempre el lote completo. Destino validado: servidor aseisa-sql-server, ASEISA_BD, EngineEdition=5. No se ejecutaron contra Azure.

- **Actualización:** una vista y 13 SP (14 definiciones iguales al proyecto), transacción/rollback, aprobación 0. Depende del esquema previo de Contabilidad/circuito, incluidas cuenta nullable, metadatos históricos y vigencia. Requiere permisos DDL sobre dbo. No modifica directamente filas empresariales ni elimina objetos, claves o índices. CREATE OR ALTER permite repetirlo. No reejecutar después scripts históricos del circuito/REP-002 que sobrescriban sus definiciones.
- **Reparación:** requiere actor empresarial activo con rol Administrador/Contador, cédula empresarial esperada y coincidencia exacta de los tres IDs, códigos, nombres, tipo y jerarquía. El usuario SQL necesita UPDATE de cuentas e INSERT de bitácora (o permisos administrativos equivalentes). No sustituir el actor por un Superadministrador. Mantiene FK; la modificación actualiza rowversion y puede invalidar formularios abiertos, por lo que se requiere mantenimiento.
- **Datos históricos:** la reparación cambia cómo se orientan los saldos por naturaleza, incluso al consultar períodos anteriores, pero no cambia débitos/créditos. No repara AST-FAC-1 ni repite cobros. Las configuraciones existentes no se reasignan.
- **Reconocimiento:** Aprobado queda fuera; revisar antes que no existan asientos reales que dependan de esa etiqueta como estado definitivo. Originales revertidos permanecen junto a su reversión reconocida. No filtrar todo por es_vigente=1.
- **Moneda/configuración:** una moneda no verificable o distinta de la base bloquea consolidación. En CxP falta de factura documentada también requiere revisión. CUENTA_CXC debe tener diario Ventas/distribución activa para nuevas facturas; CIRCUITO_COBROS conserva Bancos. No cambiar esas filas automáticamente durante el despliegue.
- **Reversión:** un fallo previo al COMMIT revierte el lote. Tras COMMIT, recuperar coordinadamente aplicación/base desde el punto/copia verificado. No eliminar/revertir movimientos para compensar un error de consulta. No cambiar conexiones ni sobrescribir la base original automáticamente.

La consulta nueva de prevalidación no llama procedimientos ni hace escrituras. Sirve también para validar la copia restaurada, comprobando siempre el nombre de base en la primera salida.



## Procedimiento vigente tras aceptación temporal (2026-12-14)
Consulte ACTUALIZACION-TEMPORAL-NET10-15.md para el orden completo de respaldo, circuito, actualización financiera, reparación independiente y ZIP. Sustituye el bloqueo preventivo anterior sólo para esta excepción autorizada; no elimina la vulnerabilidad residual ni las comprobaciones de integridad. Las SQL y reparaciones no cambiaron por el ajuste de runtime.

