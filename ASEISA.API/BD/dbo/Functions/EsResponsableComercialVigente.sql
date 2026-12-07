CREATE FUNCTION dbo.EsResponsableComercialVigente(@usuario INT) RETURNS BIT AS
BEGIN
 IF dbo.UsuarioVigente(@usuario)=1 AND EXISTS(SELECT 1 FROM dbo.ROL_USUARIO ru JOIN dbo.ROL r ON r.id_rol=ru.id_rol
 JOIN dbo.ESTADO ea ON ea.id_estado=ru.id_estado JOIN dbo.ESTADO er ON er.id_estado=r.id_estado
 WHERE ru.id_usuario=@usuario AND r.nombre IN('Administrador','Vendedor') AND ea.nombre_estado='Activo' AND er.nombre_estado='Activo') RETURN 1;
 RETURN 0;
END;
