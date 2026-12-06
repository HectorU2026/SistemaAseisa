CREATE PROCEDURE ObtenerProducto
    @id_producto INT,
    @id_empresa  INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        p.id_producto AS IdProducto,
        p.codigo AS Codigo,
        p.nombre AS Nombre,
        p.tipo_producto AS TipoProducto,
        p.politica_facturacion AS PoliticaFacturacion,
        p.precio_venta AS PrecioVenta,
        p.id_impuesto_venta AS IdImpuestoVenta,p.id_impuesto_compra AS IdImpuestoCompra,
        p.porcentaje_impuesto_venta AS PorcentajeImpuestoVenta,
        p.costo_promedio AS CostoPromedio,
        p.porcentaje_impuesto_compra AS PorcentajeImpuestoCompra,
        p.descripcion AS Descripcion,
        p.peso AS Peso,
        p.volumen AS Volumen,
        p.tiempo_entrega AS TiempoEntrega,
        p.id_cuenta_ingreso AS IdCuentaIngreso,
        (ci.codigo + ' - ' + ci.nombre) AS CuentaIngreso,
        p.id_cuenta_gasto AS IdCuentaGasto,
        (cg.codigo + ' - ' + cg.nombre) AS CuentaGasto,
        p.id_estado AS IdEstado,
        e.nombre_estado AS Estado
    FROM PRODUCTO p
    INNER JOIN ESTADO e
        ON e.id_estado = p.id_estado
    INNER JOIN CUENTA_CONTABLE ci
        ON ci.id_cuenta_contable = p.id_cuenta_ingreso
       AND ci.id_empresa = p.id_empresa
    INNER JOIN CUENTA_CONTABLE cg
        ON cg.id_cuenta_contable = p.id_cuenta_gasto
       AND cg.id_empresa = p.id_empresa
    WHERE p.id_producto = @id_producto
      AND p.id_empresa = @id_empresa;

    SELECT
        ex.id_bodega AS IdBodega,
        (b.codigo + ' - ' + b.nombre) AS Bodega,
        ex.cantidad_disponible AS CantidadDisponible
    FROM EXISTENCIA ex
    INNER JOIN PRODUCTO p
        ON p.id_producto = ex.id_producto
       AND p.id_empresa = @id_empresa
    INNER JOIN BODEGA b
        ON b.id_bodega = ex.id_bodega
       AND b.id_empresa = p.id_empresa
    WHERE ex.id_producto = @id_producto
      AND p.id_producto = @id_producto
    ORDER BY b.codigo, ex.id_bodega;
END;
