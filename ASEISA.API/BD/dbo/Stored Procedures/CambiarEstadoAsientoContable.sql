CREATE PROCEDURE dbo.CambiarEstadoAsientoContable
 @empresa INT,@actor INT,@id INT,@accion VARCHAR(20),@version BINARY(8),@fecha_reversion DATE=NULL,
 @clave_operacion UNIQUEIDENTIFIER=NULL,@lineas_correccion NVARCHAR(MAX)=NULL,@diario_correccion INT=NULL,
 @referencia_correccion NVARCHAR(150)=NULL,@contacto_correccion NVARCHAR(200)=NULL,@descripcion_correccion VARCHAR(500)=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 EXEC dbo.ValidarActorContable @empresa,@actor;
 IF @accion NOT IN('contabilizar','cancelar','revertir','corregir') OR @accion IS NULL
  THROW 51502,'La acción no está permitida.',1;
 IF @clave_operacion IS NULL OR @clave_operacion='00000000-0000-0000-0000-000000000000'
  THROW 51502,'Indique una clave de operación válida.',1;
 IF @accion IN('revertir','corregir') EXEC dbo.ValidarActorContable @empresa,@actor,1;
 DECLARE @peticion NVARCHAR(MAX)=(SELECT @empresa empresa,@actor actor,@id id,@accion accion,
 CONVERT(VARCHAR(16),@version,2) version,@fecha_reversion fecha,@lineas_correccion lineas,@diario_correccion diario,
 @referencia_correccion referencia,@contacto_correccion contacto,@descripcion_correccion descripcion FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES);
 DECLARE @huella VARBINARY(32)=HASHBYTES('SHA2_256',@peticion);
 BEGIN TRY
 BEGIN TRANSACTION;
 DECLARE @lock INT,@recurso NVARCHAR(255)=CONCAT('ACCION-ASIENTO-',CONVERT(VARCHAR(36),@clave_operacion)),@resultado INT;
 EXEC @lock=sys.sp_getapplock @Resource=@recurso,@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=8000;
 IF @lock<0 THROW 51509,'No fue posible bloquear la operación.',1;
 IF EXISTS(SELECT 1 FROM dbo.OPERACION_ASIENTO_CONTABLE WHERE clave=@clave_operacion)
 BEGIN
  SELECT @resultado=id_resultado FROM dbo.OPERACION_ASIENTO_CONTABLE
   WHERE clave=@clave_operacion AND id_empresa=@empresa AND id_usuario=@actor AND id_asiento=@id AND huella=@huella;
  IF @resultado IS NULL THROW 51506,'La clave corresponde a otra operación.',1;
  COMMIT;SELECT @resultado;RETURN;
 END;
 DECLARE @fecha DATE,@estado VARCHAR(100),@diario INT,@tipo VARCHAR(50),@operacion INT,@vigente BIT,
  @id_reversion INT,@lineas NVARCHAR(MAX),@texto VARCHAR(500),@referencia NVARCHAR(150),@contacto NVARCHAR(200),
  @descripcion VARCHAR(500),@total_original_debe DECIMAL(18,2),@total_original_haber DECIMAL(18,2),@snapshot NVARCHAR(MAX),@moneda VARCHAR(10),@cambio DECIMAL(18,6),@nuevo INT,@anterior INT;
 SELECT @fecha=fecha_asiento FROM dbo.ASIENTO_CONTABLE WHERE id_empresa=@empresa AND id_asiento=@id;
 IF @fecha IS NULL THROW 51504,'El asiento no existe.',1;
 DECLARE @fecha_operacion DATE=CASE WHEN @accion IN('revertir','corregir') THEN @fecha_reversion ELSE @fecha END;
 EXEC dbo.ValidarPeriodoContable @empresa,@fecha_operacion;
 SELECT @estado=e.nombre_estado,@diario=a.id_diario,@referencia=a.referencia,@contacto=a.contacto,
  @total_original_debe=a.total_debe,@total_original_haber=a.total_haber,@descripcion=a.descripcion,@tipo=a.tipo_origen,@operacion=a.origen_id,@snapshot=a.conciliacion_origen,
  @moneda=a.moneda_documento,@cambio=a.tipo_cambio_historico,@vigente=a.es_vigente,@anterior=a.id_asiento_anterior
 FROM dbo.ASIENTO_CONTABLE a WITH(UPDLOCK,HOLDLOCK)
 JOIN dbo.ESTADO e ON e.id_estado=a.id_estado
 WHERE a.id_empresa=@empresa AND a.id_asiento=@id AND a.version_fila=@version;
 IF @estado IS NULL THROW 51503,'El asiento cambió. Vuelva a consultarlo.',1;
 IF @tipo IS NULL OR @vigente<>1 OR @tipo IN('Factura','Reversion') OR EXISTS(SELECT 1 FROM dbo.ASIENTO_CONTABLE WHERE id_asiento_revertido=@id)
  THROW 51507,'El asiento está sustituido, revertido o requiere su flujo específico.',1;
 SET @lineas=(SELECT id_cuenta_contable cuenta,id_distribucion_analitica distribucion,descripcion,debe,haber FROM dbo.DETALLE_ASIENTO WHERE id_asiento=@id ORDER BY id_linea FOR JSON PATH);
 IF @accion<>'cancelar' AND
  ((SELECT SUM(debe) FROM dbo.DETALLE_ASIENTO WHERE id_asiento=@id)<>@total_original_debe
   OR (SELECT SUM(haber) FROM dbo.DETALLE_ASIENTO WHERE id_asiento=@id)<>@total_original_haber
   OR @total_original_debe<=0 OR @total_original_debe<>@total_original_haber)
  THROW 51502,'Revise la concordancia entre encabezado y líneas del asiento.',1;
 IF @accion IN('revertir','corregir')
 BEGIN
  IF @estado NOT IN('Contabilizado','Activo','Emitida') OR @diario IS NULL THROW 51507,'Sólo se corrigen asientos contabilizados con diario.',1;
  IF @accion='revertir' AND @tipo IN('Compra','CobroVenta') THROW 51507,'El origen comercial requiere corrección con reemplazo.',1;
  IF @accion='corregir' AND (@tipo NOT IN('Compra','CobroVenta') OR @tipo IS NULL) THROW 51507,'La corrección requiere un origen comercial.',1;
  IF NULLIF(TRIM(@moneda),'') IS NULL OR @cambio IS NULL OR @cambio<=0 THROW 51507,'Revise los datos históricos de moneda antes de corregir.',1;
  IF @accion='corregir'
  BEGIN
   EXEC dbo.ValidarConciliacionAsiento @empresa,@tipo,@operacion,@lineas_correccion,@snapshot OUTPUT;
   IF @diario_correccion IS NULL THROW 51502,'Seleccione el diario de la corrección.',1;
  END;
  DECLARE @inversas NVARCHAR(MAX)=(SELECT id_cuenta_contable cuenta,id_distribucion_analitica distribucion,descripcion,haber debe,debe haber FROM dbo.DETALLE_ASIENTO WHERE id_asiento=@id ORDER BY id_linea FOR JSON PATH);
  SET @texto=CONCAT('Reversión del asiento ',@id);
  EXEC dbo.GuardarAsientoContable @empresa=@empresa,@actor=@actor,@diario=@diario,@fecha=@fecha_operacion,
   @referencia=@referencia,@contacto=@contacto,@descripcion=@texto,@lineas=@inversas,@origen='Reversion',@origen_id=@id,@id_resultado=@id_reversion OUTPUT,@devolver=0;
  SET @nuevo=(SELECT id_estado FROM dbo.ESTADO WHERE nombre_estado='Contabilizado');
  IF @nuevo IS NULL THROW 51508,'Configure el estado Contabilizado.',1;
  UPDATE dbo.ASIENTO_CONTABLE SET id_asiento_revertido=@id,id_estado=@nuevo,moneda_documento=@moneda,tipo_cambio_historico=@cambio,
   fecha_modificacion=SYSDATETIME() WHERE id_asiento=@id_reversion AND id_empresa=@empresa;
  UPDATE dbo.ASIENTO_CONTABLE SET es_vigente=0,fecha_modificacion=SYSDATETIME() WHERE id_asiento=@id AND id_empresa=@empresa;
  INSERT dbo.BITACORA(id_empresa,id_usuario,tabla_afectada,registro_id,accion,valor_nuevo)
  VALUES(@empresa,@actor,'ASIENTO_CONTABLE',CONVERT(VARCHAR(100),@id_reversion),'CONTABILIZAR_REVERSION',CONCAT('Origen ',@id,'; moneda ',@moneda,'; tipo de cambio ',@cambio));
  SET @resultado=@id_reversion;
  IF @accion='corregir'
  BEGIN
   EXEC dbo.GuardarAsientoContable @empresa=@empresa,@actor=@actor,@diario=@diario_correccion,@fecha=@fecha_operacion,
    @referencia=@referencia_correccion,@contacto=@contacto_correccion,@descripcion=@descripcion_correccion,
    @lineas=@lineas_correccion,@origen=@tipo,@origen_id=@operacion,@conciliacion_base=@snapshot,@id_resultado=@resultado OUTPUT,@devolver=0;
   UPDATE dbo.ASIENTO_CONTABLE SET id_estado=@nuevo,id_asiento_anterior=@id,moneda_documento=@moneda,tipo_cambio_historico=@cambio,
    fecha_modificacion=SYSDATETIME() WHERE id_asiento=@resultado AND id_empresa=@empresa;
   INSERT dbo.BITACORA(id_empresa,id_usuario,tabla_afectada,registro_id,accion,valor_nuevo)
   VALUES(@empresa,@actor,'ASIENTO_CONTABLE',CONVERT(VARCHAR(100),@resultado),'CONTABILIZAR_CORRECCION',CONCAT('Sustituye ',@id,'; reversión ',@id_reversion));
  END;
 END
 ELSE
 BEGIN
  IF @estado<>'Borrador' THROW 51507,'Sólo se modifican borradores vigentes.',1;
  IF @accion='contabilizar'
  BEGIN
   -- Reutilizar el guardado valida origen, cuentas, distribución, importes y versión antes de contabilizar.
   EXEC dbo.GuardarAsientoContable @empresa=@empresa,@actor=@actor,@id=@id,@diario=@diario,@fecha=@fecha,
    @referencia=@referencia,@contacto=@contacto,@descripcion=@descripcion,@lineas=@lineas,@version=@version,@devolver=0,@solo_validar=1,@conciliacion_base=@snapshot OUTPUT;
   SET @nuevo=(SELECT id_estado FROM dbo.ESTADO WHERE nombre_estado='Contabilizado');
   IF @nuevo IS NULL THROW 51508,'Configure el estado Contabilizado.',1;
   UPDATE dbo.ASIENTO_CONTABLE SET id_estado=@nuevo,conciliacion_origen=@snapshot,fecha_modificacion=SYSDATETIME() WHERE id_asiento=@id AND id_empresa=@empresa;
   SET @resultado=@id;
  END
  ELSE
  BEGIN
   SET @nuevo=(SELECT id_estado FROM dbo.ESTADO WHERE nombre_estado='Cancelado');
   IF @nuevo IS NULL THROW 51508,'Configure el estado Cancelado.',1;
   -- Toda obligación comercial vigente conserva un borrador sustituto en la misma transacción.
   IF @tipo IN('Compra','CobroVenta') EXEC dbo.ValidarConciliacionAsiento @empresa,@tipo,@operacion,@lineas,@snapshot OUTPUT;
   UPDATE dbo.ASIENTO_CONTABLE SET id_estado=@nuevo,es_vigente=0,fecha_modificacion=SYSDATETIME() WHERE id_asiento=@id AND id_empresa=@empresa;
   SET @resultado=@id;
   IF @tipo IN('Compra','CobroVenta')
   BEGIN
    EXEC dbo.GuardarAsientoContable @empresa=@empresa,@actor=@actor,@diario=@diario,@fecha=@fecha,
     @referencia=@referencia,@contacto=@contacto,@descripcion='Reemplazo de borrador cancelado',@lineas=@lineas,
     @origen=@tipo,@origen_id=@operacion,@conciliacion_base=@snapshot,@id_resultado=@resultado OUTPUT,@devolver=0;
    UPDATE dbo.ASIENTO_CONTABLE SET id_asiento_anterior=@id,moneda_documento=@moneda,tipo_cambio_historico=@cambio WHERE id_asiento=@resultado AND id_empresa=@empresa;
   END;
  END;
 END;
 INSERT dbo.OPERACION_ASIENTO_CONTABLE(clave,id_empresa,id_usuario,id_asiento,accion,huella,id_resultado)
 VALUES(@clave_operacion,@empresa,@actor,@id,@accion,@huella,@resultado);
 INSERT dbo.BITACORA(id_empresa,id_usuario,tabla_afectada,registro_id,accion,valor_anterior,valor_nuevo)
 VALUES(@empresa,@actor,'ASIENTO_CONTABLE',CONVERT(VARCHAR(100),@id),UPPER(@accion),@estado,
  CONCAT('Resultado ',@resultado,'; reversión ',@id_reversion));
 COMMIT;SELECT @resultado;
 END TRY
 BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
