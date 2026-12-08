CREATE PROCEDURE [dbo].[RegistrarPagoCliente]
    @id_empresa INT,
    @id_usuario INT,
    @id_cuenta_cobrar INT,
    @id_cuenta_bancaria INT,
    @fecha_pago DATETIME2,
    @monto DECIMAL(18,2),
    @metodo_pago VARCHAR(50),
    @referencia VARCHAR(150) = NULL,
    @id_estado INT,
    @clave_operacion UNIQUEIDENTIFIER=NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF @clave_operacion IS NULL OR @clave_operacion='00000000-0000-0000-0000-000000000000' THROW 51502,'La clave de operación no es válida.',1;
    IF @monto IS NULL OR @monto<=0 THROW 51502,'El pago requiere un monto positivo.',1;
    SET @id_estado=(SELECT id_estado FROM dbo.ESTADO WHERE nombre_estado='Activo');
    IF @id_estado IS NULL THROW 51508,'Configure el estado Activo.',1;

    BEGIN TRY
        BEGIN TRANSACTION;
        EXEC dbo.ValidarActorContable @empresa=@id_empresa,@actor=@id_usuario,@administrar=1;
        IF @clave_operacion IS NOT NULL BEGIN
        DECLARE @lock_cobro INT,@recurso_cobro NVARCHAR(255)=CONCAT('COBRO-',CONVERT(VARCHAR(36),@clave_operacion));
        EXEC @lock_cobro=sys.sp_getapplock @Resource=@recurso_cobro,@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=8000;
        IF @lock_cobro<0 THROW 51509,'No fue posible bloquear el cobro.',1;
        IF EXISTS(SELECT 1 FROM dbo.PAGO_CLIENTE WHERE clave_operacion=@clave_operacion) BEGIN
        IF NOT EXISTS(SELECT 1 FROM dbo.PAGO_CLIENTE p JOIN dbo.CUENTA_POR_COBRAR c ON c.id_cuenta_cobrar=p.id_cuenta_cobrar JOIN dbo.VENTAS v ON v.id_venta=c.id_venta WHERE p.clave_operacion=@clave_operacion AND v.id_empresa=@id_empresa AND p.id_cuenta_cobrar=@id_cuenta_cobrar AND p.id_cuenta_bancaria=@id_cuenta_bancaria AND p.monto=@monto AND p.metodo_pago=@metodo_pago AND ISNULL(p.referencia,'')=ISNULL(@referencia,'') AND CONVERT(DATE,p.fecha_pago)=CONVERT(DATE,@fecha_pago))THROW 51506,'La clave ya fue utilizada para otra operación.',1;
        COMMIT;SELECT 1;RETURN;END;END;

        -- Bloquear primero la factura para serializar cobros desde Bancos y Facturación.
        DECLARE @id_factura INT,@saldo_factura DECIMAL(18,2),@estado_factura VARCHAR(100),
            @estado_emitida INT,@estado_pagada INT,@id_venta INT;
        SELECT @id_venta=c.id_venta FROM dbo.CUENTA_POR_COBRAR c
        JOIN dbo.VENTAS v ON v.id_venta=c.id_venta
        JOIN dbo.CLIENTE cl ON cl.id_cliente=c.id_cliente AND cl.id_cliente=v.id_cliente AND cl.id_empresa=v.id_empresa
        WHERE c.id_cuenta_cobrar=@id_cuenta_cobrar AND v.id_empresa=@id_empresa;
        IF @id_venta IS NULL THROW 51502,'La cuenta por cobrar no pertenece a la empresa.',1;
        IF (SELECT COUNT(*) FROM dbo.FACTURA WHERE id_venta=@id_venta)<>1
            THROW 51506,'La venta debe tener una única factura.',1;
        SELECT @id_factura=f.id_factura,@saldo_factura=f.saldo_pendiente,@estado_factura=e.nombre_estado
        FROM dbo.FACTURA f WITH(UPDLOCK,HOLDLOCK)
        JOIN dbo.ESTADO_FACTURA e ON e.id_estado_factura=f.id_estado_factura
        WHERE f.id_venta=@id_venta AND f.id_empresa=@id_empresa;
        IF @id_factura IS NULL OR @estado_factura<>'Emitida' OR @saldo_factura<=0
            THROW 51502,'El cobro requiere una factura emitida con saldo pendiente.',1;
        IF (SELECT COUNT(*) FROM dbo.ESTADO_FACTURA WHERE nombre_estado='Emitida')<>1
            OR (SELECT COUNT(*) FROM dbo.ESTADO_FACTURA WHERE nombre_estado='Pagada')<>1
            THROW 51508,'Configure los estados Emitida y Pagada.',1;
        SELECT @estado_emitida=id_estado_factura FROM dbo.ESTADO_FACTURA WHERE nombre_estado='Emitida';
        SELECT @estado_pagada=id_estado_factura FROM dbo.ESTADO_FACTURA WHERE nombre_estado='Pagada';

        -- 1. Validar que la cuenta bancaria exista y pertenezca a la empresa
        IF NOT EXISTS (SELECT 1 FROM dbo.CUENTA_BANCARIA WITH (UPDLOCK) WHERE id_cuenta_bancaria = @id_cuenta_bancaria AND id_empresa = @id_empresa)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 4; -- Código 4: Cuenta bancaria inválida
            RETURN;
        END;

        IF NOT EXISTS(SELECT 1 FROM dbo.CUENTA_BANCARIA b
            JOIN dbo.ESTADO e ON e.id_estado=b.id_estado
            JOIN dbo.FACTURA f ON f.id_factura=@id_factura AND f.id_empresa=b.id_empresa
            WHERE b.id_cuenta_bancaria=@id_cuenta_bancaria AND b.id_empresa=@id_empresa
                AND e.nombre_estado='Activo' AND NULLIF(TRIM(b.moneda),'') IS NOT NULL
                AND UPPER(TRIM(b.moneda))=UPPER(TRIM(f.moneda)))
            THROW 51502,'Seleccione una cuenta bancaria activa de la misma moneda de la factura.',1;

        -- 2. Validar que la cuenta por cobrar exista y el monto no supere el saldo
        DECLARE @saldo_pendiente DECIMAL(18,2);
        
        SELECT @saldo_pendiente = cpc.saldo_pendiente
        FROM dbo.CUENTA_POR_COBRAR cpc WITH (UPDLOCK)
        INNER JOIN dbo.VENTAS v ON cpc.id_venta = v.id_venta
        WHERE cpc.id_cuenta_cobrar = @id_cuenta_cobrar AND v.id_empresa = @id_empresa;

        IF @saldo_pendiente IS NULL
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 5; -- Código 5: Cuenta por cobrar no encontrada
            RETURN;
        END;

        IF @saldo_pendiente<>@saldo_factura
            THROW 51506,'El saldo de la cuenta por cobrar no coincide con la factura.',1;

        IF @monto > @saldo_pendiente
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 6; -- Código 6: El pago supera el saldo pendiente de la factura
            RETURN;
        END;

        -- 3. Insertar el pago
        INSERT INTO dbo.PAGO_CLIENTE (id_cuenta_cobrar, id_cuenta_bancaria, fecha_pago, monto, metodo_pago, referencia, id_estado, clave_operacion)
        VALUES (@id_cuenta_cobrar, @id_cuenta_bancaria, @fecha_pago, @monto, @metodo_pago, @referencia, @id_estado, @clave_operacion);
        
        DECLARE @id_pago INT = SCOPE_IDENTITY();

        -- 4. Actualizar saldo de la cuenta por cobrar
        UPDATE dbo.CUENTA_POR_COBRAR
        SET saldo_pendiente = saldo_pendiente - @monto
        WHERE id_cuenta_cobrar = @id_cuenta_cobrar;

        UPDATE dbo.FACTURA
        SET saldo_pendiente=@saldo_pendiente-@monto,
            id_estado_factura=CASE WHEN @saldo_pendiente-@monto=0 THEN @estado_pagada ELSE @estado_emitida END,
            fecha_modificacion=SYSDATETIME()
        WHERE id_factura=@id_factura AND id_empresa=@id_empresa;

        -- 5. Actualizar saldo del banco
        UPDATE dbo.CUENTA_BANCARIA
        SET saldo_actual = saldo_actual + @monto
        WHERE id_cuenta_bancaria = @id_cuenta_bancaria;

        -- 6. Generar el movimiento bancario automático
        INSERT INTO dbo.MOVIMIENTO_BANCARIO (id_cuenta_bancaria, fecha_movimiento, descripcion, referencia, tipo_movimiento, monto, origen, id_estado)
        VALUES (@id_cuenta_bancaria, CAST(@fecha_pago AS DATE), 'Pago de cliente por factura', @referencia, 'Ingreso', @monto, 'PAGO_CLIENTE', @id_estado);

        DECLARE @asiento_contable INT;
        EXEC dbo.GenerarAsientoOperacion @empresa=@id_empresa,@actor=@id_usuario,@tipo='CobroVenta',@origen=@id_pago,@asiento=@asiento_contable OUTPUT;
        -- 7. Registrar en bitácora
        DECLARE @nuevo VARCHAR(MAX) = (SELECT * FROM dbo.PAGO_CLIENTE WHERE id_pago_cliente = @id_pago FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
        INSERT INTO dbo.BITACORA (id_usuario, id_empresa, tabla_afectada, registro_id, accion, valor_anterior, valor_nuevo)
        VALUES (@id_usuario, @id_empresa, 'PAGO_CLIENTE', @id_pago, 'REGISTRAR_PAGO', NULL, @nuevo);

        COMMIT TRANSACTION;
        SELECT 1; -- Éxito
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;