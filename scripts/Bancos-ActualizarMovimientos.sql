-- PREPARADO. NO EJECUTADO. Revise y respalde antes de aplicar personalmente.
USE [ASEISA_BD];
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))<>N'JACP-DESKTOP130' OR DB_NAME()<>N'ASEISA_BD' OR DB_ID()<>5
 THROW 51000,'Instancia o base inesperada.',1;
IF @@TRANCOUNT<>0 THROW 51000,'Cierre otras transacciones antes de continuar.',1;
-- Solo definiciones. Los cobros requieren una clave no vacía para reintentos idempotentes.
BEGIN TRY
 BEGIN TRANSACTION;
 EXEC sys.sp_executesql N'ALTER PROCEDURE [dbo].[ObtenerMovimientosBancarios]
    @id_empresa INT,
    @id_cuenta_bancaria INT = NULL, 
    @pagina INT = 1,
    @tamano_pagina INT = 10
AS
BEGIN
    SET NOCOUNT ON;

    SET @pagina=CASE WHEN @pagina IS NULL OR @pagina<1 THEN 1 ELSE @pagina END;
    SET @tamano_pagina=CASE WHEN @tamano_pagina IS NULL OR @tamano_pagina<1 THEN 10 WHEN @tamano_pagina>100 THEN 100 ELSE @tamano_pagina END;
    DECLARE @Offset BIGINT = (CONVERT(BIGINT,@pagina) - 1) * @tamano_pagina;

    -- 1. Retornar el total de registros 
    SELECT COUNT(*) 
    FROM dbo.MOVIMIENTO_BANCARIO mb WITH (NOLOCK)
    INNER JOIN dbo.CUENTA_BANCARIA cb WITH (NOLOCK) ON mb.id_cuenta_bancaria = cb.id_cuenta_bancaria
    WHERE cb.id_empresa = @id_empresa
      AND (@id_cuenta_bancaria IS NULL OR mb.id_cuenta_bancaria = @id_cuenta_bancaria);

    -- 2. Retornar los registros de la página solicitada
    SELECT 
        mb.id_movimiento_bancario AS IdMovimientoBancario,
        cb.numero_cuenta AS NumeroCuenta,
        cb.moneda AS Moneda,
        mb.fecha_movimiento AS FechaMovimiento,
        mb.tipo_movimiento AS TipoMovimiento,
        mb.monto AS Monto,
        mb.descripcion AS Descripcion,
        mb.referencia AS Referencia,
        e.nombre_estado AS Estado
    FROM dbo.MOVIMIENTO_BANCARIO mb WITH (NOLOCK)
    INNER JOIN dbo.CUENTA_BANCARIA cb WITH (NOLOCK) ON mb.id_cuenta_bancaria = cb.id_cuenta_bancaria
    INNER JOIN dbo.ESTADO e WITH (NOLOCK) ON mb.id_estado = e.id_estado
    WHERE cb.id_empresa = @id_empresa
      AND (@id_cuenta_bancaria IS NULL OR mb.id_cuenta_bancaria = @id_cuenta_bancaria)
    ORDER BY mb.fecha_movimiento DESC, mb.id_movimiento_bancario DESC -- De más reciente a más antiguo
    OFFSET @Offset ROWS FETCH NEXT @tamano_pagina ROWS ONLY;
END;';
 EXEC sys.sp_executesql N'ALTER PROCEDURE [dbo].[ObtenerCuentasPorCobrar]
    @id_empresa INT,
    @id_usuario INT
AS
BEGIN
    SET NOCOUNT ON;

    -- 1. Insertar en bitácora la acción de consulta
    INSERT INTO dbo.BITACORA (id_usuario, id_empresa, tabla_afectada, accion)
    VALUES (@id_usuario, @id_empresa, ''CUENTA_POR_COBRAR'', ''CONSULTAR_LISTADO'');

    -- 2. Retornar el listado de cuentas por cobrar con días de atraso
    SELECT 
        cpc.id_cuenta_cobrar AS IdCuentaCobrar,
        c.nombre_razon_social AS NombreCliente,
        f.numero_factura AS NumeroFactura,
        f.moneda AS Moneda,
        cpc.fecha_emision AS FechaEmision,
        cpc.fecha_vencimiento AS FechaVencimiento,
        cpc.monto_original AS MontoOriginal,
        cpc.saldo_pendiente AS SaldoPendiente,
        CASE 
            WHEN cpc.saldo_pendiente > 0 AND CAST(cpc.fecha_vencimiento AS DATE) < CAST(SYSDATETIME() AS DATE) THEN ''Atrasado''
            ELSE ''Al día''
        END AS EstadoMorosidad,
        CASE 
            WHEN CAST(cpc.fecha_vencimiento AS DATE) < CAST(SYSDATETIME() AS DATE) 
            THEN DATEDIFF(DAY, cpc.fecha_vencimiento, SYSDATETIME())
            ELSE 0 
        END AS DiasAtraso,
        e.nombre_estado AS EstadoRegistro
    FROM dbo.CUENTA_POR_COBRAR cpc WITH (NOLOCK)
    INNER JOIN dbo.CLIENTE c WITH (NOLOCK) ON cpc.id_cliente = c.id_cliente
    INNER JOIN dbo.VENTAS v WITH (NOLOCK) ON cpc.id_venta = v.id_venta
    INNER JOIN dbo.FACTURA f WITH (NOLOCK) ON v.id_venta = f.id_venta AND f.id_empresa=v.id_empresa
    INNER JOIN dbo.ESTADO e WITH (NOLOCK) ON cpc.id_estado = e.id_estado
    INNER JOIN dbo.ESTADO_FACTURA ef ON ef.id_estado_factura=f.id_estado_factura
    WHERE ef.nombre_estado=''Emitida'' AND cpc.id_cliente=v.id_cliente AND c.id_empresa = @id_empresa AND v.id_empresa = @id_empresa
      AND cpc.saldo_pendiente > 0
    ORDER BY c.nombre_razon_social ASC, cpc.fecha_vencimiento ASC;
END;';
 EXEC sys.sp_executesql N'ALTER PROCEDURE [dbo].[RegistrarPagoCliente]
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
    IF @clave_operacion IS NULL OR @clave_operacion=''00000000-0000-0000-0000-000000000000'' THROW 51502,''La clave de operación no es válida.'',1;
    IF @monto IS NULL OR @monto<=0 THROW 51502,''El pago requiere un monto positivo.'',1;
    SET @id_estado=(SELECT id_estado FROM dbo.ESTADO WHERE nombre_estado=''Activo'');
    IF @id_estado IS NULL THROW 51508,''Configure el estado Activo.'',1;

    BEGIN TRY
        BEGIN TRANSACTION;
        EXEC dbo.ValidarActorContable @empresa=@id_empresa,@actor=@id_usuario;
        IF @clave_operacion IS NOT NULL BEGIN
        DECLARE @lock_cobro INT,@recurso_cobro NVARCHAR(255)=CONCAT(''COBRO-'',CONVERT(VARCHAR(36),@clave_operacion));
        EXEC @lock_cobro=sys.sp_getapplock @Resource=@recurso_cobro,@LockMode=''Exclusive'',@LockOwner=''Transaction'',@LockTimeout=8000;
        IF @lock_cobro<0 THROW 51509,''No fue posible bloquear el cobro.'',1;
        IF EXISTS(SELECT 1 FROM dbo.PAGO_CLIENTE WHERE clave_operacion=@clave_operacion) BEGIN
        IF NOT EXISTS(SELECT 1 FROM dbo.PAGO_CLIENTE p JOIN dbo.CUENTA_POR_COBRAR c ON c.id_cuenta_cobrar=p.id_cuenta_cobrar JOIN dbo.VENTAS v ON v.id_venta=c.id_venta WHERE p.clave_operacion=@clave_operacion AND v.id_empresa=@id_empresa AND p.id_cuenta_cobrar=@id_cuenta_cobrar AND p.id_cuenta_bancaria=@id_cuenta_bancaria AND p.monto=@monto AND p.metodo_pago=@metodo_pago AND ISNULL(p.referencia,'''')=ISNULL(@referencia,'''') AND CONVERT(DATE,p.fecha_pago)=CONVERT(DATE,@fecha_pago))THROW 51506,''La clave ya fue utilizada para otra operación.'',1;
        COMMIT;SELECT 1;RETURN;END;END;

        -- Bloquear primero la factura para serializar cobros desde Bancos y Facturación.
        DECLARE @id_factura INT,@saldo_factura DECIMAL(18,2),@estado_factura VARCHAR(100),
            @estado_emitida INT,@estado_pagada INT,@id_venta INT;
        SELECT @id_venta=c.id_venta FROM dbo.CUENTA_POR_COBRAR c
        JOIN dbo.VENTAS v ON v.id_venta=c.id_venta
        JOIN dbo.CLIENTE cl ON cl.id_cliente=c.id_cliente AND cl.id_cliente=v.id_cliente AND cl.id_empresa=v.id_empresa
        WHERE c.id_cuenta_cobrar=@id_cuenta_cobrar AND v.id_empresa=@id_empresa;
        IF @id_venta IS NULL THROW 51502,''La cuenta por cobrar no pertenece a la empresa.'',1;
        IF (SELECT COUNT(*) FROM dbo.FACTURA WHERE id_venta=@id_venta)<>1
            THROW 51506,''La venta debe tener una única factura.'',1;
        SELECT @id_factura=f.id_factura,@saldo_factura=f.saldo_pendiente,@estado_factura=e.nombre_estado
        FROM dbo.FACTURA f WITH(UPDLOCK,HOLDLOCK)
        JOIN dbo.ESTADO_FACTURA e ON e.id_estado_factura=f.id_estado_factura
        WHERE f.id_venta=@id_venta AND f.id_empresa=@id_empresa;
        IF @id_factura IS NULL OR @estado_factura<>''Emitida'' OR @saldo_factura<=0
            THROW 51502,''El cobro requiere una factura emitida con saldo pendiente.'',1;
        IF (SELECT COUNT(*) FROM dbo.ESTADO_FACTURA WHERE nombre_estado=''Emitida'')<>1
            OR (SELECT COUNT(*) FROM dbo.ESTADO_FACTURA WHERE nombre_estado=''Pagada'')<>1
            THROW 51508,''Configure los estados Emitida y Pagada.'',1;
        SELECT @estado_emitida=id_estado_factura FROM dbo.ESTADO_FACTURA WHERE nombre_estado=''Emitida'';
        SELECT @estado_pagada=id_estado_factura FROM dbo.ESTADO_FACTURA WHERE nombre_estado=''Pagada'';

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
                AND e.nombre_estado=''Activo'' AND NULLIF(TRIM(b.moneda),'''') IS NOT NULL
                AND UPPER(TRIM(b.moneda))=UPPER(TRIM(f.moneda)))
            THROW 51502,''Seleccione una cuenta bancaria activa de la misma moneda de la factura.'',1;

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
            THROW 51506,''El saldo de la cuenta por cobrar no coincide con la factura.'',1;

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
        VALUES (@id_cuenta_bancaria, CAST(@fecha_pago AS DATE), ''Pago de cliente por factura'', @referencia, ''Ingreso'', @monto, ''PAGO_CLIENTE'', @id_estado);

        DECLARE @asiento_contable INT;
        EXEC dbo.GenerarAsientoOperacion @empresa=@id_empresa,@actor=@id_usuario,@tipo=''CobroVenta'',@origen=@id_pago,@asiento=@asiento_contable OUTPUT;
        -- 7. Registrar en bitácora
        DECLARE @nuevo VARCHAR(MAX) = (SELECT * FROM dbo.PAGO_CLIENTE WHERE id_pago_cliente = @id_pago FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
        INSERT INTO dbo.BITACORA (id_usuario, id_empresa, tabla_afectada, registro_id, accion, valor_anterior, valor_nuevo)
        VALUES (@id_usuario, @id_empresa, ''PAGO_CLIENTE'', @id_pago, ''REGISTRAR_PAGO'', NULL, @nuevo);

        COMMIT TRANSACTION;
        SELECT 1; -- Éxito
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;';
 EXEC sys.sp_executesql N'ALTER PROCEDURE dbo.RegistrarPagoFactura
    @id_factura  INT,
    @id_empresa  INT,
    @monto       DECIMAL(18, 2),
    @metodo_pago VARCHAR(50),
    @id_usuario INT,
    @clave_operacion UNIQUEIDENTIFIER=NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF @clave_operacion IS NULL OR @clave_operacion=''00000000-0000-0000-0000-000000000000'' THROW 51502,''La clave de operación no es válida.'',1;

    DECLARE @id_estado_factura_emitida INT;
    DECLARE @id_estado_factura_pagada INT;
    DECLARE @id_estado_activo INT;
    DECLARE @id_venta INT;
    DECLARE @id_cliente INT;
    DECLARE @id_estado_actual INT;
    DECLARE @id_cuenta_cobrar INT;
    DECLARE @id_pago_cliente INT;
    DECLARE @cantidad_facturas INT;
    DECLARE @cantidad_cxc INT;
    DECLARE @existe BIT;
    DECLARE @numero_factura VARCHAR(50);
    DECLARE @saldo_factura DECIMAL(18, 2);
    DECLARE @saldo_cxc DECIMAL(18, 2);
    DECLARE @total DECIMAL(18, 2);
    DECLARE @fecha_emision DATETIME2(7);
    DECLARE @fecha_vencimiento DATETIME2(7);
    DECLARE @saldo_nuevo DECIMAL(18, 2);
    DECLARE @metodo VARCHAR(50);
    DECLARE @id_estado_factura_destino INT;
    DECLARE @nombre_estado_destino VARCHAR(100);

    BEGIN TRY
        BEGIN TRANSACTION;
        EXEC dbo.ValidarActorContable @empresa=@id_empresa,@actor=@id_usuario;
        IF @clave_operacion IS NOT NULL BEGIN
        DECLARE @lock_cobro INT,@recurso_cobro NVARCHAR(255)=CONCAT(''COBRO-'',CONVERT(VARCHAR(36),@clave_operacion));
        EXEC @lock_cobro=sys.sp_getapplock @Resource=@recurso_cobro,@LockMode=''Exclusive'',@LockOwner=''Transaction'',@LockTimeout=8000;
        IF @lock_cobro<0 THROW 51509,''No fue posible bloquear el cobro.'',1;
        IF EXISTS(SELECT 1 FROM dbo.PAGO_CLIENTE WHERE clave_operacion=@clave_operacion) BEGIN
        IF NOT EXISTS(SELECT 1 FROM dbo.PAGO_CLIENTE p JOIN dbo.CUENTA_POR_COBRAR c ON c.id_cuenta_cobrar=p.id_cuenta_cobrar JOIN dbo.FACTURA f ON f.id_venta=c.id_venta WHERE p.clave_operacion=@clave_operacion AND f.id_empresa=@id_empresa AND f.id_factura=@id_factura AND p.monto=@monto AND p.metodo_pago=TRIM(@metodo_pago) AND p.id_cuenta_bancaria IS NULL)THROW 51506,''La clave ya fue utilizada para otra operación.'',1;
        COMMIT;
        SELECT 1 Codigo,''Pago ya confirmado'' Mensaje,f.id_factura IdFactura,f.numero_factura NumeroFactura,e.nombre_estado Estado,f.saldo_pendiente SaldoPendiente,p.id_pago_cliente IdPagoCliente,f.version_fila VersionFila FROM dbo.PAGO_CLIENTE p JOIN dbo.CUENTA_POR_COBRAR c ON c.id_cuenta_cobrar=p.id_cuenta_cobrar JOIN dbo.FACTURA f ON f.id_venta=c.id_venta JOIN dbo.ESTADO_FACTURA e ON e.id_estado_factura=f.id_estado_factura WHERE p.clave_operacion=@clave_operacion AND f.id_factura=@id_factura AND f.id_empresa=@id_empresa;
        RETURN;END;END;

        SET @metodo = NULLIF(LTRIM(RTRIM(@metodo_pago)), '''');

        IF @metodo IS NULL
        BEGIN
            ROLLBACK TRANSACTION;

            SELECT
                5 AS Codigo,
                ''Por favor, rellene los campos obligatorios'' AS Mensaje,
                CAST(NULL AS INT) AS IdFactura,
                CAST(NULL AS VARCHAR(50)) AS NumeroFactura,
                CAST(NULL AS VARCHAR(100)) AS Estado,
                CAST(NULL AS DECIMAL(18, 2)) AS SaldoPendiente,
                CAST(NULL AS INT) AS IdPagoCliente,
                CAST(NULL AS BINARY(8)) AS VersionFila;

            RETURN;
        END;

        IF @monto IS NULL
           OR @monto <= 0
        BEGIN
            ROLLBACK TRANSACTION;

            SELECT
                5 AS Codigo,
                ''Por favor, rellene los campos obligatorios'' AS Mensaje,
                CAST(NULL AS INT) AS IdFactura,
                CAST(NULL AS VARCHAR(50)) AS NumeroFactura,
                CAST(NULL AS VARCHAR(100)) AS Estado,
                CAST(NULL AS DECIMAL(18, 2)) AS SaldoPendiente,
                CAST(NULL AS INT) AS IdPagoCliente,
                CAST(NULL AS BINARY(8)) AS VersionFila;

            RETURN;
        END;

        SELECT @id_estado_factura_emitida = id_estado_factura
        FROM dbo.ESTADO_FACTURA
        WHERE nombre_estado = N''Emitida'';

        SELECT @id_estado_factura_pagada = id_estado_factura
        FROM dbo.ESTADO_FACTURA
        WHERE nombre_estado = N''Pagada'';

        SELECT @id_estado_activo = id_estado
        FROM dbo.ESTADO
        WHERE nombre_estado = N''Activo'';

        IF @id_estado_factura_emitida IS NULL
           OR @id_estado_factura_pagada IS NULL
           OR @id_estado_activo IS NULL
           OR (SELECT COUNT(*) FROM dbo.ESTADO_FACTURA WHERE nombre_estado = N''Emitida'') <> 1
           OR (SELECT COUNT(*) FROM dbo.ESTADO_FACTURA WHERE nombre_estado = N''Pagada'') <> 1
           OR (SELECT COUNT(*) FROM dbo.ESTADO WHERE nombre_estado = N''Activo'') <> 1
        BEGIN
            ROLLBACK TRANSACTION;

            SELECT
                7 AS Codigo,
                ''No se encontraron los estados de facturación'' AS Mensaje,
                CAST(NULL AS INT) AS IdFactura,
                CAST(NULL AS VARCHAR(50)) AS NumeroFactura,
                CAST(NULL AS VARCHAR(100)) AS Estado,
                CAST(NULL AS DECIMAL(18, 2)) AS SaldoPendiente,
                CAST(NULL AS INT) AS IdPagoCliente,
                CAST(NULL AS BINARY(8)) AS VersionFila;

            RETURN;
        END;

        SET @existe = 0;

        SELECT
            @existe = 1,
            @id_venta = f.id_venta,
            @id_estado_actual = f.id_estado_factura,
            @numero_factura = f.numero_factura,
            @saldo_factura = f.saldo_pendiente,
            @total = f.total,
            @fecha_emision = f.fecha_emision,
            @fecha_vencimiento = f.fecha_vencimiento
        FROM dbo.FACTURA f WITH (UPDLOCK, HOLDLOCK)
        WHERE f.id_factura = @id_factura
          AND f.id_empresa = @id_empresa;

        IF @existe = 0
        BEGIN
            ROLLBACK TRANSACTION;

            SELECT
                0 AS Codigo,
                ''La factura no existe'' AS Mensaje,
                CAST(NULL AS INT) AS IdFactura,
                CAST(NULL AS VARCHAR(50)) AS NumeroFactura,
                CAST(NULL AS VARCHAR(100)) AS Estado,
                CAST(NULL AS DECIMAL(18, 2)) AS SaldoPendiente,
                CAST(NULL AS INT) AS IdPagoCliente,
                CAST(NULL AS BINARY(8)) AS VersionFila;

            RETURN;
        END;

        IF @saldo_factura IS NULL
           OR @saldo_factura <= 0
        BEGIN
            ROLLBACK TRANSACTION;

            SELECT
                4 AS Codigo,
                ''Esta factura no cuenta con saldo pendiente'' AS Mensaje,
                CAST(NULL AS INT) AS IdFactura,
                CAST(NULL AS VARCHAR(50)) AS NumeroFactura,
                CAST(NULL AS VARCHAR(100)) AS Estado,
                CAST(NULL AS DECIMAL(18, 2)) AS SaldoPendiente,
                CAST(NULL AS INT) AS IdPagoCliente,
                CAST(NULL AS BINARY(8)) AS VersionFila;

            RETURN;
        END;

        IF @id_estado_actual <> @id_estado_factura_emitida
        BEGIN
            ROLLBACK TRANSACTION;

            SELECT
                9 AS Codigo,
                ''Solo se pueden registrar pagos de facturas Emitida'' AS Mensaje,
                CAST(NULL AS INT) AS IdFactura,
                CAST(NULL AS VARCHAR(50)) AS NumeroFactura,
                CAST(NULL AS VARCHAR(100)) AS Estado,
                CAST(NULL AS DECIMAL(18, 2)) AS SaldoPendiente,
                CAST(NULL AS INT) AS IdPagoCliente,
                CAST(NULL AS BINARY(8)) AS VersionFila;

            RETURN;
        END;

        IF @monto > @saldo_factura
        BEGIN
            ROLLBACK TRANSACTION;

            SELECT
                6 AS Codigo,
                ''El monto no puede ser mayor al saldo pendiente'' AS Mensaje,
                CAST(NULL AS INT) AS IdFactura,
                CAST(NULL AS VARCHAR(50)) AS NumeroFactura,
                CAST(NULL AS VARCHAR(100)) AS Estado,
                CAST(NULL AS DECIMAL(18, 2)) AS SaldoPendiente,
                CAST(NULL AS INT) AS IdPagoCliente,
                CAST(NULL AS BINARY(8)) AS VersionFila;

            RETURN;
        END;

        SELECT @cantidad_facturas = COUNT(*)
        FROM dbo.FACTURA WITH (HOLDLOCK)
        WHERE id_venta = @id_venta;

        IF @cantidad_facturas <> 1
        BEGIN
            ROLLBACK TRANSACTION;

            SELECT
                8 AS Codigo,
                ''La venta de la factura no es única'' AS Mensaje,
                CAST(NULL AS INT) AS IdFactura,
                CAST(NULL AS VARCHAR(50)) AS NumeroFactura,
                CAST(NULL AS VARCHAR(100)) AS Estado,
                CAST(NULL AS DECIMAL(18, 2)) AS SaldoPendiente,
                CAST(NULL AS INT) AS IdPagoCliente,
                CAST(NULL AS BINARY(8)) AS VersionFila;

            RETURN;
        END;

        SELECT @id_cliente = v.id_cliente
        FROM dbo.VENTAS v WITH (HOLDLOCK)
        WHERE v.id_venta = @id_venta
          AND v.id_empresa = @id_empresa;

        IF @id_cliente IS NULL
        BEGIN
            ROLLBACK TRANSACTION;

            SELECT
                0 AS Codigo,
                ''La factura no existe'' AS Mensaje,
                CAST(NULL AS INT) AS IdFactura,
                CAST(NULL AS VARCHAR(50)) AS NumeroFactura,
                CAST(NULL AS VARCHAR(100)) AS Estado,
                CAST(NULL AS DECIMAL(18, 2)) AS SaldoPendiente,
                CAST(NULL AS INT) AS IdPagoCliente,
                CAST(NULL AS BINARY(8)) AS VersionFila;

            RETURN;
        END;

        SELECT @cantidad_cxc = COUNT(*)
        FROM dbo.CUENTA_POR_COBRAR WITH (UPDLOCK, HOLDLOCK)
        WHERE id_venta = @id_venta;

        IF @cantidad_cxc > 1
        BEGIN
            ROLLBACK TRANSACTION;

            SELECT
                8 AS Codigo,
                ''La cuenta por cobrar de la venta no es única'' AS Mensaje,
                CAST(NULL AS INT) AS IdFactura,
                CAST(NULL AS VARCHAR(50)) AS NumeroFactura,
                CAST(NULL AS VARCHAR(100)) AS Estado,
                CAST(NULL AS DECIMAL(18, 2)) AS SaldoPendiente,
                CAST(NULL AS INT) AS IdPagoCliente,
                CAST(NULL AS BINARY(8)) AS VersionFila;

            RETURN;
        END;

        IF @cantidad_cxc = 1
        BEGIN
            SELECT
                @id_cuenta_cobrar = cxc.id_cuenta_cobrar,
                @saldo_cxc = cxc.saldo_pendiente
            FROM dbo.CUENTA_POR_COBRAR cxc WITH (UPDLOCK, HOLDLOCK)
            WHERE cxc.id_venta = @id_venta;

            IF @saldo_cxc <> @saldo_factura
            BEGIN
                ROLLBACK TRANSACTION;

                SELECT
                    10 AS Codigo,
                    ''El saldo de la cuenta por cobrar no coincide con el de la factura'' AS Mensaje,
                    CAST(NULL AS INT) AS IdFactura,
                    CAST(NULL AS VARCHAR(50)) AS NumeroFactura,
                    CAST(NULL AS VARCHAR(100)) AS Estado,
                    CAST(NULL AS DECIMAL(18, 2)) AS SaldoPendiente,
                    CAST(NULL AS INT) AS IdPagoCliente,
                    CAST(NULL AS BINARY(8)) AS VersionFila;

                RETURN;
            END;
        END;
        ELSE
        BEGIN
            IF @fecha_emision IS NULL
               OR @fecha_vencimiento IS NULL
            BEGIN
                ROLLBACK TRANSACTION;

                SELECT
                    11 AS Codigo,
                    ''La factura no tiene fechas de emisión y vencimiento para crear la cuenta por cobrar'' AS Mensaje,
                    CAST(NULL AS INT) AS IdFactura,
                    CAST(NULL AS VARCHAR(50)) AS NumeroFactura,
                    CAST(NULL AS VARCHAR(100)) AS Estado,
                    CAST(NULL AS DECIMAL(18, 2)) AS SaldoPendiente,
                    CAST(NULL AS INT) AS IdPagoCliente,
                    CAST(NULL AS BINARY(8)) AS VersionFila;

                RETURN;
            END;

            INSERT dbo.CUENTA_POR_COBRAR
            (
                id_venta,
                id_cliente,
                fecha_emision,
                fecha_vencimiento,
                monto_original,
                saldo_pendiente,
                id_estado
            )
            VALUES
            (
                @id_venta,
                @id_cliente,
                @fecha_emision,
                @fecha_vencimiento,
                @total,
                @saldo_factura,
                @id_estado_activo
            );

            SET @id_cuenta_cobrar = CONVERT(INT, SCOPE_IDENTITY());
        END;

        SET @saldo_nuevo = @saldo_factura - @monto;

        IF @saldo_nuevo = 0
        BEGIN
            SET @id_estado_factura_destino = @id_estado_factura_pagada;
            SET @nombre_estado_destino = N''Pagada'';
        END;
        ELSE
        BEGIN
            SET @id_estado_factura_destino = @id_estado_factura_emitida;
            SET @nombre_estado_destino = N''Emitida'';
        END;

        INSERT dbo.PAGO_CLIENTE
        (
            id_cuenta_cobrar,
            id_cuenta_bancaria,
            fecha_pago,
            monto,
            metodo_pago,
            referencia,
            id_estado, clave_operacion
        )
        VALUES
        (
            @id_cuenta_cobrar,
            NULL,
            SYSDATETIME(),
            @monto,
            @metodo,
            NULL,
            @id_estado_activo, @clave_operacion
        );

        SET @id_pago_cliente = CONVERT(INT, SCOPE_IDENTITY());

        UPDATE dbo.FACTURA
        SET saldo_pendiente = @saldo_nuevo,
            id_estado_factura = @id_estado_factura_destino,
            fecha_modificacion = SYSDATETIME()
        WHERE id_factura = @id_factura
          AND id_empresa = @id_empresa;

        UPDATE dbo.CUENTA_POR_COBRAR
        SET saldo_pendiente = @saldo_nuevo
        WHERE id_cuenta_cobrar = @id_cuenta_cobrar;

        DECLARE @asiento_cobro INT;
        EXEC dbo.GenerarAsientoOperacion @empresa=@id_empresa,@actor=@id_usuario,@tipo=''CobroVenta'',@origen=@id_pago_cliente,@asiento=@asiento_cobro OUTPUT;
        INSERT dbo.BITACORA(id_empresa,id_usuario,tabla_afectada,registro_id,accion,valor_nuevo)VALUES(@id_empresa,@id_usuario,''PAGO_CLIENTE'',CONVERT(VARCHAR(100),@id_pago_cliente),''REGISTRAR_PAGO_FACTURA'',CONCAT(''Factura '',@id_factura,''; asiento '',@asiento_cobro));
        COMMIT TRANSACTION;

        SELECT
            1 AS Codigo,
            ''Pago registrado'' AS Mensaje,
            f.id_factura AS IdFactura,
            f.numero_factura AS NumeroFactura,
            @nombre_estado_destino AS Estado,
            f.saldo_pendiente AS SaldoPendiente,
            @id_pago_cliente AS IdPagoCliente,
            f.version_fila AS VersionFila
        FROM dbo.FACTURA f
        WHERE f.id_factura = @id_factura
          AND f.id_empresa = @id_empresa;

    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH
END;
';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;
