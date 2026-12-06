# Contabilidad — Verificación previa a publicación

Fecha: 1 de diciembre de 2026. Revisión de solo lectura; no se publicó ni ejecutó el script generado. No se modificaron datos, permisos ni configuraciones. No se ejecutaron procedimientos de negocio.


## Hallazgo final prioritario: el destino ya cambió respecto del informe anterior

El DeployReport regenerado contra localhost/ASEISA_BD (JACP-DESKTOP130, ID 5) ya **no** propone crear las tablas/procedimientos ni reconstruir DETALLE_ASIENTO. Una consulta directa confirmó IMPUESTO, DIARIO_CONTABLE, GuardarAsientoContable y DETALLE_ASIENTO.id_linea. sys.objects registra creación/modificación de estos objetos el 01/12/2026 alrededor de 17:08:33–34 según reloj del servidor, sin conversión de zona horaria. Esta revisión no ejecutó Publish ni ningún script de modificación; no se determinó el actor/mecanismo que realizó ese cambio. Confirmar con el responsable antes de nuevas operaciones.

El **plan vigente** contiene únicamente **9 Drop de CHECK y 9 Create de los mismos CHECK**, sin Alert, TableRebuild, alteraciones de tabla ni procedimientos. Son los cinco CHECK de seguridad ya estudiados más CK_DIARIO_PREFIJO, CK_DIARIO_TIPO, CK_IMPUESTO_PORCENTAJE y CK_PERIODO_INTERVALO; las cuatro definiciones adicionales instaladas corresponden a las del repositorio normalizadas por SQL Server. Su recreación no aporta una funcionalidad nueva. No publicar por rutina para intentar hacer desaparecer diferencias textuales.

Se repitió íntegramente Contabilidad-VerificacionPrevia.sql sobre el estado actual: las nueve consultas de discrepancias volvieron a devolver cero filas. Conteos actuales: impuestos 0, diarios 0, asientos 0, detalles 0, períodos 0, configuración 0, pagos 0; cuentas 5, distribuciones 3, productos 2 y estados 6. El esquema nuevo existe, pero los seis estados actuales indican que no puede asumirse que se ejecutó el PostDeploy contable completo. No se insertó ningún estado para corregirlo: comprobar catálogo/PostDeploy en el ensayo aislado antes de habilitar operaciones.

DeployReport.xml y Script.sql de la carpeta de artefactos corresponden al DACPAC final con hash 99D993BF… y a este estado actualizado. Ambos terminaron con exit 0; persiste únicamente el aviso de intercalación. El script mantiene DatabaseName=ASEISA_BD y no contiene ALTER DATABASE. PostDeploy sigue incluido en Script.sql aunque los estados no aparezcan como diferencia de esquema.

Los inventarios y diferencias descritos más abajo como «informe anterior» son antecedentes, no operaciones pendientes del plan vigente. La validación real de integraciones y restauración sigue pendiente. Las pruebas finales incluyen además **121/121 comprobaciones del ejecutor Seguridad**, sin SQL ni red: total .NET **480/480** entre ambos ejecutores, más **62/62 JavaScript**. Logs build-tests-seguridad-final.log y tests-seguridad-final.log.

**Recomendación vigente:** detener cualquier publicación adicional hasta confirmar cómo se actualizó la base y revisar PostDeploy. Puede prepararse una restauración aislada bajo autorización, pero el respaldo ahora contendría el esquema ya cambiado; no sustituye a un respaldo anterior a ese cambio para una reversión. Localizar y verificar ese respaldo previo si se requiere poder volver al esquema antiguo. No hay justificación para reconstruir nuevamente DETALLE_ASIENTO: el plan vigente no lo requiere.
## Dictamen

**Preparado para validar primero en una copia restaurada; no publicar todavía en la base habitual.** La revisión final resolvió el fallo de la prueba, confirmó la procedencia legítima de las diferencias adicionales y no identificó incompatibilidades en los datos consultados. Falta ejecutar el ensayo aislado, aprobar el alcance completo del plan y comprobar las integraciones reales. Generar el plan correctamente no demuestra que su ejecución vaya a ser satisfactoria.

## Destino y configuración

- Conexión verificada: localhost → JACP-DESKTOP130, SQL Server 2022, versión 16.0.1220.3.
- Base habitual verificada: ASEISA_BD, ID 5, ONLINE, compatibilidad 160, intercalación Modern_Spanish_CI_AS.
- Aseisa_Pruebas existe, ID 6, ONLINE, compatibilidad 160; no fue el destino de la comparación.
- ASEISA.API utiliza ConnectionStrings:BD; valor observado procede de appsettings.json y apunta a localhost/Aseisa_BD, autenticación integrada.
- Seguridad.API utiliza la misma clave; en Development el valor observado procede de appsettings.Development.json y apunta al mismo destino, autenticación integrada.
- Se revisaron los identificadores de User Secrets y sus posibles sobrescrituras de esta clave, además del entorno del proceso de revisión. Los perfiles https declaran Development y no sobrescriben la conexión.
- Web declara las URL https://localhost:7044/api y https://localhost:7253/api. No conecta directamente a SQL para estas operaciones.
- No había procesos dotnet identificables en la consulta realizada. Esto confirma configuración disponible, no el entorno heredado de una futura instancia de Visual Studio: verificar nuevamente sus variables de entorno antes de iniciar/publicar. No se muestran secretos.

## Datos existentes y comprobaciones — inventario del informe anterior

Se ejecutó íntegro scripts/Contabilidad-VerificacionPrevia.sql contra el destino anterior. Cada consulta de discrepancias devolvió **cero filas**: períodos repetidos; fechas/años/meses inválidos; solapamientos; nombres de estados repetidos; asientos sin líneas o descuadrados frente a sus totales; cuentas/distribuciones de otra empresa; configuración de otra empresa; consecutivos repetidos; períodos que no corresponden exactamente al mes indicado.

| Tabla | Registros observados |
|---|---:|
| ASIENTO_CONTABLE | 0 |
| DETALLE_ASIENTO | 0 |
| PERIODO_CONTABLE | 0 |
| CONFIGURACION_CONTABLE | 0 |
| PAGO_CLIENTE | 0 |
| CUENTA_CONTABLE | 5 |
| DISTRIBUCION_ANALITICA | 3 |
| PRODUCTO | 2 |
| ESTADO | 6 |

Conteos obtenidos del catálogo sys.partitions para índices heap/clustered. IMPUESTO y DIARIO_CONTABLE todavía no existen. La ausencia de asientos/períodos hace vacías varias comprobaciones: no constituye una validación funcional de sus operaciones futuras.

También se verificaron por SELECT los cinco CHECK de plataforma/correos que el plan recrea: cero registros incompatibles. La consulta adicional de cuentas padre de distinta empresa tampoco detectó discrepancias. No se consultaron ni expusieron tokens, hashes ni contraseñas.

## Compilación y artefactos actuales

Compilación real con MSBuild/SSDT de Visual Studio 18 Community, proyecto autoritativo ASEISA.API/BD/BD.sqlproj, override temporal DSP Sql160, configuración Debug y salidas temporales. Exit 0, sin advertencias SQL ni errores observados. No se cambió la plataforma permanente del proyecto.

DACPAC: C:\Users\jacru\AppData\Local\Temp\ASEISA-Contabilidad-Prepublicacion\sql160\BD.dacpac

SHA256: 99D993BFC790F1DBDBAE813D33D8A085B406C0A453DC9D4413C8FD027A3AB376

Se abrió model.xml dentro del DACPAC y se confirmó Microsoft.Data.Tools.Schema.Sql.Sql160DatabaseSchemaProvider.

Directorio de resultados: C:\Users\jacru\AppData\Local\Temp\ASEISA-Contabilidad-Prepublicacion

- DeployReport.xml y DeployReport.log: generación exitosa, no ejecución.
- Script.sql y Script.log: generación exitosa, no ejecución.
- compilacion-sql.log, compilacion-pruebas.log y pruebas-dotnet.log.

SqlPackage utilizó destino explícito localhost/ASEISA_BD, ScriptDatabaseOptions=False, BlockOnPossibleDataLoss=True y AllowIncompatiblePlatform=False. No se utilizó Action:Publish. Los artefactos temporales deben conservarse en una ubicación aprobada antes de una publicación posterior y volver a generarse si cambia el código o el destino.

## Plan de despliegue y conservación — plan anterior, sustituido

El DeployReport propone 10 eliminaciones de restricciones, 35 alteraciones, 63 creaciones, 1 reconstrucción de tabla y 21 actualizaciones de metadatos de módulos. Las cantidades son elementos de operaciones, no tablas distintas ni filas.

**DETALLE_ASIENTO** es la única TableRebuild. El script crea tmp_ms_xx_DETALLE_ASIENTO con id_linea IDENTITY y PK sobre esa columna; copia explícitamente id_asiento, id_cuenta_contable, id_distribucion_analitica, descripcion, debe y haber desde la tabla original; elimina la tabla original y renombra la temporal. El bloque está dentro de una transacción SERIALIZABLE con XACT_ABORT. Reconstruye los tres FK existentes y agrega el índice de cabecera. No hay filas actuales que mover, pero la operación sigue siendo estructural y requiere respaldo. No se debe interpretar DROP TABLE aislado como una autorización para omitir la revisión de la copia.

Se añaden rowversion a ASIENTO_CONTABLE, CONFIGURACION_CONTABLE, CUENTA_CONTABLE, DISTRIBUCION_ANALITICA y PERIODO_CONTABLE; las nuevas tablas también incluyen su versión. Los clientes deben recargar los datos para obtener la versión vigente antes de editar.

Nuevos vínculos: diario/empresa/cuentas de efectivo, ganancia y pérdida; impuesto/empresa; asiento/diario/reversión; configuración/diario/distribución; producto/impuestos de compra y venta. Se incorporan unicidad de período por empresa/año/mes, CHECK mensual y claves únicas filtradas de origen/reversión/consecutivo y pago idempotente. Las columnas nuevas opcionales conservan asociaciones históricas nulas.

Las FK existentes hacia cuentas incluyen bancos, empresa, activos y productos; hacia asientos incluyen conciliación y depreciación. Los módulos SQL dependientes observados incluyen Facturación, consultas de factura y reportes de mayor/balance/flujo. La lista completa de operaciones está en DeployReport.xml.

## Diferencias adicionales y advertencias — identificadas en el informe anterior

1. SqlPackage advierte intercalación distinta entre modelo y destino. El destino es Modern_Spanish_CI_AS; no se propuso ni ejecutó un cambio de intercalación de base. ScriptDatabaseOptions=False evita ALTER DATABASE, pero no resuelve por sí solo los posibles conflictos de comparación entre columnas/modelo/tempdb. Validar en copia restaurada con la misma intercalación antes de publicar; no cambiarla automáticamente.
2. Se crearían DICCIONARIO_DATOS, ObtenerDiccionarioDatos, ObtenerReporteAdHoc y múltiples VW_AdHoc_* (activos, compras, cobros, pagos, facturas, inventario, bancos y ventas, además de asientos). También se alterarían ObtenerCotizaciones y ObtenerCotizacionesCanceladasRechazadas. Son divergencias del repositorio completo respecto a la base, no requisitos exclusivos de esta entrega contable. Requieren revisión con sus responsables; no se retiraron ni alteraron para forzar un plan reducido.
3. Se recrearían cinco CHECK de confirmación de plataforma, correos, perfil de superadministrador y propósito de solicitud de contraseña. Las definiciones examinadas son lógicamente equivalentes (IN/BETWEEN frente a expresión normalizada por SQL Server); las consultas de compatibilidad devolvieron cero. Aun así implican tocar objetos fuera del módulo y validar nuevamente sus registros.
4. No se encontraron ALTER DATABASE ni cambios operativos de contexto a otras bases en el script revisado; USE utiliza DatabaseName fijado a ASEISA_BD. Las inserciones dentro de definiciones de procedimientos son código que se instala, no llamadas de negocio realizadas durante la revisión.
5. PostDeploy conserva las cuatro inserciones idempotentes de ESTADO_FACTURA (Borrador, Emitida, Inactiva, Pagada) y agrega por nombre los estados contables Abierto, Cerrado, Borrador, Contabilizado y Cancelado si faltan. No crea configuraciones empresariales ni usuarios. Este bloque no se ejecutó.

## Contratos e impacto de actualización — diferencias del informe anterior

Se compararon parámetros instalados y fuentes de los puntos sensibles. RegistrarPagoFactura instalado todavía no recibe el nuevo id_usuario obligatorio ni clave_operacion opcional. EditarCuentaContable y EditarDistribucionAnalitica instalados no tienen @version; el modelo nuevo añade BINARY(8) y exige coincidencia al editar. RegistrarProducto/EditarProducto agregan asociaciones opcionales de impuestos. Coordinar despliegue de API/Web y SQL: aplicaciones nuevas con procedimientos antiguos pueden fallar por parámetros desconocidos; aplicaciones antiguas con procedimientos nuevos pueden omitir actor/versión. No mantener versiones mixtas operativas.

Facturación adquiere validación de períodos abiertos y los pagos/compras dependen de configuración contable y diario válidos. Que no haya datos incompatibles no elimina la necesidad de configurar cuentas/períodos antes de probar transacciones. Se mantienen las limitaciones aceptadas de Facturación, multimoneda y liquidación de compras de contado; no se corrigieron en esta revisión.

## Pruebas de la versión actual — revisión final

- Causa raíz del fallo anterior: simulación desactualizada en PruebasFlujoLogin.cs, no una regresión introducida por Contabilidad. Desde el commit 2262678, CompraController convierte el error SQL de versión en HTTP 409 con objeto `codigoCompra: VERSION_OBSOLETA`; ComprasApiService lo transforma en ConflictoVersionCompraException y el PageModel conserva el formulario. La simulación todavía enviaba un string JSON. El manejador central lo trataba como conflicto genérico, por lo que no aparecía la frase especializada esperada.
- Se adaptó exclusivamente la respuesta simulada al contrato público actual. Se mantuvieron las comprobaciones HTTP 409, mensaje y ausencia de otra escritura; se reforzó el caso ingresando cantidad 3 y comprobando que sigue en el HTML junto al formulario. No se modificó código funcional ni se relajó el control de concurrencia.
- Build del ejecutor: 0 errores; suite completa .NET **359/359**, incluidas las diez pruebas Contabilidad y los flujos Razor/HTTP simulados de login, sesión, errores, Compras y CxC. Log: pruebas-dotnet-final.log. No equivale a pruebas contra SQL o API reales.
- JavaScript: Contabilidad 13, Compras 23, mensajes 9 y campos de registro 17: **62/62**. Logs node-*-final.log.
- Compilaciones actuales sin restauración de paquetes: ASEISA.API 0 errores/3 advertencias; ASEISA.Web 0/0; Seguridad.API 0/2. API: dos NU1510 por referencias redundantes y aviso de herramienta «No Authorization header detected». Seguridad: dos NU1902 por dependencia WebUtilities 2.3.10 con aviso de vulnerabilidad moderada. No se actualizaron paquetes ajenos a este alcance; revisar esa dependencia en una tarea separada.
- Rebuild SQL real Sql160: 0 errores, sin advertencias SQL observadas. Log compilacion-sql-final.log; DACPAC actualizado y hash indicado arriba. No cambió ninguna definición SQL en esta revisión.
- No hubo bloqueos de Smart App Control en estos intentos. No se cambiaron políticas. No se iniciaron aplicaciones reales, enviaron correos ni ejecutaron procedimientos de negocio.
## Respaldo, recuperación y siguiente paso recomendado

1. Revisar con los responsables las diferencias ajenas a Contabilidad y resolver la advertencia de intercalación mediante prueba en una copia aislada, sin cambiar la base habitual.
2. El caso desactualizado de Compras ya fue corregido y la suite completa pasó; conservar estas pruebas como regresión y complementar con el ensayo integral aislado.
3. Bajo autorización separada, obtener respaldo completo con CHECKSUM de ASEISA_BD, conservar copia segura y verificar restauración real con otro nombre y archivos propios. Documentar tamaño, rutas, hora y responsable. RESTORE VERIFYONLY complementa, no sustituye, esa restauración.
4. Aplicar el mismo artefacto primero a la copia restaurada, con protecciones activas; comprobar conteos y valores de las seis columnas históricas de DETALLE_ASIENTO, FK/CHECK confiables, versiones, permisos y PostDeploy. Probar pagos, compras, facturación, productos y reportes con datos ficticios aislados.
5. Revisar nuevamente DeployReport y Script contra el destino real inmediatamente antes de una publicación autorizada. Detener aplicaciones durante la ventana coordinada, respaldar y actualizar esquema y aplicaciones compatibles.
6. Ante falla antes de aceptar operaciones nuevas, restaurar el respaldo verificado con autorización y recuperar la versión compatible de las aplicaciones. Si ya hubo escrituras, detener y evaluar recuperación a punto en el tiempo/conciliación; no intentar revertir con DROP ni reinstalar el esquema antiguo sobre datos nuevos.

No se ejecutó ninguno de estos pasos de respaldo/restauración/publicación. La autorización actual solo produjo consultas, compilación, pruebas aisladas, artefactos y este informe. No se realizaron commit ni push ni se implementó SES-008.
## Procedencia comprobada de diferencias adicionales

Se utilizó el historial local, sin fetch, commit, push ni modificaciones de otros compañeros. `origin/main` local apunta a 184d126; las conclusiones sobre main se limitan a esa referencia local.

| Objetos | Procedencia | Compatibilidad y decisión |
|---|---|---|
| DICCIONARIO_DATOS, ObtenerReporteAdHoc, VW_AdHoc_* | bea6b96, JorgeMadri, 29/11/2026, «AdHoc y Estado Flujo Funcionales»; ancestro confirmado de origin/main | Funcionalidad legítima de reportes aún no instalada. Conservar; coordinar prueba del diccionario y sus vistas antes de publicar el modelo completo. |
| ObtenerCotizaciones y ObtenerCotizacionesCanceladasRechazadas | 46e8147, JorgeMadri, 30/11/2026, «Agregar Menu Reportes y correccion procedure»; ancestro de origin/main | Separación del listado normal y canceladas/rechazadas. Mantienen parámetros y aislamiento por empresa; no son modificaciones accidentales de Contabilidad. Verificar ambos listados con catálogos completos. |
| CHECK de CORREO_ENLACE | e715b3d, 24/11/2026; ancestro de origin/main | Expresión equivalente, recreación por normalización textual IN/BETWEEN. Cero registros incompatibles. |
| CHECK de CONFIRMACION_PLATAFORMA, PERFIL_SUPERADMINISTRADOR y SOLICITUD_CONTRASENA | d3a4e63, 29/11/2026; ancestro de origin/main | Mismo conjunto de valores/reglas que el catálogo instalado; no se debilitan restricciones. Cero discrepancias consultadas. |
| VW_AdHoc_Asientos | Base bea6b96; diff local de Contabilidad de 4 inserciones/3 eliminaciones | Ajuste intencional para reportar únicamente asientos efectivos con aislamiento empresarial; no se revierte la vista del compañero. |

Los archivos anteriores, salvo VW_AdHoc_Asientos ya modificado por Contabilidad, no presentan diferencias locales contra HEAD. El plan completo instala el conjunto del repositorio; no es un paquete exclusivo de Contabilidad. No se eliminaron objetos para ocultar esas diferencias. La ausencia de errores SSDT verifica referencias, no garantiza contenido del diccionario ni autorización de todos los reportes en ejecución.

## Análisis preciso de intercalación

- BD.sqlproj define ModelCollation `1033, CI` (resolución de identificadores del modelo); el DACPAC declara propiedad Collation **SQL_Latin1_General_CP1_CI_AS**. Son propiedades distintas.
- Instancia, ASEISA_BD y tempdb: **Modern_Spanish_CI_AS**. Se repitió el inventario filtrando sys.tables.is_ms_shipped=0: **137 columnas de texto, todas Modern_Spanish_CI_AS**. El recuento inicial sin ese filtro incluía objetos del sistema; no representaba columnas empresariales con intercalaciones mezcladas.
- El script generado no contiene ALTER DATABASE ni cláusulas COLLATE para nuevas tablas/columnas. Estas heredan la intercalación de la base destino. La advertencia del comparador persiste porque el modelo y la base declaran valores distintos; no demuestra una conversión automática de datos en este script.
- Punto sensible identificado: ObtenerReporteAdHoc compara #sel/#vistas con DICCIONARIO_DATOS y sys.views/sys.schemas. Las tablas temporales heredan tempdb y el diccionario nuevo heredaría ASEISA_BD; en esta instancia ambas intercalaciones coinciden. No hay conflicto concreto demostrado por esos joins actualmente. Una restauración en otra instancia con tempdb distinto sí puede provocarlo: ensayar en la misma instancia o verificar ese dato antes.
- Contabilidad enlaza principalmente por claves numéricas; comparaciones por nombres de estados, tipos/orígenes y unicidad de nombres/prefijos dependen de las reglas de intercalación. Ambos juegos son CI/AS, pero no se debe asumir ordenación lingüística idéntica para todos los caracteres. Verificar nombres con acentos y unicidad en la copia.
- FacturarOrdenDeVenta ya tiene un COLLATE Latin1_General_CI_AI para normalizar una condición de venta; no se añadió ni generalizó en esta revisión.
- No se modifica el esquema para silenciar el aviso, ni se aplica COLLATE indiscriminadamente. Recomendación: conservar la intercalación habitual y comprobar el plan/joins reales en la restauración aislada. No sustituir por un cambio global de base.

## Procedimiento preparado de respaldo y restauración — NO EJECUTADO

Los bloques siguientes realizan escrituras y requieren autorización posterior. Utilizar una ventana coordinada y una ruta nueva accesible a la cuenta del servicio SQL; no usar un respaldo viejo ni sobrescribir archivos. El respaldo COPY_ONLY no altera la base diferencial existente. Confirmar permisos, espacio y política de recuperación antes.

### 1. Respaldo completo con destino nuevo

Ejecutar como un único lote en master, solo después de completar una ruta inédita. La variable nula impide una ejecución accidental del ejemplo.

```sql
USE master;
DECLARE @archivo nvarchar(4000)=NULL; -- Ruta absoluta NUEVA aprobada: ...\ASEISA_BD_Contabilidad_<fecha>.bak
IF CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))<>N'JACP-DESKTOP130'
    THROW 51000,'Instancia inesperada.',1;
IF DB_ID(N'ASEISA_BD')<>5 OR DB_ID(N'Aseisa_Pruebas')<>6
    THROW 51000,'Identidad de bases inesperada.',1;
IF @archivo IS NULL THROW 51000,'Configure una ruta nueva autorizada.',1;
IF EXISTS(SELECT 1 FROM sys.master_files WHERE physical_name=@archivo)
    THROW 51000,'La ruta coincide con un archivo de base.',1;
-- Antes: comprobar que el archivo no existe en el sistema de archivos.
-- No usar INIT, FORMAT, SKIP ni reutilizar un archivo existente.
BACKUP DATABASE [ASEISA_BD] TO DISK=@archivo
    WITH COPY_ONLY,CHECKSUM,NOINIT,STATS=10;
RESTORE VERIFYONLY FROM DISK=@archivo WITH CHECKSUM,FILE=1;
RESTORE HEADERONLY FROM DISK=@archivo;
RESTORE FILELISTONLY FROM DISK=@archivo;
```

Revisar encabezado: DatabaseName=ASEISA_BD, BackupType=1, HasBackupChecksums=1, IsDamaged=0 y posición 1. Si hay más conjuntos o archivos lógicos distintos, detenerse y ajustar el plan. Los nombres actuales observados son ASEISA_BD y ASEISA_BD_log; verificar nuevamente contra el respaldo, no asumirlos.

### 2. Restauración con archivos físicos nuevos

Preparar dos rutas inéditas para MDF/LDF en un directorio de pruebas aprobado, con espacio y permisos de servicio. Verificar en disco que NO existan; comparar también con sys.master_files. No usar WITH REPLACE, SINGLE_USER ni ROLLBACK IMMEDIATE. Este lote no afecta las bases existentes si sus guardas se respetan.

```sql
USE master;
DECLARE @archivo nvarchar(4000)=NULL; -- Respaldo verificado del paso anterior
DECLARE @datos nvarchar(4000)=NULL; -- ...\ASEISA_Contabilidad_Pruebas.mdf
DECLARE @log nvarchar(4000)=NULL; -- ...\ASEISA_Contabilidad_Pruebas_log.ldf
IF CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))<>N'JACP-DESKTOP130'
    THROW 51000,'Instancia inesperada.',1;
IF DB_ID(N'ASEISA_BD')<>5 OR DB_ID(N'Aseisa_Pruebas')<>6
    THROW 51000,'Identidad de bases inesperada.',1;
IF DB_ID(N'ASEISA_Contabilidad_Pruebas') IS NOT NULL
    THROW 51000,'La base aislada ya existe: no reutilizar.',1;
IF @archivo IS NULL OR @datos IS NULL OR @log IS NULL OR @datos=@log
    THROW 51000,'Complete rutas independientes autorizadas.',1;
IF EXISTS(SELECT 1 FROM sys.master_files WHERE physical_name IN(@datos,@log))
    THROW 51000,'Una ruta ya pertenece a otra base.',1;
-- Validar previamente HEADERONLY/FILELISTONLY y ausencia de archivos físicos.
RESTORE DATABASE [ASEISA_Contabilidad_Pruebas] FROM DISK=@archivo
 WITH FILE=1,CHECKSUM,
 MOVE N'ASEISA_BD' TO @datos,
 MOVE N'ASEISA_BD_log' TO @log,
 RECOVERY,STATS=10;
SELECT name,database_id,state_desc,compatibility_level,collation_name
 FROM sys.databases WHERE name IN(N'ASEISA_BD',N'Aseisa_Pruebas',N'ASEISA_Contabilidad_Pruebas');
SELECT DB_NAME(database_id) Base,type_desc,physical_name
 FROM sys.master_files WHERE database_id IN(DB_ID(N'ASEISA_BD'),DB_ID(N'Aseisa_Pruebas'),DB_ID(N'ASEISA_Contabilidad_Pruebas'));
```

Confirmar ID nuevo distinto de 5 y 6, ONLINE, compatibilidad 160, Modern_Spanish_CI_AS y archivos independientes. En la consulta actual ASEISA_Contabilidad_Pruebas NO existe. La restauración copiaría datos habituales: tratarla como copia confidencial, restringir acceso, nunca enviar correos ni habilitar su trabajador. No usar cuentas reales para pruebas de mutación; preparar datos ficticios en la copia bajo autorización específica. No cambiar conexiones permanentes.

### 3. Plan exclusivo contra copia, sin publicar

Tras autorizar y completar la restauración, regenerar con el DACPAC cuyo hash figura arriba. Ejemplo PowerShell: completar rutas locales; nunca cambiar TargetDatabaseName por la habitual. No ejecutar aún estos comandos: no existe la copia.

```powershell
$paquete = '<ruta verificada a BD.dacpac>'
$salida = '<directorio nuevo de artefactos de la copia>'
$sqlpackage = 'C:\Program Files\Microsoft Visual Studio\18\Community\Common7\IDE\Extensions\Microsoft\SQLDB\DAC\SqlPackage.exe'
if ((Get-FileHash $paquete -Algorithm SHA256).Hash -ne '99D993BFC790F1DBDBAE813D33D8A085B406C0A453DC9D4413C8FD027A3AB376') { throw 'DACPAC distinto' }
foreach ($accion in 'DeployReport','Script') {
    $extension = if ($accion -eq 'DeployReport') { 'xml' } else { 'sql' }
    & $sqlpackage "/Action:$accion" "/SourceFile:$paquete" `
      /TargetServerName:localhost /TargetDatabaseName:ASEISA_Contabilidad_Pruebas `
      /TargetTrustServerCertificate:True /p:ScriptDatabaseOptions=False `
      /p:BlockOnPossibleDataLoss=True /p:AllowIncompatiblePlatform=False `
      "/OutputPath:$salida\$accion.$extension"
    if ($LASTEXITCODE -ne 0) { throw 'Falló la generación; no continuar' }
}
```

Revisar DatabaseName exacto de la copia, operaciones y ausencia de referencias operativas externas. No generar permisos de publicación para otras bases. No usar Action:Publish hasta otra autorización.

### 4. Ensayo posterior que requiere autorización

- Verificar integridad de la restauración (DBCC CHECKDB en copia), conteos exactos y firma/conjunto de columnas históricas antes del esquema.
- Aplicar únicamente el plan revisado a la copia, luego verificar PK id_linea y unicidad, mismos valores históricos de seis columnas, FK/CHECK habilitadas y confiables, índices, parámetros, estados PostDeploy y ausencia de duplicados.
- Obtener otro DeployReport contra la copia: no deben quedar diferencias inesperadas; considerar que la normalización de CHECK puede seguir generando ruido.
- Configuración de proceso aislada para las API/Web, correo deshabilitado, secretos temporales y sin destinos operativos hacia ASEISA_BD/Aseisa_Pruebas.
- Probar empresas separadas, actor revocado, concurrencia, períodos cerrados, impuestos históricos, diario/numeración, compra reconocida, pago idempotente, reversión y reportes. Revalidar cotizaciones normales/canceladas y Reportes Ad Hoc, incluyendo nombres acentuados y joins temporales.
- No reutilizar credenciales de producción ni activar correos al restaurar la cola. Un respaldo contiene solicitudes y mensajes existentes; mantener apagados los procesos consumidores hasta definir aislamiento efectivo.

## Conclusión actualizada

La prueba fallida quedó resuelta justificadamente sin cambios funcionales; 480 comprobaciones .NET (359 ASEISA y 121 Seguridad) y 62 JavaScript pasan. Las tres aplicaciones y Sql160 compilan. Las diferencias SQL adicionales tienen procedencia legítima y no se identificó un conflicto de intercalación concreto en el script actual. Persisten la validación real en copia, la aprobación del conjunto integrado de cambios, las advertencias de paquetes y las limitaciones funcionales ya aceptadas. Se recomienda autorizar primero respaldo/restauración y revisión del plan contra la copia, **no publicar directamente sobre ASEISA_BD**. Ningún respaldo, restauración, publicación ni cambio de datos se ejecutó en esta revisión.