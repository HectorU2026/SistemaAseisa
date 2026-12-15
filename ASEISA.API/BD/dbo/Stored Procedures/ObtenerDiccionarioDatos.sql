CREATE   PROCEDURE dbo.ObtenerDiccionarioDatos
AS
BEGIN
    SELECT 
        modulo AS Modulo,
        vista AS Vista,
        columna AS Columna,
        nombre_amigable AS NombreAmigable,
        tipo_dato AS TipoDato,
        es_medida AS EsMedida
    FROM dbo.DICCIONARIO_DATOS
    WHERE columna NOT LIKE 'AdHoc%'
    ORDER BY modulo, vista, columna;
END