# Actividad de catálogos contables — diagnóstico y corrección local 2026-12-14

## Git y alcance

Se comenzó con árbol limpio en JoséCruz, commit 2cc5e96 (correcciones financieras ya confirmadas). Tras fetch, origin/JoséCruz coincide con HEAD. origin/main tiene cuatro commits adicionales de merge, pero su árbol de archivos es idéntico a HEAD (git diff HEAD origin/main vacío). No se hizo merge/rebase, no se cambió de rama, no se prepararon archivos ni se realizó commit/push. Se conservó la integración financiera validada, incluidos MonedaEmpresa, PDF vacío, moneda y fechas; no se modificó Costo de Ventas.

No se accedió a Azure ni se modificó producción. Las pruebas con escrituras utilizaron una base NUEVA ASEISA_Cobros_Pruebas_yyyyMMddHHmmss en la instancia LocalDB privada de pruebas, vacía antes de instalar la fixture. No se reutilizó ASEISA_BD ni una base operativa. No se cambiaron objetos SQL autoritativos ni procedimientos del sistema.

## Causas

### Impuestos y diarios: defecto funcional confirmado

Catalogos.cshtml pasaba directamente un booleano a value en el hidden habilitar. El comportamiento condicional de atributos de Razor no garantiza la cadena false/true necesaria: la reproducción con la vista de HEAD falla exactamente porque no obtiene el false explícito renderizado. El handler anterior además aceptaba bool no nullable, de modo que la ausencia del campo podía convertirse silenciosamente en false. El resto de validaciones seguía protegiendo versión, actor y datos, pero un valor inválido o ausente impedía distinguir correctamente la intención.

Las pruebas anteriores escribían habilitar=false manualmente: no enviaban el valor realmente renderizado, por lo que no detectaban la inconsistencia. No era un error de porcentajes, de moneda ni de las transacciones de compra/cobro.

Se cambió exclusivamente la serialización a cadena minúscula invariable y la entrada del handler a bool? con comprobación explícita de presencia. Se conservan registro, rowversion de ocho bytes, confirmación y validación del modelo correspondiente. Una acción ausente o inválida no escribe. La vista anterior se compiló y probó en una carpeta temporal, sin revertir archivos del repositorio: falla la nueva regresión; la versión corregida pasa.

### Cuentas raíz: restricción legítima y defecto de mensajes

El usuario corroboró que las hijas funcionan y las raíces muestran un conflicto genérico. InhabilitarCuentaContable.sql impide inhabilitar una cuenta con subcuentas activas (51410). HabilitarCuentaContable.sql impide activar una hija cuya principal está inactiva (51412). No existe una regla que bloquee todas las raíces: la prueba HTTP/SQL permite inhabilitar la raíz cuando sus hijas ya están inactivas y habilitarla antes de sus hijas.

El filtro de excepciones del controlador y la traducción genérica de estos números no conservaban un código funcional específico; podía terminar mostrándose «Los datos o el estado del registro entran en conflicto...». Ahora se resuelven por número Y procedimiento y devuelven códigos conocidos, saneados y HTTP 409:

- CUENTA_SUBCUENTAS_ACTIVAS: «No puede inhabilitar esta cuenta porque tiene subcuentas activas. Inhabilite primero las subcuentas.»
- CUENTA_PRINCIPAL_INACTIVA: «Para habilitar esta cuenta, habilite primero su cuenta principal.»

El listado también deja de atribuir cualquier fallo técnico a una raíz inactiva y conserva Busqueda/Estado en los retornos de error. Su acción exige habilitar explícito, igual que los otros catálogos. No se eliminó ningún guard SQL. Sin consultar Azure, no se afirma que cada cuenta raíz concreta tenga exactamente esas dependencias; el diagnóstico se apoya en el caso comunicado, código y reproducción sintética.

## Recorrido revisado

| Módulo | Web / JS / HTTP | Backend y SQL |
|---|---|---|
| Impuestos | Catalogos.cshtml, confirmacionContable y contabilidad.js; handler Actividad carga catálogo, conserva versión y llama ContabilidadApiService.Guardar mediante PUT | ContabilidadController.Impuesto → ContabilidadFlujo.Impuesto (DataAnnotations/versión) → ContabilidadDA.Impuesto → GuardarImpuesto; actor/empresa, versión, nombre único, porcentaje y auditoría/transacción |
| Diarios | Mismo modal/handler; modelo activo del catálogo, cuentas y versión conservadas | ContabilidadController.Diario → Flujo/DA → GuardarDiarioContable; cuentas activas/de empresa/con movimientos, tipo, prefijo, duplicados, versión; un diario usado no cambia tipo/prefijo |
| Cuentas | Modal Bootstrap con JS inline escribe id y cadenas true/false; handler CambiarEstado → CuentaContableApiService PUT /{id}/habilitar o inhabilitar | CuentaContableController → CuentaContableFlujo → CuentaContableDA → Habilitar/InhabilitarCuentaContable; contexto desde actor autenticado, guard SQL, auditoría y locks |

Los modales no realizan la operación al abrirse. Los tests JavaScript verifican la asignación de id/acción y que la confirmación envíe una sola vez, bloquee duplicados y use textContent. Se mantienen antiforgery y los controles Web/API/SQL; no se usan valores de empresa enviados en formularios como autorización.

Distribuciones Analíticas usa handlers separados Habilitar/Inhabilitar y sólo el identificador; no necesita el hidden booleano que provocaba el defecto. Contactos/Productos y sus recorridos no se modificaron. El modal de cuentas ya asignaba correctamente sus cadenas mediante JS: no se le aplicó un arreglo ficticio de serialización.

## Restricciones conservadas

- Cuentas: subcuentas activas y principal inactiva mantienen bloqueo, no eliminación de historia. Un movimiento histórico por sí solo no se convirtió en una nueva prohibición general de inhabilitar; no se añadieron reglas de negocio sin requerimiento.
- Impuestos: GuardarImpuesto actualiza su catálogo lógico, no recalcula documentos que guardan valores históricos. No impide por sí solo inactivar un impuesto sólo porque su porcentaje se usó antes; no se añadió ese bloqueo arbitrariamente.
- Diarios: mantener tipo/prefijo de uno utilizado; requiere cuentas asociadas activas, de la empresa y con movimientos incluso al guardar cambios de actividad. Esa validación existente no se retiró para permitir inactivaciones artificiales. La prueba confirma la inactivación de un diario usado con identidad intacta y cuentas válidas, conservando su asiento.
- Inactivar elementos que utiliza una configuración comercial puede requerir reparametrización futura; se mantienen los diagnósticos/validaciones del circuito. No se reasignan cuentas o diarios automáticamente ni se alteran asientos históricos.

## Archivos cambiados

Producción: ASEISA.Web/Web/Pages/Contabilidad/Catalogos.cshtml y .cshtml.cs; Listado_CuentaContable.cshtml.cs; ASEISA.API/API/Controllers/CuentaContableController.cs; Compartido/Errores/ErroresSql.cs y MensajesErrores.cs.

Pruebas: tests/RevalidacionIdentidad/PruebasFlujoLogin.cs y PruebasManejoErrores.cs; su csproj ASEISA enlaza ahora también listado/servicio reales de cuentas; tests/ActividadContable (nuevo ejecutor HTTP/SQL aislado, README y modales.cjs); tests/Ejecutar-Regresiones.ps1 incorpora la prueba JS sin ejecutar el integrador mutante.

Documentación: este informe, CONFIGURACION-GENERAL-ANALISIS.md y actualización breve de MODULO-CONTABILIDAD.md. No se modificaron los archivos de navegación/Configuración General ni CSS.

## Resultados

- 35 suites generales / 7614 comprobaciones aprobadas, ninguna suite fallida. Incluyen seguridad, multirrol, empresas, reportes financieros, fechas, PDF/Excel, compras, bancos y regresiones previas. No sumar como únicas las pruebas específicas que ya contiene esta suite.
- RevalidacionIdentidad.ASEISA: 551 comprobaciones, incluyendo nuevos recorridos Razor reales, model binding, filtros, cookies y antiforgery; el submit usa el booleano extraído de HTML y cubre habilitar/inhabilitar Impuestos y Diarios, versión/acción inválidas y conflictos.
- 10 pruebas JS de modal de cuenta, confirmación y doble envío, incluidas en la suite general.
- 28 pruebas HTTP/SQL adicionales en nueva fixture LocalDB: anónimo/Auxiliar/administrador, empresas distintas, actividad de impuestos/diarios/cuentas, versión obsoleta 409, raíz con hijas 409 y código, hija con principal inactiva, diario usado/prefijo bloqueado, conservación de historia y auditoría.
- Compilaciones Release API, Web y Seguridad satisfactorias, cero errores. Persisten advertencias previas NU1510, nulabilidad y SqlConnection obsoleto; no se suprimieron. Se utilizó el runtime privado 10.0.15 por la excepción temporal vigente, sin alterar sus mínimos o NuGet.
- git diff --check satisfactorio; diff SQL autoritativo vacío. No se generaron paquetes ni se desplegó. El SQL de prueba/DACPAC se usó únicamente para crear la fixture sintética nueva.

Limitaciones: no se inspeccionó la base de Azure ni se probaron sus registros concretos; no se ejecutó autenticación SQL real (LocalDB integrada). La revisión de JS usa ejecución controlada del script y pruebas HTTP reales de Razor, no automatización de un navegador completo en Azure. Las pruebas del handler Razor no sustituyen el clic manual posterior en el sitio publicado. La validación SQL sí utiliza procedimientos y API reales en Production local, no un doble de DA.

## Recomendaciones de Configuración General

Consultar CONFIGURACION-GENERAL-ANALISIS.md. Hay seis accesos duplicados con Contabilidad, no mantenimientos duplicados; Términos y Métodos de pago no están en ese índice contable, y Datos de empresa es una tarjeta informativa. No ocultar todo sin reubicar los accesos exclusivos. Se propone separar configuración empresarial de preferencias personales; sin implementar cambios.

Preferencias locales: prototipo acotado 4–8 h; tema/fuente completos con revisión de módulos/gráficos 16–28 h. Persistencia por usuario entre dispositivos: 24–44 h totales, sujeta a diseño/API/SQL autorizado. Bootstrap 5.3.3 ayuda, pero los colores/píxeles fijos y los SVG requieren adaptación y pruebas. No se amplían permisos empresariales para ofrecer un tema visual.

## Comprobación manual posterior, sólo cuando se autorice desplegar

No requiere sincronización SQL: únicamente API/Web para los cambios funcionales. No se preparó un despliegue automático ni un nuevo ZIP en este encargo.

1. Con Administrador/Contador, abrir Impuestos y Diarios en Todos los estados; cancelar el modal y comprobar que no cambia nada; confirmar inactivación y volver a habilitar. Si filtra Activos, es correcto que el registro inactivo deje de aparecer: usar Todos/Inactivos para comprobarlo.
2. En cuentas raíz con hijas activas, esperar el mensaje específico y 409, sin cambio. Usar una cuenta de prueba sin dependencias para el éxito; habilitar primero principal y luego hija. No inhabilitar cuentas operativas reales sólo para demostrarlo.
3. Probar versión antigua, Auxiliar y empresa distinta en un entorno de prueba; conservar bloqueo y no reintentar escrituras automáticamente. Un diario con cuentas asociadas inválidas puede seguir rechazado legítimamente.
4. Repetir las consultas financieras ya validadas para confirmar que el estado de catálogo no reescribió historia. No tocar Costo de Ventas ni sus asientos.

La deuda de seguridad del runtime 10.0.15 sigue pendiente; no se redujo ningún otro control. No hubo operaciones sobre Azure, producción, commits o push.

## Resultado manual confirmado en Azure — 2026-12-14

Después de publicar ASEISA.API y ASEISA.Web, el usuario confirmó satisfactoriamente:

- Habilitación e inhabilitación de impuestos y diarios contables.
- Habilitación e inhabilitación de subcuentas.
- Restricción de inhabilitación de cuentas raíz con subcuentas activas y mensaje específico correcto.
- Configuración General limitada a Términos y Métodos de pago, con las funciones contables conservadas en Contabilidad.
- Regresión del Balance de Comprobación, Estado de Resultados y Balance General satisfactoria; resultados financieros sin cambios respecto al cierre anterior.

Valores del cierre conservados: débitos y créditos CRC 299.450 cada uno; Bancos CRC 107.350; CxC CRC 0; CxP CRC 84.750; ingresos CRC 95.000; utilidad CRC 20.000; activos CRC 117.100; pasivos CRC 97.100; patrimonio CRC 20.000. No se modificó el reconocimiento de Costo de Ventas.

Esta confirmación sustituye el pendiente manual de las operaciones anteriores, no acredita otros escenarios no informados (concurrencia, otro tenant o dependencias distintas). La comprobación manual de REP-005 en Web/Azure fue completada posteriormente por el usuario: consulta Auxiliar permitida y consistente con Inventario, botones ocultos, GET directo de Excel/PDF con HTTP 403 y página de acceso denegado correcta. No se probaron directamente los endpoints de API. Detalle de navegación y permisos: CONFIGURACION-NAVEGACION.md y SEGURIDAD-SES008.md. En esta etapa sólo se actualiza documentación; sin SQL, despliegues ni cambios funcionales.

## Cierre visual posterior A-01 a A-06 — 15/12/2026

El usuario confirmó en Azure los modales diferenciados de habilitar/inhabilitar Impuestos y Diarios, inhabilitaciones exitosas y Diario Bancario nuevamente activo. Se conservaron permisos y validaciones de las capas existentes. Se publicó sólo Web a las 21:43:10 UTC (15:43:10 Costa Rica), sin API/Seguridad/BD. La evidencia nueva no sustituye la distinción histórica entre restricción legítima por dependencias y fallo de interfaz.

Pruebas locales consolidadas: 37 suites/8075 comprobaciones; 669 Razor y 22 JS incluidos, 152 de navegador adicionales. Rechazos por dependencias/versiones, manipulación, antiforgery y doble envío siguen cubiertos localmente; no se afirma reproducción manual completa en Azure en esta ronda. Logs sin coincidencias en los patrones buscados, con alcance limitado por corresponder los eventos recientes al despliegue. Véase [cierre y pendientes](deploy/azure/WEB-VISUALES-A01-A06.md); no hay cambios SQL ni nuevas publicaciones por este cierre documental.
