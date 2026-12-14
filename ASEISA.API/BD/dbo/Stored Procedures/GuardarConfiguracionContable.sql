CREATE PROCEDURE dbo.GuardarConfiguracionContable @empresa INT,@actor INT,@clave VARCHAR(50),@cuenta INT=NULL,@diario INT,@distribucion INT,@version BINARY(8)=NULL AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.ValidarActorContable @empresa,@actor,1;
 IF @clave IS NULL OR @clave NOT IN('CUENTA_CXP','CUENTA_IVA_COMPRAS','CUENTA_GASTO_COMPRAS','CUENTA_CXC','CUENTA_IVA_VENTAS','CUENTA_INGRESO_DEFECTO','CUENTA_EFECTIVO_COBRO','CIRCUITO_COBROS')THROW 51502,'Seleccione una clave contable válida.',1;
 BEGIN TRY BEGIN TRAN;
 IF @clave='CIRCUITO_COBROS' AND @cuenta IS NOT NULL THROW 51502,'El circuito de cobros no admite cuenta contable.',1;
 IF @clave<>'CIRCUITO_COBROS' AND (@cuenta IS NULL OR NOT EXISTS(SELECT 1 FROM dbo.CUENTA_CONTABLE c WITH(HOLDLOCK) JOIN dbo.ESTADO e ON e.id_estado=c.id_estado WHERE c.id_empresa=@empresa AND c.id_cuenta_contable=@cuenta AND e.nombre_estado='Activo' AND c.permite_movimientos=1))THROW 51502,'La cuenta debe estar activa y permitir movimientos.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.DIARIO_CONTABLE WITH(HOLDLOCK) WHERE id_empresa=@empresa AND id_diario=@diario AND activo=1)THROW 51508,'Seleccione un diario activo de su empresa.',1;
 IF @clave='CIRCUITO_COBROS' AND NOT EXISTS(SELECT 1 FROM dbo.DIARIO_CONTABLE WITH(HOLDLOCK) WHERE id_empresa=@empresa AND id_diario=@diario AND activo=1 AND tipo='Bancos') THROW 51521,'El circuito de cobros requiere un diario activo de Bancos.',1;
 IF @clave='CUENTA_CXC' AND NOT EXISTS(SELECT 1 FROM dbo.DIARIO_CONTABLE WITH(HOLDLOCK) WHERE id_empresa=@empresa AND id_diario=@diario AND activo=1 AND tipo='Ventas') THROW 51529,'El reconocimiento de nuevas ventas requiere un diario activo de Ventas.',1;
 IF @clave='CUENTA_CXP' AND NOT EXISTS(SELECT 1 FROM dbo.DIARIO_CONTABLE WITH(HOLDLOCK) WHERE id_empresa=@empresa AND id_diario=@diario AND activo=1 AND tipo='Compras') THROW 51526,'El reconocimiento de compras requiere un diario activo de Compras.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.DISTRIBUCION_ANALITICA d WITH(HOLDLOCK) JOIN dbo.ESTADO e ON e.id_estado=d.id_estado WHERE d.id_empresa=@empresa AND d.id_distribucion_analitica=@distribucion AND e.nombre_estado='Activo')THROW 51508,'Seleccione una distribución activa de su empresa.',1;
 DECLARE @id INT,@antes NVARCHAR(MAX);
 SELECT @id=id_configuracion FROM dbo.CONFIGURACION_CONTABLE WITH(UPDLOCK,HOLDLOCK) WHERE id_empresa=@empresa AND clave=@clave;
 IF @id IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.CONFIGURACION_CONTABLE WHERE id_configuracion=@id AND version_fila=@version) THROW 51503,'La configuración cambió. Vuelva a consultarla.',1;
 SELECT @antes=(SELECT * FROM dbo.CONFIGURACION_CONTABLE WHERE id_configuracion=@id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 IF @id IS NULL BEGIN INSERT dbo.CONFIGURACION_CONTABLE(id_empresa,clave,id_cuenta_contable,id_diario,id_distribucion_analitica)VALUES(@empresa,@clave,@cuenta,@diario,@distribucion);SET @id=CONVERT(INT,SCOPE_IDENTITY());END
 ELSE UPDATE dbo.CONFIGURACION_CONTABLE SET id_cuenta_contable=@cuenta,id_diario=@diario,id_distribucion_analitica=@distribucion WHERE id_configuracion=@id AND id_empresa=@empresa;
 DECLARE @nuevo NVARCHAR(MAX)=(SELECT * FROM dbo.CONFIGURACION_CONTABLE WHERE id_configuracion=@id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 INSERT dbo.BITACORA(id_empresa,id_usuario,tabla_afectada,registro_id,accion,valor_anterior,valor_nuevo)VALUES(@empresa,@actor,'CONFIGURACION_CONTABLE',CONVERT(VARCHAR(100),@id),'GUARDAR',@antes,@nuevo);
 COMMIT;SELECT @id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH
END;
