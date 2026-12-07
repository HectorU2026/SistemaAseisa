CREATE PROCEDURE RegistrarIngresoProducto
    @id_empresa                 INT,
    @id_producto                INT,
    @id_bodega                  INT,
    @id_usuario                 INT,
    @id_contacto                INT,
    @fecha_entrega              DATETIME2(7),
    @tipo_operacion             VARCHAR(50),
    @cantidad                   DECIMAL(18, 4),
    @cotizacion_compra          VARCHAR(50) = NULL,
    @id_cotizacion              INT = NULL,
    @id_distribucion_analitica  INT = NULL,
    @id_orden_compra INT=NULL,
    @clave_operacion UNIQUEIDENTIFIER=NULL,
    @estado                     VARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    -- Códigos: 1 éxito; 0 incompleto; 2 cantidad negativa; 3 producto no existe;
    -- 4 referencias inválidas o distinta empresa; 5 entrega Listo sin existencia;
    -- 8 catálogo ESTADO inválido; 9 fallo inesperado al actualizar existencia en recepción;
    -- 10 existencias insuficientes; 11 tipo u estado no permitido;
    -- 12 cotización de venta inválida; 13 distribución analítica inválida.
    BEGIN TRY
        BEGIN TRANSACTION;

        SET @tipo_operacion = NULLIF(LTRIM(RTRIM(@tipo_operacion)), '');
        SET @estado = NULLIF(LTRIM(RTRIM(@estado)), '');
        SET @cotizacion_compra = NULLIF(LTRIM(RTRIM(@cotizacion_compra)), '');

        IF @id_empresa IS NULL OR @id_empresa <= 0
            OR @id_producto IS NULL OR @id_producto <= 0
            OR @id_bodega IS NULL OR @id_bodega <= 0
            OR @id_usuario IS NULL OR @id_usuario <= 0
            OR @id_contacto IS NULL OR @id_contacto <= 0
            OR @fecha_entrega IS NULL
            OR @tipo_operacion IS NULL
            OR @cantidad IS NULL
            OR @estado IS NULL
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0;
            RETURN;
        END;

        IF @cantidad < 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 2;
            RETURN;
        END;

        IF @tipo_operacion NOT IN ('recepcion', 'entrega')
            OR @estado NOT IN ('Borrador', 'Listo')
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 11;
            RETURN;
        END;

        IF @id_orden_compra IS NOT NULL
        BEGIN
            EXEC dbo.ValidarActorCompra @id_empresa,@id_usuario;
            DECLARE @estado_oc VARCHAR(100),@recepcion_historica BIT;
            SELECT @estado_oc=e.nombre_estado,@recepcion_historica=o.confirmacion_llegada FROM dbo.ORDEN_COMPRA o WITH(UPDLOCK,HOLDLOCK)
              JOIN dbo.ESTADO e ON e.id_estado=o.id_estado WHERE o.id_orden_compra=@id_orden_compra AND o.id_empresa=@id_empresa;
            IF @estado_oc IS NULL OR @tipo_operacion<>'recepcion' OR @cantidad<=0 OR @clave_operacion IS NULL OR @clave_operacion='00000000-0000-0000-0000-000000000000'
            BEGIN ROLLBACK;SELECT 14;RETURN;END;
            IF EXISTS(SELECT 1 FROM dbo.INGRESO_PRODUCTO WITH(UPDLOCK,HOLDLOCK) WHERE id_empresa=@id_empresa AND clave_operacion=@clave_operacion)
            BEGIN
                IF EXISTS(SELECT 1 FROM dbo.INGRESO_PRODUCTO i JOIN dbo.ESTADO e ON e.id_estado=i.id_estado
                 WHERE i.id_empresa=@id_empresa AND i.clave_operacion=@clave_operacion AND i.id_orden_compra=@id_orden_compra
                 AND i.id_producto=@id_producto AND i.id_bodega=@id_bodega AND i.cantidad=@cantidad AND i.id_contacto=@id_contacto
                 AND i.id_usuario=@id_usuario AND i.fecha_entrega=@fecha_entrega AND e.nombre_estado=@estado AND i.tipo_operacion=@tipo_operacion
                 AND ISNULL(i.id_cotizacion,0)=ISNULL(@id_cotizacion,0) AND ISNULL(i.id_distribucion_analitica,0)=ISNULL(@id_distribucion_analitica,0)
                 AND ISNULL(i.cotizacion_compra,'')=ISNULL(@cotizacion_compra,''))
                BEGIN COMMIT;SELECT 1;RETURN;END;
                ROLLBACK;SELECT 15;RETURN;
            END;
            IF @recepcion_historica=1 AND NOT EXISTS(SELECT 1 FROM dbo.INGRESO_PRODUCTO WHERE id_orden_compra=@id_orden_compra AND id_empresa=@id_empresa)
            BEGIN ROLLBACK;SELECT 14;RETURN;END;
            IF @estado_oc COLLATE Latin1_General_CI_AI<>'Orden de compra' OR EXISTS(SELECT 1 FROM dbo.CUENTA_POR_PAGAR WHERE id_orden_compra=@id_orden_compra)
            BEGIN ROLLBACK;SELECT 14;RETURN;END;
            DECLARE @solicitada DECIMAL(18,4),@recibida DECIMAL(18,4);
            SELECT @solicitada=solicitada,@recibida=recibida FROM dbo.VW_RecepcionCompra WHERE id_empresa=@id_empresa AND id_orden_compra=@id_orden_compra AND id_producto=@id_producto;
            IF @solicitada IS NULL OR (@recibida+@cantidad>@solicitada)
            BEGIN ROLLBACK;SELECT 16;RETURN;END;
        END;
        DECLARE @id_empresa_producto INT;
        DECLARE @costo_producto DECIMAL(18, 4);

        SELECT @id_empresa_producto = id_empresa,
               @costo_producto = costo_promedio
        FROM PRODUCTO WITH (UPDLOCK, HOLDLOCK)
        WHERE id_producto = @id_producto;

        IF @id_empresa_producto IS NULL
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 3;
            RETURN;
        END;

        IF @id_empresa_producto <> @id_empresa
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
            FROM USUARIO WITH (HOLDLOCK)
            WHERE id_usuario = @id_usuario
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
            FROM CONTACTO WITH (HOLDLOCK)
            WHERE id_contacto = @id_contacto
              AND id_empresa = @id_empresa
        )
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 4;
            RETURN;
        END;

        IF @id_cotizacion IS NOT NULL
           AND NOT EXISTS
        (
            SELECT 1
            FROM COTIZACION WITH (HOLDLOCK)
            WHERE id_cotizacion = @id_cotizacion
              AND id_empresa = @id_empresa
        )
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 12;
            RETURN;
        END;

        IF @id_distribucion_analitica IS NOT NULL
           AND NOT EXISTS
        (
            SELECT 1
            FROM DISTRIBUCION_ANALITICA WITH (HOLDLOCK)
            WHERE id_distribucion_analitica = @id_distribucion_analitica
              AND id_empresa = @id_empresa
        )
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 13;
            RETURN;
        END;

        DECLARE @id_estado_documento INT;
        DECLARE @id_activo INT;

        IF
        (
            SELECT COUNT(*)
            FROM ESTADO WITH (HOLDLOCK)
            WHERE LTRIM(RTRIM(nombre_estado)) = @estado
        ) <> 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 8;
            RETURN;
        END;

        SELECT @id_estado_documento = id_estado
        FROM ESTADO WITH (HOLDLOCK)
        WHERE LTRIM(RTRIM(nombre_estado)) = @estado;

        IF @estado = 'Listo' AND @cantidad > 0
        BEGIN
            IF
            (
                SELECT COUNT(*)
                FROM ESTADO WITH (HOLDLOCK)
                WHERE LTRIM(RTRIM(nombre_estado)) = 'Activo'
            ) <> 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 8;
                RETURN;
            END;

            SELECT @id_activo = id_estado
            FROM ESTADO WITH (HOLDLOCK)
            WHERE LTRIM(RTRIM(nombre_estado)) = 'Activo';
        END;

        INSERT INTO INGRESO_PRODUCTO
        (
            id_empresa,
            id_producto,
            id_bodega,
            id_usuario,
            id_contacto,
            fecha_entrega,
            tipo_operacion,
            cantidad,
            id_orden_compra,clave_operacion,
            cotizacion_compra,
            id_cotizacion,
            id_distribucion_analitica,
            id_estado
        )
        VALUES
        (
            @id_empresa,
            @id_producto,
            @id_bodega,
            @id_usuario,
            @id_contacto,
            @fecha_entrega,
            @tipo_operacion,
            @cantidad,
            @id_orden_compra,@clave_operacion,
            @cotizacion_compra,
            @id_cotizacion,
            @id_distribucion_analitica,
            @id_estado_documento
        );

        DECLARE @id_ingreso_producto INT = SCOPE_IDENTITY();

        IF @estado = 'Borrador'
        BEGIN
            COMMIT TRANSACTION;
            SELECT 1;
            RETURN;
        END;

        DECLARE @cantidad_disponible DECIMAL(18, 4);
        DECLARE @costo_promedio DECIMAL(18, 4);
        DECLARE @id_existencia INT;
        DECLARE @fecha DATETIME2(7) = SYSDATETIME();

        SELECT @id_existencia = id_existencia,
               @cantidad_disponible = cantidad_disponible,
               @costo_promedio = costo_promedio
        FROM EXISTENCIA WITH (UPDLOCK, HOLDLOCK)
        WHERE id_producto = @id_producto
          AND id_bodega = @id_bodega;

        IF @tipo_operacion = 'entrega'
        BEGIN
            IF @id_existencia IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 5;
                RETURN;
            END;

            IF @cantidad_disponible < @cantidad
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 10;
                RETURN;
            END;

            UPDATE EXISTENCIA
            SET cantidad_disponible = cantidad_disponible - @cantidad,
                fecha_actualizacion = @fecha
            WHERE id_existencia = @id_existencia
              AND cantidad_disponible >= @cantidad;

            IF @@ROWCOUNT <> 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 10;
                RETURN;
            END;
        END;
        ELSE
        BEGIN
            IF @id_existencia IS NULL
            BEGIN
                INSERT INTO EXISTENCIA
                (
                    id_producto,
                    id_bodega,
                    cantidad_disponible,
                    cantidad_reservada,
                    costo_promedio
                )
                VALUES
                (
                    @id_producto,
                    @id_bodega,
                    @cantidad,
                    0,
                    @costo_producto
                );

                SET @costo_promedio = @costo_producto;
            END;
            ELSE IF @cantidad > 0
            BEGIN
                UPDATE EXISTENCIA
                SET cantidad_disponible = cantidad_disponible + @cantidad,
                    fecha_actualizacion = @fecha
                WHERE id_existencia = @id_existencia;

                IF @@ROWCOUNT <> 1
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT 9;
                    RETURN;
                END;
            END;
        END;

        IF @cantidad > 0
        BEGIN
            DECLARE @cantidad_movimiento DECIMAL(18, 4) =
                CASE
                    WHEN @tipo_operacion = 'recepcion' THEN @cantidad
                    ELSE -@cantidad
                END;

            INSERT INTO MOVIMIENTO_INVENTARIO
            (
                id_producto,
                id_bodega,
                tipo_movimiento,
                cantidad,
                costo_unitario,
                fecha_movimiento,
                documento_origen,
                observacion,
                id_usuario,
                id_estado
            )
            VALUES
            (
                @id_producto,
                @id_bodega,
                @tipo_operacion,
                @cantidad_movimiento,
                @costo_promedio,
                @fecha,
                CONVERT(VARCHAR(100), @id_ingreso_producto),
                NULL,
                @id_usuario,
                @id_activo
            );
        END;

        IF @id_orden_compra IS NOT NULL BEGIN
            UPDATE dbo.ORDEN_COMPRA SET confirmacion_llegada=dbo.CompraRecepcionCompleta(@id_empresa,@id_orden_compra),fecha_modificacion=SYSDATETIME()
             WHERE id_orden_compra=@id_orden_compra AND id_empresa=@id_empresa;
            INSERT dbo.BITACORA(id_usuario,id_empresa,tabla_afectada,registro_id,accion,valor_nuevo)
             VALUES(@id_usuario,@id_empresa,'ORDEN_COMPRA',CONVERT(VARCHAR(100),@id_orden_compra),'RECIBIR_PRODUCTO',
              (SELECT @id_ingreso_producto ingreso,@id_producto producto,@cantidad cantidad FOR JSON PATH,WITHOUT_ARRAY_WRAPPER));
        END;
        COMMIT TRANSACTION;
        SELECT 1;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH
END;
