
CREATE   PROCEDURE [dbo].[ObtenerBalanceComprobacion]
    @id_empresa             INT,
    @fecha_inicio           DATE,
    @fecha_fin              DATE,
    @codigo_cuenta_inicio   VARCHAR(50) = NULL,
    @codigo_cuenta_fin      VARCHAR(50) = NULL,
    @incluir_sin_mov        BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    SET @codigo_cuenta_inicio = NULLIF(LTRIM(RTRIM(@codigo_cuenta_inicio)), '');
    SET @codigo_cuenta_fin    = NULLIF(LTRIM(RTRIM(@codigo_cuenta_fin)), '');

    -- 1. Catálogo de cuentas de la empresa filtrado por rango opcional de códigos
    SELECT
        cc.id_cuenta_contable,
        LTRIM(RTRIM(cc.codigo)) AS CodigoCuenta,
        cc.nombre AS NombreCuenta,
        LTRIM(RTRIM(cc.tipo_cuenta)) AS TipoCuenta,
        UPPER(LTRIM(RTRIM(cc.naturaleza))) AS Naturaleza,
        cc.nivel AS Nivel
    INTO #Cuentas
    FROM dbo.CUENTA_CONTABLE cc
    WHERE cc.id_empresa = @id_empresa
      AND (@codigo_cuenta_inicio IS NULL OR LTRIM(RTRIM(cc.codigo)) >= @codigo_cuenta_inicio)
      AND (@codigo_cuenta_fin IS NULL OR LTRIM(RTRIM(cc.codigo)) <= @codigo_cuenta_fin);

    -- 2. Movimientos contabilizados anteriores a @fecha_inicio (para Saldo Inicial)
    SELECT
        da.id_cuenta_contable,
        SUM(da.debe) AS DebePrevio,
        SUM(da.haber) AS HaberPrevio
    INTO #MovPrevios
    FROM dbo.DETALLE_ASIENTO da
    INNER JOIN dbo.ASIENTO_CONTABLE ac ON ac.id_asiento = da.id_asiento
    INNER JOIN dbo.ESTADO e ON e.id_estado = ac.id_estado
    WHERE ac.id_empresa = @id_empresa
      AND ac.fecha_asiento < @fecha_inicio
      AND LTRIM(RTRIM(e.nombre_estado)) IN ('Contabilizado', 'Aprobado', 'Activo')
    GROUP BY da.id_cuenta_contable;

    -- 3. Movimientos contabilizados dentro del período [@fecha_inicio, @fecha_fin]
    SELECT
        da.id_cuenta_contable,
        SUM(da.debe) AS Debitos,
        SUM(da.haber) AS Creditos
    INTO #MovPeriodo
    FROM dbo.DETALLE_ASIENTO da
    INNER JOIN dbo.ASIENTO_CONTABLE ac ON ac.id_asiento = da.id_asiento
    INNER JOIN dbo.ESTADO e ON e.id_estado = ac.id_estado
    WHERE ac.id_empresa = @id_empresa
      AND ac.fecha_asiento BETWEEN @fecha_inicio AND @fecha_fin
      AND LTRIM(RTRIM(e.nombre_estado)) IN ('Contabilizado', 'Aprobado', 'Activo')
    GROUP BY da.id_cuenta_contable;

    -- 4. Cálculo de Saldo Inicial, Débitos, Créditos y Saldo Final por cuenta
    SELECT
        c.CodigoCuenta,
        c.NombreCuenta,
        c.TipoCuenta,
        c.Naturaleza,
        c.Nivel,
        CAST(
            CASE
                WHEN c.Naturaleza IN ('ACREEDORA', 'ACREEDOR', 'CREDITO', 'CRÉDITO')
                    THEN ISNULL(mp.HaberPrevio, 0) - ISNULL(mp.DebePrevio, 0)
                ELSE ISNULL(mp.DebePrevio, 0) - ISNULL(mp.HaberPrevio, 0)
            END AS DECIMAL(18,2)
        ) AS SaldoInicial,
        CAST(ISNULL(m.Debitos, 0) AS DECIMAL(18,2)) AS Debitos,
        CAST(ISNULL(m.Creditos, 0) AS DECIMAL(18,2)) AS Creditos,
        CAST(
            CASE
                WHEN c.Naturaleza IN ('ACREEDORA', 'ACREEDOR', 'CREDITO', 'CRÉDITO')
                    THEN (ISNULL(mp.HaberPrevio, 0) - ISNULL(mp.DebePrevio, 0)) + ISNULL(m.Creditos, 0) - ISNULL(m.Debitos, 0)
                ELSE (ISNULL(mp.DebePrevio, 0) - ISNULL(mp.HaberPrevio, 0)) + ISNULL(m.Debitos, 0) - ISNULL(m.Creditos, 0)
            END AS DECIMAL(18,2)
        ) AS SaldoFinal
    INTO #ResultadoCuentas
    FROM #Cuentas c
    LEFT JOIN #MovPrevios mp ON mp.id_cuenta_contable = c.id_cuenta_contable
    LEFT JOIN #MovPeriodo m ON m.id_cuenta_contable = c.id_cuenta_contable;

    -- ResultSet 1: Detalle por cuenta
    SELECT
        CodigoCuenta,
        NombreCuenta,
        TipoCuenta,
        Naturaleza,
        Nivel,
        SaldoInicial,
        Debitos,
        Creditos,
        SaldoFinal
    FROM #ResultadoCuentas
    WHERE @incluir_sin_mov = 1
       OR SaldoInicial <> 0
       OR Debitos <> 0
       OR Creditos <> 0
       OR SaldoFinal <> 0
    ORDER BY CodigoCuenta;

    -- ResultSet 2: Totales y verificación de igualdad
    DECLARE @TotalSaldoInicial DECIMAL(18,2) = ISNULL((SELECT SUM(SaldoInicial) FROM #ResultadoCuentas), 0);
    DECLARE @TotalDebitos      DECIMAL(18,2) = ISNULL((SELECT SUM(Debitos) FROM #ResultadoCuentas), 0);
    DECLARE @TotalCreditos     DECIMAL(18,2) = ISNULL((SELECT SUM(Creditos) FROM #ResultadoCuentas), 0);
    DECLARE @TotalSaldoFinal   DECIMAL(18,2) = ISNULL((SELECT SUM(SaldoFinal) FROM #ResultadoCuentas), 0);
    DECLARE @Diferencia        DECIMAL(18,2) = @TotalDebitos - @TotalCreditos;

    DECLARE @TieneMovimientos BIT = CASE
        WHEN EXISTS (
            SELECT 1
            FROM dbo.ASIENTO_CONTABLE ac
            INNER JOIN dbo.ESTADO e ON e.id_estado = ac.id_estado
            WHERE ac.id_empresa = @id_empresa
              AND ac.fecha_asiento BETWEEN @fecha_inicio AND @fecha_fin
              AND LTRIM(RTRIM(e.nombre_estado)) IN ('Contabilizado', 'Aprobado', 'Activo')
        ) THEN 1
        ELSE 0
    END;

    SELECT
        @TotalSaldoInicial AS TotalSaldoInicial,
        @TotalDebitos AS TotalDebitos,
        @TotalCreditos AS TotalCreditos,
        @TotalSaldoFinal AS TotalSaldoFinal,
        @Diferencia AS Diferencia,
        CAST(CASE WHEN @Diferencia = 0 THEN 1 ELSE 0 END AS BIT) AS EstaCuadrado,
        @TieneMovimientos AS TieneMovimientos,
        CASE
            WHEN @TieneMovimientos = 0 THEN 'No hay movimientos disponibles para el período seleccionado.'
            ELSE NULL
        END AS Mensaje;

    DROP TABLE #Cuentas;
    DROP TABLE #MovPrevios;
    DROP TABLE #MovPeriodo;
    DROP TABLE #ResultadoCuentas;
END;