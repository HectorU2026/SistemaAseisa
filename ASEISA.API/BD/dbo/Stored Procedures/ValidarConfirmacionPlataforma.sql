CREATE PROCEDURE dbo.ValidarConfirmacionPlataforma @actor INT,@sesion BINARY(32),@hash BINARY(32),@valida BIT AS
BEGIN
    SET NOCOUNT ON;SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        EXEC dbo.ProtegerSuperadministradores;
        IF dbo.EsSuperadministradorActivo(@actor)=0 THROW 51025,'Operacion no autorizada.',1;
        UPDATE C SET verificada=@valida FROM dbo.CONFIRMACION_PLATAFORMA C JOIN dbo.USUARIO U ON U.id_usuario=C.id_actor
        WHERE C.hash_confirmacion=@hash AND C.id_actor=@actor AND C.hash_sesion=@sesion AND C.version_credencial=U.version_credencial
            AND C.intentada IS NOT NULL AND C.verificada=0 AND C.consumida IS NULL AND C.vence>SYSUTCDATETIME();
        IF @@ROWCOUNT<>1 THROW 51421,'Confirmacion no disponible.',1;
        INSERT dbo.BITACORA(id_usuario,id_empresa,tabla_afectada,registro_id,accion)
            VALUES(@actor,NULL,'USUARIO',CONVERT(VARCHAR(100),@actor),CASE WHEN @valida=1 THEN 'CONFIRMAR_IDENTIDAD' ELSE 'CONFIRMACION_IDENTIDAD_FALLIDA' END);
        COMMIT;
    END TRY
    BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;