CREATE PROCEDURE dbo.GestionarSuperadministrador @actor INT,@sesion BINARY(32),@confirmacion BINARY(32)=NULL,@datos NVARCHAR(MAX),
    @nombre_usuario VARCHAR(100)=NULL,@hash_inicial VARCHAR(500)=NULL,@hash_enlace BINARY(32)=NULL,@sobre VARCHAR(500)=NULL AS
BEGIN
    SET NOCOUNT ON;SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        EXEC dbo.ProtegerSuperadministradores;
        IF dbo.EsSuperadministradorActivo(@actor)=0 THROW 51025,'Operacion no autorizada.',1;
        IF ISJSON(@datos)<>1 THROW 51424,'Datos invalidos.',1;
        DECLARE @op VARCHAR(12)=JSON_VALUE(@datos,'$.Operacion'),@usuario INT=TRY_CONVERT(INT,JSON_VALUE(@datos,'$.IdUsuario')),
            @activo BIT=CASE JSON_VALUE(@datos,'$.Activo') WHEN 'true' THEN 1 WHEN 'false' THEN 0 END;
        IF @op IS NULL OR @op NOT IN('Crear','Datos','Estado','Enlace','Correo') THROW 51424,'Operacion invalida.',1;
        IF @op='Crear' AND @usuario IS NOT NULL THROW 51424,'Objetivo invalido.',1;
        IF @op<>'Crear' AND (@usuario IS NULL OR @usuario=@actor OR dbo.EsCuentaSuperadministrador(@usuario)=0) THROW 51423,'Cuenta no administrable.',1;
        IF @op<>'Datos'
        BEGIN
            UPDATE C WITH(UPDLOCK,HOLDLOCK) SET consumida=SYSUTCDATETIME()
            FROM dbo.CONFIRMACION_PLATAFORMA C JOIN dbo.USUARIO U ON U.id_usuario=C.id_actor
            WHERE C.hash_confirmacion=@confirmacion AND C.id_actor=@actor AND C.hash_sesion=@sesion
              AND C.hash_datos=HASHBYTES('SHA2_256',@datos) AND C.operacion=@op
              AND (C.id_objetivo=@usuario OR (C.id_objetivo IS NULL AND @usuario IS NULL))
              AND C.version_credencial=U.version_credencial AND C.verificada=1 AND C.consumida IS NULL AND C.vence>SYSUTCDATETIME();
            IF @@ROWCOUNT<>1 THROW 51421,'Confirmacion no disponible.',1;
        END;
        DECLARE @nombre VARCHAR(80)=JSON_VALUE(@datos,'$.Datos.Nombre'),@apellido VARCHAR(80)=JSON_VALUE(@datos,'$.Datos.PrimerApellido'),
            @segundo VARCHAR(80)=JSON_VALUE(@datos,'$.Datos.SegundoApellido'),@correo VARCHAR(150)=JSON_VALUE(@datos,'$.Datos.Correo'),
            @identificacion VARCHAR(9)=REPLACE(JSON_VALUE(@datos,'$.Datos.Identificacion'),'-',''),@telefono VARCHAR(9)=JSON_VALUE(@datos,'$.Datos.Telefono');
        IF @op IN('Crear','Datos','Correo')
        BEGIN
            IF NULLIF(LTRIM(RTRIM(@nombre)),'') IS NULL OR NULLIF(LTRIM(RTRIM(@apellido)),'') IS NULL OR @correo IS NULL OR @correo NOT LIKE '%_@_%._%'
               OR @identificacion IS NULL OR LEN(@identificacion)<>9 OR @identificacion LIKE '%[^0-9]%' OR LEFT(@identificacion,1) NOT LIKE '[1-9]'
                THROW 51424,'Datos personales invalidos.',1;
            IF EXISTS(SELECT 1 FROM dbo.PERFIL_SUPERADMINISTRADOR WITH(UPDLOCK,HOLDLOCK) WHERE identificacion=@identificacion AND (@usuario IS NULL OR id_usuario<>@usuario)) THROW 51422,'Identificacion duplicada.',1;
        END;
        DECLARE @estado_activo INT=(SELECT MIN(id_estado) FROM dbo.ESTADO WHERE LTRIM(RTRIM(nombre_estado))='Activo'),
            @estado_inactivo INT=(SELECT MIN(id_estado) FROM dbo.ESTADO WHERE LTRIM(RTRIM(nombre_estado))='Inactivo');
        IF @estado_activo IS NULL OR @estado_inactivo IS NULL THROW 51020,'Catalogo de estados incompleto.',1;
        IF @op='Crear'
        BEGIN
            IF NULLIF(LTRIM(RTRIM(@hash_inicial)),'') IS NULL OR NULLIF(@nombre_usuario,'') IS NULL THROW 51424,'Credencial inicial no disponible.',1;
            IF (SELECT COUNT(*) FROM dbo.ROL WHERE nombre='Superadministrador' AND id_estado=@estado_activo)<>1 THROW 51020,'Catalogo de plataforma ambiguo.',1;
            DECLARE @rol INT=(SELECT id_rol FROM dbo.ROL WHERE nombre='Superadministrador' AND id_estado=@estado_activo);
            INSERT dbo.USUARIO(id_empresa,es_plataforma,nombre,primer_apellido,segundo_apellido,correo,nombre_usuario,contrasena_hash,id_estado,estado_aprobacion)
                VALUES(NULL,1,@nombre,@apellido,@segundo,@correo,@nombre_usuario,@hash_inicial,@estado_activo,'Aprobado');
            SET @usuario=CONVERT(INT,SCOPE_IDENTITY());
            INSERT dbo.ROL_USUARIO(id_usuario,id_rol,id_estado) VALUES(@usuario,@rol,@estado_activo);
            UPDATE dbo.CONFIRMACION_PLATAFORMA SET id_objetivo=@usuario WHERE hash_confirmacion=@confirmacion;
        END
        ELSE IF @op IN('Datos','Correo')
        BEGIN
            IF @op='Datos' AND NOT EXISTS(SELECT 1 FROM dbo.USUARIO WHERE id_usuario=@usuario AND correo=@correo) THROW 51421,'El cambio de correo requiere confirmacion.',1;
            IF @op='Correo' AND EXISTS(SELECT 1 FROM dbo.USUARIO WHERE id_usuario=@usuario AND correo=@correo) THROW 51424,'El correo no cambio.',1;
            UPDATE dbo.USUARIO SET nombre=@nombre,primer_apellido=@apellido,segundo_apellido=@segundo,
                correo=CASE WHEN @op='Correo' THEN @correo ELSE correo END,
                correo_verificado=CASE WHEN @op='Correo' THEN 0 ELSE correo_verificado END,
                version_credencial=version_credencial+CASE WHEN @op='Correo' THEN 1 ELSE 0 END,fecha_modificacion=SYSDATETIME() WHERE id_usuario=@usuario;
        END
        ELSE IF @op='Estado'
        BEGIN
            IF @activo IS NULL THROW 51424,'Estado requerido.',1;
            IF @activo=1 AND EXISTS(SELECT 1 FROM dbo.USUARIO WHERE id_usuario=@usuario AND correo_verificado=0) THROW 51424,'Debe verificarse el correo antes de activar.',1;
            UPDATE dbo.USUARIO SET id_estado=CASE WHEN @activo=1 THEN @estado_activo ELSE @estado_inactivo END,fecha_modificacion=SYSDATETIME() WHERE id_usuario=@usuario;
        END;
        IF @op IN('Crear','Datos','Correo')
        BEGIN
            UPDATE dbo.PERFIL_SUPERADMINISTRADOR SET identificacion=@identificacion,telefono=@telefono WHERE id_usuario=@usuario;
            IF @@ROWCOUNT=0 INSERT dbo.PERFIL_SUPERADMINISTRADOR(id_usuario,identificacion,telefono) VALUES(@usuario,@identificacion,@telefono);
        END;
        IF @op IN('Crear','Correo','Enlace')
        BEGIN
            DECLARE @proposito VARCHAR(20)=CASE WHEN @op='Crear' THEN 'Invitacion'
                WHEN EXISTS(SELECT 1 FROM dbo.USUARIO WHERE id_usuario=@usuario AND correo_verificado=0) THEN 'VerificarCorreo' ELSE 'Administrativo' END;
            EXEC dbo.CrearSolicitudContrasena @hash_token=@hash_enlace,@token_cifrado=@sobre,@proposito=@proposito,
                @id_usuario=@usuario,@id_empresa=NULL,@id_usuario_accion=@actor,@confirmacion_super=@confirmacion,@devolver=0;
        END;
        IF @op<>'Enlace' INSERT dbo.BITACORA(id_usuario,id_empresa,tabla_afectada,registro_id,accion)
            VALUES(@actor,NULL,'USUARIO',CONVERT(VARCHAR(100),@usuario),CASE @op WHEN 'Crear' THEN 'REGISTRAR_SUPERADMINISTRADOR' WHEN 'Datos' THEN 'EDITAR_SUPERADMINISTRADOR' WHEN 'Correo' THEN 'CAMBIAR_CORREO_SUPERADMINISTRADOR' WHEN 'Estado' THEN CASE WHEN @activo=1 THEN 'ACTIVAR_SUPERADMINISTRADOR' ELSE 'DESACTIVAR_SUPERADMINISTRADOR' END END);
        COMMIT;
        SELECT @usuario IdUsuario,CAST(CASE WHEN @op IN('Crear','Correo','Enlace') THEN 1 ELSE 0 END AS BIT) EnvioProgramado;
    END TRY
    BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;