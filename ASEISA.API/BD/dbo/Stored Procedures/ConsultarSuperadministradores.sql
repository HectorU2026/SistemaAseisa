CREATE PROCEDURE dbo.ConsultarSuperadministradores @actor INT,@usuario INT=NULL AS
BEGIN
    SET NOCOUNT ON;
    IF dbo.EsSuperadministradorActivo(@actor)=0 THROW 51025,'Operacion no autorizada.',1;
    IF @usuario=@actor THROW 51423,'No puede administrar su propia cuenta.',1;
    IF @usuario IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.USUARIO WHERE id_usuario=@usuario AND es_plataforma=1 AND id_empresa IS NULL) THROW 51015,'Cuenta no disponible.',1;
    SELECT U.id_usuario IdUsuario,U.nombre Nombre,U.primer_apellido PrimerApellido,U.segundo_apellido SegundoApellido,
        U.correo Correo,U.nombre_usuario NombreUsuario,P.identificacion Identificacion,P.telefono Telefono,
        U.correo_verificado CorreoVerificado,U.estado_aprobacion EstadoAprobacion,
        LTRIM(RTRIM(E.nombre_estado)) Estado
    FROM dbo.USUARIO U JOIN dbo.ESTADO E ON E.id_estado=U.id_estado LEFT JOIN dbo.PERFIL_SUPERADMINISTRADOR P ON P.id_usuario=U.id_usuario
    WHERE U.es_plataforma=1 AND U.id_empresa IS NULL AND (@usuario IS NULL OR U.id_usuario=@usuario) ORDER BY U.nombre,U.id_usuario;
END;