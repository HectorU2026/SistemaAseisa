
-- ACTIVOS FIJOS
CREATE   VIEW dbo.VW_AdHoc_ActivosFijos AS
SELECT
    af.id_empresa AS IdEmpresa,
    af.codigo AS Codigo,
    af.nombre AS Nombre,
    af.fecha_adquisicion AS FechaAdquisicion,
    af.metodo_depreciacion AS MetodoDepreciacion,
    af.vida_util_meses AS VidaUtilMeses,
    e.nombre_estado AS Estado,
    af.costo_adquisicion AS CostoAdquisicion,
    af.valor_residual AS ValorResidual,
    ISNULL(dep.total, 0) AS DepreciacionAcumulada,
    af.costo_adquisicion - ISNULL(dep.total, 0) AS ValorEnLibros
FROM dbo.ACTIVO_FIJO af
INNER JOIN dbo.ESTADO e ON e.id_estado = af.id_estado
OUTER APPLY (SELECT SUM(d.monto_despreciacion) AS total
             FROM dbo.DEPRECIACION d
             WHERE d.id_activo_fijo = af.id_activo_fijo) dep;