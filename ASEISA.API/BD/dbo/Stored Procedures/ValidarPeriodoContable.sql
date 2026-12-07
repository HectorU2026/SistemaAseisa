CREATE PROCEDURE dbo.ValidarPeriodoContable @empresa INT,@fecha DATE AS
BEGIN
 SET NOCOUNT ON;
 IF @@TRANCOUNT=0 THROW 51500,'La validación de período requiere una transacción.',1;
 DECLARE @lock INT,@recurso NVARCHAR(255)=CONCAT('CONTABILIDAD-',@empresa);
 EXEC @lock=sys.sp_getapplock @Resource=@recurso,@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=8000;
 IF @lock<0 THROW 51509,'No fue posible bloquear el período. Consulte el resultado antes de repetir.',1;
 IF @fecha IS NULL OR (SELECT COUNT(*) FROM dbo.PERIODO_CONTABLE p WITH(UPDLOCK,HOLDLOCK) JOIN dbo.ESTADO e ON e.id_estado=p.id_estado WHERE p.id_empresa=@empresa AND @fecha BETWEEN p.fecha_inicio AND p.fecha_fin AND e.nombre_estado='Abierto')<>1
  THROW 51505,'No existe un período contable abierto para la fecha indicada.',1;
END;