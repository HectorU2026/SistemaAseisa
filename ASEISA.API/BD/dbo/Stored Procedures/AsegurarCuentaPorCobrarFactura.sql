CREATE PROCEDURE dbo.AsegurarCuentaPorCobrarFactura
    @id_factura INT,
    @id_empresa INT,
    @id_usuario INT,
    @id_cuenta_cobrar INT = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF @@TRANCOUNT = 0 THROW 51500, 'La cuenta por cobrar requiere la transacción de confirmación o reparación.', 1;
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
    IF @venta IS NULL OR @estado NOT IN ('Emitida','Pagada')
        THROW 51502, 'La factura debe estar emitida y pertenecer a la empresa.', 1;
    IF (SELECT COUNT(*) FROM dbo.FACTURA WITH(HOLDLOCK) WHERE id_venta=@venta)<>1
        THROW 51506, 'La venta debe tener una única factura.', 1;
    SELECT @cliente=v.id_cliente,@condicion=TRIM(v.condicion_venta)
    FROM dbo.VENTAS v WITH(UPDLOCK,HOLDLOCK)
    JOIN dbo.CLIENTE c ON c.id_cliente=v.id_cliente AND c.id_empresa=v.id_empresa
    WHERE v.id_venta=@venta AND v.id_empresa=@id_empresa;
    IF @cliente IS NULL THROW 51502, 'La venta o su cliente no pertenecen a la empresa.', 1;
    -- No interpretar nombres del término ni IDs numéricos como condición de venta.
    IF @condicion COLLATE Latin1_General_CI_AI IN ('Contado','01') RETURN;
    IF @condicion IS NULL OR @condicion COLLATE Latin1_General_CI_AI NOT IN ('Credito','02')
        THROW 51502, 'La condición de venta de la factura no es válida.', 1;
    IF @total<=0 OR @saldo<0 OR @saldo>@total OR @vence IS NULL OR @vence<=@emision
        THROW 51502, 'Revise los importes y el vencimiento de la factura a crédito.', 1;
    IF (SELECT COUNT(*) FROM dbo.ESTADO WHERE nombre_estado='Activo')<>1
        THROW 51508, 'Configure un único estado Activo.', 1;
    SELECT @activo=id_estado FROM dbo.ESTADO WHERE nombre_estado='Activo';
    IF (SELECT COUNT(*) FROM dbo.CUENTA_POR_COBRAR WITH(UPDLOCK,HOLDLOCK) WHERE id_venta=@venta)>1
        THROW 51506, 'La cuenta por cobrar de la venta está duplicada.', 1;
    SELECT @id_cuenta_cobrar=id_cuenta_cobrar
    FROM dbo.CUENTA_POR_COBRAR WITH(UPDLOCK,HOLDLOCK) WHERE id_venta=@venta;
    IF @id_cuenta_cobrar IS NOT NULL
    BEGIN
        IF NOT EXISTS(SELECT 1 FROM dbo.CUENTA_POR_COBRAR WHERE id_cuenta_cobrar=@id_cuenta_cobrar
            AND id_cliente=@cliente AND monto_original=@total AND saldo_pendiente=@saldo
            AND fecha_emision=@emision AND fecha_vencimiento=@vence AND id_estado=@activo)
            THROW 51506, 'La cuenta por cobrar existente no coincide con la factura.', 1;
        RETURN;
    END;
    -- Una reparación automática no debe inferir saldos con abonos o ajustes previos.
    IF @estado<>'Emitida' OR @saldo<>@total
        THROW 51506, 'La cuenta faltante requiere revisar los abonos o ajustes existentes.', 1;
    IF EXISTS(SELECT 1 FROM dbo.NOTA_CREDITO WHERE id_factura=@id_factura)
        THROW 51506, 'Revise las notas de crédito antes de reconstruir la cuenta por cobrar.', 1;
    IF (SELECT COUNT(*) FROM dbo.ASIENTO_CONTABLE WHERE id_empresa=@id_empresa AND tipo_origen='Factura'
        AND numero_asiento=CONCAT('AST-FAC-',@id_factura))<>1
        THROW 51506, 'El reconocimiento de la factura no es único.', 1;
    IF (SELECT COUNT(*) FROM dbo.ASIENTO_CONTABLE a JOIN dbo.ESTADO e ON e.id_estado=a.id_estado
        WHERE a.id_empresa=@id_empresa AND a.tipo_origen='Factura'
        AND a.numero_asiento=CONCAT('AST-FAC-',@id_factura)
        AND e.nombre_estado IN ('Emitida','Contabilizado','Activo')
        AND a.total_debe=@total AND a.total_haber=@total
        AND (SELECT SUM(d.debe) FROM dbo.DETALLE_ASIENTO d WHERE d.id_asiento=a.id_asiento)=@total
        AND (SELECT SUM(d.haber) FROM dbo.DETALLE_ASIENTO d WHERE d.id_asiento=a.id_asiento)=@total)<>1
        THROW 51506, 'La factura requiere un único asiento de reconocimiento cuadrado.', 1;
    INSERT dbo.CUENTA_POR_COBRAR(id_venta,id_cliente,fecha_emision,fecha_vencimiento,monto_original,saldo_pendiente,id_estado)
    VALUES(@venta,@cliente,@emision,@vence,@total,@saldo,@activo);
    SET @id_cuenta_cobrar=CONVERT(INT,SCOPE_IDENTITY());
    INSERT dbo.BITACORA(id_usuario,id_empresa,tabla_afectada,registro_id,accion,valor_nuevo)
    VALUES(@id_usuario,@id_empresa,'CUENTA_POR_COBRAR',CONVERT(VARCHAR(100),@id_cuenta_cobrar),'CREAR',
        CONCAT('Factura ',@id_factura,'; venta ',@venta));
END;
