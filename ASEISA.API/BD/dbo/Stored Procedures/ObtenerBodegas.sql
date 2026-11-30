CREATE PROCEDURE ObtenerBodegas
    @id_empresa INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        b.id_bodega AS IdBodega,
        b.codigo AS Codigo,
        b.nombre AS Nombre,
        e.nombre_estado AS Estado
    FROM BODEGA b
    INNER JOIN ESTADO e
        ON e.id_estado = b.id_estado
    WHERE b.id_empresa = @id_empresa
    ORDER BY b.codigo, b.id_bodega;
END;
