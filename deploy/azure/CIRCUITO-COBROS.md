# Actualización manual del circuito de cobros — 2026-12-13

## Comparación de FacturarOrdenDeVenta

Fuente instalada: archivo proporcionado por el usuario C:/Users/jacru/Downloads/FacturarOrdenDeVenta-Azure.sql. Comparado con ASEISA.API/BD/dbo/Stored Procedures/FacturarOrdenDeVenta.sql: **cuerpo completo idéntico línea por línea**, normalizando CR/LF y retirando exclusivamente el encabezado de fecha SSMS, SET ANSI_NULLS/QUOTED_IDENTIFIER y GO exteriores. No se eliminaron comentarios del cuerpo para conseguir igualdad. La captura confirma servidor aseisa-sql-server, ASEISA_BD, EngineEdition 5, ANSI_NULLS=1, QUOTED_IDENTIFIER=1, SchemaBound=0 y contexto de ejecución predeterminado. Los 16 parámetros coinciden.

No hay diferencias funcionales, ni cambios requeridos en facturación, asientos o CxC derivados de esta comparación. El procedimiento obtiene cuentas de CUENTA_CXC/IVA/ingresos y no utiliza CIRCUITO_COBROS. La generación de CxC sigue en la confirmación. No se modifica ni se incluye FacturarOrdenDeVenta en la actualización. Los metadatos históricos nulos de su asiento permanecen como limitación conocida, sin reconstrucción automática.

## Alcance y artefactos

Publicar únicamente **Web-CircuitoCobros.zip** en aseisa-web y **API-CircuitoCobros.zip** en aseisa-api. No actualizar aseisa-seguridad: se verifica compatibilidad con Seguridad v2. El nuevo API incluye los contratos y errores compartidos que consume este circuito; Seguridad no participa en esa generación.

Preparador: scripts/Preparar-CircuitoCobrosAzure.ps1 -Salida <carpeta-nueva-fuera-del-repo>. Conserva los catálogos funcionales, limpia conexiones/secretos/destinos locales sólo en los archivos publicados y genera Production explícito. Conserva métodos, logging, configuración funcional y la corrección de administradores; no publica ni cambia variables de Azure. Los valores reales deben proceder de las variables de entorno existentes. No usar el preparador histórico de instalación inicial para esta actualización puntual.

Los paquetes se prueban después de extraer los ZIP definitivos; no se modifica su contenido para ejecutar las pruebas. Los valores sintéticos se inyectan por entorno. No se incluyen SQL/DACPAC ni claves privadas en los ZIP. Las rutas y hashes finales están en SHA256.json de la carpeta de entrega; mantener ese manifiesto junto a los ZIP.

## Respaldo y reversión (acciones futuras del operador)

1. Conservar los ZIP actualmente desplegados, sus hashes y una copia privada de la configuración de App Services (sin incorporar secretos a Git). Exportar por SSMS las definiciones actuales de GuardarConfiguracionContable y GenerarAsientoOperacion y la definición/columnas/restricciones de CONFIGURACION_CONTABLE, para revisión de reversión.
2. En Azure SQL revisar la política de retención y disponibilidad de restauración a un punto en el tiempo. Registrar la hora UTC previa a la actualización y verificar que existe un punto recuperable. Para ensayar la recuperación, restaurar a **otra base**, por ejemplo ASEISA_BD_PreCircuito_20261213, y validar sus objetos/datos antes de continuar. Esto genera costes y requiere acción/autorización manual; no se realizó aquí.
3. Azure SQL Database utiliza copias administradas; no ejecutar BACKUP DATABASE de SQL Server tradicional. Un BACPAC es una exportación lógica, no sustituye la recuperación PITR. Si se desea exportación adicional, hacerla en una copia coherente sin escrituras concurrentes y custodiarla fuera de Git.
4. Si falla el lote de actualización antes del COMMIT, su CATCH ejecuta ROLLBACK del DDL completo. No volver a ejecutar parcialmente una selección del lote. Conservar el error y comprobar el estado antes de repetir.
5. Si ya se confirmó la actualización y aparecen fallos, mantener Web/API detenidas y restaurar PITR a una base nueva; validar y decidir el retorno coordinado de aplicaciones/conexión con el operador. No sobrescribir/eliminar ASEISA_BD ni cambiar conexiones automáticamente. La restauración a una hora anterior excluye operaciones posteriores: conciliarlas antes de cualquier cambio de destino.
6. No restaurar aisladamente NOT NULL ni borrar CIRCUITO_COBROS después de parametrizarlo. Su cuenta legítimamente NULL impide un downgrade simple. No eliminar pagos, asientos ni configuraciones para forzarlo.

Referencias oficiales: https://learn.microsoft.com/en-us/azure/azure-sql/database/recovery-using-backups?view=azuresql y https://learn.microsoft.com/en-us/azure/sql-database/sql-database-export .

## Orden exacto de actualización

1. Revisar este documento, manifiesto y script. Confirmar mantenimiento y respaldo recuperable; detener aseisa-web y aseisa-api para evitar operaciones durante el cambio. Mantener Seguridad y variables existentes; no tocar roles ni datos de negocio.
2. Abrir scripts/Contabilidad-ActualizarCircuitoCobros.sql completo en SSMS conectado a aseisa-sql-server.database.windows.net / ASEISA_BD. Ejecutar con @aprobar=0: valida destino exacto y presenta plan sin DDL. No requiere modo SQLCMD; no contiene GO.
3. Revisar que las dos definiciones locales sean las esperadas. Con respaldo y aprobación, cambiar @aprobar a 1 y ejecutar **el lote completo**. Sólo modifica id_cuenta_contable a nullable, crea/valida CHECK y actualiza dos SP. No crea ni modifica configuraciones empresariales, pagos, asientos, obligaciones o inventario.
4. El script rechaza transacción previa, esquema faltante, datos incompatibles y CHECK homónimo distinto. Mantiene FK y unicidad. Verifica columna y CHECK habilitado/confiable antes del COMMIT; cualquier error revierte. La segunda ejecución compatible es idempotente (no duplica objetos ni datos). No usar Schema Compare/DACPAC completo adicionalmente.
5. Publicar manualmente API-CircuitoCobros.zip en aseisa-api y Web-CircuitoCobros.zip en aseisa-web. Mantener URLs base /api y catálogos; no reemplazar appsettings por JSON vacío. Conservar variables SQL/JWT/URLs; CorreoEnlaces__EnviosHabilitados=false en Seguridad. Iniciar API y luego Web. No cambiar Seguridad.zip.
6. Acceder e iniciar sesión. Comprobar panel y administradores antes de operaciones financieras. Revisar diagnósticos contables; no intentar cobros reales hasta terminar la parametrización.

Comandos opcionales, **sólo para ejecutar manualmente** después de aprobar el mantenimiento, con cuenta/suscripción ya verificadas:

```powershell
az webapp stop --resource-group rg-aseisa --name aseisa-web
az webapp stop --resource-group rg-aseisa --name aseisa-api
# Ejecutar y validar el SQL desde SSMS según pasos anteriores.
az webapp deploy --resource-group rg-aseisa --name aseisa-api --src-path '<ruta>\API-CircuitoCobros.zip' --type zip
az webapp deploy --resource-group rg-aseisa --name aseisa-web --src-path '<ruta>\Web-CircuitoCobros.zip' --type zip
az webapp start --resource-group rg-aseisa --name aseisa-api
az webapp start --resource-group rg-aseisa --name aseisa-web
```

No ejecutados por Codex. No mezclar estos comandos con la instalación inicial de esquema/catálogos.

## Guía de prueba manual desde Web

Usar actor empresarial Administrador/Contador autorizado y confirmar la empresa de prueba. Estas operaciones sí escriben en Azure y requieren la autorización posterior del operador. Registrar capturas, IDs, referencia, fecha/hora y saldos; evitar información sensible.

1. **Estado inicial**: consultar FAC-000001 y su CxC, moneda, estado Emitida y saldo actual; comprobar igualdad de saldos. Consultar la cuenta bancaria 000-000001-0 y su saldo inicial. Confirmar que no hay pagos del intento anterior y que la factura tiene reconocimiento contable vigente. Si los datos difieren, detenerse y ajustar expectativas, no reparar manualmente.
2. **Conservar CxC**: Contabilidad → Configuración; anotar cuenta, diario y distribución de CUENTA_CXC. Deben seguir iguales después del SQL; no cambiar Ventas por Bancos para resolver cobros. Revisar cuenta contable del banco y moneda CRC de empresa/venta/factura/banco.
3. **Sin circuito**: si CIRCUITO_COBROS no existe, intentar una única vez el cobro parcial con los datos de prueba. Debe mostrar mensaje funcional que indique configurarlo, conservar entradas y clave del intento. Verificar que saldo/banco/CxC/pagos/movimientos/asientos no cambiaron. Si ya existe circuito, no borrarlo para esta prueba: usar empresa sintética o registrar caso como ya cubierto localmente.
4. **Selector y ayuda**: en Configuración seleccionar CIRCUITO_COBROS; leer ayuda. No debe solicitar cuenta. El selector debe ofrecer sólo diarios activos de Bancos de la empresa y distribuciones activas. Cambiar a CUENTA_CXP y comprobar diarios Compras. CUENTA_CXC conserva su finalidad y no queda forzada a Bancos.
5. **Errores de parametrización**: omitir diario o distribución y guardar; comprobar mensaje por campo y conservación de datos. Las pruebas HTTP locales cubren diario Ventas, cuenta sobreenviada, otra empresa y actor sin permisos. No manipular peticiones financieras reales para repetir esos casos en Azure.
6. **Configurar**: seleccionar diario Bancos y distribución correctos, guardar CIRCUITO_COBROS sin cuenta. Confirmar diagnóstico compatible y auditoría de configuración; CUENTA_CXC y las demás filas siguen sin reasignaciones. Si no hay diario Bancos, crearlo desde su formulario con cuentas válidas y permisos; no insertar registros mediante SQL.
7. **Abono de 50.000**: verificar inmediatamente antes que FAC-000001 sigue pendiente, en CRC y con saldo >=50.000. Si es menor, no ejecutar el importe solicitado. Registrar una sola vez 50.000 en el banco correcto con referencia única. Conservar la confirmación e ID; si hay timeout, consultar los registros antes de repetir. El saldo esperado es **saldo actual − 50.000**, no una cifra histórica fija. Sólo si continúa en 107.350, el saldo resultante será 57.350.
8. **Movimiento**: verificar ingreso +50.000, fecha/cuenta/tipo correctos y saldo bancario inicial +50.000. Debe existir un pago y un movimiento asociados, no duplicados.
9. **Contabilidad**: localizar asiento automático de origen CobroVenta vinculado al pago, estado Borrador, diario Bancos configurado; debe 50.000 a la cuenta real del banco y haber 50.000 a CUENTA_CXC. Total debe=haber=50.000, distribución correcta, moneda CRC y datos de origen. No contabilizar/revertir automáticamente para esta comprobación.
10. **Saldos**: factura y CxC deben coincidir en saldo inicial −50.000. El reconocimiento de factura permanece y la compra/inventario no cambian. La bitácora debe mostrar operación/configuración y actor correctos.
11. **Saldo restante**: volver a consultar saldo vigente y registrar una única vez exactamente ese remanente con referencia distinta. Verificar saldo cero coherente, estado Pagada/cancelación según catálogo, nuevo movimiento de ingreso y asiento balanceado por el remanente. El incremento bancario total equivale al saldo inicial cobrado.
12. **Duplicados**: comprobar que la consulta/recarga tras éxito no crea registros. La idempotencia técnica protege la misma clave de solicitud; no probarla creando un cobro nuevo con otra clave. Dos pagos legítimos del mismo importe no se consideran iguales por sí solos. Una factura sin saldo no debe admitir otro pago; el intento no puede alterar ningún saldo.
13. **Auditoría y seguridad**: revisar bitácora, IDs/orígenes y ausencia de duplicados; acceso no autorizado debe devolver 403. Inactivaciones/errores transaccionales y concurrencia se comprobaron localmente; no desactivar configuración usada por otras operaciones reales para repetir la prueba.
14. **Regresión**: en una empresa/datos sintéticos autorizados, una compra a crédito recibida/facturada debe generar obligación y borrador equilibrado en Compras; una cotización→orden→factura debe conservar vendedor/importes, confirmación y CxC; un cobro debe usar el circuito Bancos. No repetir operaciones de FAC-000001 ni reconstruir inventario/obligaciones históricas para esta regresión.

## Pendientes y límites

No se consultó ni modificó Azure. El saldo actual de FAC-000001 no se conoce al preparar esta entrega y debe verificarse antes del abono. No se implementaron otras incidencias ni cambios a Reportes. Los casos locales demuestran comportamiento de los artefactos exactos, no sustituyen la conectividad/configuración de App Service ni las comprobaciones manuales posteriores. La recuperación requiere validación y decisión del operador.