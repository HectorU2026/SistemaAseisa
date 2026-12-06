CREATE PROCEDURE dbo.GuardarImpuesto @empresa INT,@actor INT,@id INT=NULL,@nombre NVARCHAR(150),@porcentaje DECIMAL(8,4),@version BINARY(8)=NULL,@activo BIT=1 AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 EXEC dbo.ValidarActorContable @empresa,@actor;
 SET @nombre=TRIM(@nombre);
 IF NULLIF(@nombre,'') IS NULL OR @porcentaje IS NULL OR @porcentaje NOT BETWEEN 0 AND 100 OR @activo IS NULL THROW 51502,'Complete el nombre y un porcentaje entre 0 y 100.',1;
 IF @activo=0 EXEC dbo.ValidarActorContable @empresa,@actor,1;
 BEGIN TRY
 BEGIN TRAN;
 DECLARE @antes NVARCHAR(MAX);
 IF @id IS NOT NULL BEGIN
 SELECT @antes=(SELECT * FROM dbo.IMPUESTO WITH(UPDLOCK,HOLDLOCK) WHERE id_empresa=@empresa AND id_impuesto=@id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 IF @antes IS NULL THROW 51504,'El impuesto no existe.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.IMPUESTO WHERE id_empresa=@empresa AND id_impuesto=@id AND version_fila=@version) THROW 51503,'El impuesto cambió. Vuelva a consultarlo.',1;
 IF EXISTS(SELECT 1 FROM dbo.IMPUESTO WHERE id_impuesto=@id AND activo<>@activo) EXEC dbo.ValidarActorContable @empresa,@actor,1;
 END;
 IF EXISTS(SELECT 1 FROM dbo.IMPUESTO WITH(UPDLOCK,HOLDLOCK) WHERE id_empresa=@empresa AND nombre=@nombre AND (@id IS NULL OR id_impuesto<>@id)) THROW 51506,'Ya existe un impuesto con ese nombre.',1;
 IF @id IS NULL BEGIN INSERT dbo.IMPUESTO(id_empresa,nombre,porcentaje,activo) VALUES(@empresa,@nombre,@porcentaje,@activo);SET @id=CONVERT(INT,SCOPE_IDENTITY());END
 ELSE UPDATE dbo.IMPUESTO SET nombre=@nombre,porcentaje=@porcentaje,activo=@activo,fecha_modificacion=SYSDATETIME() WHERE id_empresa=@empresa AND id_impuesto=@id;
 DECLARE @nuevo NVARCHAR(MAX)=(SELECT * FROM dbo.IMPUESTO WHERE id_impuesto=@id AND id_empresa=@empresa FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 INSERT dbo.BITACORA(id_empresa,id_usuario,tabla_afectada,registro_id,accion,valor_anterior,valor_nuevo)VALUES(@empresa,@actor,'IMPUESTO',CONVERT(VARCHAR(100),@id),'GUARDAR',@antes,@nuevo);
 COMMIT;SELECT @id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH
END;