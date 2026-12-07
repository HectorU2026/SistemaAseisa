CREATE PROCEDURE dbo.ValidarActorContable @empresa INT,@actor INT,@administrar BIT=0 AS
BEGIN
 SET NOCOUNT ON;
 IF dbo.UsuarioVigente(@actor)<>1 OR NOT EXISTS(SELECT 1 FROM dbo.USUARIO WHERE id_usuario=@actor AND id_empresa=@empresa AND es_plataforma=0)
  THROW 51501,'La identidad empresarial no está autorizada.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.ROL_USUARIO ru JOIN dbo.ROL r ON r.id_rol=ru.id_rol JOIN dbo.ESTADO e ON e.id_estado=ru.id_estado JOIN dbo.ESTADO er ON er.id_estado=r.id_estado
 WHERE ru.id_usuario=@actor AND e.nombre_estado='Activo' AND er.nombre_estado='Activo' AND (r.nombre IN('Administrador','Contador') OR (@administrar=0 AND r.nombre='Auxiliar')))
  THROW 51501,'No dispone del permiso contable requerido.',1;
END;