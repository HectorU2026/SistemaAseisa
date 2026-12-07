
/* ============================================================================
   3. PROCEDIMIENTO DEL MÓDULO FINANZAS -> CUENTAS POR COBRAR
   ============================================================================ */
CREATE   PROCEDURE [dbo].[ObtenerCuentasPorCobrar]
    @id_empresa INT,
    @id_usuario INT
AS
BEGIN
    SET NOCOUNT ON;

    -- Sincronizar facturas a crédito emitidas antes de consultar
    EXEC dbo.SincronizarCuentasPorCobrar @id_empresa = @id_empresa;

    -- 1. Insertar en bitácora la acción de consulta
    INSERT INTO dbo.BITACORA (id_usuario, id_empresa, tabla_afectada, accion)
    VALUES (@id_usuario, @id_empresa, 'CUENTA_POR_COBRAR', 'CONSULTAR_LISTADO');

    -- 2. Retornar el listado de cuentas por cobrar con días de atraso y estado CxC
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
            WHEN cpc.saldo_pendiente > 0 AND CAST(cpc.fecha_vencimiento AS DATE) < CAST(SYSDATETIME() AS DATE) THEN 'Atrasado'
            ELSE 'Al día'
        END AS EstadoMorosidad,
        CASE 
            WHEN CAST(cpc.fecha_vencimiento AS DATE) < CAST(SYSDATETIME() AS DATE) 
            THEN DATEDIFF(DAY, cpc.fecha_vencimiento, SYSDATETIME())
            ELSE 0 
        END AS DiasAtraso,
        COALESCE(ecxc.nombre_estado, e.nombre_estado) AS EstadoRegistro
    FROM dbo.CUENTA_POR_COBRAR cpc WITH (NOLOCK)
    INNER JOIN dbo.CLIENTE c WITH (NOLOCK)
        ON cpc.id_cliente = c.id_cliente
    INNER JOIN dbo.VENTAS v WITH (NOLOCK)
        ON cpc.id_venta = v.id_venta
    INNER JOIN dbo.FACTURA f WITH (NOLOCK)
        ON v.id_venta = f.id_venta
       AND f.id_empresa = v.id_empresa
    INNER JOIN dbo.ESTADO e WITH (NOLOCK)
        ON cpc.id_estado = e.id_estado
    INNER JOIN dbo.ESTADO_FACTURA ef
        ON ef.id_estado_factura = f.id_estado_factura
    LEFT JOIN dbo.ESTADO_CUENTA_POR_COBRAR ecxc
        ON ecxc.nombre_estado = CASE
            WHEN cpc.saldo_pendiente <= 0 THEN 'Pagada'
            WHEN CAST(cpc.fecha_vencimiento AS DATE) < CAST(SYSDATETIME() AS DATE) THEN 'Vencida'
            WHEN cpc.saldo_pendiente < cpc.monto_original THEN 'Pagada Parcial'
            ELSE 'Pendiente'
        END
    WHERE ef.nombre_estado IN ('Emitida', 'Pagada Parcial')
      AND cpc.id_cliente = v.id_cliente
      AND c.id_empresa = @id_empresa
      AND v.id_empresa = @id_empresa
      AND cpc.saldo_pendiente > 0
    ORDER BY c.nombre_razon_social ASC, cpc.fecha_vencimiento ASC;
END;