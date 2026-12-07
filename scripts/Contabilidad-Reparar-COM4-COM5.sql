-- REPARACIÓN EXCEPCIONAL PREPARADA. NO EJECUTADA.
-- Primero publique el esquema y los procedimientos revisados en una copia aislada autorizada.
USE [ASEISA_BD];
SET NOCOUNT ON;SET XACT_ABORT ON;
IF CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))<>N'JACP-DESKTOP130' OR DB_NAME()<>N'ASEISA_BD' OR DB_ID()<>5
 THROW 51000,'Instancia o base inesperada.',1;
IF @@TRANCOUNT<>0 THROW 51000,'Cierre otras transacciones antes de continuar.',1;
DECLARE @aprobar_lineas BIT = 0,
        @actor INT = 1004,
        @fecha DATE = '2026-12-05',
        @version_original BINARY(8) = 0x000000000006232C,
        @version_reversion BINARY(8) = 0x0000000000062313;
-- PROPUESTA, NO APROBACIÓN: revise cuentas y distribuciones antes de cambiar @aprobar_lineas.
DECLARE @propuesta TABLE(orden INT,cuenta INT,distribucion INT,descripcion VARCHAR(500),debe DECIMAL(18,2),haber DECIMAL(18,2));
INSERT @propuesta VALUES
 (1,1014,1004,'Adquisición de compra',100000,0),
 (2,1009,1004,'IVA de compra',13000,0),
 (3,1010,1004,'Obligación por factura de compra',0,113000);
SELECT p.*,c.codigo,c.nombre Cuenta,d.descripcion Distribucion FROM @propuesta p
 LEFT JOIN dbo.CUENTA_CONTABLE c ON c.id_cuenta_contable=p.cuenta AND c.id_empresa=1
 LEFT JOIN dbo.DISTRIBUCION_ANALITICA d ON d.id_distribucion_analitica=p.distribucion AND d.id_empresa=1 ORDER BY p.orden;
SELECT id_asiento,numero_asiento,CONVERT(VARCHAR(16),version_fila,2) VersionHex FROM dbo.ASIENTO_CONTABLE WHERE id_empresa=1 AND id_asiento IN(7,8);
IF @aprobar_lineas<>1 BEGIN PRINT 'Vista previa: no se modificó ningún dato. Requiere aprobación explícita de líneas, actor y fecha.';RETURN;END;
IF @actor IS NULL OR @fecha IS NULL OR @version_original IS NULL OR @version_reversion IS NULL THROW 51000,'Indique actor autorizado y fecha en período abierto.',1;
DECLARE @lineas NVARCHAR(MAX)=(SELECT cuenta,distribucion,descripcion,debe,haber FROM @propuesta ORDER BY orden FOR JSON PATH),
 @clave UNIQUEIDENTIFIER='B8DCEB92-74D4-4C10-AB10-884E38CB4005',@huella VARBINARY(32),@resultado INT,@snapshot NVARCHAR(MAX);
DECLARE @solicitud NVARCHAR(MAX)=(SELECT @actor actor,@fecha fecha,@lineas lineas,CONVERT(VARCHAR(16),@version_original,2) original,CONVERT(VARCHAR(16),@version_reversion,2) reversion FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
SET @huella=HASHBYTES('SHA2_256',@solicitud);
BEGIN TRY
 BEGIN TRANSACTION;
 EXEC dbo.ValidarActorContable 1,@actor,1;
 DECLARE @lock INT;
 EXEC @lock=sys.sp_getapplock @Resource='REPARAR-COM4-COM5',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=8000;
 IF @lock<0 THROW 51509,'No se pudo bloquear la reparación.',1;
 IF EXISTS(SELECT 1 FROM dbo.OPERACION_ASIENTO_CONTABLE WHERE clave=@clave)
 BEGIN
  SELECT @resultado=id_resultado FROM dbo.OPERACION_ASIENTO_CONTABLE WHERE clave=@clave AND id_empresa=1 AND id_usuario=@actor AND huella=@huella;
  IF @resultado IS NULL THROW 51506,'La reparación ya existe con otra propuesta, actor o fecha.',1;
  COMMIT;SELECT @resultado AsientoCompensatorio,'Reparación ya aplicada, no se repitió' Resultado;RETURN;
 END;
 EXEC dbo.ValidarPeriodoContable 1,@fecha;
 IF NOT EXISTS(SELECT 1 FROM dbo.ASIENTO_CONTABLE a WITH(UPDLOCK,HOLDLOCK) JOIN dbo.ESTADO e ON e.id_estado=a.id_estado
  WHERE a.version_fila=@version_original AND a.id_asiento=7 AND a.id_empresa=1 AND a.numero_asiento='COM-4' AND a.tipo_origen='Compra' AND a.origen_id=14
   AND a.moneda_documento='CRC' AND a.tipo_cambio_historico=1 AND a.total_debe=113000 AND a.total_haber=113000
   AND a.fecha_asiento='2026-12-04' AND a.id_diario=1 AND e.nombre_estado='Contabilizado')
  THROW 51000,'COM-4 cambió respecto al diagnóstico.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.ASIENTO_CONTABLE a WITH(UPDLOCK,HOLDLOCK) JOIN dbo.ESTADO e ON e.id_estado=a.id_estado
  WHERE a.version_fila=@version_reversion AND a.id_asiento=8 AND a.id_empresa=1 AND a.numero_asiento='COM-5' AND a.tipo_origen='Reversion'
   AND a.origen_id=7 AND a.id_asiento_revertido=7 AND a.total_debe=113000 AND a.total_haber=113000
   AND a.fecha_asiento='2026-12-04' AND a.id_diario=1 AND e.nombre_estado='Contabilizado'
   AND (a.moneda_documento IS NULL OR a.moneda_documento='CRC') AND (a.tipo_cambio_historico IS NULL OR a.tipo_cambio_historico=1))
  THROW 51000,'COM-5 cambió respecto al diagnóstico.',1;
 IF (SELECT COUNT(*) FROM dbo.DETALLE_ASIENTO WHERE id_asiento=7)<>3 OR (SELECT COUNT(*) FROM dbo.DETALLE_ASIENTO WHERE id_asiento=8)<>3
  THROW 51000,'Las líneas históricas cambiaron.',1;
 IF EXISTS(SELECT id_cuenta_contable,id_distribucion_analitica,debe,haber FROM dbo.DETALLE_ASIENTO WHERE id_asiento=7
  EXCEPT SELECT cuenta,distribucion,debe,haber FROM(VALUES(2,1004,CONVERT(DECIMAL(18,2),100000),CONVERT(DECIMAL(18,2),0)),(1009,1004,13000,0),(1010,1004,0,113000))v(cuenta,distribucion,debe,haber))
  THROW 51000,'Las líneas originales no coinciden con el diagnóstico.',1;
 IF EXISTS(SELECT id_cuenta_contable,id_distribucion_analitica,haber,debe FROM dbo.DETALLE_ASIENTO WHERE id_asiento=8
  EXCEPT SELECT id_cuenta_contable,id_distribucion_analitica,debe,haber FROM dbo.DETALLE_ASIENTO WHERE id_asiento=7)
  THROW 51000,'COM-5 no invierte exactamente COM-4.',1;
 IF EXISTS(SELECT 1 FROM dbo.ASIENTO_CONTABLE WHERE id_asiento_revertido=8 OR id_asiento_anterior IN(7,8))
  THROW 51506,'Existe una corrección posterior que requiere conciliación manual.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.CUENTA_POR_PAGAR cp WITH(UPDLOCK,HOLDLOCK) JOIN dbo.ORDEN_COMPRA o ON o.id_orden_compra=cp.id_orden_compra
  JOIN dbo.ESTADO e ON e.id_estado=o.id_estado WHERE cp.id_cuenta_pagar=4 AND cp.id_orden_compra=14 AND o.id_empresa=1
   AND o.numero_orden='OC-0000000014' AND o.total=113000 AND cp.monto_original=113000 AND cp.saldo_pendiente=113000 AND e.nombre_estado='Facturada')
  THROW 51000,'La obligación o la compra cambiaron.',1;
 EXEC dbo.ValidarConciliacionAsiento 1,'Compra',14,@lineas,@snapshot OUTPUT;
 -- Mantener asientos contabilizados y obligación; restituir solo el reconocimiento contable.
 UPDATE dbo.ASIENTO_CONTABLE SET moneda_documento='CRC',tipo_cambio_historico=1,fecha_modificacion=SYSDATETIME() WHERE id_asiento=8 AND id_empresa=1;
 UPDATE dbo.ASIENTO_CONTABLE SET es_vigente=0,fecha_modificacion=SYSDATETIME() WHERE id_asiento=7 AND id_empresa=1;
 EXEC dbo.GuardarAsientoContable @empresa=1,@actor=@actor,@diario=1,@fecha=@fecha,@referencia='OC-0000000014',
  @descripcion='Ajuste compensatorio excepcional de COM-5; líneas aprobadas',@lineas=@lineas,@origen='Compra',@origen_id=14,
  @conciliacion_base=@snapshot,@id_resultado=@resultado OUTPUT,@devolver=0;
 UPDATE dbo.ASIENTO_CONTABLE SET id_asiento_anterior=8,moneda_documento='CRC',tipo_cambio_historico=1,
  id_estado=(SELECT id_estado FROM dbo.ESTADO WHERE nombre_estado='Contabilizado'),fecha_modificacion=SYSDATETIME()
 WHERE id_asiento=@resultado AND id_empresa=1;
 INSERT dbo.OPERACION_ASIENTO_CONTABLE(clave,id_empresa,id_usuario,id_asiento,accion,huella,id_resultado)
 VALUES(@clave,1,@actor,8,'reparar',@huella,@resultado);
 INSERT dbo.BITACORA(id_empresa,id_usuario,tabla_afectada,registro_id,accion,valor_anterior,valor_nuevo)
 VALUES(1,@actor,'ASIENTO_CONTABLE','8','REPARAR_COM4_COM5','Moneda histórica ausente; reconocimiento neutralizado',CONCAT('CRC; tipo cambio 1; ajuste ',@resultado,'; propuesta ',@lineas));
 COMMIT;SELECT @resultado AsientoCompensatorio,'Reparación aplicada sin modificar documentos comerciales' Resultado;
END TRY
BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
