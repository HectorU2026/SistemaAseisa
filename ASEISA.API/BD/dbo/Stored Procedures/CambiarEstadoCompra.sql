CREATE PROCEDURE dbo.CambiarEstadoCompra
 @id_empresa INT,@id_usuario INT,@id_compra INT,@id_estado INT,@version_esperada DATETIME2(7)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 EXEC dbo.ValidarActorCompra @empresa=@id_empresa,@actor=@id_usuario;
 IF @@TRANCOUNT<>0 THROW 51200,'Ejecute sin una transacción externa.',1;
 BEGIN TRY
  BEGIN TRANSACTION;
 DECLARE @bloqueo_recepcion INT;SELECT @bloqueo_recepcion=id_orden_compra FROM dbo.ORDEN_COMPRA WITH(UPDLOCK,HOLDLOCK) WHERE id_orden_compra=@id_compra AND id_empresa=@id_empresa;
 IF EXISTS(SELECT 1 FROM dbo.INGRESO_PRODUCTO WHERE id_orden_compra=@id_compra AND id_empresa=@id_empresa)
 THROW 51211,'La compra tiene recepciones vinculadas y no admite cambios desde Compras.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.USUARIO u JOIN dbo.ESTADO e ON e.id_estado=u.id_estado WHERE u.id_usuario=@id_usuario AND u.id_empresa=@id_empresa AND e.nombre_estado='Activo' AND u.estado_aprobacion='Aprobado')
   THROW 51201,'Identidad empresarial no válida.',1;
  DECLARE @origen NVARCHAR(100),@destino NVARCHAR(100),@version DATETIME2(7),@recibida BIT;
  SELECT @origen=e.nombre_estado,@version=COALESCE(o.fecha_modificacion,o.fecha_creacion,o.fecha_emision),@recibida=o.confirmacion_llegada
  FROM dbo.ORDEN_COMPRA o WITH(UPDLOCK,HOLDLOCK) JOIN dbo.ESTADO e ON e.id_estado=o.id_estado WHERE o.id_orden_compra=@id_compra AND o.id_empresa=@id_empresa;
  IF @origen IS NULL THROW 51209,'La compra no existe en esta empresa.',1;
  IF @version_esperada IS NULL OR @version<>@version_esperada THROW 51210,'La compra cambió. Vuelva a consultarla.',1;
  SELECT @destino=nombre_estado FROM dbo.ESTADO WITH(HOLDLOCK) WHERE id_estado=@id_estado;
  IF NOT((@origen COLLATE Latin1_General_CI_AI='Solicitud de cotizacion' AND @destino IN('Solicitud enviada','Orden de compra')) OR (@origen='Solicitud enviada' AND @destino='Orden de compra')) OR @destino IS NULL
   THROW 51210,'La transición de estado no está permitida.',1;
  IF @recibida=1 OR EXISTS(SELECT 1 FROM dbo.CUENTA_POR_PAGAR WITH(UPDLOCK,HOLDLOCK) WHERE id_orden_compra=@id_compra)
   THROW 51211,'La compra tiene operaciones asociadas y no puede cambiar de estado.',1;
  UPDATE dbo.ORDEN_COMPRA SET id_estado=@id_estado,fecha_modificacion=SYSDATETIME() WHERE id_orden_compra=@id_compra AND id_empresa=@id_empresa;
  INSERT dbo.BITACORA(id_usuario,id_empresa,tabla_afectada,registro_id,accion,valor_anterior,valor_nuevo)
  VALUES(@id_usuario,@id_empresa,'ORDEN_COMPRA',CONVERT(VARCHAR(100),@id_compra),'CAMBIAR_ESTADO',@origen,@destino);
  COMMIT; SELECT @id_compra;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK; THROW;
 END CATCH;
END;