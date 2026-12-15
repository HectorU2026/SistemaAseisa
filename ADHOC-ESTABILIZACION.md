# Constructor Ad-Hoc — estabilización y cierre en Azure (2026-12-15)

## Cierre manual confirmado en Azure — 15/12/2026

Estado actual: despliegue consolidado completado por el usuario. Las secciones de implementación local y preparación siguientes se conservan como historial; las referencias antiguas a «sin despliegue» o a propuestas de relaciones/instantáneas no describen este cierre.

El usuario confirmó actualización de nueve vistas y dos procedimientos, publicación de los paquetes API y Web y resultado satisfactorio de las once pruebas principales PA-01 a PA-11. Confirmó relaciones Facturas–Detalle y Facturas–Ventas, rechazo controlado de combinaciones no autorizadas, columnas/registros de Excel y PDF, conservación de configuración, cambio de módulo, limpieza y caducidad de la instantánea. Los reportes financieros/comerciales conservaron sus resultados esperados. Los logs descargados de API/Web fueron revisados por el usuario sin coincidencias con los patrones SQL, HTTP y errores inesperados buscados. Esa búsqueda no demuestra ausencia absoluta de errores ni constituye inspección remota realizada por Codex.

Evidencia automatizada independiente: 37 suites y 7797 comprobaciones satisfactorias en la preparación local; no confundirlas con las once pruebas manuales ni sumar nuevamente las 117 AdHoc/403 Razor incluidas. Los logs originales y las pruebas sobre ZIP se conservan fuera de Git en las rutas de preparación documentadas. El resumen de la última repetición previa al commit se registra en el cierre de validación local.

Pendientes expresos: inventario perpetuo (sin iniciar ninguna etapa); reconocimiento y clasificación de Costo de Ventas (sin alterar el tratamiento validado); dependencias/runtime vulnerables pospuestos temporalmente; diferencias de zona horaria (sin conversión histórica implementada); comprobaciones manuales complementarias de aislamiento entre empresas/usuarios e inmutabilidad del snapshot en Azure. No se acredita prueba manual específica de cada exportación financiera, de cada origen individual ni de cada celda de exportación cuando no exista registro detallado de ese recorrido. Las validaciones de rondas anteriores conservan su fecha y alcance, sin extenderlas a este despliegue.


> Fase 2 (2026-12-15): las relaciones de los casos A/B, el orden SQL y las instantáneas acotadas ya están implementados localmente. La sección final «Relaciones e instantáneas — fase 2» sustituye los pendientes de la fase 1 para esos puntos. No hay despliegue ni ejecución en Azure.


## Alcance y evidencias

Implementación local autorizada; sin Azure, escrituras de bases, cambios de estados/identificadores históricos, SQL de publicación ni paquetes. Se preservan los cinco documentos ya pendientes antes del encargo. No se implementaron relaciones nuevas ni cambios de reconocimiento contable.

El usuario confirmó en Azure las nueve fuentes individuales (Compras, Contabilidad, CxC, CxP, Inventario, Movimientos de inventario, Detalle de facturas, Facturas y Ventas), Limpiar, selección mínima, acceso A/C, equivalencia de ambos botones Excel y omisión de IdentificacionCliente en Excel. No equivalen a pruebas realizadas por Codex contra Azure.

## Correcciones implementadas

- Un botón Excel y uno PDF; eliminación de referencia a reporte-adhoc.css inexistente. Estilos acotados al constructor en Reportes.css.
- Módulo enlazado y columnas conservadas al ejecutar o fallar. Reconstrucción por Vista/Columna, sin depender de igualdad literal de JSON.
- Cinco estados: inicial, resultados, vacía, modificada y fallida. Modificar módulo/columnas retira resultados y exportaciones en el navegador. Limpiar es un GET al constructor vacío. Los campos de exportación conservan la última selección ejecutada.
- DOM mediante createElement/textContent, sin interpolar metadatos en innerHTML. Razor codifica los atributos ocultos. Formularios POST conservan antiforgery.
- Metadatos compartidos: etiquetas, fechas, cantidades, porcentajes, importes e identificadores. No cambian los nombres de vista/columna usados por SQL.
- Fecha simple dd/MM/yyyy; actualización/movimiento con hora relevante dd/MM/yyyy HH:mm cuando el tipo no es DATE. Sin conversiones de zona horaria ni cambios de precisión almacenada.
- Identificadores textuales conservan ceros iniciales. Nulo se presenta como raya, distinto de cero. Cantidades sin ceros superfluos; importes con dos decimales y porcentajes sin multiplicación visual por 100.
- Moneda sólo si la columna Moneda de la misma fuente está seleccionada y documentada. No se atribuye moneda de otra fuente. Inventario, movimientos, CxC/CxP, detalles y asientos requieren revisión de procedencia antes de ampliar moneda; sin símbolo mientras sea desconocida. Seleccionar Moneda en Facturas/Ventas permite identificarla en sus importes.
- Exportador Excel exclusivo Ad-Hoc: incluye todas las columnas permitidas/seleccionadas, incluso IdentificacionCliente; conserva su orden, números/fechas nativos y texto identificador. Sin cambios al helper genérico ni a exportadores REP001–005/financieros.
- Excel y PDF válidos sin filas, con encabezados definidos por la selección. Empresa consultada en EMPRESA por ID del contexto autenticado, usando la misma conexión configurada, sin reconstruir ConnectionString.
- PDF A4 horizontal, letra 9, bloques de hasta cinco columnas, número de fila correlativo común y encabezados según tipo; conserva todas las columnas. Facturas con 16 columnas ocupa cuatro bloques en la fixture de una fila. Se cambia espacio por legibilidad, no se omite información.
- Se rechazan columnas repetidas, nombres de salida colisionados y fuentes/módulos/columnas ajenos al diccionario. Límites permanecen: 1–10000 filas, máximo 64 columnas; Web usa 1000. Mensajes funcionales Ad-Hoc mediante códigos conocidos del manejo centralizado, sin exponer SQL.
- Orden estable del conjunto recibido, usando valores originales de columnas seleccionadas y comparador ordinal. No resuelve el subconjunto de TOP sin ORDER BY SQL: esa garantía requiere claves verificables y aprobación de cambios de vistas/procedimiento. Al alcanzar el límite se advierte posible truncamiento en Web/Excel/PDF.

## Correspondencia y limitación de instantánea

Las exportaciones reejecutan la última selección, validada nuevamente en servidor; no aceptan filas del navegador. Web, Excel y PDF utilizan los mismos metadatos de columnas y presentación. No se garantiza una instantánea exacta si cambian datos, diccionario o el subconjunto TOP entre solicitudes; se informa en pantalla y documentos. No se afirma que el resultado limitado contenga todos los registros.

Propuesta pendiente: instantánea server-side identificada por nonce aleatorio, ligada a empresa y usuario autenticados, revalidación de permisos al exportar y TTL corto. Presupuesto global y por usuario, tamaño máximo serializado y rechazo explícito al excederlo; nunca fallback silencioso a reconsulta. En F1 evitar caché sin límite, filas en cookies/TempData y almacenamiento de datos financieros en el navegador. Reinicio/expiración debe pedir generar nuevamente. Deben aprobarse almacenamiento, presupuesto y caducidad antes de implementarla; una solución distribuida agregaría infraestructura. No implementada en este encargo.

## Relaciones: causa, granularidad y propuesta pendiente

ObtenerReporteAdHoc exige coincidencias no nulas de DICCIONARIO_DATOS.llave para conectar vistas. 01-CatalogosIniciales.sql inserta esas llaves NULL y las vistas actuales no exponen IdFactura/IdVenta. Esto explica el impedimento del diseño actual; confirmar los valores instalados exactos con scripts/Diagnostico-AdHoc-Relaciones.sql (sólo SELECT, no ejecutado). No se dispone del número SQL del fallo remoto para certificarlo independientemente. El mensaje genérico pierde detalle porque las respuestas BadRequest antiguas eran strings y el lector central sólo reconoce objetos/códigos seguros; las rutas actuales devuelven códigos conocidos.

| Caso | Relación real | Granularidad propuesta | Riesgo |
|---|---|---|---|
| A: Facturas + DetalleFacturas | FACTURA.id_factura → DETALLE_FACTURA.id_factura, 1:N | Una fila por (IdFactura, IdProducto), PK del detalle | Total/IVA/saldo de factura repetidos por producto |
| B: Facturas + Ventas | FACTURA.id_venta → VENTAS.id_venta, N:1 | Una fila por IdFactura | Una venta puede tener varias facturas: el esquema no impone UNIQUE sobre FACTURA.id_venta; no afirmar 1:1 |

Diseño propuesto: agregar IDs técnicos necesarios a las vistas, sin ofrecerlos automáticamente como columnas públicas; permitir sólo relaciones explícitas aprobadas por par de fuentes. Unir por IdFactura/IdVenta y comprobar IdEmpresa en cada extremo y relación. Nunca relacionar NumeroFactura, nombres, importes, ni llaves de texto inventadas. No usar DISTINCT para eliminar líneas reales. Definir fuente base canónica y orden estable por clave física, independiente del orden en que el usuario selecciona columnas.

Caso A: marcar cada medida como Encabezado de factura (repetido, NO sumar por línea) o Detalle de factura (sumable según moneda y significado). Mostrar documento identificador y advertencia en los tres formatos; no generar total de encabezado sobre las filas del detalle. Un resumen separado por IdFactura podría agregarse sólo con alcance aprobado. Caso B: diferenciar Total de factura de Total de venta; repetir una venta en varias facturas tampoco la convierte en medida sumable por factura. Las etiquetas compartidas ya distinguen fuentes cuando el alias se repite.

No habilitar automáticamente combinaciones N:M o dos ramas 1:N (por ejemplo, factura/detalles/pagos) sin granularidad explícita. Fuentes incompatibles deben mostrar una explicación y conservar selección. Los nueve orígenes individuales siguen permitidos. No se bloquean todas las combinaciones: se conserva el mecanismo existente para relaciones válidas ya configuradas dentro del módulo; no se agregan llaves arbitrarias ni SQL nuevo. El módulo es una validación adicional, no una prueba de relación.

## Análisis semántico

- VW_AdHoc_Ventas.NumeroFactura es VENTAS.numero_comprobante: VEN-COT es identificador de venta, no FAC. La presentación ahora dice Número de venta sin modificar identificador ni valor. Incorporar un Número de factura separado exige resolver la relación N:1 y no escoger una factura arbitraria.
- Estado de venta y Estado de factura provienen de catálogos/ciclos distintos; Emitida/Pagada no deben forzarse a coincidir. Se etiquetan por origen.
- VW_AdHoc_Ventas.Vendedor procede de VENTAS.id_usuario, mientras REP002 usa id_vendedor_responsable. No se reasigna historia ni se cambia la vista. Se presenta Usuario registrado en la venta para no afirmar que representa al responsable comercial. Propuesta pendiente: columna separada y nullable de responsable histórico con su FK empresarial, sin backfill inventado.
- CxC Estado procede de ESTADO a través de cxc.id_estado; Activo es administrativo. Saldo cero sigue incluido y ahora se etiqueta Estado del registro. El estado de factura es independiente. No se reescriben saldos ni estados.
- VW_AdHoc_Asientos filtra Contabilizado/Activo/Emitida pero no aplica exactamente VW_AsientosReconocidos ni es historial completo (excluye borradores/cancelados). No se cambió. Propuesta: definir explícitamente fuente de reconocimiento basada en la vista financiera común y otra modalidad histórica con estado/vigencia/vínculos. Conservar original y reversión reconocidos para no perder el efecto neto; no sumar duplicados ni excluir arbitrariamente el original. Requiere decisión previa.

## Referencias de Azure para regresión

Compras: cuatro órdenes. Contabilidad: diez líneas/cuatro asientos, Debe/Haber 299450. CxC 107350 original/0 pendiente; CxP 84750 pendiente. Inventario: teclados 23 × 15000 = 345000; mouse 27 × 8000 = 216000. Recepción de cinco teclados: 75000. Detalle factura: dos líneas, 2 × 25000 y 3 × 15000, subtotal 95000. Factura FAC-000001 Pagada: 16 columnas, IVA 12350, total 107350, saldo 0. Ventas: 13 columnas, subtotal 95000, IVA 12350, total 107350. Fixtures locales se identifican como sintéticas, no consultas remotas.

## Archivos de implementación y pruebas

- Compartido/Reportes/PresentacionAdHoc.cs; enlaces en ambas Abstracciones.csproj.
- Web/Pages/Reportes/ReporteAdHoc.cshtml y .cshtml.cs; wwwroot/js/reporte-adhoc.js; estilos acotados en wwwroot/css/Reportes.css.
- API/Controllers/ReportesController.cs; DA/ReportesDA.cs; Flujo/ReportesFlujo.cs; IReportesDA/IReportesFlujo; Servicio/ExportadorReporteAdHoc.cs.
- Compartido/Errores/MensajesErrores.cs: sólo cuatro códigos Ad-Hoc nuevos.
- tests/AdHoc (programa y JS), tests/ReportesVentas/Web/Program.cs, enlace compartido en RevalidacionIdentidad.ASEISA.csproj y tests/Ejecutar-Regresiones.ps1.
- scripts/Diagnostico-AdHoc-Relaciones.sql: diagnóstico de sólo lectura, no sincronización.

## Límites de validación y riesgos

Las pruebas locales no prueban autenticación SQL real de Azure ni relaciones ejecutadas en Azure. No se dispone de un SQL Server aislado con autenticación SQL preparado para esta tarea; no se modificaron bases reales para obtenerlo. El acceso a datos conserva ConnectionStrings:BD y la misma SqlConnection; no reconstruye cadenas tras abrir y no habilita Persist Security Info ni MARS. El pipeline HTTP/Razor y los servicios SQL simulados cubren permisos, empresa y solicitudes manipuladas; no sustituyen una prueba SQL de integración real.

No se cambió el runtime mínimo temporal .NET 10.0.15 ni las dependencias de producción corregidas. Permanece la deuda del runtime y las advertencias previas; no se certifica seguridad del runtime. Las exportaciones muy grandes (10000 filas × 64 columnas) y múltiples usuarios pueden consumir recursos de F1; los bloques PDF aumentan páginas. Requieren ensayo de carga antes de uso intensivo. El estado modificado depende de JS; una exportación enviada sin JS sigue validando la selección y permisos en servidor.

## Validación manual futura (después de autorización de despliegue)

1. Administrador/Contador: generar cada fuente, verificar las referencias anteriores; comparar Web/Excel/PDF.
2. Conservar módulo/columnas al éxito, error y exportación fallida. Cambiar módulo/checkbox: sin filas ni exportaciones antiguas; ejecutar nuevamente. Limpiar debe reiniciar.
3. Facturas: exactamente 16 columnas en los tres formatos, incluida Identificación del cliente; ceros iniciales como texto y números/fechas reales en Excel.
4. Ventas 13 columnas: Número de venta, Estado de venta y Usuario registrado en la venta; no asumir responsable REP002. PDF en bloques legibles con la misma fila correlativa.
5. Resultado vacío válido y exportable; nulos distintos de cero; porcentajes y cantidades; Moneda seleccionada en su propia fuente, sin CRC inventado en otras.
6. Selección duplicada/manipulada, alias ambiguos, límite alcanzado y fuentes incompatibles: mensaje específico; no filtración SQL ni empresa ajena.
7. Casos A/B permanecen pendientes de aprobación/actualización de relaciones. El error debe conservar la selección y explicar la falta de relación; no demostrar éxito mediante un join inventado.
8. Auxiliar/Vendedor/Cliente: acceso directo de consulta/exportación denegado conforme SES008. Repetir REP001–005 y reportes financieros sin alterar importes.

Posteriormente requieren publicación API y Web, ninguna modificación funcional de Seguridad.API. No se prepararon ZIP ni SQL de actualización. No ejecutar el script de diagnóstico como si fuera una migración. No hubo commit/push.

## Validación final local

Resultado definitivo: **37 suites, 7,776 comprobaciones aprobadas, cero suites fallidas**. Incluye 99 pruebas específicas de formatos/archivos/validación Ad-Hoc, 10 de JavaScript y 402 de Razor Reportes/Web (incluyen las regresiones anteriores, no sumar de nuevo como independientes). SES008 API 2514, Web 2361; revalidación ASEISA 551. REP001–005 y reportes financieros incluidos en el ejecutor general. Se generaron Excel y PDF reales, con lectura ClosedXML y revisión visual de páginas renderizadas de los bloques 1 y 2 del PDF de Facturas (16 columnas, identificación con ceros preservada).

API y Web compilan Release con cero errores. Compilación final incremental: API dos advertencias NU1510, Web cero; la compilación completa previa mostró advertencias de nulabilidad existentes. El ejecutor histórico RevalidacionIdentidad.ASEISA también informa NU1903 por su dependencia de prueba Cryptography 10.0.2; no es la dependencia corregida 10.0.16 de las aplicaciones y no se publican esos ejecutores. No se alteraron paquetes para ocultar advertencias.

Los primeros intentos detectaron una dependencia de fuente enlazada faltante en el ejecutor antiguo y defectos de codificación/conteo/decodificación HTML en las pruebas nuevas; se corrigieron conservando las verificaciones y la ejecución final completa anterior pasó. No se eliminaron ni deshabilitaron pruebas.

Logs definitivos: `C:\Users\jacru\AppData\Local\Temp\ASEISA-AdHoc-Validado-20261215-002136`. Archivos sintéticos definitivos: `C:\Users\jacru\AppData\Local\Temp\ASEISA-AdHoc-Pruebas-33d468efa76c481eb70fd31137924da5`. No son paquetes de despliegue. El diff del proyecto SQL está vacío; no hay SP/vistas a sincronizar por la implementación actual. `git diff --check` satisfactorio. Sólo diagnóstico SELECT nuevo, no ejecutado.


## Relaciones e instantáneas — fase 2 autorizada

### Evidencia y diseño implementado

El usuario confirmó en Azure 106 columnas públicas, las 106 llaves NULL y las FK de detalle/factura y factura/venta habilitadas y confiables. El mecanismo genérico de llaves no sirve como catálogo de cardinalidades. ObtenerReporteAdHoc ahora mantiene una lista explícita de los nueve orígenes y permite únicamente los pares Facturas–DetalleFacturas y Facturas–Ventas, por claves físicas, independientemente del orden de selección. Otras combinaciones y tres fuentes simultáneas se rechazan de forma funcional; no se infieren transitivamente nuevas combinaciones.

Las nueve vistas incorporan AdHocId1/AdHocId2 para ordenación. Facturas/Detalle/Ventas además incorporan las claves de relación. No se ofrecen en el diccionario ni se insertan por la semilla de Azure, ni son seleccionables en el procedimiento. No cambian tablas, PK, FK ni datos históricos. Los 106 campos existentes se conservan; DICCIONARIO_DATOS.llave no se rellena.

| Fuente | Clave física de orden/granularidad |
|---|---|
| Compras | id_orden_compra |
| Contabilidad | DETALLE_ASIENTO.id_linea |
| CxC | id_cuenta_cobrar |
| CxP | id_cuenta_pagar |
| Facturas | id_factura |
| Detalle | (id_factura, id_producto), PK actual |
| Ventas | id_venta |
| Inventario | id_existencia |
| Movimientos | id_movimiento_inventario |

Caso A usa detalle como base canónica: cada fila física del detalle une a su factura por id_factura. Caso B usa factura como base: cada factura une a su venta por id_venta. Todas las vistas se restringen a @id_empresa, también dentro de cada JOIN. Los LEFT JOIN conservan la fila base; bajo las FK confiables y no nulas actuales sus padres existen. La selección de columnas mantiene el orden solicitado; el orden de filas depende de las claves de la base, no del orden de vistas solicitado. No hay DISTINCT, agrupación ni eliminación de líneas.

La PK de DETALLE_FACTURA no admite dos filas del mismo producto dentro de la misma factura; no inventar un id de línea independiente. El producto sí puede repetirse en facturas distintas y cada línea se conserva. Para permitir más de una línea de un producto en la misma factura se requeriría un cambio operativo/estructural fuera de alcance. FACTURA.id_venta es NOT NULL pero no UNIQUE: una venta puede tener varias facturas; no se supone 1:1.

Las medidas monetarias de Facturas junto a Detalle se marcan «encabezado no sumable por línea» en los tres formatos. Lo mismo para las medidas de Ventas junto a Facturas. No se genera una suma general de esas columnas. El caso actual A conserva dos líneas, subtotal de detalle 95000 y total de encabezado 107350 en cada fila; sumar ambos totales de encabezado sería incorrecto.

### Orden y límite

ORDER BY AdHocId1, AdHocId2 ocurre en SQL antes de TOP. El SP obtiene límite+1 filas como sonda; DA marca Truncado y elimina sólo la fila adicional. El límite visible sigue 1–10000 (1000 en Web); 64 columnas. Llegar exactamente al límite sin otra fila no produce un falso truncamiento. La API comunica la bandera en cabecera y la conserva en la instantánea/documentos. Se retiró la ordenación por valores de presentación de la fase 1. La consulta de fechas y los criterios de reconocimiento existentes no se modificaron.

### Instantánea acotada implementada, sin infraestructura nueva

La API conserva un JSON privado inmutable de filas, metadatos, nombre de empresa y truncamiento. La consulta devuelve el identificador en X-AdHoc-Consulta y la bandera en X-AdHoc-Truncado; el cuerpo de filas sigue siendo compatible. Web guarda el identificador opaco en los formularios de exportación y no envía filas como autoridad.

- Caducidad absoluta: cinco minutos, basada en TimeProvider UTC. No es una conversión de las fechas de negocio.
- Máximo por instantánea: 2 MiB serializados; el stream corta durante la serialización, antes de crear un JSON ilimitado.
- Máximo global retenido: 8 MiB serializados y cuatro consultas por usuario/empresa; las caducadas se purgan al acceder.
- Dos exportaciones simultáneas Ad-Hoc por proceso; se rechaza la tercera sin cola ilimitada. Las lecturas no consumen ni modifican la instantánea.
- Identificador aleatorio criptográfico de 256 bits. Lectura ligada a usuario, empresa y firma de la selección/límite. Se revalidan SES008 y empresa en cada solicitud.
- Excel/PDF (incluida la ruta genérica de Excel) usan sólo la instantánea. No hay fallback a reconsulta si falta, caduca, cambia la configuración o se reinicia la API.
- Modificar la configuración retira los formularios/identificador de la interfaz; una solicitud con el identificador anterior y columnas alteradas es rechazada por firma. La copia anterior del servidor caduca; no se hace una llamada remota en cada checkbox para borrarla. Un identificador antiguo sigue representando exclusivamente su consulta original hasta caducar, con permisos vigentes.
- No hay datos de filas en cookies, TempData, logs ni un nuevo almacenamiento externo. No se implementó caché distribuida. En múltiples instancias sin afinidad puede requerirse regenerar; App Service F1 actual utiliza el proceso local. El presupuesto serializado no es una garantía absoluta sobre toda la memoria de QuestPDF/ClosedXML; sigue pendiente ensayo de carga intensiva.

La empresa y las etiquetas exportadas son las capturadas al ejecutar, aunque después cambie el catálogo. Las solicitudes paralelas de exportación leen copias del mismo contenido. Los endpoints directos de exportación Ad-Hoc ahora requieren ConsultaId obtenido al ejecutar; los clientes que reconsultaban directamente deben adaptarse. No se amplían permisos.

### SQL incremental y reversión preparados

- scripts/AdHoc-ActualizarRelaciones.sql: nueve vistas y dos procedimientos existentes, CREATE OR ALTER, sin cambios de datos comerciales ni de catálogo. @aprobar=0. Un solo lote, no requiere SQLCMD. Valida servidor aseisa-sql-server, ASEISA_BD, EngineEdition=5, transacción externa inexistente y objetos previos; valida las claves después. XACT_ABORT, transacción y rollback completo.
- scripts/AdHoc-RevertirRelaciones.sql: restaura esas once definiciones anteriores tomadas de HEAD, sin BOM dentro del SQL dinámico. Mismas guardas y aprobación desactivada. No borra tablas ni datos.
- deploy/azure/01-CatalogosIniciales.sql excluye las claves AdHoc% en instalaciones nuevas; ObtenerDiccionarioDatos también las oculta. El PostDeploy histórico no incluye semilla dinámica que requiera modificación. BD.sqlproj ya incluye los once objetos existentes; no hay nuevos objetos que registrar.
- Los scripts históricos de integración se conservan como históricos. La prueba de correspondencia verifica las definiciones sustituidas contra el nuevo incremental y las restantes contra el script anterior, manteniendo comparación exacta. No aplicar después un script histórico que restaure versiones antiguas de estas once definiciones.

Procedimiento manual FUTURO, sólo después de autorización: verificar respaldo recuperable/PITR y exportar las definiciones instaladas (especialmente si difieren de HEAD); revisar ambos scripts y destino; reservar mantenimiento/pausar solicitudes Ad-Hoc porque API y SQL cambian juntos; ejecutar el incremental completo en SSMS con aprobación explícita; revisar resultado y 106 columnas públicas; publicar API/Web coordinadamente cuando se autoricen paquetes y probar A/B, nueve fuentes y regresión financiera. No publicar sólo Web con API antigua, ni API nueva contra SP antiguo. Seguridad.API no requiere republicación.

Reversión: en mantenimiento restaurar el par API/Web previo y las once definiciones previas coordinadamente. El script de reversión entregado sólo es correcto si el respaldo de definiciones coincide con la versión previa de HEAD; ante cambios remotos adicionales usar la copia real exportada. Confirmar datos comerciales sin cambios, catálogo y funcionamiento anterior. No restaurar ni borrar la base como medida rutinaria. No ejecutar PostDeploy histórico. Los scripts no se ejecutaron en Azure.

### Validaciones SQL locales y límites

Se creó una instancia LocalDB nueva y bases sintéticas nuevas ASEISA_AdHoc_Pruebas_<timestamp>, sin consultar ni modificar ASEISA_BD/Aseisa_Pruebas ni Azure. Fixture y procedimientos reales del proyecto. 26 comprobaciones SQL aprobadas: nueve orígenes, A/B, 95000 de líneas, 107350 de encabezado, factura pagada/saldo cero, múltiples facturas, producto repetido entre facturas, PK que impide duplicarlo dentro de una, nulos, alias, aislamiento, relaciones no aprobadas, orden y truncamiento real.

Siete comprobaciones de actualización/reversión aprobadas en esa misma base sintética: destino real rechazado, aprobación desactivada, repetición idempotente, fallo inyectado con rollback DDL, reversión y reaplicación, preservación de facturas/líneas/diccionario y cero claves técnicas seleccionables. La guarda Azure se adaptó sólo en memoria a la base sintética exacta; los archivos entregados conservan servidor/base Azure y @aprobar=0. Un primer intento reveló una marca BOM heredada en el cuerpo de reversión, corregida antes de la repetición satisfactoria.

Las pruebas son con autenticación integrada LocalDB y Persist Security Info=false. No existe aquí un entorno preparado de autenticación SQL real equivalente al de Azure; esa comprobación sigue pendiente y no se acredita por usar la propiedad false con autenticación integrada.

Compilación del proyecto SQL: Sql160 y copia del modelo Azure SQL, sin PostDeploy histórico. ScriptDom Sql160: 24 bloques (dos envoltorios más 22 cuerpos dinámicos) sin errores de sintaxis. Los DACPAC intermedios sólo se usaron para la fixture, no son paquetes definitivos de publicación.

### Resultado definitivo de fase 2

- Suite general final: **37 suites, 7797 comprobaciones aprobadas, cero fallidas**. Incluye AdHoc 117, Razor Reportes/Web 403 y JavaScript del constructor 10, además de SES008 y regresión financiera/REP001–005. No sumar esas subcantidades dos veces.
- SQL real aislado: **26/26**, en la base nueva `ASEISA_AdHoc_Pruebas_20261215004121` de la instancia privada `ASEISA_AdHoc_Test_20261215003820`. Script de actualización/reversión: **7/7** adicionales, en esa misma base sintética. No fueron ejecutados contra Azure ni bases existentes. Se conservan también las bases sintéticas de intentos previos; no se borraron datos para lograr éxito. La instancia creada quedó detenida al finalizar.
- API y Web Release: cero errores; compilación final incremental API dos advertencias NU1510, Web cero. Persisten las advertencias históricas documentadas de los ejecutores; no cambian los paquetes de producción corregidos ni el mínimo temporal 10.0.15.
- Proyecto SQL: copia Sql160 compilada y copia Azure SQL compilada sin PostDeploy histórico; 24 bloques ScriptDom sin errores (dos scripts y sus 22 cuerpos dinámicos). No se generó paquete definitivo de despliegue.
- Prueba de correspondencia real de controlador: ejecutar consulta, modificar el origen simulado y exportar Excel/PDF conserva el importe capturado y no vuelve a llamar DA; otro usuario no accede a la instantánea. Pruebas de caducidad, reinicio, manipulación, cambio de columnas, límite por entrada, vacío y exportaciones simultáneas incluidas en las 117.
- El contrato estático de integración histórica se adaptó para comparar contra el nuevo script incremental cuando sustituye una definición, conservando las comprobaciones exactas de los demás objetos; 42 comprobaciones aprobadas. El contrato anterior de exportación sin instantánea se reemplazó por rechazo funcional sin reconsulta y se mantiene una prueba de propagación de errores técnicos al filtro central.
- Logs de regresión: `C:\Users\jacru\AppData\Local\Temp\ASEISA-AdHoc-Relaciones-Final-20261215-004447`. Compilación/SQL/migraciones: `C:\Users\jacru\AppData\Local\Temp\ASEISA-AdHoc-SQL-20261215-003707`. Fuentes optativas: tests/AdHoc/SQL; no se ejecutan desde el runner general sin SQL.

Archivos adicionales de esta fase: nueve VW_AdHoc, ObtenerReporteAdHoc.sql y ObtenerDiccionarioDatos.sql; deploy/azure/01-CatalogosIniciales.sql; DTO AdHoc de API/Web; Servicio/InstantaneasAdHoc.cs y registro singleton en API/Program.cs; ReportesController, DA/Flujo y Web/ReportesApiService/PageModel/vista; metadatos y exportador compartidos Ad-Hoc; códigos centrales; pruebas y scripts incrementales. El resto de correcciones financieras y cinco documentos pendientes previos se conservan. `git diff --check` sin errores; índice vacío, sin commit/push. El script de diagnóstico de la fase anterior sigue sólo como lectura, no como migración.

### Preparación consolidada del 15/12/2026

Entrega local y guía: `deploy/azure/REPORTES-CONSOLIDADO.md`. API/Web Release en `C:\Users\jacru\ASEISA-Respaldos\2026-12-15-Reportes-Consolidado-112940`; hashes SHA256 en SHA256.json. Seguridad compilada pero no empaquetada. Regresión repetida: 37 suites/7797 comprobaciones, cero fallos; pruebas adicionales sobre ensamblados de los ZIP: AdHoc 117 y Razor Production 403. Migración/reversión repetida en LocalDB sintética: 7/7; integración SQL previa sin cambios funcionales: 26/26. Modelos Sql160 y AzureV12 compilados; cuatro scripts completos validados con ScriptDom. No se probó autenticación SQL real ni se accedió a Azure.

Se agregaron consultas exclusivamente de lectura `AdHoc-RespaldarDefiniciones.sql` y `AdHoc-VerificarActualizacion.sql`. La guía exige respaldo de once definiciones instaladas y contraste antes de usar la reversión del repositorio. No ejecutar inicializadores ni publicar DACPAC completo. Inventario perpetuo permanece sólo como documentación. Las correcciones financieras y de inhabilitación se conservaron.

Advertencia pendiente: Seguridad resuelve Microsoft.AspNetCore.Mvc.Core 2.3.12 (NU1903, GHSA-c35g-x539-955v/CVE-2026-133298); el mismo aviso afecta ASP.NET Core 10.0.15. No se cambió la dependencia ni el mínimo temporal autorizado. Requiere revisión/aceptación explícita antes del despliegue; no se declara ausencia de vulnerabilidades. No hubo publicación, cambios remotos, commit ni push.


## Validación local final previa al control de versiones — 15/12/2026

Repetición completa: 37 suites, 7797 comprobaciones aprobadas, cero fallidas. API, Web, Seguridad Release y copia del modelo Sql160: cero errores. Verificación de contratos del esquema ejecutada por el runner. No se repitieron las pruebas SQL con escrituras ni pruebas remotas; se conservan como evidencia anterior 26 comprobaciones SQL y 7 de migración/reversión en LocalDB sintética.

| Suite | Comprobaciones aprobadas |
|---|---:|
| AdHoc | 117 |
| ReportesContables | 12 |
| ReportesConexion | 2 |
| CircuitoCobros | 23 |
| ConfiguracionWeb | 81 |
| AdministradoresEmpresa-Web | 330 |
| SES008-API | 2515 |
| SES008-Web | 2361 |
| SES008-Seguridad | 275 |
| ASEISA | 551 |
| Seguridad | 124 |
| Dapper | 7 |
| FechasReportes | 75 |
| FiltrosCxP | 16 |
| REP001-API | 458 |
| REP001-Web | 403 |
| constructor-JS | 10 |
| modales-JS | 10 |
| naturaleza-JS | 8 |
| filtros-JS | 10 |
| preparacion-JS | 26 |
| semilla-comprador-JS | 18 |
| contratos-merge-JS | 42 |
| contratos-JS | 22 |
| fase2-JS | 29 |
| panel-JS | 27 |
| contabilidad-JS | 13 |
| compras-JS | 23 |
| aseisa-mensajes-JS | 9 |
| registro-campos-JS | 17 |
| moneda-JS | 8 |
| sql-contratos-JS | 17 |
| rep002-contratos-JS | 39 |
| rep003-contratos-JS | 22 |
| rep004-contratos-JS | 24 |
| rep005-contratos-JS | 30 |
| navegacion-reportes-JS | 43 |

Logs de esta repetición: `C:\Users\jacru\AppData\Local\Temp\ASEISA-Cierre-Reportes-20261215-132540`. Advertencias conocidas conservadas: dos NU1510 de API y NU1903 en Seguridad por Mvc.Core 2.3.12; vulnerabilidades/runtime temporal 10.0.15 pospuestos por decisión del usuario. Revisión de archivos pendientes: sin artefactos ZIP/temporales/secretos ni scripts nuevos con aprobación activada. El único patrón sensible señalado correspondía a una expresión regular que sanea errores, no a una credencial. Los cambios funcionales anteriores siguen dentro de las regresiones.
