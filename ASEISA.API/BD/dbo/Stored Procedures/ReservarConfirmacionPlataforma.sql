CREATE PROCEDURE dbo.ReservarConfirmacionPlataforma @actor INT,@sesion BINARY(32),@hash BINARY(32),@datos NVARCHAR(MAX) AS
BEGIN
    SET NOCOUNT ON;SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        EXEC dbo.ProtegerSuperadministradores;
        IF dbo.EsSuperadministradorActivo(@actor)=0 THROW 51025,'Operacion no autorizada.',1;
        IF (SELECT COUNT(*) FROM dbo.CONFIRMACION_PLATAFORMA WHERE id_actor=@actor AND intentada>DATEADD(MINUTE,-15,SYSUTCDATETIME()) AND verificada=0)>=5 THROW 51420,'Limite temporal de confirmaciones.',1;
        UPDATE C WITH(UPDLOCK,HOLDLOCK) SET intentada=SYSUTCDATETIME()
        FROM dbo.CONFIRMACION_PLATAFORMA C JOIN dbo.USUARIO U ON U.id_usuario=C.id_actor
        WHERE C.hash_confirmacion=@hash AND C.id_actor=@actor AND C.hash_sesion=@sesion AND C.hash_datos=HASHBYTES('SHA2_256',@datos)
          AND C.version_credencial=U.version_credencial AND C.vence>SYSUTCDATETIME() AND C.intentada IS NULL AND C.consumida IS NULL;
        IF @@ROWCOUNT<>1 THROW 51421,'Confirmacion no disponible.',1;
        COMMIT;
        SELECT contrasena_hash ContrasenaHash FROM dbo.USUARIO WHERE id_usuario=@actor;
    END TRY
    BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;