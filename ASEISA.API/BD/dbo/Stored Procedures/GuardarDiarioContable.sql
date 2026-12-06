CREATE PROCEDURE dbo.GuardarDiarioContable @empresa INT,@actor INT,@id INT=NULL,@tipo VARCHAR(20),@nombre NVARCHAR(150),@prefijo VARCHAR(15),@efectivo INT,@ganancia INT,@perdida INT,@version BINARY(8)=NULL,@activo BIT=1 AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.ValidarActorContable @empresa,@actor;
 IF NULLIF(TRIM(@nombre),'') IS NULL OR NULLIF(TRIM(@prefijo),'') IS NULL OR @prefijo LIKE '%[^A-Za-z0-9-]%' OR @tipo NOT IN('Compras','Ventas','Bancos','General') OR @tipo IS NULL OR @activo IS NULL THROW 51502,'Complete los datos del diario.',1;
 IF @activo=0 EXEC dbo.ValidarActorContable @empresa,@actor,1;
 BEGIN TRY BEGIN TRAN;
 DECLARE @antes NVARCHAR(MAX);
 IF @id IS NOT NULL BEGIN
 SELECT @antes=(SELECT * FROM dbo.DIARIO_CONTABLE WITH(UPDLOCK,HOLDLOCK) WHERE id_empresa=@empresa AND id_diario=@id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 IF @antes IS NULL THROW 51504,'El diario no existe.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.DIARIO_CONTABLE WHERE id_diario=@id AND id_empresa=@empresa AND version_fila=@version)THROW 51503,'El diario cambió. Vuelva a consultarlo.',1;
 IF EXISTS(SELECT 1 FROM dbo.DIARIO_CONTABLE WHERE id_diario=@id AND activo<>@activo) EXEC dbo.ValidarActorContable @empresa,@actor,1;
 IF EXISTS(SELECT 1 FROM dbo.ASIENTO_CONTABLE WHERE id_diario=@id AND id_empresa=@empresa) AND EXISTS(SELECT 1 FROM dbo.DIARIO_CONTABLE WHERE id_diario=@id AND (prefijo<>@prefijo OR tipo<>@tipo)) THROW 51507,'No cambie el tipo o prefijo de un diario utilizado.',1;
 END;
 IF EXISTS(SELECT 1 FROM (VALUES(@efectivo),(@ganancia),(@perdida)) v(id) WHERE NOT EXISTS(SELECT 1 FROM dbo.CUENTA_CONTABLE c WITH(HOLDLOCK) JOIN dbo.ESTADO e ON e.id_estado=c.id_estado WHERE c.id_cuenta_contable=v.id AND c.id_empresa=@empresa AND c.permite_movimientos=1 AND e.nombre_estado='Activo'))THROW 51502,'Seleccione cuentas activas de su empresa que permitan movimientos.',1;
 IF EXISTS(SELECT 1 FROM dbo.DIARIO_CONTABLE WITH(UPDLOCK,HOLDLOCK) WHERE id_empresa=@empresa AND (nombre=TRIM(@nombre) OR prefijo=TRIM(@prefijo)) AND (@id IS NULL OR id_diario<>@id))THROW 51506,'El nombre o prefijo del diario ya existe.',1;
 IF @id IS NULL BEGIN INSERT dbo.DIARIO_CONTABLE(id_empresa,tipo,nombre,prefijo,id_cuenta_efectivo,id_cuenta_ganancia,id_cuenta_perdida,activo)VALUES(@empresa,@tipo,TRIM(@nombre),TRIM(@prefijo),@efectivo,@ganancia,@perdida,@activo);SET @id=CONVERT(INT,SCOPE_IDENTITY());END
 ELSE UPDATE dbo.DIARIO_CONTABLE SET tipo=@tipo,nombre=TRIM(@nombre),prefijo=TRIM(@prefijo),id_cuenta_efectivo=@efectivo,id_cuenta_ganancia=@ganancia,id_cuenta_perdida=@perdida,activo=@activo WHERE id_empresa=@empresa AND id_diario=@id;
 DECLARE @nuevo NVARCHAR(MAX)=(SELECT * FROM dbo.DIARIO_CONTABLE WHERE id_diario=@id AND id_empresa=@empresa FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 INSERT dbo.BITACORA(id_empresa,id_usuario,tabla_afectada,registro_id,accion,valor_anterior,valor_nuevo)VALUES(@empresa,@actor,'DIARIO_CONTABLE',CONVERT(VARCHAR(100),@id),'GUARDAR',@antes,@nuevo);
 COMMIT;SELECT @id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH
END;