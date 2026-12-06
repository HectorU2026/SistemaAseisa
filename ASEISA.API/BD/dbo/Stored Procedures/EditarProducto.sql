CREATE PROCEDURE EditarProducto
    @id_producto                INT,
    @id_empresa                 INT,
    @nombre                     VARCHAR(150),
    @descripcion                VARCHAR(300) = NULL,
    @tipo_producto              VARCHAR(50),
    @costo_promedio             DECIMAL(18, 4),
    @precio_venta               DECIMAL(18, 2),
    @id_estado                  INT,
    @politica_facturacion       VARCHAR(50),
    @porcentaje_impuesto_venta  DECIMAL(8, 4),
    @porcentaje_impuesto_compra DECIMAL(8, 4),
    @peso                       DECIMAL(18, 4) = NULL,
    @volumen                    DECIMAL(18, 4) = NULL,
    @tiempo_entrega             INT,
    @id_cuenta_ingreso          INT,
    @id_cuenta_gasto            INT,
    @id_bodega                  INT,
    @id_impuesto_venta INT=NULL,
    @id_impuesto_compra INT=NULL
AS
BEGIN
    SET NOCOUNT ON;

    -- Códigos: 1 éxito; 3 no existe o de otra empresa; 4 referencias inválidas;
    -- 5 sin existencia; 6 varias existencias; 7 conflicto en destino.
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @tasa_venta_enviada DECIMAL(8,4)=@porcentaje_impuesto_venta,@tasa_compra_enviada DECIMAL(8,4)=@porcentaje_impuesto_compra;
        -- Los clientes anteriores sin IDs conservan las asociaciones y tasas históricas.
        IF @id_impuesto_venta IS NULL SELECT @id_impuesto_venta=id_impuesto_venta FROM dbo.PRODUCTO WHERE id_producto=@id_producto AND id_empresa=@id_empresa;
        IF @id_impuesto_compra IS NULL SELECT @id_impuesto_compra=id_impuesto_compra FROM dbo.PRODUCTO WHERE id_producto=@id_producto AND id_empresa=@id_empresa;

        IF @id_impuesto_venta IS NOT NULL BEGIN
        IF NOT EXISTS(SELECT 1 FROM dbo.IMPUESTO WITH(HOLDLOCK) WHERE id_impuesto=@id_impuesto_venta AND id_empresa=@id_empresa AND (activo=1 OR EXISTS(SELECT 1 FROM dbo.PRODUCTO pr WHERE pr.id_producto=@id_producto AND pr.id_empresa=@id_empresa AND pr.id_impuesto_venta=@id_impuesto_venta))) THROW 51502,'Seleccione un impuesto de venta activo de la empresa.',1;
        SELECT @porcentaje_impuesto_venta=porcentaje FROM dbo.IMPUESTO WHERE id_impuesto=@id_impuesto_venta AND id_empresa=@id_empresa;
        END;
        IF @id_impuesto_compra IS NOT NULL BEGIN
        IF NOT EXISTS(SELECT 1 FROM dbo.IMPUESTO WITH(HOLDLOCK) WHERE id_impuesto=@id_impuesto_compra AND id_empresa=@id_empresa AND (activo=1 OR EXISTS(SELECT 1 FROM dbo.PRODUCTO pr WHERE pr.id_producto=@id_producto AND pr.id_empresa=@id_empresa AND pr.id_impuesto_compra=@id_impuesto_compra))) THROW 51502,'Seleccione un impuesto de compra activo de la empresa.',1;
        SELECT @porcentaje_impuesto_compra=porcentaje FROM dbo.IMPUESTO WHERE id_impuesto=@id_impuesto_compra AND id_empresa=@id_empresa;
        END;
        IF EXISTS(SELECT 1 FROM dbo.PRODUCTO WHERE id_producto=@id_producto AND id_empresa=@id_empresa AND id_impuesto_venta=@id_impuesto_venta AND (porcentaje_impuesto_venta=@tasa_venta_enviada OR NOT EXISTS(SELECT 1 FROM dbo.IMPUESTO WHERE id_impuesto=@id_impuesto_venta AND id_empresa=@id_empresa AND activo=1))) SELECT @porcentaje_impuesto_venta=porcentaje_impuesto_venta FROM dbo.PRODUCTO WHERE id_producto=@id_producto AND id_empresa=@id_empresa;
        IF EXISTS(SELECT 1 FROM dbo.PRODUCTO WHERE id_producto=@id_producto AND id_empresa=@id_empresa AND id_impuesto_compra=@id_impuesto_compra AND (porcentaje_impuesto_compra=@tasa_compra_enviada OR NOT EXISTS(SELECT 1 FROM dbo.IMPUESTO WHERE id_impuesto=@id_impuesto_compra AND id_empresa=@id_empresa AND activo=1))) SELECT @porcentaje_impuesto_compra=porcentaje_impuesto_compra FROM dbo.PRODUCTO WHERE id_producto=@id_producto AND id_empresa=@id_empresa;


        DECLARE @id_producto_empresa INT;

        SELECT @id_producto_empresa = id_producto
        FROM PRODUCTO WITH (UPDLOCK, HOLDLOCK)
        WHERE id_producto = @id_producto
          AND id_empresa = @id_empresa;

        IF @id_producto_empresa IS NULL
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 3;
            RETURN;
        END;

        IF NOT EXISTS
        (
            SELECT 1
            FROM ESTADO WITH (HOLDLOCK)
            WHERE id_estado = @id_estado
        )
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 4;
            RETURN;
        END;

        IF NOT EXISTS
        (
            SELECT 1
            FROM BODEGA WITH (HOLDLOCK)
            WHERE id_bodega = @id_bodega
              AND id_empresa = @id_empresa
        )
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 4;
            RETURN;
        END;

        IF NOT EXISTS
        (
            SELECT 1
            FROM CUENTA_CONTABLE WITH (HOLDLOCK)
            WHERE id_cuenta_contable = @id_cuenta_ingreso
              AND id_empresa = @id_empresa
        )
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 4;
            RETURN;
        END;

        IF NOT EXISTS
        (
            SELECT 1
            FROM CUENTA_CONTABLE WITH (HOLDLOCK)
            WHERE id_cuenta_contable = @id_cuenta_gasto
              AND id_empresa = @id_empresa
        )
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 4;
            RETURN;
        END;

        DECLARE @cantidad_existencias INT;
        DECLARE @id_bodega_actual INT;

        SELECT @cantidad_existencias = COUNT(*)
        FROM EXISTENCIA WITH (UPDLOCK, HOLDLOCK)
        WHERE id_producto = @id_producto;

        IF @cantidad_existencias = 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 5;
            RETURN;
        END;

        IF @cantidad_existencias > 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 6;
            RETURN;
        END;

        SELECT @id_bodega_actual = id_bodega
        FROM EXISTENCIA WITH (UPDLOCK, HOLDLOCK)
        WHERE id_producto = @id_producto;

        IF @id_bodega_actual <> @id_bodega
        BEGIN
            IF EXISTS
            (
                SELECT 1
                FROM EXISTENCIA WITH (UPDLOCK, HOLDLOCK)
                WHERE id_producto = @id_producto
                  AND id_bodega = @id_bodega
            )
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 7;
                RETURN;
            END;

            UPDATE EXISTENCIA
            SET id_bodega = @id_bodega,
                fecha_actualizacion = SYSDATETIME()
            WHERE id_producto = @id_producto
              AND id_bodega = @id_bodega_actual;
        END;

        UPDATE PRODUCTO
        SET nombre = @nombre,
            descripcion = @descripcion,
            tipo_producto = @tipo_producto,
            costo_promedio = @costo_promedio,
            precio_venta = @precio_venta,
            id_estado = @id_estado,
            politica_facturacion = @politica_facturacion,
            id_impuesto_venta=@id_impuesto_venta,id_impuesto_compra=@id_impuesto_compra,
            porcentaje_impuesto_venta = @porcentaje_impuesto_venta,
            porcentaje_impuesto_compra = @porcentaje_impuesto_compra,
            peso = @peso,
            volumen = @volumen,
            tiempo_entrega = @tiempo_entrega,
            id_cuenta_ingreso = @id_cuenta_ingreso,
            id_cuenta_gasto = @id_cuenta_gasto,
            fecha_modificacion = SYSDATETIME()
        WHERE id_producto = @id_producto
          AND id_empresa = @id_empresa;

        COMMIT TRANSACTION;
        SELECT 1;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH
END;
