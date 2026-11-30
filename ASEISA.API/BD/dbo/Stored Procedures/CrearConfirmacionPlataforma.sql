CREATE PROCEDURE dbo.CrearConfirmacionPlataforma @actor INT,@sesion BINARY(32),@hash BINARY(32),@datos NVARCHAR(MAX) AS
BEGIN
    SET NOCOUNT ON;SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        EXEC dbo.ProtegerSuperadministradores;
        IF dbo.EsSuperadministradorActivo(@actor)=0 THROW 51025,'Operacion no autorizada.',1;
        IF ISJSON(@datos)<>1 OR @sesion IS NULL OR @hash IS NULL THROW 51424,'Solicitud invalida.',1;
        DECLARE @op VARCHAR(12)=JSON_VALUE(@datos,'$.Operacion'),@objetivo INT=TRY_CONVERT(INT,JSON_VALUE(@datos,'$.IdUsuario'));
        IF @op IS NULL OR @op NOT IN('Crear','Estado','Enlace','Correo') THROW 51424,'Operacion invalida.',1;
        IF @op='Crear' AND @objetivo IS NOT NULL THROW 51424,'Objetivo invalido.',1;
        IF @op<>'Crear' AND (@objetivo IS NULL OR @objetivo<=0 OR @objetivo=@actor OR dbo.EsCuentaSuperadministrador(@objetivo)=0)
            THROW 51423,'No se permite administrar esa cuenta.',1;
        IF (SELECT COUNT(*) FROM dbo.CONFIRMACION_PLATAFORMA WHERE id_actor=@actor AND creada>DATEADD(MINUTE,-1,SYSUTCDATETIME()))>=20
            OR (SELECT COUNT(*) FROM dbo.CONFIRMACION_PLATAFORMA WHERE id_actor=@actor AND intentada>DATEADD(MINUTE,-15,SYSUTCDATETIME()) AND verificada=0)>=5
            THROW 51420,'Limite temporal de confirmaciones.',1;
        INSERT dbo.CONFIRMACION_PLATAFORMA(hash_confirmacion,id_actor,version_credencial,hash_sesion,hash_datos,operacion,id_objetivo,vence)
            SELECT @hash,@actor,version_credencial,@sesion,HASHBYTES('SHA2_256',@datos),@op,@objetivo,DATEADD(MINUTE,2,SYSUTCDATETIME()) FROM dbo.USUARIO WHERE id_usuario=@actor;
        COMMIT;
    END TRY
    BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;