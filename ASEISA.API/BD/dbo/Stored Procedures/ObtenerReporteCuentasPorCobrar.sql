
/* ============================================================================
   4. PROCEDIMIENTO DEL REPORTE DE CUENTAS POR COBRAR (VISTA, EXCEL Y PDF)
   ============================================================================ */
CREATE   PROCEDURE [dbo].[ObtenerReporteCuentasPorCobrar]
    @id_empresa         INT,
    @id_cliente         INT = NULL,
    @solo_vencidas      BIT = 0,
    @fecha_corte        DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;

    -- Sincronizar facturas a crédito emitidas antes de generar el reporte
    EXEC dbo.SincronizarCuentasPorCobrar @id_empresa = @id_empresa;

    SET @fecha_corte = ISNULL(@fecha_corte, CAST(GETDATE() AS DATE));

    SELECT
        cl.id_cliente AS IdCliente,
        cl.nombre_razon_social AS Cliente,
        cxc.id_cuenta_cobrar AS IdCuentaCobrar,
        ISNULL(f.id_factura, 0) AS IdFactura,
        COALESCE(f.numero_factura, v.numero_comprobante, CONCAT('VTA-', v.id_venta)) AS NumeroFactura,
        cxc.fecha_emision AS FechaEmision,
        cxc.fecha_vencimiento AS FechaVencimiento,
        CAST(cxc.monto_original AS DECIMAL(18,2)) AS MontoOriginal,
        CAST(cxc.monto_original - cxc.saldo_pendiente AS DECIMAL(18,2)) AS MontoPagado,
        CAST(cxc.saldo_pendiente AS DECIMAL(18,2)) AS SaldoPendiente,
        CASE
            WHEN cxc.saldo_pendiente <= 0 THEN 'Pagada'
            WHEN cxc.fecha_vencimiento < @fecha_corte THEN 'Vencida'
            ELSE 'Vigente'
        END AS EstadoVencimiento,
        CASE
            WHEN cxc.fecha_vencimiento < @fecha_corte AND cxc.saldo_pendiente > 0
                THEN DATEDIFF(DAY, cxc.fecha_vencimiento, @fecha_corte)
            ELSE 0
        END AS DiasAtraso
    FROM dbo.CUENTA_POR_COBRAR cxc
    INNER JOIN dbo.VENTAS v
        ON v.id_venta = cxc.id_venta
       AND v.id_empresa = @id_empresa
    INNER JOIN dbo.CLIENTE cl
        ON cl.id_cliente = cxc.id_cliente
       AND cl.id_cliente = v.id_cliente
       AND cl.id_empresa = v.id_empresa
    LEFT JOIN dbo.FACTURA f
        ON f.id_venta = v.id_venta
       AND f.id_empresa = v.id_empresa
    WHERE v.id_empresa = @id_empresa
      AND cxc.saldo_pendiente > 0
      AND (@id_cliente IS NULL OR cxc.id_cliente = @id_cliente)
      AND (@solo_vencidas = 0 OR cxc.fecha_vencimiento < @fecha_corte)
    ORDER BY cl.nombre_razon_social, cxc.fecha_vencimiento;
END;