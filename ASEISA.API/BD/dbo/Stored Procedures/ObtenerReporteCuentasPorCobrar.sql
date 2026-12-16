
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
    IF @id_empresa IS NULL OR @id_empresa<=0 THROW 51501,'Contexto empresarial no válido.',1;
    -- Saldos actuales: fecha_corte sólo es referencia de vencimiento, no saldo histórico.


    -- No multiplicar obligaciones si hay datos históricos ambiguos; no repararlos al leer.
    IF EXISTS(SELECT 1 FROM dbo.CUENTA_POR_COBRAR x JOIN dbo.VENTAS v ON v.id_venta=x.id_venta
              WHERE v.id_empresa=@id_empresa GROUP BY x.id_venta HAVING COUNT(*)>1)
       OR EXISTS(SELECT 1 FROM dbo.FACTURA f WHERE f.id_empresa=@id_empresa
                 AND EXISTS(SELECT 1 FROM dbo.CUENTA_POR_COBRAR x WHERE x.id_venta=f.id_venta)
                 GROUP BY f.id_venta HAVING COUNT(*)>1)
       THROW 51506,'Las obligaciones requieren una revisión de integridad.',1;

    SET @fecha_corte = ISNULL(@fecha_corte, CAST(GETDATE() AS DATE));

    SELECT
        f.moneda AS Moneda,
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
    FROM dbo.CUENTA_POR_COBRAR cxc WITH (READCOMMITTEDLOCK)
    INNER JOIN dbo.VENTAS v WITH (READCOMMITTEDLOCK)
        ON v.id_venta = cxc.id_venta
       AND v.id_empresa = @id_empresa
    INNER JOIN dbo.CLIENTE cl WITH (READCOMMITTEDLOCK)
        ON cl.id_cliente = cxc.id_cliente
       AND cl.id_cliente = v.id_cliente
       AND cl.id_empresa = v.id_empresa
    INNER JOIN dbo.FACTURA f WITH (READCOMMITTEDLOCK)
        ON f.id_venta = v.id_venta
       AND f.id_empresa = v.id_empresa
    INNER JOIN dbo.ESTADO_FACTURA ef ON ef.id_estado_factura=f.id_estado_factura
    INNER JOIN dbo.ESTADO ec ON ec.id_estado=cxc.id_estado
    WHERE ef.nombre_estado IN ('Emitida','Pagada Parcial')
      AND ec.nombre_estado='Activo' AND v.id_empresa = @id_empresa
      AND cxc.saldo_pendiente > 0
      AND (@id_cliente IS NULL OR cxc.id_cliente = @id_cliente)
      AND (@solo_vencidas = 0 OR cxc.fecha_vencimiento < @fecha_corte)
    ORDER BY cl.nombre_razon_social, cxc.fecha_vencimiento;
END;