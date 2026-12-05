CREATE PROCEDURE ObtenerIngresosProducto
    @id_empresa            INT,
    @busqueda              VARCHAR(150) = NULL,
    @id_bodega             INT = NULL,
    @tipo_operacion        VARCHAR(50) = NULL,
    @estado                VARCHAR(100) = NULL,
    @fecha_entrega_desde   DATETIME2(7) = NULL,
    @fecha_entrega_hasta   DATETIME2(7) = NULL,
    @pagina                INT = 1,
    @tamano_pagina         INT = 10
AS
BEGIN
    SET NOCOUNT ON;

    SET @busqueda = NULLIF(LTRIM(RTRIM(@busqueda)), '');
    SET @tipo_operacion = NULLIF(LOWER(LTRIM(RTRIM(@tipo_operacion))), '');
    SET @estado = NULLIF(LTRIM(RTRIM(@estado)), '');

    IF @id_bodega IS NOT NULL AND @id_bodega <= 0
        SET @id_bodega = NULL;

    IF @pagina IS NULL OR @pagina < 1
        SET @pagina = 1;

    IF @tamano_pagina IS NULL OR @tamano_pagina < 1
        SET @tamano_pagina = 10;

    IF @tamano_pagina > 100
        SET @tamano_pagina = 100;

    SELECT COUNT(*) AS Total
    FROM INGRESO_PRODUCTO ip
    INNER JOIN PRODUCTO p
        ON p.id_producto = ip.id_producto
       AND p.id_empresa = ip.id_empresa
    INNER JOIN BODEGA b
        ON b.id_bodega = ip.id_bodega
       AND b.id_empresa = ip.id_empresa
    INNER JOIN CONTACTO c
        ON c.id_contacto = ip.id_contacto
       AND c.id_empresa = ip.id_empresa
    INNER JOIN ESTADO e
        ON e.id_estado = ip.id_estado
    WHERE ip.id_empresa = @id_empresa
      AND (
            @busqueda IS NULL
            OR CHARINDEX(@busqueda, p.codigo) > 0
            OR CHARINDEX(@busqueda, p.nombre) > 0
          )
      AND (@id_bodega IS NULL OR ip.id_bodega = @id_bodega)
      AND (@tipo_operacion IS NULL OR ip.tipo_operacion = @tipo_operacion)
      AND (@estado IS NULL OR e.nombre_estado = @estado)
      AND (@fecha_entrega_desde IS NULL OR ip.fecha_entrega >= CAST(@fecha_entrega_desde AS date))
      AND (
            @fecha_entrega_hasta IS NULL
            OR ip.fecha_entrega < DATEADD(DAY, 1, CAST(@fecha_entrega_hasta AS date))
          );

    SELECT
        ip.id_ingreso_producto AS IdIngresoProducto,
        ip.fecha_entrega AS FechaEntrega,
        ip.fecha_creacion AS FechaCreacion,
        ip.id_producto AS IdProducto,
        p.codigo AS CodigoProducto,
        p.nombre AS NombreProducto,
        ip.id_bodega AS IdBodega,
        b.codigo AS CodigoBodega,
        b.nombre AS NombreBodega,
        ip.tipo_operacion AS TipoOperacion,
        ip.cantidad AS Cantidad,
        ip.id_contacto AS IdContacto,
        c.nombre AS NombreContacto,
        e.nombre_estado AS Estado
    FROM INGRESO_PRODUCTO ip
    INNER JOIN PRODUCTO p
        ON p.id_producto = ip.id_producto
       AND p.id_empresa = ip.id_empresa
    INNER JOIN BODEGA b
        ON b.id_bodega = ip.id_bodega
       AND b.id_empresa = ip.id_empresa
    INNER JOIN CONTACTO c
        ON c.id_contacto = ip.id_contacto
       AND c.id_empresa = ip.id_empresa
    INNER JOIN ESTADO e
        ON e.id_estado = ip.id_estado
    WHERE ip.id_empresa = @id_empresa
      AND (
            @busqueda IS NULL
            OR CHARINDEX(@busqueda, p.codigo) > 0
            OR CHARINDEX(@busqueda, p.nombre) > 0
          )
      AND (@id_bodega IS NULL OR ip.id_bodega = @id_bodega)
      AND (@tipo_operacion IS NULL OR ip.tipo_operacion = @tipo_operacion)
      AND (@estado IS NULL OR e.nombre_estado = @estado)
      AND (@fecha_entrega_desde IS NULL OR ip.fecha_entrega >= CAST(@fecha_entrega_desde AS date))
      AND (
            @fecha_entrega_hasta IS NULL
            OR ip.fecha_entrega < DATEADD(DAY, 1, CAST(@fecha_entrega_hasta AS date))
          )
    ORDER BY ip.fecha_creacion DESC, ip.id_ingreso_producto DESC
    OFFSET (@pagina - 1) * @tamano_pagina ROWS
    FETCH NEXT @tamano_pagina ROWS ONLY;
END;
