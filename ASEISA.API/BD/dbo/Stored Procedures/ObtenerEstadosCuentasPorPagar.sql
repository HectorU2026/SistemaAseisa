CREATE PROCEDURE dbo.ObtenerEstadosCuentasPorPagar
AS
BEGIN
 SET NOCOUNT ON;
 -- El catálogo ESTADO es compartido: sólo estas denominaciones pertenecen al filtro de CxP.
 SELECT id_estado AS IdEstado,LTRIM(RTRIM(nombre_estado)) AS NombreEstado
 FROM dbo.ESTADO
 WHERE LTRIM(RTRIM(nombre_estado)) IN(N'Pendiente',N'Pagada',N'Vencida',N'Abono')
 ORDER BY CASE LTRIM(RTRIM(nombre_estado)) WHEN N'Pendiente' THEN 0 WHEN N'Pagada' THEN 1 WHEN N'Vencida' THEN 2 ELSE 3 END,id_estado;
END;
