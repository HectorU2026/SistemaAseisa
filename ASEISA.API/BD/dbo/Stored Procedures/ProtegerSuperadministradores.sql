CREATE PROCEDURE dbo.ProtegerSuperadministradores AS
BEGIN
    SET NOCOUNT ON;
    IF @@TRANCOUNT=0 THROW 51300,'Transaccion requerida.',1;
    DECLARE @resultado INT;
    EXEC @resultado=sys.sp_getapplock @Resource=N'ASEISA:Superadministradores',@LockMode=N'Exclusive',@LockOwner=N'Transaction',@LockTimeout=8000;
    IF @resultado<0 THROW 51301,'Operacion temporalmente no disponible.',1;
END;