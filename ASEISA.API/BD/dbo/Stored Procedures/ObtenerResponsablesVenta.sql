CREATE PROCEDURE dbo.ObtenerResponsablesVenta @empresa INT,@actor INT AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @comprobacion INT=NULL;
 EXEC dbo.ValidarResponsableVenta @empresa,@actor,@comprobacion OUTPUT,@preservar=1;
 DECLARE @admin BIT=CASE WHEN EXISTS(SELECT 1 FROM dbo.ROL_USUARIO ru JOIN dbo.ROL r ON r.id_rol=ru.id_rol
 JOIN dbo.ESTADO ea ON ea.id_estado=ru.id_estado JOIN dbo.ESTADO er ON er.id_estado=r.id_estado
 WHERE ru.id_usuario=@actor AND r.nombre='Administrador' AND ea.nombre_estado='Activo' AND er.nombre_estado='Activo') THEN 1 ELSE 0 END;
 SELECT u.id_usuario IdUsuario,CONCAT(u.nombre,' ',u.primer_apellido,' ',u.segundo_apellido,
 CASE WHEN @admin=1 AND u.id_usuario=@actor THEN ' (Mi cuenta)' ELSE '' END) Nombre,CAST(1 AS BIT) Activo
 FROM dbo.USUARIO u JOIN dbo.ESTADO e ON e.id_estado=u.id_estado
 WHERE u.id_empresa=@empresa AND u.es_plataforma=0 AND u.estado_aprobacion='Aprobado' AND e.nombre_estado='Activo'
 AND (@admin=1 OR u.id_usuario=@actor)
 AND EXISTS(SELECT 1 FROM dbo.ROL_USUARIO ru JOIN dbo.ROL r ON r.id_rol=ru.id_rol
 JOIN dbo.ESTADO ea ON ea.id_estado=ru.id_estado JOIN dbo.ESTADO er ON er.id_estado=r.id_estado
 WHERE ru.id_usuario=u.id_usuario AND ea.nombre_estado='Activo' AND er.nombre_estado='Activo'
 AND (r.nombre='Vendedor' OR (r.nombre='Administrador' AND u.id_usuario=@actor))) ORDER BY Nombre,u.id_usuario;
END;
