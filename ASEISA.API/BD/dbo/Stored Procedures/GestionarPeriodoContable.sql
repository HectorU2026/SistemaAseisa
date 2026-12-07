CREATE PROCEDURE dbo.GestionarPeriodoContable @empresa INT,@actor INT,@anio INT=NULL,@id INT=NULL,@cerrar BIT=NULL,@version BINARY(8)=NULL AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.ValidarActorContable @empresa,@actor,1;
 BEGIN TRY BEGIN TRAN;
 DECLARE @lock INT,@recurso NVARCHAR(255)=CONCAT('CONTABILIDAD-',@empresa),@abierto INT=(SELECT id_estado FROM dbo.ESTADO WHERE nombre_estado='Abierto'),@cerrado INT=(SELECT id_estado FROM dbo.ESTADO WHERE nombre_estado='Cerrado');
 EXEC @lock=sys.sp_getapplock @Resource=@recurso,@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=8000;
 IF @lock<0 THROW 51509,'No fue posible bloquear el período.',1;
 IF @abierto IS NULL OR @cerrado IS NULL THROW 51508,'Configure los estados de períodos.',1;
 IF @id IS NULL BEGIN
 IF @anio IS NULL OR @anio NOT BETWEEN 1900 AND 9998 THROW 51502,'Seleccione un año válido.',1;
 DECLARE @mes INT=1;
 WHILE @mes<=12 BEGIN
 IF NOT EXISTS(SELECT 1 FROM dbo.PERIODO_CONTABLE WHERE id_empresa=@empresa AND anio=@anio AND mes=@mes) BEGIN
 IF EXISTS(SELECT 1 FROM dbo.PERIODO_CONTABLE WHERE id_empresa=@empresa AND fecha_inicio<=EOMONTH(DATEFROMPARTS(@anio,@mes,1)) AND fecha_fin>=DATEFROMPARTS(@anio,@mes,1))THROW 51507,'Hay períodos que se solapan con el año solicitado.',1;
 INSERT dbo.PERIODO_CONTABLE(id_empresa,anio,mes,fecha_inicio,fecha_fin,id_estado)VALUES(@empresa,@anio,@mes,DATEFROMPARTS(@anio,@mes,1),EOMONTH(DATEFROMPARTS(@anio,@mes,1)),@abierto);
 END;SET @mes+=1;END;
 INSERT dbo.BITACORA(id_empresa,id_usuario,tabla_afectada,registro_id,accion)VALUES(@empresa,@actor,'PERIODO_CONTABLE',CONVERT(VARCHAR(100),@anio),'GENERAR_ANIO');
 END ELSE BEGIN
 DECLARE @inicio DATE,@fin DATE,@estado INT;
 SELECT @inicio=fecha_inicio,@fin=fecha_fin,@estado=id_estado FROM dbo.PERIODO_CONTABLE WITH(UPDLOCK,HOLDLOCK) WHERE id_empresa=@empresa AND id_periodo=@id;
 IF @inicio IS NULL THROW 51504,'El período no existe.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.PERIODO_CONTABLE WHERE id_empresa=@empresa AND id_periodo=@id AND version_fila=@version) THROW 51503,'El período cambió. Vuelva a consultarlo.',1;
 IF @cerrar IS NULL OR (@cerrar=1 AND @estado<>@abierto) OR (@cerrar=0 AND @estado<>@cerrado) THROW 51507,'La transición de período no está permitida.',1;
 IF @cerrar=1 AND EXISTS(SELECT 1 FROM dbo.ASIENTO_CONTABLE a JOIN dbo.ESTADO e ON e.id_estado=a.id_estado WHERE a.id_empresa=@empresa AND a.fecha_asiento BETWEEN @inicio AND @fin AND e.nombre_estado='Borrador')THROW 51505,'Resuelva los asientos en borrador antes de cerrar el período.',1;
 UPDATE dbo.PERIODO_CONTABLE SET id_estado=CASE WHEN @cerrar=1 THEN @cerrado ELSE @abierto END,fecha_cierre=CASE WHEN @cerrar=1 THEN SYSDATETIME() END,id_usuario_cierre=CASE WHEN @cerrar=1 THEN @actor END WHERE id_empresa=@empresa AND id_periodo=@id;
 INSERT dbo.BITACORA(id_empresa,id_usuario,tabla_afectada,registro_id,accion,valor_anterior,valor_nuevo)VALUES(@empresa,@actor,'PERIODO_CONTABLE',CONVERT(VARCHAR(100),@id),CASE WHEN @cerrar=1 THEN 'CERRAR' ELSE 'REABRIR' END,CONVERT(VARCHAR(20),@estado),CASE WHEN @cerrar=1 THEN 'Cerrado' ELSE 'Abierto' END);
 END;COMMIT;SELECT COALESCE(@id,@anio);
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH
END;