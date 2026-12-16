# Cierre financiero de ASEISA en Azure — 2026-12-14

## Evidencia y alcance

Resultados de pruebas manuales informados y confirmados por el usuario después de la actualización SQL y publicación de API/Web. Codex no accedió a Azure, no volvió a ejecutar allí las pruebas y no descargó ni contrastó hashes de las aplicaciones remotas. Fecha de registro del cierre: 2026-12-14; no se aportaron horarios/cantidad de casos manuales individuales. No se sustituyen estos resultados por los de las pruebas locales ni se presenta una certificación de valoración de inventarios.

## Consolidación manual

| Reporte | Resultado informado | Referencia financiera conciliada |
|---|---|---|
| Balance de Comprobación | Satisfactorio | Débitos CRC 299.450 y créditos CRC 299.450; siete cuentas en el escenario previamente validado. |
| Estado de Resultados | Satisfactorio en importes/moneda | Ingresos CRC 95.000; utilidad reportada CRC 20.000. Costos/Gastos quedan sujetos al diagnóstico separado. |
| Balance General | Satisfactorio | Activos CRC 117.100; pasivos CRC 97.100; patrimonio CRC 20.000. |
| Libro Mayor | Satisfactorio | Bancos CRC 107.350; Cuentas por Cobrar CRC 0. |
| Estado de Flujo de Efectivo | Satisfactorio | Conciliación con Bancos CRC 107.350. |
| Cuentas por Cobrar | Satisfactorio | Cero pendientes en el escenario de la factura pagada; PDF vacío funciona. |
| Cuentas por Pagar | Satisfactorio | Saldo CRC 84.750. |

Se registra la confirmación conjunta de filtros, exportaciones Excel/PDF, presentación en CRC, consultas sin registros y validación de fechas. No se inventa una matriz de horas/casos individuales por reporte que no fue proporcionada. Las regresiones concretas MonedaEmpresa/HTTP 503 y PDF vacío de CxC quedaron corregidas y confirmadas funcionalmente por el usuario en Azure. Los retornos de fechas ISO y conservación de filtros fueron parte de la entrega validada; la evidencia automatizada detallada permanece en CXC-PDF-FECHAS-ISO.md y CORRECCION-MONEDAEMPRESA.md.

La suma de pasivos y patrimonio (97.100 + 20.000) coincide con activos (117.100); débitos y créditos coinciden en 299.450. No hubo corrección de registros en este cierre. Esta conciliación no demuestra por sí sola que el costo de la mercadería se haya reconocido en el momento económico correcto.

## Diagnóstico contable pendiente

Consulte CONTABILIDAD-COSTO-VENTAS-DIAGNOSTICO.md en la raíz. El Estado de Resultados clasifica por tipo_cuenta, no por nombre/código: COSTO% está previsto en SQL, pero el mantenimiento admite sólo los cinco tipos habituales. La cuenta 5.01 mantenida como Gasto aparece en Gastos. Además, Compra debita la cuenta de gasto del producto/defecto y no se identificó el reconocimiento automático Costo de Ventas contra Inventarios al vender/entregar. No es sólo presentación.

No se habilitó tipo Costo, no se cambió la clasificación de cuentas y no se modificó compra, inventario, factura, asientos o reportes. Deben aprobarse por separado el método de inventario, valoración, evento de reconocimiento y clasificación de resultados; no inferir el costo vendido únicamente de CRC 75.000 de compra. La utilidad CRC 20.000 se registra como resultado actual reportado, sin afirmar que esté completado un circuito de costeo permanente.

## Respaldo persistente

Carpeta: C:\Users\jacru\ASEISA-Respaldos\2026-12-14-Cierre-Financiero . Fuera del repositorio y de TEMP. Tres ZIP vigentes y tres anteriores de referencia/reversión, copias verificadas byte a byte mediante SHA256. MANIFIESTO-SHA256.json conserva rutas, tamaños, origen y función; VERSIONES-VERIFICADAS.json contiene los mínimos de runtime y la verificación de configuración saneada sin valores sensibles. LEAME.md distingue reversión inmediata de archivos históricos conocidos con defectos. No se agregaron ZIP al repositorio.

La versión exacta del build es nombre+hash del artefacto: contiene cambios locales sin commit, por lo que no debe identificarse falsamente como un build limpio de HEAD. La correspondencia con lo desplegado se basa en el historial y confirmación del usuario, no en una comprobación remota. La copia local persistente no es un respaldo de SQL ni una segunda copia externa del equipo.

## Control de versiones y entrega

Rama personal JoséCruz, remoto origin=https://github.com/HectorU2026/SistemaAseisa. Referencias actualizadas mediante fetch sin merge/rebase. HEAD y origin/JoséCruz coinciden en c5d3842b8c70f84f77df26234ec388a910becc55: cero commits por delante y cero por detrás a la consulta de este cierre. El índice permanece sin preparar. Hay cambios funcionales locales aún no comprometidos; no se perdieron ni descartaron.

CIERRE-FINANCIERO-GIT.md e INVENTARIO-CIERRE-GIT.json documentan todos los archivos modificados/nuevos, clasificación propuesta y bloques compartidos. Ninguna preparación parcial, git add, commit o push se ejecutó. No usar git add . ni construir un commit completo de archivos mixtos sin revisar sus bloques y dependencias. Repetir validación aislada de cada contenido preparado cuando se autorice.

## Riesgos y pendientes

- Runtime 10.0.15: excepción temporal autorizada; permanecen avisos del runtime. NuGet corregido no lo remedia. Revisar después de la presentación la disponibilidad de Core/ASP.NET Core 10.0.16 o posterior compatible, restituir el mínimo, reconstruir y probar; no asumir actualizaciones de Azure sin comprobar el proceso cargado.
- Costo de Ventas/inventario: diagnóstico pendiente de decisión, sin reparación automática. No declarar cumplimiento integral de costeo por el éxito de los reportes.
- Pruebas locales con LocalDB integrada y Seguridad simulada en algunos recorridos: limitaciones explícitas de cada guía. Las pruebas manuales reales de Azure comunicadas por el usuario complementan esa evidencia, no la convierten en una prueba automatizada de login SQL.
- Otros patrones de clonación de ConnectionString fuera de ReportesDA permanecen documentados como candidatos en CORRECCION-MONEDAEMPRESA.md; no se ampliaron cambios a esos módulos sin diagnóstico específico.
- Registros con moneda desconocida y multimoneda real siguen sujetos a sus limitaciones; no se inventan conversiones ni valores históricos.
- Advertencias previas de compilación NU1510, nulabilidad y SqlConnection obsoleto no se ocultaron. Conservar respaldos y una copia externa por el operador; no añadir secretos ni archivos generados a Git.

No se modificó la base de datos, no se desplegó, no se implementó Costo de Ventas y no hubo commit/push.

## Comprobaciones locales de este cierre

Se volvieron a ejecutar 34 suites generales con 7586 comprobaciones aprobadas y cero suites fallidas. El ejecutor compila los proyectos de prueba y sus dependencias en Release sobre SDK privado 10.0.404/runtime 10.0.15. No se ejecutaron integraciones SQL con preparación/mutación de fixtures ni consultas a Azure. git diff --check satisfactorio; cero archivos preparados, cero ZIP pendientes en Git y cero cambios pendientes de appsettings/.env/secrets/certificados privados detectados por nombre. Esto no constituye una garantía matemática de ausencia de cualquier secreto en todo el historial; los paquetes respaldados se revisaron además por sus campos sensibles sin exponer valores.

Inventario final: 85 archivos modificados y 54 nuevos (139); las carpetas nuevas se expandieron a sus archivos individuales. Los cuatro documentos/artefactos de inventario nuevos de este cierre son CONTABILIDAD-COSTO-VENTAS-DIAGNOSTICO.md, CIERRE-FINANCIERO-AZURE.md, CIERRE-FINANCIERO-GIT.md e INVENTARIO-CIERRE-GIT.json. No se modificó código funcional. Las rutas de los respaldos y sus seis hashes están en MANIFIESTO-SHA256.json de la carpeta persistente.

