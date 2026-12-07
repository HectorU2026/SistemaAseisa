CREATE PROCEDURE dbo.GuardarAsientoContable @empresa INT,@actor INT,@id INT=NULL,@diario INT,@fecha DATE,@referencia NVARCHAR(150)=NULL,@contacto NVARCHAR(200)=NULL,@descripcion VARCHAR(500)=NULL,@lineas NVARCHAR(MAX),@version BINARY(8)=NULL,@origen VARCHAR(50)=NULL,@origen_id INT=NULL,@id_resultado INT=NULL OUTPUT,@devolver BIT=1,@generacion_compra BIT=0,@conciliacion_base NVARCHAR(MAX)=NULL OUTPUT,@solo_validar BIT=0 AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 IF @generacion_compra=1 BEGIN
 IF @@TRANCOUNT=0 OR @id IS NOT NULL OR @origen<>'Compra' OR @origen IS NULL OR @origen_id IS NULL
 THROW 51501,'La generación comercial requiere una compra verificada y una transacción activa.',1;
 EXEC dbo.ValidarActorCompra @empresa,@actor;
 IF dbo.CompraRecepcionCompleta(@empresa,@origen_id)<>1 OR NOT EXISTS(SELECT 1 FROM dbo.ORDEN_COMPRA o JOIN dbo.ESTADO e ON e.id_estado=o.id_estado JOIN dbo.CUENTA_POR_PAGAR cp ON cp.id_orden_compra=o.id_orden_compra WHERE o.id_orden_compra=@origen_id AND o.id_empresa=@empresa AND o.dias_credito>0 AND e.nombre_estado='Facturada') THROW 51501,'La compra no acredita su reconocimiento.',1;
 END ELSE EXEC dbo.ValidarActorContable @empresa,@actor;
 IF ISJSON(@lineas)<>1 OR @lineas IS NULL OR LEFT(LTRIM(@lineas),1)<>'[' THROW 51502,'Indique líneas contables válidas.',1;
 DECLARE @l TABLE(cuenta INT,distribucion INT,descripcion VARCHAR(500),debe DECIMAL(18,2),haber DECIMAL(18,2));
 IF (SELECT COUNT(*) FROM OPENJSON(@lineas)) NOT BETWEEN 2 AND 500 THROW 51502,'El asiento requiere entre dos y 500 líneas.',1;
 IF EXISTS(SELECT 1 FROM OPENJSON(@lineas) j WHERE j.type<>5 OR TRY_CONVERT(DECIMAL(28,8),JSON_VALUE(j.value,'$.debe'))<>TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(j.value,'$.debe')) OR TRY_CONVERT(DECIMAL(28,8),JSON_VALUE(j.value,'$.haber'))<>TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(j.value,'$.haber')))THROW 51502,'Los importes admiten dos decimales.',1;
 INSERT @l SELECT cuenta,distribucion,descripcion,debe,haber FROM OPENJSON(@lineas) WITH(cuenta INT,distribucion INT,descripcion VARCHAR(500),debe DECIMAL(18,2),haber DECIMAL(18,2));
 IF EXISTS(SELECT 1 FROM @l WHERE cuenta IS NULL OR debe IS NULL OR haber IS NULL OR debe<0 OR haber<0 OR (debe=0 AND haber=0) OR (debe>0 AND haber>0))THROW 51502,'Cada línea debe contener un débito o un crédito positivo.',1;
 DECLARE @debe DECIMAL(18,2),@haber DECIMAL(18,2);
 SELECT @debe=TRY_CONVERT(DECIMAL(18,2),SUM(debe)),@haber=TRY_CONVERT(DECIMAL(18,2),SUM(haber)) FROM @l;
 IF @debe IS NULL OR @haber IS NULL OR @debe<>@haber OR @debe<=0 THROW 51502,'El asiento debe estar balanceado y tener movimientos válidos.',1;
 BEGIN TRY BEGIN TRAN;
 EXEC dbo.ValidarPeriodoContable @empresa,@fecha;
 DECLARE @snapshot NVARCHAR(MAX)=@conciliacion_base,@tipo VARCHAR(50)=@origen,@operacion INT=@origen_id;
 DECLARE @antes NVARCHAR(MAX),@fecha_original DATE,@borrador INT=(SELECT id_estado FROM dbo.ESTADO WHERE nombre_estado='Borrador');
 IF @borrador IS NULL THROW 51508,'Configure el estado Borrador.',1;
 IF @id IS NOT NULL BEGIN
 SELECT @fecha_original=fecha_asiento FROM dbo.ASIENTO_CONTABLE WITH(UPDLOCK,HOLDLOCK) WHERE id_empresa=@empresa AND id_asiento=@id;
 IF @fecha_original IS NULL THROW 51504,'El asiento no existe.',1;
 EXEC dbo.ValidarPeriodoContable @empresa,@fecha_original;
 IF NOT EXISTS(SELECT 1 FROM dbo.ASIENTO_CONTABLE WHERE id_empresa=@empresa AND id_asiento=@id AND version_fila=@version)THROW 51503,'El asiento cambió. Vuelva a consultarlo.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.ASIENTO_CONTABLE WHERE id_asiento=@id AND id_estado=@borrador AND es_vigente=1 AND tipo_origen<>'Reversion')THROW 51507,'Sólo se pueden editar asientos en borrador.',1;
 IF EXISTS(SELECT 1 FROM dbo.ASIENTO_CONTABLE WHERE id_asiento=@id AND tipo_origen='Factura')THROW 51507,'La edición de este asiento depende del flujo de Facturación. No se alterará su documento comercial.',1;
 SELECT @tipo=tipo_origen,@operacion=origen_id,@snapshot=conciliacion_origen FROM dbo.ASIENTO_CONTABLE WHERE id_asiento=@id AND id_empresa=@empresa;
 SELECT @antes=(SELECT a.*,JSON_QUERY((SELECT * FROM dbo.DETALLE_ASIENTO WHERE id_asiento=@id FOR JSON PATH)) lineas FROM dbo.ASIENTO_CONTABLE a WHERE a.id_asiento=@id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 END ELSE IF @origen IS NULL OR @origen NOT IN('Compra','CobroVenta','Reversion') OR @origen_id IS NULL THROW 51502,'La creación requiere una operación de origen verificada.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.DIARIO_CONTABLE WITH(UPDLOCK,HOLDLOCK) WHERE id_empresa=@empresa AND id_diario=@diario AND activo=1)THROW 51508,'Seleccione un diario activo de su empresa.',1;
 IF EXISTS(SELECT 1 FROM @l l WHERE NOT EXISTS(SELECT 1 FROM dbo.CUENTA_CONTABLE c WITH(HOLDLOCK) JOIN dbo.ESTADO e ON e.id_estado=c.id_estado WHERE c.id_empresa=@empresa AND c.id_cuenta_contable=l.cuenta AND c.permite_movimientos=1 AND e.nombre_estado='Activo'))THROW 51502,'Las cuentas deben estar activas y pertenecer a su empresa.',1;
 IF EXISTS(SELECT 1 FROM @l l WHERE l.distribucion IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.DISTRIBUCION_ANALITICA d WITH(HOLDLOCK) JOIN dbo.ESTADO e ON e.id_estado=d.id_estado WHERE d.id_empresa=@empresa AND d.id_distribucion_analitica=l.distribucion AND e.nombre_estado='Activo'))THROW 51502,'Seleccione distribuciones activas de su empresa.',1;
 EXEC dbo.ValidarConciliacionAsiento @empresa=@empresa,@tipo=@tipo,@origen=@operacion,@lineas=@lineas,@snapshot=@snapshot OUTPUT;
 IF @solo_validar=1 BEGIN
 IF @id IS NULL THROW 51502,'La validación requiere un asiento existente.',1;
 SET @conciliacion_base=@snapshot;COMMIT;RETURN;
 END;
 IF @id IS NULL BEGIN
 IF EXISTS(SELECT 1 FROM dbo.ASIENTO_CONTABLE WITH(UPDLOCK,HOLDLOCK) WHERE id_empresa=@empresa AND tipo_origen=@origen AND origen_id=@origen_id AND es_vigente=1)THROW 51506,'La operación ya tiene un asiento.',1;
 DECLARE @n BIGINT,@prefijo VARCHAR(15),@numero VARCHAR(50);
 UPDATE dbo.DIARIO_CONTABLE SET ultimo_numero=ultimo_numero+1 WHERE id_diario=@diario AND id_empresa=@empresa;
 SELECT @n=ultimo_numero,@prefijo=prefijo FROM dbo.DIARIO_CONTABLE WHERE id_diario=@diario AND id_empresa=@empresa;
 SET @numero=CONCAT(@prefijo,'-',@n);
 IF EXISTS(SELECT 1 FROM dbo.ASIENTO_CONTABLE WITH(UPDLOCK,HOLDLOCK) WHERE id_empresa=@empresa AND numero_asiento=@numero)THROW 51506,'El consecutivo coincide con un asiento histórico. Revise el prefijo del diario.',1;
 INSERT dbo.ASIENTO_CONTABLE(id_empresa,numero_asiento,fecha_asiento,descripcion,tipo_origen,total_debe,total_haber,id_estado,id_usuario,id_diario,referencia,contacto,origen_id)
 VALUES(@empresa,@numero,@fecha,@descripcion,@origen,@debe,@haber,@borrador,@actor,@diario,@referencia,@contacto,@origen_id);SET @id=CONVERT(INT,SCOPE_IDENTITY());
 END ELSE UPDATE dbo.ASIENTO_CONTABLE SET id_diario=@diario,fecha_asiento=@fecha,referencia=@referencia,contacto=@contacto,descripcion=@descripcion,total_debe=@debe,total_haber=@haber,fecha_modificacion=SYSDATETIME() WHERE id_empresa=@empresa AND id_asiento=@id;
 UPDATE dbo.ASIENTO_CONTABLE SET conciliacion_origen=@snapshot WHERE id_asiento=@id AND id_empresa=@empresa;
 DELETE dbo.DETALLE_ASIENTO WHERE id_asiento=@id;
 INSERT dbo.DETALLE_ASIENTO(id_asiento,id_cuenta_contable,id_distribucion_analitica,descripcion,debe,haber)SELECT @id,cuenta,distribucion,descripcion,debe,haber FROM @l;
 DECLARE @nuevo NVARCHAR(MAX)=(SELECT a.*,JSON_QUERY((SELECT * FROM dbo.DETALLE_ASIENTO WHERE id_asiento=@id FOR JSON PATH)) lineas FROM dbo.ASIENTO_CONTABLE a WHERE a.id_asiento=@id AND a.id_empresa=@empresa FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 INSERT dbo.BITACORA(id_empresa,id_usuario,tabla_afectada,registro_id,accion,valor_anterior,valor_nuevo)VALUES(@empresa,@actor,'ASIENTO_CONTABLE',CONVERT(VARCHAR(100),@id),CASE WHEN @antes IS NULL THEN 'GENERAR_BORRADOR' ELSE 'EDITAR' END,@antes,@nuevo);
 SET @id_resultado=@id;COMMIT;IF @devolver=1 SELECT @id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH
END;