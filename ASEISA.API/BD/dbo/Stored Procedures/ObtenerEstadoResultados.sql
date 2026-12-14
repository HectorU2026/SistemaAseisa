
CREATE   PROCEDURE [dbo].[ObtenerEstadoResultados]
    @id_empresa         INT,
    @fecha_inicio_1     DATE,
    @fecha_fin_1        DATE,
    @fecha_inicio_2     DATE = NULL,
    @fecha_fin_2        DATE = NULL,
    @incluir_sin_mov    BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
 DECLARE @limite_moneda DATE=CASE WHEN @fecha_fin_2>@fecha_fin_1 THEN @fecha_fin_2 ELSE @fecha_fin_1 END; EXEC dbo.ValidarMonedaReporteContable @empresa=@id_empresa,@hasta=@limite_moneda;


    -- 1. Cuentas de resultados de la empresa (Ingresos, Costos, Gastos)
    SELECT
        cc.id_cuenta_contable,
        cc.codigo AS CodigoCuenta,
        cc.nombre AS NombreCuenta,
        CASE
            WHEN UPPER(LTRIM(RTRIM(cc.tipo_cuenta))) LIKE 'INGRESO%' THEN 'Ingresos'
            WHEN UPPER(LTRIM(RTRIM(cc.tipo_cuenta))) LIKE 'COSTO%'   THEN 'Costos'
            WHEN UPPER(LTRIM(RTRIM(cc.tipo_cuenta))) LIKE 'GASTO%'   THEN 'Gastos'
            ELSE LTRIM(RTRIM(cc.tipo_cuenta))
        END AS Clasificacion,
        UPPER(LTRIM(RTRIM(cc.naturaleza))) AS Naturaleza,
        cc.nivel AS Nivel
    INTO #CuentasResultados
    FROM dbo.CUENTA_CONTABLE cc
    WHERE cc.id_empresa = @id_empresa
      AND (
          UPPER(LTRIM(RTRIM(cc.tipo_cuenta))) LIKE 'INGRESO%'
          OR UPPER(LTRIM(RTRIM(cc.tipo_cuenta))) LIKE 'COSTO%'
          OR UPPER(LTRIM(RTRIM(cc.tipo_cuenta))) LIKE 'GASTO%'
      );

    -- 2. Movimientos contabilizados Período 1
    SELECT
        da.id_cuenta_contable,
        SUM(da.debe) AS TotalDebe,
        SUM(da.haber) AS TotalHaber
    INTO #MovP1
    FROM dbo.DETALLE_ASIENTO da
    INNER JOIN dbo.VW_AsientosReconocidos ac ON ac.id_asiento = da.id_asiento
    INNER JOIN dbo.ESTADO e ON e.id_estado = ac.id_estado
    WHERE ac.id_empresa = @id_empresa
      AND ac.fecha_asiento BETWEEN @fecha_inicio_1 AND @fecha_fin_1

    GROUP BY da.id_cuenta_contable;

    -- 3. Movimientos contabilizados Período 2 (Comparativo opcional)
    SELECT
        da.id_cuenta_contable,
        SUM(da.debe) AS TotalDebe,
        SUM(da.haber) AS TotalHaber
    INTO #MovP2
    FROM dbo.DETALLE_ASIENTO da
    INNER JOIN dbo.VW_AsientosReconocidos ac ON ac.id_asiento = da.id_asiento
    INNER JOIN dbo.ESTADO e ON e.id_estado = ac.id_estado
    WHERE @fecha_inicio_2 IS NOT NULL
      AND @fecha_fin_2 IS NOT NULL
      AND ac.id_empresa = @id_empresa
      AND ac.fecha_asiento BETWEEN @fecha_inicio_2 AND @fecha_fin_2

    GROUP BY da.id_cuenta_contable;

    -- 4. Cálculo por cuenta según naturaleza (Ingresos: Haber - Debe | Costos/Gastos: Debe - Haber)
    SELECT
        c.CodigoCuenta,
        c.NombreCuenta,
        c.Clasificacion,
        c.Nivel,
        CAST(
            CASE
                WHEN c.Clasificacion = 'Ingresos' THEN ISNULL(m1.TotalHaber, 0) - ISNULL(m1.TotalDebe, 0)
                ELSE ISNULL(m1.TotalDebe, 0) - ISNULL(m1.TotalHaber, 0)
            END AS DECIMAL(18,2)
        ) AS MontoActual,
        CAST(
            CASE
                WHEN @fecha_inicio_2 IS NULL THEN 0
                WHEN c.Clasificacion = 'Ingresos' THEN ISNULL(m2.TotalHaber, 0) - ISNULL(m2.TotalDebe, 0)
                ELSE ISNULL(m2.TotalDebe, 0) - ISNULL(m2.TotalHaber, 0)
            END AS DECIMAL(18,2)
        ) AS MontoAnterior
    INTO #DetalleCalculado
    FROM #CuentasResultados c
    LEFT JOIN #MovP1 m1 ON m1.id_cuenta_contable = c.id_cuenta_contable
    LEFT JOIN #MovP2 m2 ON m2.id_cuenta_contable = c.id_cuenta_contable;

    -- ResultSet 1: Detalle de cuentas
    SELECT
        CodigoCuenta,
        NombreCuenta,
        Clasificacion,
        Nivel,
        MontoActual,
        MontoAnterior,
        CAST(MontoActual - MontoAnterior AS DECIMAL(18,2)) AS Variacion,
        CAST(
            CASE
                WHEN @fecha_inicio_2 IS NULL OR MontoAnterior = 0 THEN 0
                ELSE ROUND(((MontoActual - MontoAnterior) / ABS(MontoAnterior)) * 100, 2)
            END AS DECIMAL(18,2)
        ) AS PorcentajeVariacion
    FROM #DetalleCalculado
    WHERE @incluir_sin_mov = 1 OR MontoActual <> 0 OR MontoAnterior <> 0
    ORDER BY
        CASE Clasificacion
            WHEN 'Ingresos' THEN 1
            WHEN 'Costos'   THEN 2
            WHEN 'Gastos'   THEN 3
            ELSE 4
        END,
        CodigoCuenta;

    -- ResultSet 2: Resumen Ejecutivo (Ingresos, Costos, Gastos, Utilidad/Pérdida Neta)
    DECLARE @IngActual DECIMAL(18,2) = ISNULL((SELECT SUM(MontoActual) FROM #DetalleCalculado WHERE Clasificacion = 'Ingresos'), 0);
    DECLARE @CosActual DECIMAL(18,2) = ISNULL((SELECT SUM(MontoActual) FROM #DetalleCalculado WHERE Clasificacion = 'Costos'), 0);
    DECLARE @GasActual DECIMAL(18,2) = ISNULL((SELECT SUM(MontoActual) FROM #DetalleCalculado WHERE Clasificacion = 'Gastos'), 0);
    DECLARE @NetoActual DECIMAL(18,2) = @IngActual - (@CosActual + @GasActual);

    DECLARE @IngAnt DECIMAL(18,2) = ISNULL((SELECT SUM(MontoAnterior) FROM #DetalleCalculado WHERE Clasificacion = 'Ingresos'), 0);
    DECLARE @CosAnt DECIMAL(18,2) = ISNULL((SELECT SUM(MontoAnterior) FROM #DetalleCalculado WHERE Clasificacion = 'Costos'), 0);
    DECLARE @GasAnt DECIMAL(18,2) = ISNULL((SELECT SUM(MontoAnterior) FROM #DetalleCalculado WHERE Clasificacion = 'Gastos'), 0);
    DECLARE @NetoAnt DECIMAL(18,2) = @IngAnt - (@CosAnt + @GasAnt);

    DECLARE @TieneMovimientos BIT = CASE
        WHEN EXISTS (SELECT 1 FROM #DetalleCalculado WHERE MontoActual <> 0 OR MontoAnterior <> 0) THEN 1
        ELSE 0
    END;

    SELECT
        @IngActual AS TotalIngresosActual,
        @CosActual AS TotalCostosActual,
        @GasActual AS TotalGastosActual,
        @NetoActual AS ResultadoNetoActual,
        CASE
            WHEN @NetoActual > 0 THEN 'Utilidad'
            WHEN @NetoActual < 0 THEN 'Pérdida'
            ELSE 'Equilibrado'
        END AS TipoResultadoActual,

        @IngAnt AS TotalIngresosAnterior,
        @CosAnt AS TotalCostosAnterior,
        @GasAnt AS TotalGastosAnterior,
        @NetoAnt AS ResultadoNetoAnterior,
        CASE
            WHEN @NetoAnt > 0 THEN 'Utilidad'
            WHEN @NetoAnt < 0 THEN 'Pérdida'
            ELSE 'Equilibrado'
        END AS TipoResultadoAnterior,

        CAST(@NetoActual - @NetoAnt AS DECIMAL(18,2)) AS VariacionNeta,
        CAST(
            CASE
                WHEN @fecha_inicio_2 IS NULL OR @NetoAnt = 0 THEN 0
                ELSE ROUND(((@NetoActual - @NetoAnt) / ABS(@NetoAnt)) * 100, 2)
            END AS DECIMAL(18,2)
        ) AS PorcentajeVariacionNeta,
        CAST(CASE WHEN @fecha_inicio_2 IS NOT NULL THEN 1 ELSE 0 END AS BIT) AS EsComparativo,
        @TieneMovimientos AS TieneMovimientos,
        CASE
            WHEN @TieneMovimientos = 0 THEN 'No existen movimientos contabilizados para el período seleccionado.'
            ELSE NULL
        END AS Mensaje;

    DROP TABLE #CuentasResultados;
    DROP TABLE #MovP1;
    DROP TABLE #MovP2;
    DROP TABLE #DetalleCalculado;
END;
