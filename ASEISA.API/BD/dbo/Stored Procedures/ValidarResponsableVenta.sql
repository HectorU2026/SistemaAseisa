CREATE PROCEDURE dbo.ValidarResponsableVenta
 @empresa INT,@actor INT,@responsable INT OUTPUT,@anterior INT=NULL,@preservar BIT=0
AS
BEGIN
 SET NOCOUNT ON;
 IF dbo.UsuarioVigente(@actor)<>1 OR NOT EXISTS(SELECT 1 FROM dbo.USUARIO WITH(HOLDLOCK) WHERE id_usuario=@actor AND id_empresa=@empresa AND es_plataforma=0)
  THROW 51701,N'No dispone de una identidad empresarial vigente.',1;
 DECLARE @administrador BIT=0,@vendedor BIT=0;
 SELECT @administrador=MAX(CASE WHEN r.nombre='Administrador' THEN 1 ELSE 0 END),@vendedor=MAX(CASE WHEN r.nombre='Vendedor' THEN 1 ELSE 0 END)
 FROM dbo.ROL_USUARIO ru WITH(HOLDLOCK) JOIN dbo.ROL r WITH(HOLDLOCK) ON r.id_rol=ru.id_rol
 JOIN dbo.ESTADO eu WITH(HOLDLOCK) ON eu.id_estado=ru.id_estado JOIN dbo.ESTADO er WITH(HOLDLOCK) ON er.id_estado=r.id_estado
 WHERE ru.id_usuario=@actor AND eu.nombre_estado='Activo' AND er.nombre_estado='Activo';
 IF ISNULL(@administrador,0)=0 AND ISNULL(@vendedor,0)=0 THROW 51701,N'No dispone del permiso comercial requerido.',1;
 IF @preservar=1 BEGIN SET @responsable=@anterior;RETURN;END;
 -- Mantener la misma atribución no constituye una asignación nueva, aunque el responsable haya sido desactivado.
 IF @anterior IS NOT NULL AND @responsable=@anterior RETURN;
 IF @administrador=0 BEGIN
  IF @responsable IS NOT NULL AND @responsable<>@actor THROW 51701,N'Un vendedor sólo puede asignarse a sí mismo.',1;
  SET @responsable=@actor;
 END;
 IF @responsable IS NULL THROW 51702,N'Seleccione al responsable comercial, incluida su propia cuenta si realiza la gestión.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.USUARIO u WITH(HOLDLOCK)
 JOIN dbo.ESTADO e WITH(HOLDLOCK) ON e.id_estado=u.id_estado
 WHERE u.id_usuario=@responsable AND u.id_empresa=@empresa AND u.es_plataforma=0 AND u.estado_aprobacion='Aprobado' AND e.nombre_estado='Activo'
 AND EXISTS(SELECT 1 FROM dbo.ROL_USUARIO ru WITH(HOLDLOCK) JOIN dbo.ROL r WITH(HOLDLOCK) ON r.id_rol=ru.id_rol
 JOIN dbo.ESTADO ea WITH(HOLDLOCK) ON ea.id_estado=ru.id_estado JOIN dbo.ESTADO er WITH(HOLDLOCK) ON er.id_estado=r.id_estado
 WHERE ru.id_usuario=u.id_usuario AND ea.nombre_estado='Activo' AND er.nombre_estado='Activo'
 AND (r.nombre='Vendedor' OR (r.nombre='Administrador' AND u.id_usuario=@actor AND @administrador=1))))
 THROW 51702,N'El responsable debe estar activo, aprobado y autorizado en la misma empresa.',1;
END;
