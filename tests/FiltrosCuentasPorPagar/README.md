# Regresión del filtro de Cuentas por Pagar

Ejecutar desde la raíz: dotnet run --project tests/FiltrosCuentasPorPagar/FiltrosCuentasPorPagar.csproj -c Release

16 comprobaciones ejecutadas: flujo y PageModel reales con HTTP/DA simulados. Verifican Pendiente con ID 13 y Pagada con ID 37 (sin inferir IDs de catálogo), Todos sin ID, transmisión individual y combinada de proveedor/factura/estado/vencimiento, empresa vigente, normalización y envío de bearer. No ejecutan SQL ni prueban persistencia ni el renderizado Razor completo. Web y API se compilaron con sus dependencias; no se modificó el diseño.

Actualización de la revisión final del 6/12/2026: la suite general fue restablecida. Se enlazaron los contratos de Reportes incorporados por el merge, se actualizaron los dobles DA y se separó la recepción API en un proyecto referenciado con alias para evitar colisiones de DTO con Web. PruebasCuentasPorPagar.cs ya se ejecutó dentro de la suite general. No se deshabilitaron escenarios ni se modificó la lógica de producción para conseguirlo.

Consultas de sólo lectura del 6/12/2026: JACP-DESKTOP130, ASEISA_BD ID 5. Catálogo observado Activo=1 y Pendiente=13; no existen los otros tres estados antiguos del selector. La consulta de listado propuesta produjo Todos=5, Pendiente=5, proveedor seleccionado=4, factura seleccionada=1, fecha seleccionada=2, combinación=1 y empresa inexistente=0. No se publican aquí nombres de proveedores ni documentos. Son verificaciones de SELECT equivalente, no una ejecución del procedimiento actualizado ni de los endpoints reales.

El script scripts/CuentasPorPagar-ActualizarFiltros.sql quedó preparado durante la corrección anterior y no fue ejecutado por el agente. En la revisión final se confirmó mediante metadatos de sólo lectura que ambos procedimientos ya están instalados y coinciden con el repositorio, normalizando el encabezado CREATE/ALTER y espacios. No es necesario reaplicarlos por esta revisión. Para repetir manualmente, actualizar/reiniciar API y Web, limpiar la URL antigua idEstado=1, seleccionar Pendiente y comprobar idEstado=13; repetir filtros individuales, combinados y Todos.


## Archivos modificados o añadidos

- ASEISA.API/API/Controllers/CuentasPorPagarController.cs
- ASEISA.API/Abstracciones/Interfaces/DA/ICuentasPorPagarDA.cs
- ASEISA.API/Abstracciones/Interfaces/Flujo/ICuentasPorPagarFlujo.cs
- ASEISA.API/Abstracciones/Modelos/CuentasPorPagar.cs
- ASEISA.API/DA/CuentasPorPagarDA.cs
- ASEISA.API/Flujo/CuentasPorPagarFlujo.cs
- ASEISA.API/BD/BD.sqlproj
- ASEISA.API/BD/dbo/Stored Procedures/ObtenerCuentasPorPagar.sql
- ASEISA.API/BD/dbo/Stored Procedures/ObtenerEstadosCuentasPorPagar.sql (nuevo)
- ASEISA.Web/Abstracciones/Modelos/CuentasPorPagar.cs
- ASEISA.Web/Web/Pages/CuentasPorPagar/CuentasPorPagar.cshtml
- ASEISA.Web/Web/Pages/CuentasPorPagar/CuentasPorPagar.cshtml.cs
- scripts/CuentasPorPagar-ActualizarFiltros.sql (nuevo)
- tests/RevalidacionIdentidad/PruebasCuentasPorPagar.cs
- tests/RevalidacionIdentidad/ASEISA/RevalidacionIdentidad.ASEISA.csproj
- tests/FiltrosCuentasPorPagar/FiltrosCuentasPorPagar.csproj (nuevo)
- tests/FiltrosCuentasPorPagar/Program.cs (nuevo)
- tests/FiltrosCuentasPorPagar/README.md (nuevo)

Compilaciones: Web y API Release con cero errores (48 y 89 advertencias previas observadas); proyecto SQL autoritativo Rebuild MSBuild/SSDT Sql160 con cero errores y sin advertencias SQL observadas. Script puntual validado con ScriptDom Sql160, tanto contenedor como definiciones dinámicas, sin BOM internos. Logs temporales: C:/Users/jacru/AppData/Local/Temp/ASEISA-CxP-Filtros. No se cambió la plataforma permanente ni se publicó el esquema. Sin escrituras SQL, commit o push.


## Revisión automatizada posterior al merge — 6/12/2026

Ejecución consolidada: tests/Ejecutar-Regresiones.ps1. Requiere .NET SDK 10, Node y restaurar previamente los cuatro proyectos .csproj de pruebas enumerados en el script (dotnet restore <proyecto>). Después ejecuta todas las suites aisladas, mantiene logs y resultados.json en una carpeta temporal y falla si alguna suite falla. No conecta a SQL ni ejecuta los scripts de integración con escrituras. La comprobación de fuente SQL única también se incluye.

Resultados: ASEISA 521, Seguridad 121, Dapper sintético 7, filtro CxP 16; total .NET 665. JavaScript: Contabilidad 13, Compras 23, mensajes 9, campos 17 y moneda bancaria 8; total 70. Cero fallidas, cero omitidas y cero bloqueadas entre estas comprobaciones ejecutables. Los 15 escenarios de recepción API se ejecutan desde la misma suite general mediante el alias Recepcion; no constituyen una suite omitida. Se añadieron 23 comprobaciones nuevas (6 recepción, 5 contratos JSON/DTO, 12 reportes) conservando las anteriores.

Integración SQL: tres programas bloqueados por ausencia de base dedicada y fixtures autorizadas; no se intentó sustituirlas por las bases existentes ASEISA_BD (5) o Aseisa_Pruebas (6). Compras define 10 casos más concurrencia opcional; correcciones contables define hasta 11 casos, incluyendo IVA exclusivo de Compra y Auxiliar condicional; Ventas define un grupo principal y otro bancario opcional. No se contaron como aprobados ni como casos deshabilitados. Los programas PowerShell pasaron análisis sintáctico sin ejecución; las comprobaciones de persistencia, rollback y concurrencia reales siguen pendientes.

Rebuild Release de las aplicaciones: Web 0 errores/48 advertencias, ASEISA.API 0/86 y Seguridad.API 0/56. También compilaron las tres soluciones específicas; la solución API se compiló con MSBuild de Visual Studio y Sql160. Rebuild separado del SQL autoritativo Sql160: cero errores y sin advertencias SQL observadas. Las advertencias de nulabilidad, paquetes y using duplicados permanecen. SistemaAseisa.slnx raíz está vacío: no utilizar su éxito como prueba de compilación del sistema. No se modificó ese archivo ni la exclusión del SQL secundario de Seguridad.

Archivos de esta revisión (además de los cambios de CxP ya existentes que se conservaron): tests/RevalidacionIdentidad/ASEISA/RevalidacionIdentidad.ASEISA.csproj; tests/RevalidacionIdentidad/Program.cs; tests/RevalidacionIdentidad/PruebasRecepcionCompra.cs; tests/RevalidacionIdentidad/PruebasCierreContabilidad.cs; tests/RevalidacionIdentidad/PruebasContratosMerge.cs (nuevo); tests/RevalidacionIdentidad/Recepcion/RevalidacionIdentidad.Recepcion.csproj (nuevo); tests/Ejecutar-Regresiones.ps1 (nuevo); este README. No se confirmó una regresión funcional nueva que exigiera alterar producción.

Revisar los diffs y preparar el commit manualmente cuando se acepte la revisión. No hay bloqueos de compilación o de pruebas aisladas para preparar el push de la rama, con las integraciones SQL pendientes explícitamente documentadas. No equivale a certificar persistencia integral ni autoriza una publicación. Logs y JSON: C:/Users/jacru/AppData/Local/Temp/ASEISA-Revision-Merge/suites-finales. DACPAC temporal Sql160: C:/Users/jacru/AppData/Local/Temp/ASEISA-Revision-Merge/sql160/BD.dacpac. No hubo escrituras SQL, publicación, commit ni push durante esta revisión.
