# Cierre visual A-01 a A-06 — Web en Azure

## Estado vigente

Aceptación manual satisfactoria comunicada por el usuario el 15/12/2026. Esta sección de cierre prevalece sobre las notas históricas de preparación local; no implica que todos los escenarios automatizados se hayan repetido en Azure.

Se publicaron únicamente las correcciones de presentación de ASEISA.Web. API, Seguridad y BD permanecieron sin modificaciones. No se cambiaron contratos, permisos, handlers de servidor, cálculos, reconocimiento contable ni flujos comerciales. Las doce fuentes funcionales y de pruebas coinciden por SHA256 con las registradas al preparar el ZIP; el cierre documental no exige regenerarlo.

## Publicación confirmada por el usuario

| Dato | Evidencia |
|---|---|
| Aplicación | aseisa-web |
| Fecha | 15/12/2026 |
| Finalización UTC | 21:43:10 |
| Finalización Costa Rica | 15:43:10 (UTC−06:00) |
| Resultado informado | Deployment successful |
| ZIP | Web-Visuales-A01-A06-net10.0.15.zip |
| Tamaño verificado localmente | 7.814.675 bytes |
| SHA256 | 6BD04062446667D8FFCACAC831013F97B722643C6227103EB58171BC67624F5C |
| Configuración | Release, framework-dependent net10.0; mínimo temporal 10.0.15 y LatestPatch |
| Base de las fuentes del artefacto | 4510b28 más los cambios locales autorizados A-01 a A-06 |

Respaldo persistente local, fuera de Git: C:\Users\jacru\ASEISA-Respaldos\2026-12-15-Web-Visuales-A01-A06-152822\Web-Visuales-A01-A06-net10.0.15.zip. La carpeta conserva SHA256.json, Manifest-Entrega.json, huellas de fuentes, verificación del ZIP y guía de publicación/reversión. No se incorporan ZIP, certificados ni logs al repositorio.

Paquete anterior de reversión, conservado y verificado: C:\Users\jacru\ASEISA-Respaldos\2026-12-15-Reportes-Consolidado-112940\Web-Reportes-Consolidado-net10.0.15.zip, 7.776.490 bytes; SHA256 7005BE3832728A67D34E2320B6612A44C05D8315D19C6FF592D7A683FF684080. Ambos paquetes usan el mínimo temporal 10.0.15. La reversión de este lote es exclusivamente Web; no requiere SQL ni revierte operaciones legítimas efectuadas por usuarios.

El procedimiento preparado incluía verificación de hash/suscripción/destino y actualización sólo de aseisa-web, sin sobrescribir variables de entorno. Se confirmó el éxito de la publicación y su hora final; no se dispone aquí de una transcripción completa para acreditar cada comando, detención o reinicio individualmente. Codex no accedió a Azure ni ejecutó el despliegue. No hay nuevas instrucciones de publicación por este cierre.

## Aceptación manual en Azure: confirmada

| Identificador | Resultado comunicado por el usuario |
|---|---|
| A-01 Impuestos | Listado, creación y edición correctamente presentados. |
| A-02 Diarios | Listado, creación, edición y detalle correctos; Tipo/Prefijo separados y cuentas asociadas verificadas. |
| A-03 Confirmaciones | Habilitación/inhabilitación diferenciadas en ambos catálogos; inhabilitaciones exitosas; Diario Bancario nuevamente activo al terminar. |
| A-04 Libro Mayor | Formato es-CR: BAN-1 50 000,00 y BAN-2 57 350,00; saldo final 107 350,00 CRC, sin alterar importes. |
| A-05 Porcentajes | Presentación de enteros y separador decimal costarricense verificada. No se acredita persistencia de un porcentaje decimal después de guardar. |
| A-06 Vacíos | Búsquedas sin coincidencias verificadas en Impuestos y Diarios. No se acredita un catálogo inicialmente vacío en Azure. |
| Regresión Reportes | Revisión manual general satisfactoria; no equivale a una nueva prueba individual documentada de todas las exportaciones, filtros y roles. |

Logs descargados: la búsqueda de patrones de error no produjo coincidencias. Los registros recientes identificados correspondían al despliegue, por lo que no constituyen evidencia completa de ausencia de errores durante la ejecución. No se afirma haber inspeccionado todos los eventos remotos ni haber demostrado ausencia absoluta de excepciones.

## Evidencia automatizada local: distinta de la aceptación manual

| Comprobación | Resultado | Alcance |
|---|---|---|
| Suite general aislada | 37 suites / 8.075 comprobaciones aprobadas, cero fallidas | Incluye seguridad, roles, reportes y regresiones existentes; no ejecuta las integraciones SQL optativas con escrituras. |
| Razor HTTP | 669 aprobadas, incluidas en 8.075 | Binding, antiforgery, catálogos, formularios, detalles, roles, filtros/página, porcentajes y errores con API simulada. |
| Modales JavaScript | 22 aprobadas, incluidas en 8.075 | JS real con DOM controlado: acción, texto seguro, colores/iconos, cancelar, doble envío y restauración del consumidor genérico. |
| Navegador Chrome | 152 adicionales aprobadas | 26 capturas; 13 casos a 1440 y 390 px, modales, textos largos y estados vacíos. |
| Web Release | Sin errores; compilación incremental final sin advertencias | Las advertencias históricas de otras recompilaciones/dependencias no fueron suprimidas. |
| git diff --check | Correcto | Revisado antes de preparar el control de versiones. |
| ZIP extraído | 335 archivos íntegros; 61 métodos conservados; 669 comprobaciones Razor Production aprobadas | Recursos extraídos, saneamiento de configuración y dependencias conservadas; no SQL ni API reales. |
| Arranque real del ZIP | GET login y logo 200; antiforgery presente | Production HTTPS local con certificado sintético temporal; no acredita inicio completo contra las API desplegadas. |

Evidencia local de ambos lotes: C:\Users\jacru\ASEISA-Respaldos\2026-12-15-Visuales-Contabilidad-135435 y C:\Users\jacru\ASEISA-Respaldos\2026-12-15-Visuales-Contabilidad-Lote2-144334. La segunda conserva Regresion-General-Final.json, Regresiones-Cierre, Pruebas-Navegador-Final.log y RESULTADOS-A01-A06.md. No sumar nuevamente las 669 y 22 al total general ni confundir las capturas locales con pruebas de Azure.

## Casos manuales complementarios no acreditados en esta ronda

- Persistencia exacta de porcentajes decimales después de guardar y volver a consultar; captura bajo distintas culturas de navegador.
- Catálogos inicialmente vacíos, diferenciados de búsquedas sin coincidencias. No borrar registros para fabricar este escenario.
- Fallos de carga/disponibilidad y comprobación de que no aparezcan como ausencia de datos.
- Matriz completa Administrador/Contador/Auxiliar, multirrol, URL/POST directo y aislamiento entre empresas; no se atribuyen resultados nuevos de API por comprobar sólo Web.
- Dependencias reales inválidas, versión obsoleta, doble envío y solicitudes sin antiforgery en Azure. La cobertura local se conserva; los rechazos de la dependencia API se simulan, no acreditan ejecución de SQL real.
- Navegación/visualización móvil específica en Azure y recorridos individuales de exportación financiera o de otros reportes sin evidencia detallada de esta ronda.

Estas comprobaciones pendientes son brechas de evidencia, no defectos confirmados. Las pruebas de rondas anteriores conservan su fecha y alcance; no se reabren automáticamente problemas ya corregidos y aceptados.

## Deudas para otra jornada

- Inventario perpetuo y reconocimiento/clasificación de Costo de Ventas: pospuestos expresamente, sin etapas implementadas ni ajustes históricos. Referencias: [propuesta](../../INVENTARIO-PERPETUO-PROPUESTA.md), [diagnóstico](../../INVENTARIO-CONTABILIDAD-DIAGNOSTICO.md) y [Costo de Ventas](../../CONTABILIDAD-COSTO-VENTAS-DIAGNOSTICO.md).
- Dependencias/runtime con vulnerabilidades conocidas, bajo la excepción temporal 10.0.15. No se declara el runtime corregido por conservar NuGet actualizados. Revisar el runtime efectivamente cargado y planificar actualización separada: [documentación](SEGURIDAD-CVE-2026-128145.md).
- Diferencias de zona horaria: definir instantes, fechas comerciales y presentación de Costa Rica antes de convertir o reparar datos; no aplicar desplazamientos indiscriminados.
- Ad-Hoc: moneda histórica de precios unitarios de detalle, distribución de columnas PDF y comprobaciones complementarias de aislamiento/inmutabilidad; no inventar monedas ni atribuciones históricas.
- Referencias de bitácora: ampliar sólo desde relaciones verificables y proyección segura, sin exponer datos privados ni rellenar historia por suposición.
- Paginación fuera de rango y retorno con contexto B-04/B-05, riesgos preventivos de validación de formularios y las demás limitaciones operativas documentadas. Este lote no incorpora bloques B/C.
- Multimoneda histórica, liquidación de compras de contado y pago operativo a proveedores conservan sus limitaciones; multibodega, semántica del rechazo de cotizaciones y metadatos históricos requieren decisiones/pruebas independientes. No alterar los flujos comerciales dentro de una corrección visual.

## Control de versiones

Se autorizó versionar las mismas correcciones y pruebas en un commit funcional y este cierre en otro documental, exclusivamente en JoséCruz. El paquete publicado y el commit base 4510b28 permanecen intactos; no se regeneran artefactos ni se publican servicios por documentar o crear commits. El hash de cada commit y los archivos incluidos se registran en el informe final de la tarea. No realizar merge, push a otras ramas ni implementación de inventario perpetuo.
