
/* ============================================================================
   3. PROCEDIMIENTO DEL MÓDULO FINANZAS -> CUENTAS POR COBRAR
   ============================================================================ */
CREATE   PROCEDURE [dbo].[ObtenerCuentasPorCobrar]
    @id_empresa INT,
    @id_usuario INT
AS
BEGIN
    SET NOCOUNT ON;
    EXEC dbo.ValidarActorContable @empresa=@id_empresa,@actor=@id_usuario,@administrar=1;
    DECLARE @hoy DATE=CAST(SYSDATETIME() AS DATE);


    -- No multiplicar obligaciones si hay datos históricos ambiguos; no repararlos al leer.
    IF EXISTS(SELECT 1 FROM dbo.CUENTA_POR_COBRAR x JOIN dbo.VENTAS v ON v.id_venta=x.id_venta
              WHERE v.id_empresa=@id_empresa GROUP BY x.id_venta HAVING COUNT(*)>1)
       OR EXISTS(SELECT 1 FROM dbo.FACTURA f WHERE f.id_empresa=@id_empresa
                 AND EXISTS(SELECT 1 FROM dbo.CUENTA_POR_COBRAR x WHERE x.id_venta=f.id_venta)
                 GROUP BY f.id_venta HAVING COUNT(*)>1)
       THROW 51506,'Las obligaciones requieren una revisión de integridad.',1;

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
            WHEN cpc.saldo_pendiente > 0 AND CAST(cpc.fecha_vencimiento AS DATE) < @hoy THEN 'Atrasado'
            ELSE 'Al día'
        END AS EstadoMorosidad,
        CASE 
            WHEN CAST(cpc.fecha_vencimiento AS DATE) < @hoy
            THEN DATEDIFF(DAY, cpc.fecha_vencimiento, SYSDATETIME())
            ELSE 0 
        END AS DiasAtraso,
        CASE WHEN cpc.saldo_pendiente <= 0 THEN 'Pagada'
             WHEN CAST(cpc.fecha_vencimiento AS DATE) < @hoy THEN 'Vencida'
             WHEN cpc.saldo_pendiente < cpc.monto_original THEN 'Pagada Parcial'
             ELSE 'Pendiente' END AS EstadoRegistro
    FROM dbo.CUENTA_POR_COBRAR cpc WITH (READCOMMITTEDLOCK)
    INNER JOIN dbo.CLIENTE c WITH (READCOMMITTEDLOCK)
        ON cpc.id_cliente = c.id_cliente
    INNER JOIN dbo.VENTAS v WITH (READCOMMITTEDLOCK)
        ON cpc.id_venta = v.id_venta
    INNER JOIN dbo.FACTURA f WITH (READCOMMITTEDLOCK)
        ON v.id_venta = f.id_venta
       AND f.id_empresa = v.id_empresa
    INNER JOIN dbo.ESTADO e WITH (READCOMMITTEDLOCK)
        ON cpc.id_estado = e.id_estado
    INNER JOIN dbo.ESTADO_FACTURA ef
        ON ef.id_estado_factura = f.id_estado_factura
    WHERE ef.nombre_estado IN ('Emitida', 'Pagada Parcial')
      AND cpc.id_cliente = v.id_cliente
      AND c.id_empresa = @id_empresa
      AND v.id_empresa = @id_empresa
      AND e.nombre_estado='Activo'
      AND cpc.saldo_pendiente > 0
    ORDER BY c.nombre_razon_social ASC, cpc.fecha_vencimiento ASC;
END;