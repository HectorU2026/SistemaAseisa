
/* ============================================================================
   2. PROCEDIMIENTO DE SINCRONIZACIÓN AUTOMÁTICA DE FACTURAS A CRÉDITO -> CXC
   ============================================================================ */
CREATE   PROCEDURE [dbo].[SincronizarCuentasPorCobrar]
    @id_empresa INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @id_estado_activo INT = COALESCE(
        (SELECT TOP 1 id_estado FROM dbo.ESTADO WHERE nombre_estado = 'Activo' ORDER BY id_estado),
        (SELECT TOP 1 id_estado FROM dbo.ESTADO ORDER BY id_estado)
    );

    -- 2.1 Registrar en CUENTA_POR_COBRAR las facturas emitidas a crédito que aún no existan en CxC
    INSERT INTO dbo.CUENTA_POR_COBRAR (
        id_venta,
        id_cliente,
        fecha_emision,
        fecha_vencimiento,
        monto_original,
        saldo_pendiente,
        id_estado
    )
    SELECT
        v.id_venta,
        v.id_cliente,
        f.fecha_emision,
        COALESCE(
            f.fecha_vencimiento,
            DATEADD(DAY, ISNULL(tp.dias_credito, 30), f.fecha_emision)
        ) AS fecha_vencimiento,
        f.total,
        f.saldo_pendiente,
        @id_estado_activo
    FROM dbo.FACTURA f
    INNER JOIN dbo.ESTADO_FACTURA ef
        ON ef.id_estado_factura = f.id_estado_factura
    INNER JOIN dbo.VENTAS v
        ON v.id_venta = f.id_venta
       AND v.id_empresa = f.id_empresa
    INNER JOIN dbo.CLIENTE c
        ON c.id_cliente = v.id_cliente
       AND c.id_empresa = v.id_empresa
    LEFT JOIN dbo.TERMINO_PAGO tp
        ON tp.id_termino_pago = f.id_termino_pago
    WHERE f.id_empresa = @id_empresa
      AND ef.nombre_estado IN ('Emitida', 'Pagada Parcial')
      AND (
            LTRIM(RTRIM(ISNULL(v.condicion_venta, ''))) COLLATE Latin1_General_CI_AI LIKE 'Credito%'
            OR LTRIM(RTRIM(ISNULL(v.condicion_venta, ''))) = '02'
          )
      AND f.saldo_pendiente > 0
      AND NOT EXISTS (
            SELECT 1
            FROM dbo.CUENTA_POR_COBRAR cxc
            WHERE cxc.id_venta = v.id_venta
          );

    -- 2.2 Mantener sincronizado el saldo pendiente y vencimiento si la factura cambió
    UPDATE cxc
    SET cxc.saldo_pendiente   = f.saldo_pendiente,
        cxc.monto_original    = f.total,
        cxc.fecha_vencimiento = COALESCE(
            f.fecha_vencimiento,
            cxc.fecha_vencimiento,
            DATEADD(DAY, 30, f.fecha_emision)
        )
    FROM dbo.CUENTA_POR_COBRAR cxc
    INNER JOIN dbo.VENTAS v
        ON v.id_venta = cxc.id_venta
    INNER JOIN dbo.FACTURA f
        ON f.id_venta = v.id_venta
       AND f.id_empresa = v.id_empresa
    WHERE v.id_empresa = @id_empresa
      AND (cxc.saldo_pendiente <> f.saldo_pendiente OR cxc.monto_original <> f.total);
END;