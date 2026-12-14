# Preparación de control de versiones — 2026-12-14

No se prepararon archivos ni se hicieron commits/push. Rama JoséCruz; origin actualizado con fetch. HEAD y origin/JoséCruz: c5d3842b8c70f84f77df26234ec388a910becc55; 0/0 commits de divergencia. Todo el trabajo listado sigue fuera del índice. Este inventario identifica rutas, no contiene secretos ni diffs completos de configuración. Los ZIP y respaldos están fuera del repositorio.

## Propuesta de commits (no ejecutada)

| Orden | Identificador/mensaje propuesto | Responsabilidad y dependencias |
|---|---|---|
| 1 | C01 fix(plataforma): aislar validación de alta y edición de administradores | PageModel/vista, errores por campo y auditoría segura, pruebas HTTP Development/Production y documentación asociada. |
| 2 | C02 fix(seguridad): actualizar NuGet y registrar excepción temporal de runtime | Cryptography 10.0.16, MVC.Core 2.3.15, mínimo 10.0.15/LatestPatch de tres apps y deuda explícita. Seleccionar sólo sus bloques de Abstracciones.csproj. No afirmar runtime corregido. |
| 3 | C03 fix(deploy): preservar endpoints y diagnosticar inicio de sesión | ValidacionEndpoints, Login/Program, scripts y pruebas de configuración/publicación. Conservar exactamente 61 métodos y sanitización selectiva. |
| 4 | C04 fix(contabilidad): separar y validar circuito de cobros | Configuración, Web/API/SQL, mensajes 51508/otros códigos y pruebas. No incluir diagnósticos de coste como implementación. |
| 5 | C05 fix(contabilidad): conciliar reportes, moneda y naturaleza | Vista común, validación moneda, reportes, naturaleza, metadatos FacturarOrdenDeVenta, contratos, SP/proyecto SQL, scripts puntuales y pruebas. Es un cambio transversal coherente, sin reparación automática de datos. |
| 6 | C06 fix(reportes): reutilizar conexiones después de consumir lectores | Sólo bloques de conexión/lectores de ReportesDA, tests/ReportesConexion y guía. Depende de C05 para los contratos/moneda; mantener la solución de 18456. |
| 7 | C07 fix(reportes): permitir PDF CxC vacío y conservar filtros ISO | MonedaBase opcional sólo para vacío, endpoint/PDF, redirecciones de cinco reportes y formularios; pruebas culturas/antiforgery/ZIP. Depende de C05/C06 y preserva cálculos previos. |
| 8 | C08 docs: consolidar validación Azure, respaldos y diagnóstico de costo | Resultados manuales aportados por el usuario, hashes persistentes, inventario Git y propuesta aún no implementada de Costo de Ventas. |

Cada commit debe incluir sus pruebas y documentación por sección. Cuando se autorice preparar, revisar hunk por hunk y validar cada índice aislado antes de confirmar. La tabla es una propuesta, no una garantía de independencia de cada archivo completo. No usar git add . ni excluir una dependencia sólo por pertenecer a una capa compartida.

## Bloques mezclados que requieren preparación parcial

- API/Abstracciones.csproj: versión MVC.Core para C02; enlace Compile de MonedaContable para C05. No tomar toda una línea XML con dos responsabilidades sin separar el parche del índice.
- ReportesDA.cs: C05 añade moneda/validaciones financieras; C06 elimina clones de ConnectionString y consume/dispose lectores; C07 añade moneda base de CxC vacío. Las últimas modificaciones dependen de las anteriores y no deben eliminarse al aislar bloques.
- ReportesController.cs: tolerancia a CxP vacío previa frente a CxC vacío nueva. Separar los bloques por endpoint.
- ReporteCuentasPorPagar.cshtml: formato monetario C05 frente a fechas ISO C07; PageModel de retornos ISO en C07.
- ErroresSql.cs/MensajesErrores.cs: códigos del circuito frente a errores de moneda. Mantener el saneamiento y su prueba correspondiente.
- Preparar-CircuitoCobrosAzure.ps1: originalmente circuito, hoy empaquetado compartido, mínimo temporal e inclusión exclusiva API opcional. Organizar por hunk o conservar un commit de infraestructura completo con dependencias expresas.
- PruebasFlujoLogin.cs/PruebasManejoErrores.cs: pruebas de circuito y metadatos/naturaleza; no debilitar ni retirar casos al separarlas.
- Ejecutar-Regresiones.ps1: registros de ejecutores nuevos por funcionalidad; no registrar una ruta que todavía no exista en el commit resultante.
- MODULO-CONTABILIDAD.md, MODULO-REPORTES.md, SUPERADMINISTRACION.md y deploy/azure/README.md: preparar secciones con su cambio, reservando el cierre conjunto para C08.

El resto de rutas está asignado a una responsabilidad principal como recomendación inicial. Los tests/PublicacionWeb y PublicacionCartera requieren artefactos/fixtures optativos: no incluyen ZIP en Git. Los scripts SQL se versionan como archivos preparados, no se ejecutan al hacer commit. Los scripts de reparación permanecen desactivados y sujetos a autorización; este cierre no añadió cambios SQL.

## Inventario exacto al cierre

Modificados: 85. Nuevos: 54. Total: 139. Preparados en índice: 0.

| Estado | Archivo | Propuesta |
|---|---|---|
| M | ASEISA.API/Abstracciones/Abstracciones.csproj | MIXTO C02/C05 |
| M | ASEISA.API/Abstracciones/Modelos/BalanceComprobacionModels.cs | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.API/Abstracciones/Modelos/BalanceGeneral.cs | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.API/Abstracciones/Modelos/EstadoResultadosModels.cs | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.API/Abstracciones/Modelos/FlujoEfectivo.cs | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.API/Abstracciones/Modelos/LibroMayor.cs | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.API/Abstracciones/Modelos/ReporteCuentaPorCobrarModels.cs | C07 PDF vacío/retornos ISO |
| M | ASEISA.API/Abstracciones/Modelos/ReporteCuentasPorPagar.cs | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.API/API/API.csproj | C02 Seguridad/runtime |
| M | ASEISA.API/API/Controllers/ContabilidadController.cs | C04 Circuito cobros |
| M | ASEISA.API/API/Controllers/ReportesController.cs | MIXTO C05/C07 |
| M | ASEISA.API/BD/BD.sqlproj | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.API/BD/dbo/Stored Procedures/AgregarCuentaContable.sql | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.API/BD/dbo/Stored Procedures/AgregarCuentaContableRaiz.sql | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.API/BD/dbo/Stored Procedures/EditarCuentaContable.sql | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.API/BD/dbo/Stored Procedures/FacturarOrdenDeVenta.sql | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.API/BD/dbo/Stored Procedures/GenerarAsientoOperacion.sql | C04 Circuito cobros |
| M | ASEISA.API/BD/dbo/Stored Procedures/GuardarConfiguracionContable.sql | C04 Circuito cobros |
| M | ASEISA.API/BD/dbo/Stored Procedures/ObtenerBalanceComprobacion.sql | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.API/BD/dbo/Stored Procedures/ObtenerBalanceGeneralDetalle.sql | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.API/BD/dbo/Stored Procedures/ObtenerBalanceGeneralTotales.sql | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.API/BD/dbo/Stored Procedures/ObtenerEstadoResultados.sql | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.API/BD/dbo/Stored Procedures/ObtenerFlujoEfectivo.sql | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.API/BD/dbo/Stored Procedures/ObtenerLibroMayor.sql | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.API/BD/dbo/Stored Procedures/ObtenerReporteCuentasPorPagar.sql | C05 Conciliación financiera/naturaleza/metadatos |
| Nuevo | ASEISA.API/BD/dbo/Stored Procedures/ValidarMonedaReporteContable.sql | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.API/BD/dbo/Tables/CONFIGURACION_CONTABLE.sql | C04 Circuito cobros |
| Nuevo | ASEISA.API/BD/dbo/Views/VW_AsientosReconocidos.sql | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.API/DA/ReportesDA.cs | MIXTO C05/C06/C07 |
| M | ASEISA.API/Flujo/ContabilidadFlujo.cs | C04 Circuito cobros |
| M | ASEISA.API/Flujo/CuentaContableFlujo.cs | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.API/Flujo/ReportesFlujo.cs | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.API/Servicio/ExportadorBalanceComprobacion.cs | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.API/Servicio/ExportadorBalanceGeneral.cs | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.API/Servicio/ExportadorCuentasPorCobrar.cs | C07 PDF vacío/retornos ISO |
| M | ASEISA.API/Servicio/ExportadorCuentasPorPagar.cs | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.API/Servicio/ExportadorEstadoResultados.cs | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.API/Servicio/ExportadorFlujoEfectivo.cs | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.API/Servicio/ExportadorLibroMayor.cs | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.API/Servicio/Servicio.csproj | C02 Seguridad/runtime |
| M | ASEISA.Web/Abstracciones/Abstracciones.csproj | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.Web/Abstracciones/Modelos/BalanceComprobacionModels.cs | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.Web/Abstracciones/Modelos/BalanceGeneral.cs | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.Web/Abstracciones/Modelos/EstadoResultadosModels.cs | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.Web/Abstracciones/Modelos/FlujoEfectivo.cs | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.Web/Abstracciones/Modelos/LibroMayor.cs | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.Web/Abstracciones/Modelos/ReporteCuentaPorCobrarModels.cs | C07 PDF vacío/retornos ISO |
| M | ASEISA.Web/Abstracciones/Modelos/ReporteCuentasPorPagar.cs | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.Web/Web/Pages/Banco/RegistrarPago.cshtml.cs | C04 Circuito cobros |
| M | ASEISA.Web/Web/Pages/Contabilidad/Catalogos.cshtml | C04 Circuito cobros |
| M | ASEISA.Web/Web/Pages/Contabilidad/Catalogos.cshtml.cs | C04 Circuito cobros |
| M | ASEISA.Web/Web/Pages/Contabilidad/Detalle_Asiento.cshtml | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.Web/Web/Pages/Contabilidad/Formulario_CuentaContable.cshtml | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.Web/Web/Pages/Contabilidad/Formulario_CuentaContable.cshtml.cs | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.Web/Web/Pages/Plataforma/Administrador.cshtml | C01 Administradores |
| M | ASEISA.Web/Web/Pages/Plataforma/Administrador.cshtml.cs | C01 Administradores |
| M | ASEISA.Web/Web/Pages/Reportes/BalanceComprobacion.cshtml | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.Web/Web/Pages/Reportes/BalanceComprobacion.cshtml.cs | C07 PDF vacío/retornos ISO |
| M | ASEISA.Web/Web/Pages/Reportes/BalanceGeneral.cshtml | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.Web/Web/Pages/Reportes/BalanceGeneral.cshtml.cs | C07 PDF vacío/retornos ISO |
| M | ASEISA.Web/Web/Pages/Reportes/EstadoResultados.cshtml | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.Web/Web/Pages/Reportes/EstadoResultados.cshtml.cs | C07 PDF vacío/retornos ISO |
| M | ASEISA.Web/Web/Pages/Reportes/ReporteCuentasPorCobrar.cshtml | C07 PDF vacío/retornos ISO |
| M | ASEISA.Web/Web/Pages/Reportes/ReporteCuentasPorCobrar.cshtml.cs | C07 PDF vacío/retornos ISO |
| M | ASEISA.Web/Web/Pages/Reportes/ReporteCuentasPorPagar.cshtml | MIXTO C05/C07 |
| M | ASEISA.Web/Web/Pages/Reportes/ReporteCuentasPorPagar.cshtml.cs | C07 PDF vacío/retornos ISO |
| M | ASEISA.Web/Web/Pages/Reportes/ReporteFlujoEfectivo.cshtml | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.Web/Web/Pages/Reportes/ReporteLibroMayor.cshtml | C05 Conciliación financiera/naturaleza/metadatos |
| M | ASEISA.Web/Web/Pages/Seguridad/Login.cshtml.cs | C03 Configuración/login/paquete |
| M | ASEISA.Web/Web/Program.cs | C03 Configuración/login/paquete |
| M | ASEISA.Web/Web/Servicios/ReportesApiService.cs | C07 PDF vacío/retornos ISO |
| Nuevo | ASEISA.Web/Web/Servicios/ValidacionEndpoints.cs | C03 Configuración/login/paquete |
| M | ASEISA.Web/Web/Web.csproj | C02 Seguridad/runtime |
| Nuevo | ASEISA.Web/Web/wwwroot/js/configuracion-contable.js | C04 Circuito cobros |
| Nuevo | ASEISA.Web/Web/wwwroot/js/naturaleza-cuenta.js | C05 Conciliación financiera/naturaleza/metadatos |
| M | Compartido/Contabilidad/ContratosContabilidad.cs | C04 Circuito cobros |
| Nuevo | Compartido/Contabilidad/MonedaContable.cs | C05 Conciliación financiera/naturaleza/metadatos |
| M | Compartido/Errores/ErroresSql.cs | MIXTO C04/C05 |
| M | Compartido/Errores/MensajesErrores.cs | MIXTO C04/C05 |
| Nuevo | CONTABILIDAD-COSTO-VENTAS-DIAGNOSTICO.md | C08 Cierre/diagnóstico sin implementar |
| Nuevo | deploy/azure/ACTUALIZACION-TEMPORAL-NET10-15.md | C02 Seguridad/runtime |
| Nuevo | deploy/azure/CIERRE-FINANCIERO-AZURE.md | C08 Cierre/diagnóstico sin implementar |
| Nuevo | deploy/azure/CIERRE-FINANCIERO-GIT.md | C08 Cierre/diagnóstico sin implementar |
| Nuevo | deploy/azure/CIRCUITO-COBROS.md | C04 Circuito cobros |
| Nuevo | deploy/azure/CORRECCION-MONEDAEMPRESA.md | C06 Conexiones reportes |
| Nuevo | deploy/azure/CXC-PDF-FECHAS-ISO.md | C07 PDF vacío/retornos ISO |
| Nuevo | deploy/azure/INVENTARIO-CIERRE-GIT.json | C08 Cierre/diagnóstico sin implementar |
| M | deploy/azure/README.md | MIXTO documentación por sección |
| Nuevo | deploy/azure/REPORTES-CONTABLES.md | C05 Conciliación financiera/naturaleza/metadatos |
| Nuevo | deploy/azure/SEGURIDAD-CVE-2026-128145.md | C02 Seguridad/runtime |
| M | MODULO-CONTABILIDAD.md | MIXTO documentación por sección |
| M | MODULO-REPORTES.md | MIXTO documentación por sección |
| Nuevo | scripts/Azure-VerificarRuntime-SoloLectura.ps1 | C02 Seguridad/runtime |
| Nuevo | scripts/Contabilidad-ActualizarCircuitoCobros.sql | C04 Circuito cobros |
| Nuevo | scripts/Contabilidad-ActualizarReportesFinancieros.sql | C05 Conciliación financiera/naturaleza/metadatos |
| Nuevo | scripts/Contabilidad-PrevalidacionAzureReportes.sql | C05 Conciliación financiera/naturaleza/metadatos |
| Nuevo | scripts/Contabilidad-RepararNaturalezasEmpresaPrueba.sql | C05 Conciliación financiera/naturaleza/metadatos |
| Nuevo | scripts/Diagnostico-Cobro-51508-Azure.sql | C04 Circuito cobros |
| Nuevo | scripts/Preparar-CircuitoCobrosAzure.ps1 | MIXTO empaquetado C02/C03/C04/C06/C07 |
| Nuevo | scripts/Preparar-WebAzure.ps1 | C03 Configuración/login/paquete |
| Nuevo | scripts/Verificar-PaquetesSeguridad.ps1 | C02 Seguridad/runtime |
| Nuevo | scripts/VerificarRuntimeKudu.ps1 | C02 Seguridad/runtime |
| M | Seguridad/Seguridad.API/API/API.csproj | C02 Seguridad/runtime |
| M | SUPERADMINISTRACION.md | MIXTO documentación por sección |
| Nuevo | tests/AdministradoresEmpresa/Integracion/AdministradoresEmpresa.Integracion.csproj | C01 Administradores |
| Nuevo | tests/AdministradoresEmpresa/Integracion/Program.cs | C01 Administradores |
| Nuevo | tests/AdministradoresEmpresa/Web/AdministradoresEmpresa.Web.csproj | C01 Administradores |
| Nuevo | tests/AdministradoresEmpresa/Web/Program.cs | C01 Administradores |
| Nuevo | tests/CircuitoCobros/CircuitoCobros.csproj | C04 Circuito cobros |
| Nuevo | tests/CircuitoCobros/filtros.cjs | C04 Circuito cobros |
| Nuevo | tests/CircuitoCobros/Fixture.sql | C04 Circuito cobros |
| Nuevo | tests/CircuitoCobros/Http/CircuitoCobros.Http.csproj | C04 Circuito cobros |
| Nuevo | tests/CircuitoCobros/Http/Program.cs | C04 Circuito cobros |
| Nuevo | tests/CircuitoCobros/Http/RegresionComercial.sql | C04 Circuito cobros |
| Nuevo | tests/CircuitoCobros/Migracion/CircuitoCobros.Migracion.csproj | C04 Circuito cobros |
| Nuevo | tests/CircuitoCobros/Migracion/Program.cs | C04 Circuito cobros |
| Nuevo | tests/CircuitoCobros/Program.cs | C04 Circuito cobros |
| Nuevo | tests/ConfiguracionWeb/ConfiguracionWeb.csproj | C03 Configuración/login/paquete |
| Nuevo | tests/ConfiguracionWeb/Program.cs | C03 Configuración/login/paquete |
| M | tests/Ejecutar-Regresiones.ps1 | MIXTO registros C01/C03-C07 |
| M | tests/FechasReportes/Program.cs | C07 PDF vacío/retornos ISO |
| Nuevo | tests/PublicacionCartera/Program.cs | C07 PDF vacío/retornos ISO |
| Nuevo | tests/PublicacionCartera/PublicacionCartera.csproj | C07 PDF vacío/retornos ISO |
| Nuevo | tests/PublicacionCartera/README.md | C07 PDF vacío/retornos ISO |
| Nuevo | tests/PublicacionWeb/Program.cs | C03 Configuración/login/paquete |
| Nuevo | tests/PublicacionWeb/PublicacionWeb.csproj | C03 Configuración/login/paquete |
| Nuevo | tests/PublicacionWeb/README.md | C03 Configuración/login/paquete |
| Nuevo | tests/ReportesConexion/HttpChecks.cs | C06 Conexiones reportes |
| Nuevo | tests/ReportesConexion/Program.cs | C06 Conexiones reportes |
| Nuevo | tests/ReportesConexion/README.md | C06 Conexiones reportes |
| Nuevo | tests/ReportesConexion/ReportesConexion.csproj | C06 Conexiones reportes |
| Nuevo | tests/ReportesContables/naturaleza.cjs | C05 Conciliación financiera/naturaleza/metadatos |
| Nuevo | tests/ReportesContables/Program.cs | C05 Conciliación financiera/naturaleza/metadatos |
| Nuevo | tests/ReportesContables/ReportesContables.csproj | C05 Conciliación financiera/naturaleza/metadatos |
| M | tests/ReportesVentas/rep002-contratos.cjs | C05 Conciliación financiera/naturaleza/metadatos |
| M | tests/ReportesVentas/Web/Program.cs | C07 PDF vacío/retornos ISO |
| M | tests/RevalidacionIdentidad/ASEISA/RevalidacionIdentidad.ASEISA.csproj | C05 Conciliación financiera/naturaleza/metadatos |
| M | tests/RevalidacionIdentidad/PruebasFlujoLogin.cs | MIXTO pruebas C04/C05 |
| M | tests/RevalidacionIdentidad/PruebasManejoErrores.cs | MIXTO pruebas C04/C05 |

## Validación de preparación
34 suites / 7586 comprobaciones aprobadas; diff --check satisfactorio; índice vacío; cero ZIP y cambios de configuración sensible pendientes por nombre. Conservar todos los 139 archivos listados. No se hizo staging ni se probó todavía un índice parcial: cuando se autorice habrá que validar cada preparación aislada antes de sus commits.

