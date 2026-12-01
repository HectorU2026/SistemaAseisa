
-- MOVIMIENTOS BANCARIOS
CREATE   VIEW dbo.VW_AdHoc_MovimientosBancarios AS
SELECT
    cb.id_empresa AS IdEmpresa,
    cb.numero_cuenta AS NumeroCuenta,
    tc.nombre AS TipoCuentaBancaria,
    cb.moneda AS Moneda,
    mb.fecha_movimiento AS FechaMovimiento,
    mb.tipo_movimiento AS TipoMovimiento,
    mb.descripcion AS Descripcion,
    mb.referencia AS Referencia,
    mb.monto AS Monto,
    mb.origen AS Origen,
    e.nombre_estado AS Estado
FROM dbo.MOVIMIENTO_BANCARIO mb
INNER JOIN dbo.CUENTA_BANCARIA cb ON cb.id_cuenta_bancaria = mb.id_cuenta_bancaria
INNER JOIN dbo.TIPO_CUENTA tc     ON tc.id_tipo_cuenta = cb.id_tipo_cuenta
LEFT  JOIN dbo.ESTADO e           ON e.id_estado = mb.id_estado;