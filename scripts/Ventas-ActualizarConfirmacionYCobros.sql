-- PREPARADO PARA REVISIÓN. NO EJECUTADO POR CODEX.
USE [ASEISA_BD];
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))<>N'JACP-DESKTOP130'
    OR DB_NAME()<>N'ASEISA_BD' OR DB_ID()<>5
    THROW 51000,'Instancia o base inesperada.',1;
IF @@TRANCOUNT<>0 THROW 51000,'Cierre otras transacciones antes de continuar.',1;
-- Solo definiciones de procedimientos. Sin cambios de tablas, catálogos ni datos de negocio.
BEGIN TRY
 BEGIN TRANSACTION;
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.AsegurarCuentaPorCobrarFactura
    @id_factura INT,
    @id_empresa INT,
    @id_usuario INT,
    @id_cuenta_cobrar INT = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF @@TRANCOUNT = 0 THROW 51500, ''La cuenta por cobrar requiere la transacción de confirmación o reparación.'', 1;
    EXEC dbo.ValidarActorContable @empresa=@id_empresa, @actor=@id_usuario;
    SET @id_cuenta_cobrar=NULL;
    DECLARE @venta INT,@cliente INT,@condicion VARCHAR(50),@estado VARCHAR(100),
        @total DECIMAL(18,2),@saldo DECIMAL(18,2),@emision DATETIME2(7),@vence DATETIME2(7),@activo INT;
    -- Mismo orden de bloqueo que los cobros: factura, venta y cuenta por cobrar.
    SELECT @venta=f.id_venta,@total=f.total,@saldo=f.saldo_pendiente,
        @emision=f.fecha_emision,@vence=f.fecha_vencimiento,@estado=e.nombre_estado
    FROM dbo.FACTURA f WITH(UPDLOCK,HOLDLOCK)
    JOIN dbo.ESTADO_FACTURA e ON e.id_estado_factura=f.id_estado_factura
    WHERE f.id_factura=@id_factura AND f.id_empresa=@id_empresa;
    IF @venta IS NULL OR @estado NOT IN (''Emitida'',''Pagada'')
        THROW 51502, ''La factura debe estar emitida y pertenecer a la empresa.'', 1;
    IF (SELECT COUNT(*) FROM dbo.FACTURA WITH(HOLDLOCK) WHERE id_venta=@venta)<>1
        THROW 51506, ''La venta debe tener una única factura.'', 1;
    SELECT @cliente=v.id_cliente,@condicion=TRIM(v.condicion_venta)
    FROM dbo.VENTAS v WITH(UPDLOCK,HOLDLOCK)
    JOIN dbo.CLIENTE c ON c.id_cliente=v.id_cliente AND c.id_empresa=v.id_empresa
    WHERE v.id_venta=@venta AND v.id_empresa=@id_empresa;
    IF @cliente IS NULL THROW 51502, ''La venta o su cliente no pertenecen a la empresa.'', 1;
    -- No interpretar nombres del término ni IDs numéricos como condición de venta.
    IF @condicion COLLATE Latin1_General_CI_AI IN (''Contado'',''01'') RETURN;
    IF @condicion IS NULL OR @condicion COLLATE Latin1_General_CI_AI NOT IN (''Credito'',''02'')
        THROW 51502, ''La condición de venta de la factura no es válida.'', 1;
    IF @total<=0 OR @saldo<0 OR @saldo>@total OR @vence IS NULL OR @vence<=@emision
        THROW 51502, ''Revise los importes y el vencimiento de la factura a crédito.'', 1;
    IF (SELECT COUNT(*) FROM dbo.ESTADO WHERE nombre_estado=''Activo'')<>1
        THROW 51508, ''Configure un único estado Activo.'', 1;
    SELECT @activo=id_estado FROM dbo.ESTADO WHERE nombre_estado=''Activo'';
    IF (SELECT COUNT(*) FROM dbo.CUENTA_POR_COBRAR WITH(UPDLOCK,HOLDLOCK) WHERE id_venta=@venta)>1
        THROW 51506, ''La cuenta por cobrar de la venta está duplicada.'', 1;
    SELECT @id_cuenta_cobrar=id_cuenta_cobrar
    FROM dbo.CUENTA_POR_COBRAR WITH(UPDLOCK,HOLDLOCK) WHERE id_venta=@venta;
    IF @id_cuenta_cobrar IS NOT NULL
    BEGIN
        IF NOT EXISTS(SELECT 1 FROM dbo.CUENTA_POR_COBRAR WHERE id_cuenta_cobrar=@id_cuenta_cobrar
            AND id_cliente=@cliente AND monto_original=@total AND saldo_pendiente=@saldo
            AND fecha_emision=@emision AND fecha_vencimiento=@vence AND id_estado=@activo)
            THROW 51506, ''La cuenta por cobrar existente no coincide con la factura.'', 1;
        RETURN;
    END;
    -- Una reparación automática no debe inferir saldos con abonos o ajustes previos.
    IF @estado<>''Emitida'' OR @saldo<>@total
        THROW 51506, ''La cuenta faltante requiere revisar los abonos o ajustes existentes.'', 1;
    IF EXISTS(SELECT 1 FROM dbo.NOTA_CREDITO WHERE id_factura=@id_factura)
        THROW 51506, ''Revise las notas de crédito antes de reconstruir la cuenta por cobrar.'', 1;
    IF (SELECT COUNT(*) FROM dbo.ASIENTO_CONTABLE WHERE id_empresa=@id_empresa AND tipo_origen=''Factura''
        AND numero_asiento=CONCAT(''AST-FAC-'',@id_factura))<>1
        THROW 51506, ''El reconocimiento de la factura no es único.'', 1;
    IF (SELECT COUNT(*) FROM dbo.ASIENTO_CONTABLE a JOIN dbo.ESTADO e ON e.id_estado=a.id_estado
        WHERE a.id_empresa=@id_empresa AND a.tipo_origen=''Factura''
        AND a.numero_asiento=CONCAT(''AST-FAC-'',@id_factura)
        AND e.nombre_estado IN (''Emitida'',''Contabilizado'',''Activo'')
        AND a.total_debe=@total AND a.total_haber=@total
        AND (SELECT SUM(d.debe) FROM dbo.DETALLE_ASIENTO d WHERE d.id_asiento=a.id_asiento)=@total
        AND (SELECT SUM(d.haber) FROM dbo.DETALLE_ASIENTO d WHERE d.id_asiento=a.id_asiento)=@total)<>1
        THROW 51506, ''La factura requiere un único asiento de reconocimiento cuadrado.'', 1;
    INSERT dbo.CUENTA_POR_COBRAR(id_venta,id_cliente,fecha_emision,fecha_vencimiento,monto_original,saldo_pendiente,id_estado)
    VALUES(@venta,@cliente,@emision,@vence,@total,@saldo,@activo);
    SET @id_cuenta_cobrar=CONVERT(INT,SCOPE_IDENTITY());
    INSERT dbo.BITACORA(id_usuario,id_empresa,tabla_afectada,registro_id,accion,valor_nuevo)
    VALUES(@id_usuario,@id_empresa,''CUENTA_POR_COBRAR'',CONVERT(VARCHAR(100),@id_cuenta_cobrar),''CREAR'',
        CONCAT(''Factura '',@id_factura,''; venta '',@venta));
END;
';
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.ConfirmarFactura
    @id_factura          INT,
    @id_empresa          INT,
    @id_usuario          INT,
    @version_fila        BINARY(8),
    @xml_firmado         VARBINARY(MAX),
    @huella_contenido    VARCHAR(128),
    @algoritmo_firma     VARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @id_estado_factura_borrador INT;
    DECLARE @id_estado_factura_emitida INT;
    DECLARE @id_estado_asiento_borrador INT;
    DECLARE @id_estado_asiento_emitida INT;
    DECLARE @id_estado_facturado INT;
    DECLARE @id_venta INT;
    DECLARE @id_asiento INT;
    DECLARE @id_estado_actual INT;
    DECLARE @id_cotizacion INT;
    DECLARE @id_estado_cotizacion INT;
    DECLARE @numero_factura VARCHAR(50);
    DECLARE @total DECIMAL(18, 2);
    DECLARE @suma_debe DECIMAL(18, 2);
    DECLARE @suma_haber DECIMAL(18, 2);
    DECLARE @total_debe DECIMAL(18, 2);
    DECLARE @total_haber DECIMAL(18, 2);
    DECLARE @existe BIT;
    DECLARE @version_actual BINARY(8);
    DECLARE @estado_factura_anterior VARCHAR(100);
    DECLARE @estado_asiento_anterior VARCHAR(100);
    DECLARE @valor_anterior VARCHAR(MAX);
    DECLARE @valor_nuevo VARCHAR(MAX);

    BEGIN TRY
        BEGIN TRANSACTION;
        EXEC dbo.ValidarActorContable @empresa=@id_empresa, @actor=@id_usuario;
        DECLARE @fecha_guardia_contable DATE;
        SELECT @fecha_guardia_contable=CONVERT(DATE,fecha_emision) FROM dbo.FACTURA WHERE id_factura=@id_factura AND id_empresa=@id_empresa;
        IF @fecha_guardia_contable IS NOT NULL EXEC dbo.ValidarPeriodoContable @empresa=@id_empresa,@fecha=@fecha_guardia_contable;
        SELECT @fecha_guardia_contable=fecha_asiento FROM dbo.ASIENTO_CONTABLE WHERE id_empresa=@id_empresa AND tipo_origen=''Factura'' AND numero_asiento=CONCAT(''AST-FAC-'',@id_factura);
        IF @fecha_guardia_contable IS NOT NULL EXEC dbo.ValidarPeriodoContable @empresa=@id_empresa,@fecha=@fecha_guardia_contable;


        IF @version_fila IS NULL
           OR DATALENGTH(@version_fila) <> 8
        BEGIN
            ROLLBACK TRANSACTION;

            SELECT
                8 AS Codigo,
                ''La versión de la factura es obligatoria'' AS Mensaje,
                CAST(NULL AS INT) AS IdFactura,
                CAST(NULL AS VARCHAR(50)) AS NumeroFactura,
                CAST(NULL AS VARCHAR(100)) AS Estado,
                CAST(NULL AS BINARY(8)) AS VersionFila;

            RETURN;
        END;

        SELECT @id_estado_factura_borrador = id_estado_factura
        FROM ESTADO_FACTURA
        WHERE nombre_estado = ''Borrador'';

        SELECT @id_estado_factura_emitida = id_estado_factura
        FROM ESTADO_FACTURA
        WHERE nombre_estado = ''Emitida'';

        SELECT @id_estado_asiento_borrador = id_estado
        FROM ESTADO
        WHERE nombre_estado = ''Borrador'';

        SELECT @id_estado_asiento_emitida = id_estado
        FROM ESTADO
        WHERE nombre_estado = ''Emitida'';

        SELECT @id_estado_facturado = id_estado_cotizacion
        FROM ESTADO_COTIZACION
        WHERE nombre_estado = ''Facturado'';

        IF @id_estado_factura_borrador IS NULL
           OR @id_estado_factura_emitida IS NULL
           OR @id_estado_asiento_borrador IS NULL
           OR @id_estado_asiento_emitida IS NULL
           OR @id_estado_facturado IS NULL
           OR (SELECT COUNT(*) FROM ESTADO_FACTURA WHERE nombre_estado = ''Borrador'') <> 1
           OR (SELECT COUNT(*) FROM ESTADO_FACTURA WHERE nombre_estado = ''Emitida'') <> 1
           OR (SELECT COUNT(*) FROM ESTADO WHERE nombre_estado = ''Borrador'') <> 1
           OR (SELECT COUNT(*) FROM ESTADO WHERE nombre_estado = ''Emitida'') <> 1
           OR (SELECT COUNT(*) FROM ESTADO_COTIZACION WHERE nombre_estado = ''Facturado'') <> 1
        BEGIN
            ROLLBACK TRANSACTION;

            SELECT
                7 AS Codigo,
                ''No se encontraron los estados de facturación'' AS Mensaje,
                CAST(NULL AS INT) AS IdFactura,
                CAST(NULL AS VARCHAR(50)) AS NumeroFactura,
                CAST(NULL AS VARCHAR(100)) AS Estado,
                CAST(NULL AS BINARY(8)) AS VersionFila;

            RETURN;
        END;

        SET @existe = 0;

        SELECT
            @existe = 1,
            @id_venta = f.id_venta,
            @id_estado_actual = f.id_estado_factura,
            @numero_factura = f.numero_factura,
            @total = f.total,
            @version_actual = f.version_fila,
            @estado_factura_anterior = ef.nombre_estado
        FROM dbo.FACTURA f WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN dbo.ESTADO_FACTURA ef
            ON ef.id_estado_factura = f.id_estado_factura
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
                CAST(NULL AS BINARY(8)) AS VersionFila;

            RETURN;
        END;

        IF @version_actual <> @version_fila
        BEGIN
            ROLLBACK TRANSACTION;

            SELECT
                2 AS Codigo,
                ''La factura fue modificada por otro usuario'' AS Mensaje,
                CAST(NULL AS INT) AS IdFactura,
                CAST(NULL AS VARCHAR(50)) AS NumeroFactura,
                CAST(NULL AS VARCHAR(100)) AS Estado,
                CAST(NULL AS BINARY(8)) AS VersionFila;

            RETURN;
        END;

        IF @id_estado_actual <> @id_estado_factura_borrador
        BEGIN
            ROLLBACK TRANSACTION;

            SELECT
                3 AS Codigo,
                ''La factura no está en Borrador'' AS Mensaje,
                CAST(NULL AS INT) AS IdFactura,
                CAST(NULL AS VARCHAR(50)) AS NumeroFactura,
                CAST(NULL AS VARCHAR(100)) AS Estado,
                CAST(NULL AS BINARY(8)) AS VersionFila;

            RETURN;
        END;

        SELECT @id_cotizacion = v.id_cotizacion
        FROM dbo.VENTAS v WITH (HOLDLOCK)
        WHERE v.id_venta = @id_venta
          AND v.id_empresa = @id_empresa;

        IF @id_cotizacion IS NULL
        BEGIN
            ROLLBACK TRANSACTION;

            SELECT
                4 AS Codigo,
                ''La cotización de origen no existe o no está facturada'' AS Mensaje,
                CAST(NULL AS INT) AS IdFactura,
                CAST(NULL AS VARCHAR(50)) AS NumeroFactura,
                CAST(NULL AS VARCHAR(100)) AS Estado,
                CAST(NULL AS BINARY(8)) AS VersionFila;

            RETURN;
        END;

        SELECT @id_estado_cotizacion = c.id_estado_cotizacion
        FROM dbo.COTIZACION c WITH (HOLDLOCK)
        WHERE c.id_cotizacion = @id_cotizacion
          AND c.id_empresa = @id_empresa;

        IF @id_estado_cotizacion IS NULL
           OR @id_estado_cotizacion <> @id_estado_facturado
        BEGIN
            ROLLBACK TRANSACTION;

            SELECT
                4 AS Codigo,
                ''La cotización de origen no existe o no está facturada'' AS Mensaje,
                CAST(NULL AS INT) AS IdFactura,
                CAST(NULL AS VARCHAR(50)) AS NumeroFactura,
                CAST(NULL AS VARCHAR(100)) AS Estado,
                CAST(NULL AS BINARY(8)) AS VersionFila;

            RETURN;
        END;

        SELECT
            @id_asiento = a.id_asiento,
            @total_debe = a.total_debe,
            @total_haber = a.total_haber,
            @estado_asiento_anterior = e.nombre_estado
        FROM dbo.ASIENTO_CONTABLE a WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN dbo.ESTADO e
            ON e.id_estado = a.id_estado
        WHERE a.id_empresa = @id_empresa
          AND a.tipo_origen = ''Factura''
          AND a.numero_asiento = CONCAT(''AST-FAC-'', CONVERT(VARCHAR(11), @id_factura));

        IF @id_asiento IS NULL
        BEGIN
            ROLLBACK TRANSACTION;

            SELECT
                5 AS Codigo,
                ''El asiento contable no existe'' AS Mensaje,
                CAST(NULL AS INT) AS IdFactura,
                CAST(NULL AS VARCHAR(50)) AS NumeroFactura,
                CAST(NULL AS VARCHAR(100)) AS Estado,
                CAST(NULL AS BINARY(8)) AS VersionFila;

            RETURN;
        END;

        SELECT
            @suma_debe = ISNULL(SUM(debe), 0),
            @suma_haber = ISNULL(SUM(haber), 0)
        FROM dbo.DETALLE_ASIENTO
        WHERE id_asiento = @id_asiento;

        IF @suma_debe <> @suma_haber
           OR @suma_debe <> @total
           OR @suma_haber <> @total
           OR @total_debe IS NULL
           OR @total_haber IS NULL
           OR @total_debe <> @total
           OR @total_haber <> @total
           OR @total_debe <> @total_haber
           OR @suma_debe <> @total_debe
           OR @suma_haber <> @total_haber
        BEGIN
            ROLLBACK TRANSACTION;

            SELECT
                5 AS Codigo,
                ''El asiento contable no está cuadrado'' AS Mensaje,
                CAST(NULL AS INT) AS IdFactura,
                CAST(NULL AS VARCHAR(50)) AS NumeroFactura,
                CAST(NULL AS VARCHAR(100)) AS Estado,
                CAST(NULL AS BINARY(8)) AS VersionFila;

            RETURN;
        END;

        SET @huella_contenido = NULLIF(LTRIM(RTRIM(@huella_contenido)), '''');
        SET @algoritmo_firma = NULLIF(LTRIM(RTRIM(@algoritmo_firma)), '''');

        IF @xml_firmado IS NULL
           OR DATALENGTH(@xml_firmado) = 0
           OR @huella_contenido IS NULL
           OR LEN(@huella_contenido) > 128
           OR @algoritmo_firma IS NULL
           OR LEN(@algoritmo_firma) > 100
        BEGIN
            ROLLBACK TRANSACTION;

            SELECT
                9 AS Codigo,
                ''El XML académico firmado es inválido'' AS Mensaje,
                CAST(NULL AS INT) AS IdFactura,
                CAST(NULL AS VARCHAR(50)) AS NumeroFactura,
                CAST(NULL AS VARCHAR(100)) AS Estado,
                CAST(NULL AS BINARY(8)) AS VersionFila;

            RETURN;
        END;

        IF EXISTS
        (
            SELECT 1
            FROM dbo.FACTURA_XML_ACADEMICO x
            WHERE x.id_factura = @id_factura
        )
        BEGIN
            ROLLBACK TRANSACTION;

            SELECT
                10 AS Codigo,
                ''La factura ya tiene un XML académico registrado'' AS Mensaje,
                CAST(NULL AS INT) AS IdFactura,
                CAST(NULL AS VARCHAR(50)) AS NumeroFactura,
                CAST(NULL AS VARCHAR(100)) AS Estado,
                CAST(NULL AS BINARY(8)) AS VersionFila;

            RETURN;
        END;

        SET @valor_anterior = CONCAT(
            ''{"estadoFactura":"'',
            @estado_factura_anterior,
            ''","estadoAsiento":"'',
            @estado_asiento_anterior,
            ''"}'');

        UPDATE dbo.FACTURA
        SET id_estado_factura = @id_estado_factura_emitida,
            fecha_modificacion = SYSDATETIME()
        WHERE id_factura = @id_factura
          AND id_empresa = @id_empresa;

        UPDATE dbo.ASIENTO_CONTABLE
        SET id_estado = @id_estado_asiento_emitida
        WHERE id_asiento = @id_asiento;

        SET @valor_nuevo = ''{"estadoFactura":"Emitida","estadoAsiento":"Emitida"}'';

        INSERT dbo.BITACORA
        (
            id_usuario,
            id_empresa,
            tabla_afectada,
            registro_id,
            accion,
            valor_anterior,
            valor_nuevo
        )
        VALUES
        (
            @id_usuario,
            @id_empresa,
            ''FACTURA'',
            CONVERT(VARCHAR(100), @id_factura),
            ''CONFIRMAR'',
            @valor_anterior,
            @valor_nuevo
        );

        INSERT dbo.FACTURA_XML_ACADEMICO
        (
            id_factura,
            id_empresa,
            xml_firmado,
            huella_contenido,
            algoritmo_firma
        )
        VALUES
        (
            @id_factura,
            @id_empresa,
            @xml_firmado,
            @huella_contenido,
            @algoritmo_firma
        );

        DECLARE @id_cuenta_cobrar INT;
        EXEC dbo.AsegurarCuentaPorCobrarFactura @id_factura=@id_factura, @id_empresa=@id_empresa,
            @id_usuario=@id_usuario, @id_cuenta_cobrar=@id_cuenta_cobrar OUTPUT;

        COMMIT TRANSACTION;

        SELECT
            1 AS Codigo,
            ''Factura confirmada'' AS Mensaje,
            f.id_factura AS IdFactura,
            f.numero_factura AS NumeroFactura,
            ef.nombre_estado AS Estado,
            f.version_fila AS VersionFila
        FROM dbo.FACTURA f
        INNER JOIN dbo.ESTADO_FACTURA ef
            ON ef.id_estado_factura = f.id_estado_factura
        WHERE f.id_factura = @id_factura
          AND f.id_empresa = @id_empresa;

    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH
END;';
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE [dbo].[RegistrarPagoCliente]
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
    IF @clave_operacion=''00000000-0000-0000-0000-000000000000'' THROW 51502,''La clave de operación no es válida.'',1;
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
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE [dbo].[ObtenerCuentasPorCobrar]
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
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;
