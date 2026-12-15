
-- ASIENTOS CONTABLES
CREATE   VIEW dbo.VW_AdHoc_Asientos AS
SELECT
    da.id_linea AS AdHocId1, CAST(0 AS int) AS AdHocId2,
    ac.id_empresa AS IdEmpresa,
    ac.numero_asiento AS NumeroAsiento,
    ac.fecha_asiento AS FechaAsiento,
    ac.tipo_origen AS TipoOrigen,
    ac.descripcion AS DescripcionAsiento,
    es.nombre_estado AS Estado,
    cc.codigo AS CodigoCuenta,
    cc.nombre AS Cuenta,
    cc.tipo_cuenta AS TipoCuenta,
    da.descripcion AS DescripcionLinea,
    da.debe AS Debe,
    da.haber AS Haber,
    CONCAT(u.nombre, ' ', u.primer_apellido) AS Usuario
FROM dbo.DETALLE_ASIENTO da
INNER JOIN dbo.ASIENTO_CONTABLE ac ON ac.id_asiento = da.id_asiento
INNER JOIN dbo.CUENTA_CONTABLE cc  ON cc.id_cuenta_contable = da.id_cuenta_contable AND cc.id_empresa=ac.id_empresa
INNER JOIN dbo.ESTADO es           ON es.id_estado = ac.id_estado
LEFT  JOIN dbo.USUARIO u           ON u.id_usuario = ac.id_usuario AND u.id_empresa=ac.id_empresa
WHERE es.nombre_estado IN ('Contabilizado','Activo','Emitida');
