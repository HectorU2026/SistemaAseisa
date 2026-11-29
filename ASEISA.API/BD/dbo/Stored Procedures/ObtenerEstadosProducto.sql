CREATE PROCEDURE ObtenerEstadosProducto
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        id_estado AS IdEstado,
        LTRIM(RTRIM(nombre_estado)) AS NombreEstado
    FROM ESTADO
    WHERE LTRIM(RTRIM(nombre_estado)) IN (N'Activo', N'Inactivo')
    ORDER BY
        CASE LTRIM(RTRIM(nombre_estado))
            WHEN N'Activo' THEN 0
            ELSE 1
        END,
        id_estado;
END;
