CREATE PROCEDURE ObtenerIngresoProducto
    @id_ingreso_producto INT,
    @id_empresa          INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        ip.id_ingreso_producto AS IdIngresoProducto,
        ip.id_empresa AS IdEmpresa,
        ip.id_producto AS IdProducto,
        p.codigo AS CodigoProducto,
        p.nombre AS NombreProducto,
        ip.id_bodega AS IdBodega,
        b.codigo AS CodigoBodega,
        b.nombre AS NombreBodega,
        ip.id_usuario AS IdUsuario,
        CONCAT(u.nombre, ' ', u.primer_apellido) AS NombreUsuario,
        ip.id_contacto AS IdContacto,
        c.nombre AS NombreContacto,
        ip.fecha_entrega AS FechaEntrega,
        ip.fecha_creacion AS FechaCreacion,
        ip.tipo_operacion AS TipoOperacion,
        ip.cantidad AS Cantidad,
        ip.cotizacion_compra AS CotizacionCompra,
        ip.id_cotizacion AS IdCotizacion,
        ip.id_distribucion_analitica AS IdDistribucionAnalitica,
        e.nombre_estado AS Estado,
        ex.cantidad_disponible AS CantidadDisponible,
        ex.cantidad_reservada AS CantidadReservada
    FROM INGRESO_PRODUCTO ip
    INNER JOIN PRODUCTO p
        ON p.id_producto = ip.id_producto
       AND p.id_empresa = ip.id_empresa
    INNER JOIN BODEGA b
        ON b.id_bodega = ip.id_bodega
       AND b.id_empresa = ip.id_empresa
    INNER JOIN USUARIO u
        ON u.id_usuario = ip.id_usuario
       AND u.id_empresa = ip.id_empresa
    INNER JOIN CONTACTO c
        ON c.id_contacto = ip.id_contacto
       AND c.id_empresa = ip.id_empresa
    INNER JOIN ESTADO e
        ON e.id_estado = ip.id_estado
    LEFT JOIN EXISTENCIA ex
        ON ex.id_producto = ip.id_producto
       AND ex.id_bodega = ip.id_bodega
    WHERE ip.id_ingreso_producto = @id_ingreso_producto
      AND ip.id_empresa = @id_empresa;
END;
