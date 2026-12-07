CREATE PROCEDURE dbo.ObtenerImpuestosProducto @empresa INT AS
BEGIN SET NOCOUNT ON;
SELECT id_impuesto Id,nombre Nombre,porcentaje Porcentaje,activo Activo,version_fila Version FROM dbo.IMPUESTO WHERE id_empresa=@empresa AND activo=1 ORDER BY nombre;
END;