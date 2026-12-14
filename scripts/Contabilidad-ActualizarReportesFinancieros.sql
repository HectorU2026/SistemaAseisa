-- PREPARADO. NO EJECUTADO EN AZURE. No repara cuentas ni asientos históricos.
DECLARE @aprobar BIT=0;
SET ANSI_NULLS ON; SET QUOTED_IDENTIFIER ON; SET NOCOUNT ON; SET XACT_ABORT ON;
IF DB_NAME()<>'ASEISA_BD' OR CONVERT(INT,SERVERPROPERTY('EngineEdition'))<>5 OR CONVERT(nvarchar(128),SERVERPROPERTY('ServerName')) NOT IN('aseisa-sql-server','aseisa-sql-server.database.windows.net') THROW 51000,'Destino no autorizado.',1;
IF @@TRANCOUNT<>0 THROW 51000,'Cierre otras transacciones antes de continuar.',1;
IF @aprobar<>1 BEGIN SELECT 'NO EJECUTADO: vista de reconocimiento y procedimientos; sin reparación de datos ni nuevos movimientos.' PlanActualizacion; RETURN; END;
IF COL_LENGTH('dbo.ASIENTO_CONTABLE','moneda_documento') IS NULL OR COL_LENGTH('dbo.ASIENTO_CONTABLE','es_vigente') IS NULL OR NOT EXISTS(SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('dbo.CONFIGURACION_CONTABLE') AND name='id_cuenta_contable' AND is_nullable=1) THROW 51000,'Falta el esquema previo de Contabilidad/circuito de cobros. Detenga la actualización.',1;
BEGIN TRY
 BEGIN TRANSACTION;
-- Fuente: Views/VW_AsientosReconocidos
 EXEC sys.sp_executesql N'CREATE OR ALTER VIEW dbo.VW_AsientosReconocidos AS
SELECT a.*,
 COALESCE(NULLIF(TRIM(a.moneda_documento),''''),CASE WHEN a.tipo_origen=''Factura'' THEN NULLIF(TRIM(f.moneda),'''') END) AS moneda_reporte,
 COALESCE(a.tipo_cambio_historico,CASE WHEN a.tipo_origen=''Factura'' THEN f.tipo_cambio END) AS cambio_reporte
FROM dbo.ASIENTO_CONTABLE a
JOIN dbo.ESTADO e ON e.id_estado=a.id_estado
LEFT JOIN dbo.FACTURA f ON a.tipo_origen=''Factura'' AND f.id_empresa=a.id_empresa AND a.numero_asiento=CONCAT(''AST-FAC-'',f.id_factura)
WHERE (e.nombre_estado IN (''Contabilizado'',''Activo'') OR (e.nombre_estado=''Emitida'' AND a.tipo_origen=''Factura''))
 AND (a.es_vigente=1 OR EXISTS(
 SELECT 1 FROM dbo.ASIENTO_CONTABLE r JOIN dbo.ESTADO er ON er.id_estado=r.id_estado
 WHERE r.id_empresa=a.id_empresa AND r.id_asiento_revertido=a.id_asiento AND er.nombre_estado IN (''Contabilizado'',''Activo'')));';
-- Fuente: Stored Procedures/ValidarMonedaReporteContable
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.ValidarMonedaReporteContable @empresa INT,@hasta DATE AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @base VARCHAR(10)=(SELECT NULLIF(TRIM(moneda_base),'''') FROM dbo.EMPRESA WHERE id_empresa=@empresa);
 IF @base IS NULL THROW 51528,''Configure la moneda base empresarial antes de consultar reportes contables.'',1;
 -- Los importes existentes son nominales: no convertir ni atribuir moneda por defecto.
 IF EXISTS(SELECT 1 FROM dbo.VW_AsientosReconocidos WHERE id_empresa=@empresa AND fecha_asiento<=@hasta
 AND (moneda_reporte IS NULL OR moneda_reporte<>@base OR cambio_reporte IS NULL OR cambio_reporte<=0))
 THROW 51528,''Existen asientos reconocidos sin moneda verificable o en una moneda distinta de la base. Solicite revisión contable antes de consolidar.'',1;
END;';
-- Fuente: Stored Procedures/ObtenerBalanceComprobacion
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE [dbo].[ObtenerBalanceComprobacion]
    @id_empresa             INT,
    @fecha_inicio           DATE,
    @fecha_fin              DATE,
    @codigo_cuenta_inicio   VARCHAR(50) = NULL,
    @codigo_cuenta_fin      VARCHAR(50) = NULL,
    @incluir_sin_mov        BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
 DECLARE @limite_moneda DATE=@fecha_fin; EXEC dbo.ValidarMonedaReporteContable @empresa=@id_empresa,@hasta=@limite_moneda;


    SET @codigo_cuenta_inicio = NULLIF(LTRIM(RTRIM(@codigo_cuenta_inicio)), '''');
    SET @codigo_cuenta_fin    = NULLIF(LTRIM(RTRIM(@codigo_cuenta_fin)), '''');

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
    INNER JOIN dbo.VW_AsientosReconocidos ac ON ac.id_asiento = da.id_asiento
    INNER JOIN dbo.ESTADO e ON e.id_estado = ac.id_estado
    WHERE ac.id_empresa = @id_empresa
      AND ac.fecha_asiento < @fecha_inicio

    GROUP BY da.id_cuenta_contable;

    -- 3. Movimientos contabilizados dentro del período [@fecha_inicio, @fecha_fin]
    SELECT
        da.id_cuenta_contable,
        SUM(da.debe) AS Debitos,
        SUM(da.haber) AS Creditos
    INTO #MovPeriodo
    FROM dbo.DETALLE_ASIENTO da
    INNER JOIN dbo.VW_AsientosReconocidos ac ON ac.id_asiento = da.id_asiento
    INNER JOIN dbo.ESTADO e ON e.id_estado = ac.id_estado
    WHERE ac.id_empresa = @id_empresa
      AND ac.fecha_asiento BETWEEN @fecha_inicio AND @fecha_fin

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
                WHEN c.Naturaleza IN (''ACREEDORA'', ''ACREEDOR'', ''CREDITO'', ''CRÉDITO'')
                    THEN ISNULL(mp.HaberPrevio, 0) - ISNULL(mp.DebePrevio, 0)
                ELSE ISNULL(mp.DebePrevio, 0) - ISNULL(mp.HaberPrevio, 0)
            END AS DECIMAL(18,2)
        ) AS SaldoInicial,
        CAST(ISNULL(m.Debitos, 0) AS DECIMAL(18,2)) AS Debitos,
        CAST(ISNULL(m.Creditos, 0) AS DECIMAL(18,2)) AS Creditos,
        CAST(
            CASE
                WHEN c.Naturaleza IN (''ACREEDORA'', ''ACREEDOR'', ''CREDITO'', ''CRÉDITO'')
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
            FROM dbo.VW_AsientosReconocidos ac
            INNER JOIN dbo.ESTADO e ON e.id_estado = ac.id_estado
            WHERE ac.id_empresa = @id_empresa
              AND ac.fecha_asiento BETWEEN @fecha_inicio AND @fecha_fin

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
            WHEN @TieneMovimientos = 0 THEN ''No hay movimientos disponibles para el período seleccionado.''
            ELSE NULL
        END AS Mensaje;

    DROP TABLE #Cuentas;
    DROP TABLE #MovPrevios;
    DROP TABLE #MovPeriodo;
    DROP TABLE #ResultadoCuentas;
END;';
-- Fuente: Stored Procedures/ObtenerEstadoResultados
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE [dbo].[ObtenerEstadoResultados]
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
            WHEN UPPER(LTRIM(RTRIM(cc.tipo_cuenta))) LIKE ''INGRESO%'' THEN ''Ingresos''
            WHEN UPPER(LTRIM(RTRIM(cc.tipo_cuenta))) LIKE ''COSTO%''   THEN ''Costos''
            WHEN UPPER(LTRIM(RTRIM(cc.tipo_cuenta))) LIKE ''GASTO%''   THEN ''Gastos''
            ELSE LTRIM(RTRIM(cc.tipo_cuenta))
        END AS Clasificacion,
        UPPER(LTRIM(RTRIM(cc.naturaleza))) AS Naturaleza,
        cc.nivel AS Nivel
    INTO #CuentasResultados
    FROM dbo.CUENTA_CONTABLE cc
    WHERE cc.id_empresa = @id_empresa
      AND (
          UPPER(LTRIM(RTRIM(cc.tipo_cuenta))) LIKE ''INGRESO%''
          OR UPPER(LTRIM(RTRIM(cc.tipo_cuenta))) LIKE ''COSTO%''
          OR UPPER(LTRIM(RTRIM(cc.tipo_cuenta))) LIKE ''GASTO%''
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
                WHEN c.Clasificacion = ''Ingresos'' THEN ISNULL(m1.TotalHaber, 0) - ISNULL(m1.TotalDebe, 0)
                ELSE ISNULL(m1.TotalDebe, 0) - ISNULL(m1.TotalHaber, 0)
            END AS DECIMAL(18,2)
        ) AS MontoActual,
        CAST(
            CASE
                WHEN @fecha_inicio_2 IS NULL THEN 0
                WHEN c.Clasificacion = ''Ingresos'' THEN ISNULL(m2.TotalHaber, 0) - ISNULL(m2.TotalDebe, 0)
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
            WHEN ''Ingresos'' THEN 1
            WHEN ''Costos''   THEN 2
            WHEN ''Gastos''   THEN 3
            ELSE 4
        END,
        CodigoCuenta;

    -- ResultSet 2: Resumen Ejecutivo (Ingresos, Costos, Gastos, Utilidad/Pérdida Neta)
    DECLARE @IngActual DECIMAL(18,2) = ISNULL((SELECT SUM(MontoActual) FROM #DetalleCalculado WHERE Clasificacion = ''Ingresos''), 0);
    DECLARE @CosActual DECIMAL(18,2) = ISNULL((SELECT SUM(MontoActual) FROM #DetalleCalculado WHERE Clasificacion = ''Costos''), 0);
    DECLARE @GasActual DECIMAL(18,2) = ISNULL((SELECT SUM(MontoActual) FROM #DetalleCalculado WHERE Clasificacion = ''Gastos''), 0);
    DECLARE @NetoActual DECIMAL(18,2) = @IngActual - (@CosActual + @GasActual);

    DECLARE @IngAnt DECIMAL(18,2) = ISNULL((SELECT SUM(MontoAnterior) FROM #DetalleCalculado WHERE Clasificacion = ''Ingresos''), 0);
    DECLARE @CosAnt DECIMAL(18,2) = ISNULL((SELECT SUM(MontoAnterior) FROM #DetalleCalculado WHERE Clasificacion = ''Costos''), 0);
    DECLARE @GasAnt DECIMAL(18,2) = ISNULL((SELECT SUM(MontoAnterior) FROM #DetalleCalculado WHERE Clasificacion = ''Gastos''), 0);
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
            WHEN @NetoActual > 0 THEN ''Utilidad''
            WHEN @NetoActual < 0 THEN ''Pérdida''
            ELSE ''Equilibrado''
        END AS TipoResultadoActual,

        @IngAnt AS TotalIngresosAnterior,
        @CosAnt AS TotalCostosAnterior,
        @GasAnt AS TotalGastosAnterior,
        @NetoAnt AS ResultadoNetoAnterior,
        CASE
            WHEN @NetoAnt > 0 THEN ''Utilidad''
            WHEN @NetoAnt < 0 THEN ''Pérdida''
            ELSE ''Equilibrado''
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
            WHEN @TieneMovimientos = 0 THEN ''No existen movimientos contabilizados para el período seleccionado.''
            ELSE NULL
        END AS Mensaje;

    DROP TABLE #CuentasResultados;
    DROP TABLE #MovP1;
    DROP TABLE #MovP2;
    DROP TABLE #DetalleCalculado;
END;';
-- Fuente: Stored Procedures/ObtenerBalanceGeneralDetalle
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.ObtenerBalanceGeneralDetalle
    @id_empresa        INT,
    @fecha_corte_1     DATE,
    @fecha_corte_2     DATE = NULL,
    @incluir_sin_mov   BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
 DECLARE @limite_moneda DATE=CASE WHEN @fecha_corte_2>@fecha_corte_1 THEN @fecha_corte_2 ELSE @fecha_corte_1 END; EXEC dbo.ValidarMonedaReporteContable @empresa=@id_empresa,@hasta=@limite_moneda;


    ;WITH SaldosPeriodo1 AS (
        SELECT 
            cc.id_cuenta_contable, cc.codigo, cc.nombre, cc.tipo_cuenta, cc.naturaleza, cc.nivel,
            CASE 
                WHEN cc.naturaleza = ''Deudora'' THEN ISNULL(SUM(da.debe - da.haber), 0)
                ELSE ISNULL(SUM(da.haber - da.debe), 0)
            END AS Saldo
        FROM dbo.CUENTA_CONTABLE cc
        LEFT JOIN dbo.DETALLE_ASIENTO da ON cc.id_cuenta_contable = da.id_cuenta_contable AND EXISTS (SELECT 1 FROM dbo.VW_AsientosReconocidos ef JOIN dbo.ESTADO ee ON ee.id_estado=ef.id_estado WHERE ef.id_asiento=da.id_asiento AND ef.id_empresa=@id_empresa )
        LEFT JOIN dbo.VW_AsientosReconocidos ac ON da.id_asiento = ac.id_asiento
        WHERE cc.id_empresa = @id_empresa
          AND cc.permite_movimientos = 1
          AND (ac.fecha_asiento <= @fecha_corte_1 OR ac.fecha_asiento IS NULL)
        GROUP BY cc.id_cuenta_contable, cc.codigo, cc.nombre, cc.tipo_cuenta, cc.naturaleza, cc.nivel
    ),
    SaldosPeriodo2 AS (
        SELECT 
            cc.id_cuenta_contable,
            CASE 
                WHEN cc.naturaleza = ''Deudora'' THEN ISNULL(SUM(da.debe - da.haber), 0)
                ELSE ISNULL(SUM(da.haber - da.debe), 0)
            END AS Saldo
        FROM dbo.CUENTA_CONTABLE cc
        LEFT JOIN dbo.DETALLE_ASIENTO da ON cc.id_cuenta_contable = da.id_cuenta_contable AND EXISTS (SELECT 1 FROM dbo.VW_AsientosReconocidos ef JOIN dbo.ESTADO ee ON ee.id_estado=ef.id_estado WHERE ef.id_asiento=da.id_asiento AND ef.id_empresa=@id_empresa )
        LEFT JOIN dbo.VW_AsientosReconocidos ac ON da.id_asiento = ac.id_asiento
        WHERE cc.id_empresa = @id_empresa
          AND cc.permite_movimientos = 1
          AND @fecha_corte_2 IS NOT NULL
          AND (ac.fecha_asiento <= @fecha_corte_2 OR ac.fecha_asiento IS NULL)
        GROUP BY cc.id_cuenta_contable, cc.naturaleza
    )
    SELECT 
        p1.codigo AS CodigoCuenta,
        p1.nombre AS NombreCuenta,
        p1.tipo_cuenta AS Clasificacion,
        p1.nivel AS Nivel,
        p1.Saldo AS SaldoActual,
        ISNULL(p2.Saldo, 0) AS SaldoAnterior,
        (p1.Saldo - ISNULL(p2.Saldo, 0)) AS Variacion
    FROM SaldosPeriodo1 p1
    LEFT JOIN SaldosPeriodo2 p2 ON p1.id_cuenta_contable = p2.id_cuenta_contable
    WHERE 
        (@incluir_sin_mov = 1 OR p1.Saldo <> 0 OR ISNULL(p2.Saldo, 0) <> 0)
        AND p1.tipo_cuenta IN (''Activo'', ''Pasivo'', ''Patrimonio'')
    ORDER BY 
        CASE p1.tipo_cuenta 
            WHEN ''Activo'' THEN 1 
            WHEN ''Pasivo'' THEN 2 
            WHEN ''Patrimonio'' THEN 3 
            ELSE 4 
        END,
        p1.codigo;
END;';
-- Fuente: Stored Procedures/ObtenerBalanceGeneralTotales
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE [dbo].[ObtenerBalanceGeneralTotales]
    @id_empresa        INT,
    @fecha_corte_1     DATE,
    @fecha_corte_2     DATE = NULL,
    @incluir_sin_mov   BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
 DECLARE @limite_moneda DATE=CASE WHEN @fecha_corte_2>@fecha_corte_1 THEN @fecha_corte_2 ELSE @fecha_corte_1 END; EXEC dbo.ValidarMonedaReporteContable @empresa=@id_empresa,@hasta=@limite_moneda;


    DECLARE @es_provisional BIT = 1;
    DECLARE @periodo_cerrado INT;

    SELECT TOP 1 @periodo_cerrado = id_estado
    FROM dbo.PERIODO_CONTABLE
    WHERE id_empresa = @id_empresa
      AND @fecha_corte_1 BETWEEN fecha_inicio AND fecha_fin;

    IF @periodo_cerrado IS NOT NULL AND @periodo_cerrado = (SELECT id_estado FROM dbo.ESTADO WHERE nombre_estado = ''Cerrado'')
        SET @es_provisional = 0;

    ;WITH SaldosPeriodo1 AS (
        SELECT 
            cc.id_cuenta_contable, cc.tipo_cuenta, cc.naturaleza,
            CASE 
                WHEN cc.naturaleza = ''Deudora'' THEN ISNULL(SUM(da.debe - da.haber), 0)
                ELSE ISNULL(SUM(da.haber - da.debe), 0)
            END AS Saldo
        FROM dbo.CUENTA_CONTABLE cc
        LEFT JOIN dbo.DETALLE_ASIENTO da ON cc.id_cuenta_contable = da.id_cuenta_contable AND EXISTS (SELECT 1 FROM dbo.VW_AsientosReconocidos ef JOIN dbo.ESTADO ee ON ee.id_estado=ef.id_estado WHERE ef.id_asiento=da.id_asiento AND ef.id_empresa=@id_empresa )
        LEFT JOIN dbo.VW_AsientosReconocidos ac ON da.id_asiento = ac.id_asiento
        WHERE cc.id_empresa = @id_empresa
          AND cc.permite_movimientos = 1
          AND (ac.fecha_asiento <= @fecha_corte_1 OR ac.fecha_asiento IS NULL)
        GROUP BY cc.id_cuenta_contable, cc.tipo_cuenta, cc.naturaleza
    ),
    SaldosPeriodo2 AS (
        SELECT 
            cc.id_cuenta_contable,
            CASE 
                WHEN cc.naturaleza = ''Deudora'' THEN ISNULL(SUM(da.debe - da.haber), 0)
                ELSE ISNULL(SUM(da.haber - da.debe), 0)
            END AS Saldo
        FROM dbo.CUENTA_CONTABLE cc
        LEFT JOIN dbo.DETALLE_ASIENTO da ON cc.id_cuenta_contable = da.id_cuenta_contable AND EXISTS (SELECT 1 FROM dbo.VW_AsientosReconocidos ef JOIN dbo.ESTADO ee ON ee.id_estado=ef.id_estado WHERE ef.id_asiento=da.id_asiento AND ef.id_empresa=@id_empresa )
        LEFT JOIN dbo.VW_AsientosReconocidos ac ON da.id_asiento = ac.id_asiento
        WHERE cc.id_empresa = @id_empresa
          AND cc.permite_movimientos = 1
          AND @fecha_corte_2 IS NOT NULL
          AND (ac.fecha_asiento <= @fecha_corte_2 OR ac.fecha_asiento IS NULL)
        GROUP BY cc.id_cuenta_contable, cc.naturaleza
    ),
    -- 1. Saldos base (Activo, Pasivo, Patrimonio) + Utilidad en una sola fila por clasificación
    Totales AS (
        SELECT 
            p1.tipo_cuenta AS Clasificacion,
            SUM(p1.Saldo) AS SaldoActual,
            SUM(ISNULL(p2.Saldo, 0)) AS SaldoAnterior,
            SUM(p1.Saldo - ISNULL(p2.Saldo, 0)) AS Variacion
        FROM SaldosPeriodo1 p1
        LEFT JOIN SaldosPeriodo2 p2 ON p1.id_cuenta_contable = p2.id_cuenta_contable
        WHERE 
            (@incluir_sin_mov = 1 OR p1.Saldo <> 0 OR ISNULL(p2.Saldo, 0) <> 0)
            AND p1.tipo_cuenta IN (''Activo'', ''Pasivo'', ''Patrimonio'')
        GROUP BY p1.tipo_cuenta

        UNION ALL

        -- Utilidad del Ejercicio (Ingresos - Gastos) se suma al Patrimonio
        SELECT 
            ''Patrimonio'' AS Clasificacion,
            ISNULL(SUM(CASE 
                WHEN p1.tipo_cuenta = ''Ingreso'' THEN p1.Saldo 
                WHEN p1.tipo_cuenta = ''Gasto'' THEN -p1.Saldo
                ELSE 0 
            END), 0) AS SaldoActual,
            ISNULL(SUM(CASE WHEN p1.tipo_cuenta=''Ingreso'' THEN ISNULL(p2.Saldo,0) WHEN p1.tipo_cuenta=''Gasto'' THEN -ISNULL(p2.Saldo,0) ELSE 0 END),0) AS SaldoAnterior,
            ISNULL(SUM(CASE WHEN p1.tipo_cuenta=''Ingreso'' THEN p1.Saldo-ISNULL(p2.Saldo,0) WHEN p1.tipo_cuenta=''Gasto'' THEN -(p1.Saldo-ISNULL(p2.Saldo,0)) ELSE 0 END),0) AS Variacion
        FROM SaldosPeriodo1 p1
        LEFT JOIN SaldosPeriodo2 p2 ON p2.id_cuenta_contable=p1.id_cuenta_contable
        WHERE p1.tipo_cuenta IN (''Ingreso'', ''Gasto'')
    )
    -- 2. Agrupar el resultado final para consolidar Patrimonio + Utilidad
    SELECT 
        Clasificacion,
        SUM(SaldoActual) AS SaldoActual,
        SUM(SaldoAnterior) AS SaldoAnterior,
        SUM(Variacion) AS Variacion,
        @es_provisional AS EsProvisional
    FROM Totales
    GROUP BY Clasificacion
    ORDER BY Clasificacion;
END;';
-- Fuente: Stored Procedures/ObtenerLibroMayor
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.ObtenerLibroMayor
    @id_empresa         INT,
    @id_cuenta_contable INT,
    @fecha_inicio       DATE,
    @fecha_fin          DATE
AS
BEGIN
    SET NOCOUNT ON;
 DECLARE @limite_moneda DATE=@fecha_fin; EXEC dbo.ValidarMonedaReporteContable @empresa=@id_empresa,@hasta=@limite_moneda;


    IF @fecha_inicio IS NULL OR @fecha_fin IS NULL OR @fecha_inicio > @fecha_fin
        THROW 50001, ''Rango de fechas inválido.'', 1;

    DECLARE @codigo VARCHAR(50), @nombre VARCHAR(150), @naturaleza VARCHAR(20);

    SELECT @codigo = codigo, @nombre = nombre, @naturaleza = naturaleza
    FROM dbo.CUENTA_CONTABLE
    WHERE id_cuenta_contable = @id_cuenta_contable
      AND id_empresa = @id_empresa;

    IF @naturaleza IS NULL
        THROW 50003, ''La cuenta contable no existe en la empresa.'', 1;

    DECLARE @saldo_inicial DECIMAL(18,2) =
    (
        SELECT ISNULL(SUM(CASE WHEN @naturaleza = ''Deudora'' THEN da.debe - da.haber
                               ELSE da.haber - da.debe END), 0)
        FROM dbo.DETALLE_ASIENTO da
        INNER JOIN dbo.VW_AsientosReconocidos ac ON ac.id_asiento = da.id_asiento
        INNER JOIN dbo.ESTADO e ON e.id_estado = ac.id_estado
        WHERE ac.id_empresa = @id_empresa
          AND da.id_cuenta_contable = @id_cuenta_contable
          AND ac.fecha_asiento < @fecha_inicio
    );

    SELECT
        ac.id_asiento                                            AS IdAsiento,
        da.id_linea                                              AS IdLinea,
        ac.fecha_asiento                                         AS Fecha,
        ac.numero_asiento                                        AS Referencia,
        COALESCE(NULLIF(da.descripcion, ''''), ac.descripcion)     AS Descripcion,
        da.debe                                                  AS Debito,
        da.haber                                                 AS Credito,
        @saldo_inicial + SUM(CASE WHEN @naturaleza = ''Deudora'' THEN da.debe - da.haber
                                  ELSE da.haber - da.debe END)
                         OVER (ORDER BY ac.fecha_asiento, ac.id_asiento, da.id_linea
                               ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW) AS SaldoAcumulado
    INTO #Mayor
    FROM dbo.DETALLE_ASIENTO da
    INNER JOIN dbo.VW_AsientosReconocidos ac ON ac.id_asiento = da.id_asiento
    INNER JOIN dbo.ESTADO e ON e.id_estado = ac.id_estado
    WHERE ac.id_empresa = @id_empresa
      AND da.id_cuenta_contable = @id_cuenta_contable
      AND ac.fecha_asiento BETWEEN @fecha_inicio AND @fecha_fin;

    SELECT
        @codigo                                   AS CodigoCuenta,
        @nombre                                   AS NombreCuenta,
        @naturaleza                               AS Naturaleza,
        @saldo_inicial                            AS SaldoInicial,
        ISNULL(SUM(Debito), 0)                    AS TotalDebito,
        ISNULL(SUM(Credito), 0)                   AS TotalCredito,
        @saldo_inicial + CASE WHEN @naturaleza = ''Deudora''
                              THEN ISNULL(SUM(Debito), 0) - ISNULL(SUM(Credito), 0)
                              ELSE ISNULL(SUM(Credito), 0) - ISNULL(SUM(Debito), 0) END AS SaldoFinal
    FROM #Mayor;

    SELECT Fecha, Referencia, Descripcion, Debito, Credito, SaldoAcumulado
    FROM #Mayor
    ORDER BY Fecha, IdAsiento, IdLinea;
END;';
-- Fuente: Stored Procedures/ObtenerFlujoEfectivo
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.ObtenerFlujoEfectivo
    @id_empresa         INT,
    @fecha_inicio       DATE,
    @fecha_fin          DATE,
    @incluir_pendientes BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
 DECLARE @limite_moneda DATE=@fecha_fin; EXEC dbo.ValidarMonedaReporteContable @empresa=@id_empresa,@hasta=@limite_moneda;


    IF @id_empresa IS NULL OR @fecha_inicio IS NULL OR @fecha_fin IS NULL OR @fecha_inicio > @fecha_fin
        THROW 50001, ''Rango de fechas inválido.'', 1;

    SET @incluir_pendientes = ISNULL(@incluir_pendientes, 1);

    DECLARE @efectivo TABLE
    (
        id_asiento          INT PRIMARY KEY,
        fecha               DATE NOT NULL,
        neto                DECIMAL(18,2) NOT NULL,
        estado_conciliacion VARCHAR(20) NOT NULL,
        incluido            BIT NOT NULL
    );

    INSERT INTO @efectivo (id_asiento, fecha, neto, estado_conciliacion, incluido)
    SELECT x.id_asiento, x.fecha, x.neto, x.estado_conciliacion,
           CASE WHEN x.estado_conciliacion = ''Pendiente'' AND @incluir_pendientes = 0 THEN 0 ELSE 1 END
    FROM (
        SELECT ac.id_asiento,
               ac.fecha_asiento AS fecha,
               SUM(da.debe - da.haber) AS neto,
               CASE WHEN MAX(CASE WHEN cb.id_cuenta_bancaria IS NOT NULL THEN 1 ELSE 0 END) = 0 THEN ''No aplica''
                    WHEN EXISTS (SELECT 1 FROM dbo.DETALLE_CONCILIACION dc WHERE dc.id_asiento = ac.id_asiento) THEN ''Conciliado''
                    ELSE ''Pendiente'' END AS estado_conciliacion
        FROM dbo.DETALLE_ASIENTO da
        INNER JOIN dbo.VW_AsientosReconocidos ac ON ac.id_asiento = da.id_asiento
        INNER JOIN dbo.ESTADO e            ON e.id_estado = ac.id_estado
        INNER JOIN dbo.CUENTA_CONTABLE cc  ON cc.id_cuenta_contable = da.id_cuenta_contable AND cc.id_empresa = @id_empresa
                                          AND cc.categoria_flujo = ''Efectivo''
        OUTER APPLY (SELECT TOP(1) b.id_cuenta_bancaria FROM dbo.CUENTA_BANCARIA b WHERE b.id_cuenta_contable=da.id_cuenta_contable AND b.id_empresa=@id_empresa ORDER BY b.id_cuenta_bancaria) cb
        WHERE ac.id_empresa = @id_empresa
          AND ac.fecha_asiento <= @fecha_fin
        GROUP BY ac.id_asiento, ac.fecha_asiento
    ) x;

    DECLARE @saldo_inicial DECIMAL(18,2) =
        (SELECT ISNULL(SUM(neto), 0) FROM @efectivo WHERE incluido = 1 AND fecha < @fecha_inicio);
    DECLARE @variacion DECIMAL(18,2) =
        (SELECT ISNULL(SUM(neto), 0) FROM @efectivo WHERE incluido = 1 AND fecha >= @fecha_inicio);

    DECLARE @flujo TABLE (id_asiento INT NOT NULL, categoria VARCHAR(20) NOT NULL, monto DECIMAL(18,2) NOT NULL);

    ;WITH Contra AS (
        SELECT e.id_asiento, e.neto,
               COALESCE(cc.categoria_flujo, ''Sin clasificar'') AS categoria,
               CASE WHEN e.neto > 0 THEN da.haber ELSE da.debe END AS peso
        FROM @efectivo e
        INNER JOIN dbo.DETALLE_ASIENTO da ON da.id_asiento = e.id_asiento
        INNER JOIN dbo.CUENTA_CONTABLE cc ON cc.id_cuenta_contable = da.id_cuenta_contable AND cc.id_empresa = @id_empresa
        WHERE e.incluido = 1 AND e.neto <> 0
          AND e.fecha BETWEEN @fecha_inicio AND @fecha_fin
          AND (cc.categoria_flujo IS NULL OR cc.categoria_flujo <> ''Efectivo'')
    ),
    Pesos AS (
        SELECT *,
               SUM(peso) OVER (PARTITION BY id_asiento) AS total_peso,
               ROW_NUMBER() OVER (PARTITION BY id_asiento ORDER BY peso DESC, categoria) AS rn
        FROM Contra
        WHERE peso > 0
    ),
    Parcial AS (
        SELECT *, CAST(ROUND(neto * peso / total_peso, 2) AS DECIMAL(18,2)) AS m
        FROM Pesos
    )
    INSERT INTO @flujo (id_asiento, categoria, monto)
    SELECT id_asiento, categoria,
           CASE WHEN rn = 1 THEN neto - (SUM(m) OVER (PARTITION BY id_asiento) - m) ELSE m END
    FROM Parcial;

    INSERT INTO @flujo (id_asiento, categoria, monto)
    SELECT e.id_asiento, ''Sin clasificar'', e.neto - ISNULL(f.total, 0)
    FROM @efectivo e
    LEFT JOIN (SELECT id_asiento, SUM(monto) AS total FROM @flujo GROUP BY id_asiento) f ON f.id_asiento = e.id_asiento
    WHERE e.incluido = 1 AND e.neto <> 0
      AND e.fecha BETWEEN @fecha_inicio AND @fecha_fin
      AND e.neto - ISNULL(f.total, 0) <> 0;

    SELECT
        cat.Categoria,
        ISNULL(SUM(CASE WHEN f.monto > 0 THEN f.monto END), 0)  AS Entradas,
        ISNULL(-SUM(CASE WHEN f.monto < 0 THEN f.monto END), 0) AS Salidas,
        ISNULL(SUM(f.monto), 0)                                 AS FlujoNeto
    FROM (VALUES (1, ''Operacion''), (2, ''Inversion''), (3, ''Financiamiento''), (4, ''Sin clasificar'')) cat (Orden, Categoria)
    LEFT JOIN @flujo f ON f.categoria = cat.Categoria
    GROUP BY cat.Orden, cat.Categoria
    ORDER BY cat.Orden;

    DECLARE @hay_movimientos BIT =
        CASE WHEN EXISTS (SELECT 1 FROM @efectivo WHERE fecha >= @fecha_inicio) THEN 1 ELSE 0 END;

    SELECT
        @saldo_inicial                 AS SaldoInicial,
        @variacion                     AS VariacionNeta,
        @saldo_inicial + @variacion    AS SaldoFinal,
        (SELECT moneda_base FROM dbo.EMPRESA WHERE id_empresa = @id_empresa) AS Moneda,
        CAST(CASE WHEN @hay_movimientos = 0 THEN 1 ELSE 0 END AS BIT) AS SinMovimientos,
        CASE WHEN @hay_movimientos = 0 THEN ''No hay movimientos de efectivo en el período seleccionado.'' END AS Mensaje,
        @incluir_pendientes            AS IncluyePendientes;

    SELECT
        s.Estado                                   AS EstadoConciliacion,
        COUNT(e.id_asiento)                        AS Movimientos,
        ISNULL(SUM(e.neto), 0)                     AS Neto,
        CAST(CASE WHEN s.Estado = ''Pendiente'' AND @incluir_pendientes = 0 THEN 0 ELSE 1 END AS BIT) AS Incluido
    FROM (VALUES (''Conciliado''), (''Pendiente''), (''No aplica'')) s (Estado)
    LEFT JOIN @efectivo e ON e.estado_conciliacion = s.Estado AND e.fecha >= @fecha_inicio
    GROUP BY s.Estado;
END;';
-- Fuente: Stored Procedures/AgregarCuentaContableRaiz
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE [dbo].[AgregarCuentaContableRaiz]
    @idEmpresa INT,
    @idUsuario INT,
    @codigo VARCHAR(50),
    @nombre VARCHAR(150),
    @tipoCuenta VARCHAR(50),
    @naturaleza VARCHAR(20),
    @conciliacionPagos BIT,
    @idEstado INT,
    @impuestos DECIMAL(9, 4) = NULL,
    @descripcion VARCHAR(500) = NULL,
    @categoriaFlujo VARCHAR(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    EXEC dbo.ValidarActorContable @empresa=@idEmpresa,@actor=@idUsuario,@administrar=1;

    SET @codigo = NULLIF(TRIM(@codigo), '''');
    SET @nombre = NULLIF(TRIM(@nombre), '''');

    IF @codigo IS NULL OR @nombre IS NULL OR @conciliacionPagos IS NULL
       OR @tipoCuenta IS NULL OR @naturaleza IS NULL
       OR @tipoCuenta NOT IN (''Activo'', ''Pasivo'', ''Patrimonio'', ''Ingreso'', ''Gasto'')
       OR @naturaleza NOT IN (''Deudora'', ''Acreedora'')
        THROW 51401, ''Complete los datos y seleccione una clasificación válida.'', 1;

    IF @idEstado IS NULL OR @idEstado NOT IN (SELECT id_estado FROM dbo.ESTADO WHERE nombre_estado IN (''Activo'',''Inactivo''))
        THROW 51402, ''Seleccione un estado válido.'', 1;

    SET @categoriaFlujo = NULLIF(TRIM(@categoriaFlujo), '''');

    IF @categoriaFlujo IS NOT NULL
       AND @categoriaFlujo NOT IN (''Efectivo'', ''Operacion'', ''Inversion'', ''Financiamiento'')
        THROW 51409, ''Seleccione una categoría de flujo válida.'', 1;

    IF @categoriaFlujo = ''Efectivo'' AND @tipoCuenta <> ''Activo''
        THROW 51410, ''La categoría Efectivo solo aplica a cuentas de tipo Activo.'', 1;

    IF @naturaleza<>CASE WHEN @tipoCuenta IN(''Activo'',''Gasto'') THEN ''Deudora'' ELSE ''Acreedora'' END THROW 51401,''La naturaleza no corresponde al tipo de cuenta.'',1;
    BEGIN TRY
        BEGIN TRANSACTION;

        IF EXISTS (
            SELECT 1 FROM dbo.CUENTA_CONTABLE WITH (UPDLOCK, HOLDLOCK)
            WHERE id_empresa = @idEmpresa AND codigo = @codigo
        )
            THROW 51404, ''Ya existe una cuenta con ese código en la empresa.'', 1;

        INSERT INTO dbo.CUENTA_CONTABLE
            (id_empresa, codigo, nombre, tipo_cuenta, naturaleza, nivel, id_estado,
             permite_movimientos, id_cuenta_principal, conciliacion_pagos, impuestos, descripcion,
             categoria_flujo)
        VALUES
            (@idEmpresa, @codigo, @nombre, @tipoCuenta, @naturaleza, 1, @idEstado,
             0, NULL, @conciliacionPagos, @impuestos, @descripcion,
             @categoriaFlujo);

        DECLARE @idCuenta INT = CONVERT(INT, SCOPE_IDENTITY());
        DECLARE @nuevo NVARCHAR(MAX) = (
            SELECT * FROM dbo.CUENTA_CONTABLE
            WHERE id_empresa = @idEmpresa AND id_cuenta_contable = @idCuenta
            FOR JSON PATH, WITHOUT_ARRAY_WRAPPER, INCLUDE_NULL_VALUES
        );

        INSERT INTO dbo.BITACORA
            (id_usuario, id_empresa, tabla_afectada, registro_id, accion, valor_anterior, valor_nuevo)
        VALUES (@idUsuario, @idEmpresa, ''CUENTA_CONTABLE'',
                CONVERT(VARCHAR(100), @idCuenta), ''AGREGAR'', NULL, @nuevo);

        COMMIT TRANSACTION;
        SELECT @idCuenta AS IdCuentaContable;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;';
-- Fuente: Stored Procedures/AgregarCuentaContable
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE [dbo].[AgregarCuentaContable]
    @idEmpresa INT,
    @idUsuario INT,
    @idCuentaPrincipal INT,
    @codigo VARCHAR(50),
    @nombre VARCHAR(150),
    @conciliacionPagos BIT,
    @idEstado INT,
    @impuestos DECIMAL(9, 4) = NULL,
    @descripcion VARCHAR(500) = NULL,
    @categoriaFlujo VARCHAR(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    EXEC dbo.ValidarActorContable @empresa=@idEmpresa,@actor=@idUsuario,@administrar=0;

    SET @codigo = NULLIF(TRIM(@codigo), '''');
    SET @nombre = NULLIF(TRIM(@nombre), '''');

    IF @codigo IS NULL OR @nombre IS NULL OR @idCuentaPrincipal IS NULL
       OR @conciliacionPagos IS NULL OR @idEstado IS NULL
        THROW 51401, ''Escriba todos los datos requeridos.'', 1;

    IF @idEstado NOT IN (SELECT id_estado FROM dbo.ESTADO WHERE nombre_estado IN (''Activo'',''Inactivo''))
        THROW 51402, ''Seleccione un estado válido.'', 1;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @tipoCuenta VARCHAR(50),
                @naturaleza VARCHAR(20),
                @nivel INT,
                @idCuenta INT,
                @nuevo NVARCHAR(MAX),
                @categoriaPadre VARCHAR(20);

        SELECT @tipoCuenta = tipo_cuenta,
               @naturaleza = naturaleza,
               @nivel = nivel + 1,
               @categoriaPadre = categoria_flujo
        FROM dbo.CUENTA_CONTABLE WITH (HOLDLOCK)
        WHERE id_cuenta_contable = @idCuentaPrincipal
          AND id_empresa = @idEmpresa
          AND id_estado = (SELECT id_estado FROM dbo.ESTADO WHERE nombre_estado=''Activo'');

        IF @nivel IS NULL
            THROW 51403, ''Seleccione una cuenta principal activa de su empresa.'', 1;

        SET @categoriaFlujo = COALESCE(NULLIF(TRIM(@categoriaFlujo), ''''), @categoriaPadre);

        IF @categoriaFlujo IS NOT NULL
           AND @categoriaFlujo NOT IN (''Efectivo'', ''Operacion'', ''Inversion'', ''Financiamiento'')
            THROW 51409, ''Seleccione una categoría de flujo válida.'', 1;

        IF @categoriaFlujo = ''Efectivo'' AND @tipoCuenta <> ''Activo''
            THROW 51410, ''La categoría Efectivo solo aplica a cuentas de tipo Activo.'', 1;

        IF EXISTS (
            SELECT 1
            FROM dbo.CUENTA_CONTABLE WITH (UPDLOCK, HOLDLOCK)
            WHERE id_empresa = @idEmpresa AND codigo = @codigo
        )
            THROW 51404, ''Ya existe una cuenta con ese código en la empresa.'', 1;


        IF @naturaleza<>CASE WHEN @tipoCuenta IN(''Activo'',''Gasto'') THEN ''Deudora'' ELSE ''Acreedora'' END THROW 51401,''La cuenta principal tiene una naturaleza incompatible. Solicite revisión contable.'',1;
        INSERT INTO dbo.CUENTA_CONTABLE
        (
            id_empresa, codigo, nombre, tipo_cuenta, naturaleza, nivel,
            id_estado, id_cuenta_principal, conciliacion_pagos, impuestos, descripcion,
            categoria_flujo
        )
        VALUES
        (
            @idEmpresa, @codigo, @nombre, @tipoCuenta, @naturaleza, @nivel,
            @idEstado, @idCuentaPrincipal, @conciliacionPagos, @impuestos, @descripcion,
            @categoriaFlujo
        );

        SET @idCuenta = CONVERT(INT, SCOPE_IDENTITY());

        SET @nuevo = (
            SELECT *
            FROM dbo.CUENTA_CONTABLE
            WHERE id_cuenta_contable = @idCuenta AND id_empresa = @idEmpresa
            FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
        );

        INSERT INTO dbo.BITACORA
            (id_usuario, id_empresa, tabla_afectada, registro_id,
             accion, valor_anterior, valor_nuevo)
        VALUES
            (@idUsuario, @idEmpresa, ''CUENTA_CONTABLE'',
             CONVERT(VARCHAR(100), @idCuenta), ''AGREGAR'', NULL, @nuevo);

        COMMIT TRANSACTION;

        SELECT @idCuenta AS IdCuentaContable;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;';
-- Fuente: Stored Procedures/EditarCuentaContable
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE [dbo].[EditarCuentaContable]
    @idEmpresa INT,
    @idUsuario INT,
    @idCuentaContable INT,
    @idCuentaPrincipal INT,
    @nombre VARCHAR(150),
    @conciliacionPagos BIT,
    @impuestos DECIMAL(9, 4) = NULL,
    @descripcion VARCHAR(500) = NULL,
    @categoriaFlujo VARCHAR(20) = NULL,
    @version BINARY(8)=NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    EXEC dbo.ValidarActorContable @empresa=@idEmpresa,@actor=@idUsuario,@administrar=0;
    SET @nombre = NULLIF(TRIM(@nombre), '''');
    SET @categoriaFlujo = NULLIF(TRIM(@categoriaFlujo), '''');

    IF @nombre IS NULL OR @conciliacionPagos IS NULL
        THROW 51401, ''Escriba todos los datos requeridos.'', 1;

    IF @categoriaFlujo IS NOT NULL
       AND @categoriaFlujo NOT IN (''Efectivo'', ''Operacion'', ''Inversion'', ''Financiamiento'')
        THROW 51409, ''Seleccione una categoría de flujo válida.'', 1;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @anterior NVARCHAR(MAX), @nuevo NVARCHAR(MAX),
                @principalAnterior INT, @nivel INT,
                @tipo VARCHAR(50), @naturaleza VARCHAR(20);

        SELECT @principalAnterior = id_cuenta_principal, @nivel = nivel,
               @tipo = tipo_cuenta, @naturaleza = naturaleza
        FROM dbo.CUENTA_CONTABLE WITH (UPDLOCK, HOLDLOCK)
        WHERE id_empresa = @idEmpresa AND id_cuenta_contable = @idCuentaContable;

        IF @naturaleza<>CASE WHEN @tipo IN(''Activo'',''Gasto'') THEN ''Deudora'' ELSE ''Acreedora'' END THROW 51401,''La cuenta tiene naturaleza incompatible; solicite revisión contable.'',1;
        IF @nivel IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.CUENTA_CONTABLE WHERE id_empresa=@idEmpresa AND id_cuenta_contable=@idCuentaContable AND version_fila=@version) THROW 51503,''La cuenta cambió. Vuelva a consultarla.'',1;
        IF @nivel IS NULL
            THROW 51405, ''La cuenta contable no existe.'', 1;

        IF @categoriaFlujo = ''Efectivo'' AND @tipo <> ''Activo''
            THROW 51410, ''La categoría Efectivo solo aplica a cuentas de tipo Activo.'', 1;

        IF @idCuentaPrincipal IS NULL AND @principalAnterior IS NOT NULL
            THROW 51403, ''Seleccione una cuenta principal activa de su empresa.'', 1;

        IF @idCuentaPrincipal = @idCuentaContable
            THROW 51407, ''Una cuenta no puede ser su propia cuenta principal.'', 1;

        IF @idCuentaPrincipal IS NOT NULL
           AND (@principalAnterior IS NULL OR @principalAnterior <> @idCuentaPrincipal)
        BEGIN
            DECLARE @nivelPrincipal INT;

            SELECT @nivelPrincipal = nivel
            FROM dbo.CUENTA_CONTABLE WITH (HOLDLOCK)
            WHERE id_empresa = @idEmpresa AND id_cuenta_contable = @idCuentaPrincipal
              AND id_estado = (SELECT id_estado FROM dbo.ESTADO WHERE nombre_estado=''Activo'') AND tipo_cuenta = @tipo AND naturaleza = @naturaleza;

            IF @nivelPrincipal IS NULL
                THROW 51403, ''Seleccione una cuenta principal activa de la misma empresa, tipo y naturaleza.'', 1;

            IF EXISTS (
                SELECT 1 FROM dbo.CUENTA_CONTABLE WITH (UPDLOCK, HOLDLOCK)
                WHERE id_empresa = @idEmpresa AND id_cuenta_principal = @idCuentaContable
            )
                THROW 51408, ''No se puede cambiar la principal de una cuenta que tiene subcuentas.'', 1;

            SET @nivel = @nivelPrincipal + 1;
        END;

        SELECT @anterior = (
            SELECT * FROM dbo.CUENTA_CONTABLE
            WHERE id_empresa = @idEmpresa AND id_cuenta_contable = @idCuentaContable
            FOR JSON PATH, WITHOUT_ARRAY_WRAPPER, INCLUDE_NULL_VALUES
        );

        UPDATE dbo.CUENTA_CONTABLE
        SET nombre = @nombre, id_cuenta_principal = @idCuentaPrincipal,
            conciliacion_pagos = @conciliacionPagos, impuestos = @impuestos,
            descripcion = @descripcion, nivel = @nivel,
            categoria_flujo = @categoriaFlujo
        WHERE id_empresa = @idEmpresa AND id_cuenta_contable = @idCuentaContable;

        SELECT @nuevo = (
            SELECT * FROM dbo.CUENTA_CONTABLE
            WHERE id_empresa = @idEmpresa AND id_cuenta_contable = @idCuentaContable
            FOR JSON PATH, WITHOUT_ARRAY_WRAPPER, INCLUDE_NULL_VALUES
        );

        INSERT dbo.BITACORA
            (id_usuario, id_empresa, tabla_afectada, registro_id,
             accion, valor_anterior, valor_nuevo)
        VALUES (@idUsuario, @idEmpresa, ''CUENTA_CONTABLE'',
                CONVERT(VARCHAR(100), @idCuentaContable), ''EDITAR'', @anterior, @nuevo);

        COMMIT TRANSACTION;
        SELECT @idCuentaContable AS IdCuentaContable;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;';
-- Fuente: Stored Procedures/GuardarConfiguracionContable
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.GuardarConfiguracionContable @empresa INT,@actor INT,@clave VARCHAR(50),@cuenta INT=NULL,@diario INT,@distribucion INT,@version BINARY(8)=NULL AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.ValidarActorContable @empresa,@actor,1;
 IF @clave IS NULL OR @clave NOT IN(''CUENTA_CXP'',''CUENTA_IVA_COMPRAS'',''CUENTA_GASTO_COMPRAS'',''CUENTA_CXC'',''CUENTA_IVA_VENTAS'',''CUENTA_INGRESO_DEFECTO'',''CUENTA_EFECTIVO_COBRO'',''CIRCUITO_COBROS'')THROW 51502,''Seleccione una clave contable válida.'',1;
 BEGIN TRY BEGIN TRAN;
 IF @clave=''CIRCUITO_COBROS'' AND @cuenta IS NOT NULL THROW 51502,''El circuito de cobros no admite cuenta contable.'',1;
 IF @clave<>''CIRCUITO_COBROS'' AND (@cuenta IS NULL OR NOT EXISTS(SELECT 1 FROM dbo.CUENTA_CONTABLE c WITH(HOLDLOCK) JOIN dbo.ESTADO e ON e.id_estado=c.id_estado WHERE c.id_empresa=@empresa AND c.id_cuenta_contable=@cuenta AND e.nombre_estado=''Activo'' AND c.permite_movimientos=1))THROW 51502,''La cuenta debe estar activa y permitir movimientos.'',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.DIARIO_CONTABLE WITH(HOLDLOCK) WHERE id_empresa=@empresa AND id_diario=@diario AND activo=1)THROW 51508,''Seleccione un diario activo de su empresa.'',1;
 IF @clave=''CIRCUITO_COBROS'' AND NOT EXISTS(SELECT 1 FROM dbo.DIARIO_CONTABLE WITH(HOLDLOCK) WHERE id_empresa=@empresa AND id_diario=@diario AND activo=1 AND tipo=''Bancos'') THROW 51521,''El circuito de cobros requiere un diario activo de Bancos.'',1;
 IF @clave=''CUENTA_CXC'' AND NOT EXISTS(SELECT 1 FROM dbo.DIARIO_CONTABLE WITH(HOLDLOCK) WHERE id_empresa=@empresa AND id_diario=@diario AND activo=1 AND tipo=''Ventas'') THROW 51529,''El reconocimiento de nuevas ventas requiere un diario activo de Ventas.'',1;
 IF @clave=''CUENTA_CXP'' AND NOT EXISTS(SELECT 1 FROM dbo.DIARIO_CONTABLE WITH(HOLDLOCK) WHERE id_empresa=@empresa AND id_diario=@diario AND activo=1 AND tipo=''Compras'') THROW 51526,''El reconocimiento de compras requiere un diario activo de Compras.'',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.DISTRIBUCION_ANALITICA d WITH(HOLDLOCK) JOIN dbo.ESTADO e ON e.id_estado=d.id_estado WHERE d.id_empresa=@empresa AND d.id_distribucion_analitica=@distribucion AND e.nombre_estado=''Activo'')THROW 51508,''Seleccione una distribución activa de su empresa.'',1;
 DECLARE @id INT,@antes NVARCHAR(MAX);
 SELECT @id=id_configuracion FROM dbo.CONFIGURACION_CONTABLE WITH(UPDLOCK,HOLDLOCK) WHERE id_empresa=@empresa AND clave=@clave;
 IF @id IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.CONFIGURACION_CONTABLE WHERE id_configuracion=@id AND version_fila=@version) THROW 51503,''La configuración cambió. Vuelva a consultarla.'',1;
 SELECT @antes=(SELECT * FROM dbo.CONFIGURACION_CONTABLE WHERE id_configuracion=@id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 IF @id IS NULL BEGIN INSERT dbo.CONFIGURACION_CONTABLE(id_empresa,clave,id_cuenta_contable,id_diario,id_distribucion_analitica)VALUES(@empresa,@clave,@cuenta,@diario,@distribucion);SET @id=CONVERT(INT,SCOPE_IDENTITY());END
 ELSE UPDATE dbo.CONFIGURACION_CONTABLE SET id_cuenta_contable=@cuenta,id_diario=@diario,id_distribucion_analitica=@distribucion WHERE id_configuracion=@id AND id_empresa=@empresa;
 DECLARE @nuevo NVARCHAR(MAX)=(SELECT * FROM dbo.CONFIGURACION_CONTABLE WHERE id_configuracion=@id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 INSERT dbo.BITACORA(id_empresa,id_usuario,tabla_afectada,registro_id,accion,valor_anterior,valor_nuevo)VALUES(@empresa,@actor,''CONFIGURACION_CONTABLE'',CONVERT(VARCHAR(100),@id),''GUARDAR'',@antes,@nuevo);
 COMMIT;SELECT @id;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH
END;';
-- Fuente: Stored Procedures/FacturarOrdenDeVenta
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE [dbo].[FacturarOrdenDeVenta]
    @id_cotizacion   INT,
    @id_empresa      INT,
    @id_cliente      INT,
    @id_usuario      INT,
    @numero_venta    VARCHAR(50),
    @numero_factura  VARCHAR(50),
    @tipo_factura    VARCHAR(50),
    @condicion_venta VARCHAR(50),
    @moneda          VARCHAR(10),
    @tipo_cambio     DECIMAL(18,6),
    @subtotal        DECIMAL(18,2),
    @impuesto        DECIMAL(18,2),
    @descuento       DECIMAL(18,2),
    @total           DECIMAL(18,2),
    @fecha_factura   DATETIME2,
    @id_termino_pago INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @id_estado_orden_venta INT;
    DECLARE @id_estado_facturado INT;
    DECLARE @id_estado_emitida INT;
    DECLARE @id_estado_borrador INT;
    DECLARE @id_estado_factura_borrador INT;
    DECLARE @id_estado_activo INT;
    DECLARE @id_venta INT;
    DECLARE @id_vendedor_responsable INT;
    DECLARE @id_factura INT;
    DECLARE @id_asiento INT;
    DECLARE @applock INT;
    DECLARE @n INT;
    DECLARE @numero_generado VARCHAR(50);
    DECLARE @numero_asiento VARCHAR(50);
    DECLARE @recurso_applock NVARCHAR(255);
    DECLARE @diario_factura INT,@distribucion_factura INT,@contacto_factura NVARCHAR(200);
    DECLARE @id_cuenta_cxc INT;
    DECLARE @id_cuenta_impuesto_ventas INT;
    DECLARE @id_cuenta_ingreso_defecto INT;
    DECLARE @termino_pago_nombre NVARCHAR(100);
    DECLARE @dias_credito INT;
    DECLARE @fecha_vencimiento DATETIME2(7);
    DECLARE @es_contado BIT;
    DECLARE @es_credito BIT;
    DECLARE @condicion_limpia VARCHAR(50);

    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @fecha_guardia_contable DATE=CONVERT(DATE,@fecha_factura);
        EXEC dbo.ValidarPeriodoContable @empresa=@id_empresa,@fecha=@fecha_guardia_contable;
        SET @fecha_guardia_contable=CONVERT(DATE,SYSDATETIME());
        EXEC dbo.ValidarPeriodoContable @empresa=@id_empresa,@fecha=@fecha_guardia_contable;

        -- Limpiamos la condición para evitar problemas con espacios o mayúsculas
        SET @condicion_limpia = LOWER(LTRIM(RTRIM(ISNULL(@condicion_venta, '''')))) COLLATE Latin1_General_CI_AI;

        -- Determinamos si es Contado o Crédito
        IF @condicion_limpia IN (''contado'', ''01'')
            SET @es_contado = 1;
        ELSE IF @condicion_limpia IN (''credito'', ''crédito'', ''02'')
            SET @es_credito = 1;
        ELSE
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS IdFactura, NULL AS NumeroFactura, ''Condición de venta inválida. Debe ser "Contado" o "Crédito".'' AS Mensaje;
            RETURN;
        END;

        /* ---------- Lógica del Término de Pago ---------- */
        IF @es_contado = 1
        BEGIN
            SET @fecha_vencimiento = @fecha_factura;
            
            -- Si es contado y mandan un id, validamos que sea de 0 días. Si no mandan, buscamos el de 0 días.
            IF @id_termino_pago IS NOT NULL AND @id_termino_pago > 0
            BEGIN
                SELECT @termino_pago_nombre = nombre FROM dbo.TERMINO_PAGO WHERE id_termino_pago = @id_termino_pago;
            END
            ELSE
            BEGIN
                SELECT TOP 1 @id_termino_pago = id_termino_pago, @termino_pago_nombre = nombre
                FROM dbo.TERMINO_PAGO 
                WHERE id_empresa = @id_empresa AND dias_credito = 0 AND activo = 1
                ORDER BY id_termino_pago;
            END
        END
        ELSE IF @es_credito = 1
        BEGIN
            -- Para crédito, el id del término es obligatorio o al menos buscamos uno con días > 0
            IF @id_termino_pago IS NOT NULL AND @id_termino_pago > 0
            BEGIN
                SELECT @termino_pago_nombre = nombre, @dias_credito = dias_credito
                FROM dbo.TERMINO_PAGO 
                WHERE id_termino_pago = @id_termino_pago AND id_empresa = @id_empresa;
            END
            ELSE
            BEGIN
                SELECT TOP 1 @id_termino_pago = id_termino_pago, @termino_pago_nombre = nombre, @dias_credito = dias_credito
                FROM dbo.TERMINO_PAGO 
                WHERE id_empresa = @id_empresa AND dias_credito > 0 AND activo = 1
                ORDER BY id_termino_pago;
            END

            SET @fecha_vencimiento = DATEADD(DAY, ISNULL(@dias_credito, 0), @fecha_factura);
        END;

        /* ---------- Estados por nombre ---------- */
        SELECT @id_estado_orden_venta = id_estado_cotizacion FROM ESTADO_COTIZACION WHERE nombre_estado = ''Orden de Venta'';
        SELECT @id_estado_facturado     = id_estado_cotizacion FROM ESTADO_COTIZACION WHERE nombre_estado = ''Facturado'';
        SELECT @id_estado_emitida       = id_estado FROM ESTADO WHERE nombre_estado = ''Emitida'';
        SELECT @id_estado_borrador      = id_estado FROM ESTADO WHERE nombre_estado = ''Borrador'';
        SELECT @id_estado_activo        = id_estado FROM ESTADO WHERE nombre_estado = ''Activo'';
        SELECT @id_estado_factura_borrador = id_estado_factura FROM ESTADO_FACTURA WHERE nombre_estado = ''Borrador'';

        /* ---------- Validaciones esenciales ---------- */
        
        -- 1. Cotización válida
        IF NOT EXISTS (SELECT 1 FROM COTIZACION WITH (UPDLOCK, HOLDLOCK) WHERE id_cotizacion = @id_cotizacion AND id_empresa = @id_empresa AND id_estado_cotizacion = @id_estado_orden_venta)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS IdFactura, NULL AS NumeroFactura, ''La cotización no está en estado Orden de Venta'' AS Mensaje;
            RETURN;
        END;

        SELECT @id_vendedor_responsable=id_vendedor_responsable FROM dbo.COTIZACION WITH(UPDLOCK,HOLDLOCK)
        WHERE id_cotizacion=@id_cotizacion AND id_empresa=@id_empresa;
        -- Copiar el histórico, incluso NULL: no reasignar al facturador ni al vendedor actual del contacto.

        -- 2. Evitar doble facturación
        IF EXISTS (SELECT 1 FROM VENTAS WITH (HOLDLOCK) WHERE id_cotizacion = @id_cotizacion)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS IdFactura, NULL AS NumeroFactura, ''La orden de venta ya fue facturada'' AS Mensaje;
            RETURN;
        END;

        -- 3. Obtener cuentas contables de la empresa (Si están en NULL, la factura se crea igual, sin asiento)
        SELECT @id_cuenta_cxc = id_cuenta_contable FROM dbo.CONFIGURACION_CONTABLE WHERE id_empresa = @id_empresa AND clave = ''CUENTA_CXC'';
        SELECT @id_cuenta_impuesto_ventas = id_cuenta_contable FROM dbo.CONFIGURACION_CONTABLE WHERE id_empresa = @id_empresa AND clave = ''CUENTA_IVA_VENTAS'';
        SELECT @id_cuenta_ingreso_defecto = id_cuenta_contable FROM dbo.CONFIGURACION_CONTABLE WHERE id_empresa = @id_empresa AND clave = ''CUENTA_INGRESO_DEFECTO'';

        /* ---------- Consecutivo de factura (Lock) ---------- */
        SET @recurso_applock = N''FAC-NUMERO-'' + CONVERT(NVARCHAR(11), @id_empresa);
        EXEC @applock = [sys].[sp_getapplock] @Resource = @recurso_applock, @LockMode = N''Exclusive'', @LockOwner = N''Transaction'', @LockTimeout = 8000;

        IF @applock < 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS IdFactura, NULL AS NumeroFactura, ''No se pudo obtener el consecutivo de factura'' AS Mensaje;
            RETURN;
        END;

        SELECT @n = ISNULL(MAX(TRY_CONVERT(INT, SUBSTRING(numero_factura, 5, 6))), 0)
        FROM FACTURA WITH (HOLDLOCK)
        WHERE id_empresa = @id_empresa AND numero_factura LIKE ''FAC-[0-9][0-9][0-9][0-9][0-9][0-9]'';

        SET @numero_generado = CONCAT(''FAC-'', RIGHT(CONCAT(''000000'', @n + 1), 6));

        /* ---------- Inserts Transaccionales ---------- */
        -- Venta
        INSERT INTO VENTAS (id_empresa, id_cliente, id_cotizacion, id_vendedor_responsable, id_usuario, numero_comprobante, tipo_comprobante, fecha_emision, condicion_venta, moneda, tipo_cambio, subtotal, impuesto, descuento, total, id_estado)
        VALUES (@id_empresa, @id_cliente, @id_cotizacion, @id_vendedor_responsable, @id_usuario, @numero_venta, ''Factura'', SYSDATETIME(), @condicion_venta, @moneda, @tipo_cambio, @subtotal, @impuesto, @descuento, @total, @id_estado_emitida);
        SET @id_venta = CAST(SCOPE_IDENTITY() AS INT);

        -- Detalle Venta
        INSERT INTO DETALLE_VENTA (id_venta, id_producto, cantidad, precio_unitario, porcentaje_descuento, porcentaje_impuesto, subtotal)
        SELECT @id_venta, id_producto, cantidad, precio_unitario, porcentaje_descuento, porcentaje_impuesto, subtotal FROM DETALLE_COTIZACION WHERE id_cotizacion = @id_cotizacion;

        -- Factura
        INSERT INTO FACTURA (id_venta, id_empresa, id_usuario, id_estado_factura, numero_factura, fecha_emision, tipo_factura, moneda, tipo_cambio, subtotal, impuesto, descuento, total, saldo_pendiente, fecha_vencimiento, id_termino_pago, termino_pago_nombre)
        VALUES (@id_venta, @id_empresa, @id_usuario, @id_estado_factura_borrador, @numero_generado, @fecha_factura, @tipo_factura, @moneda, @tipo_cambio, @subtotal, @impuesto, @descuento, @total, @total, @fecha_vencimiento, @id_termino_pago, @termino_pago_nombre);
        SET @id_factura = CAST(SCOPE_IDENTITY() AS INT);

        -- Detalle Factura
        INSERT INTO DETALLE_FACTURA (id_factura, id_producto, cantidad, precio_unitario, porcentaje_descuento, porcentaje_impuesto, subtotal)
        SELECT @id_factura, id_producto, cantidad, precio_unitario, porcentaje_descuento, porcentaje_impuesto, subtotal FROM DETALLE_COTIZACION WHERE id_cotizacion = @id_cotizacion;

        /* ---------- Asiento contable (Solo si la empresa tiene CxC configurada) ---------- */
        IF @id_cuenta_cxc IS NOT NULL
        BEGIN
            SELECT @diario_factura=c.id_diario,@distribucion_factura=c.id_distribucion_analitica
            FROM dbo.CONFIGURACION_CONTABLE c WITH(HOLDLOCK)
            JOIN dbo.DIARIO_CONTABLE d WITH(HOLDLOCK) ON d.id_diario=c.id_diario AND d.id_empresa=c.id_empresa AND d.tipo=''Ventas'' AND d.activo=1
            JOIN dbo.DISTRIBUCION_ANALITICA da ON da.id_distribucion_analitica=c.id_distribucion_analitica AND da.id_empresa=c.id_empresa
            JOIN dbo.ESTADO ed ON ed.id_estado=da.id_estado AND ed.nombre_estado=''Activo''
            WHERE c.id_empresa=@id_empresa AND c.clave=''CUENTA_CXC'';
            IF @diario_factura IS NULL THROW 51508,''Configure CUENTA_CXC con diario activo de Ventas y distribución activa para nuevas facturas.'',1;
            IF NULLIF(TRIM(@moneda),'''') IS NULL OR @moneda<>(SELECT moneda_base FROM dbo.EMPRESA WHERE id_empresa=@id_empresa) OR ISNULL(@tipo_cambio,0)<>1
             THROW 51508,''La facturación contable requiere moneda base y tipo de cambio 1; no se admite conversión histórica no implementada.'',1;
            SELECT @contacto_factura=nombre_razon_social FROM dbo.CLIENTE WHERE id_cliente=@id_cliente AND id_empresa=@id_empresa;
            IF @contacto_factura IS NULL THROW 51508,''El cliente de la factura no pertenece a la empresa.'',1;
            SET @numero_asiento = CONCAT(''AST-FAC-'', CONVERT(VARCHAR(11), @id_factura));
            
            INSERT INTO ASIENTO_CONTABLE (id_empresa, numero_asiento, fecha_asiento, descripcion, tipo_origen, total_debe, total_haber, id_estado, id_usuario,id_diario,moneda_documento,tipo_cambio_historico,referencia,contacto,origen_id)
            VALUES (@id_empresa, @numero_asiento, CAST(SYSDATETIME() AS DATE), CONCAT(''Factura '', @numero_generado), ''Factura'', @total, @total, @id_estado_borrador, @id_usuario,@diario_factura,@moneda,@tipo_cambio,@numero_generado,@contacto_factura,@id_factura);
            
            SET @id_asiento = CAST(SCOPE_IDENTITY() AS INT);

            -- Cargo a CxC
            INSERT INTO DETALLE_ASIENTO (id_asiento, id_cuenta_contable, id_distribucion_analitica, descripcion, debe, haber)
            VALUES (@id_asiento, @id_cuenta_cxc, @distribucion_factura, CONCAT(''CXC factura '', @numero_generado), @total, 0);

            -- Abono a Cuentas de Ingreso
            INSERT INTO DETALLE_ASIENTO (id_asiento, id_cuenta_contable, id_distribucion_analitica, descripcion, debe, haber)
            SELECT @id_asiento, COALESCE(p.id_cuenta_ingreso, @id_cuenta_ingreso_defecto), @distribucion_factura, CONCAT(''Ingreso factura '', @numero_generado), 0, SUM(df.subtotal)
            FROM DETALLE_FACTURA df
            INNER JOIN PRODUCTO p ON p.id_producto = df.id_producto
            WHERE df.id_factura = @id_factura AND COALESCE(p.id_cuenta_ingreso, @id_cuenta_ingreso_defecto) IS NOT NULL
            GROUP BY COALESCE(p.id_cuenta_ingreso, @id_cuenta_ingreso_defecto)
            HAVING SUM(df.subtotal) <> 0;

            -- Abono a IVA
            IF @impuesto > 0 AND @id_cuenta_impuesto_ventas IS NOT NULL
            BEGIN
                INSERT INTO DETALLE_ASIENTO (id_asiento, id_cuenta_contable, id_distribucion_analitica, descripcion, debe, haber)
                VALUES (@id_asiento, @id_cuenta_impuesto_ventas, @distribucion_factura, CONCAT(''Impuesto factura '', @numero_generado), 0, @impuesto);
            END;
        END;

        /* ---------- Actualizar estado de la cotización ---------- */
        UPDATE COTIZACION SET id_estado_cotizacion = @id_estado_facturado WHERE id_cotizacion = @id_cotizacion;

        COMMIT TRANSACTION;

        SELECT @id_factura AS IdFactura, @numero_generado AS NumeroFactura, ''Facturación exitosa'' AS Mensaje;

    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;';
-- Fuente: Stored Procedures/ObtenerReporteCuentasPorPagar
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE [dbo].[ObtenerReporteCuentasPorPagar]
    @id_empresa        INT,
    @id_proveedor      INT = NULL,
    @solo_vencidas     BIT = 0,
    @fecha_corte       DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
 
    SET @fecha_corte = ISNULL(@fecha_corte, CAST(GETDATE() AS DATE));
 
    SELECT 
    p.id_proveedor AS IdProveedor, NULLIF(TRIM(fp.moneda),'''') AS Moneda,
    p.nombre_razon_social AS Proveedor,
    cpp.id_cuenta_pagar AS IdCuentaPagar,
    COALESCE(NULLIF(TRIM(fp.numero_factura), ''''), CONCAT(N''Orden '', oc.numero_orden, N'' (sin factura documentada)'')) AS NumeroFacturaCompra,
    cpp.fecha_emision AS FechaEmision,
    cpp.fecha_vencimiento AS FechaVencimiento,
    cpp.monto_original AS MontoTotal,
    (cpp.monto_original - cpp.saldo_pendiente) AS PagosAplicados,
    cpp.saldo_pendiente AS SaldoPendiente,
    CASE 
        WHEN cpp.saldo_pendiente = 0 THEN ''Pagada''
        WHEN cpp.fecha_vencimiento < @fecha_corte THEN ''Vencida''
        ELSE ''Por Vencer''
    END AS EstadoVencimiento,
    CASE 
        WHEN cpp.fecha_vencimiento < @fecha_corte AND cpp.saldo_pendiente > 0 
        THEN DATEDIFF(DAY, cpp.fecha_vencimiento, @fecha_corte)
        ELSE 0
    END AS DiasAtraso
    FROM dbo.CUENTA_POR_PAGAR cpp
    INNER JOIN dbo.ORDEN_COMPRA oc ON oc.id_orden_compra = cpp.id_orden_compra
    INNER JOIN dbo.PROVEEDOR p ON p.id_proveedor = cpp.id_proveedor
        AND p.id_proveedor = oc.id_proveedor
        AND p.id_empresa = oc.id_empresa
    LEFT JOIN dbo.FACTURA_PROVEEDOR fp ON fp.id_cuenta_pagar = cpp.id_cuenta_pagar
        AND fp.id_orden_compra = oc.id_orden_compra
        AND fp.id_proveedor = p.id_proveedor
        AND fp.id_empresa = oc.id_empresa
    WHERE oc.id_empresa = @id_empresa
      AND cpp.saldo_pendiente > 0
      AND (@id_proveedor IS NULL OR cpp.id_proveedor = @id_proveedor)
      AND (@solo_vencidas = 0 OR cpp.fecha_vencimiento < @fecha_corte)
    ORDER BY p.nombre_razon_social, cpp.fecha_vencimiento;
 
    IF NOT EXISTS (
        SELECT 1 
        FROM dbo.CUENTA_POR_PAGAR cpp
        INNER JOIN dbo.ORDEN_COMPRA oc ON oc.id_orden_compra = cpp.id_orden_compra
        INNER JOIN dbo.PROVEEDOR p ON p.id_proveedor = cpp.id_proveedor
            AND p.id_proveedor = oc.id_proveedor
            AND p.id_empresa = oc.id_empresa
        WHERE oc.id_empresa = @id_empresa
          AND cpp.saldo_pendiente > 0
          AND (@id_proveedor IS NULL OR cpp.id_proveedor = @id_proveedor)
          AND (@solo_vencidas = 0 OR cpp.fecha_vencimiento < @fecha_corte)
    )
    BEGIN
        SELECT 
            ''No hay cuentas por pagar registradas para los filtros seleccionados'' AS Mensaje;
    END;
END;';
 IF OBJECT_ID('dbo.VW_AsientosReconocidos','V') IS NULL OR OBJECT_ID('dbo.ValidarMonedaReporteContable','P') IS NULL THROW 51000,'No se verificaron los objetos nuevos.',1;
 COMMIT;
 SELECT 'Actualización completada. No se repararon naturalezas ni metadatos históricos.' Resultado;
 SELECT name,type_desc FROM sys.objects WHERE object_id IN(OBJECT_ID('dbo.VW_AsientosReconocidos'),OBJECT_ID('dbo.ValidarMonedaReporteContable'));
END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK; THROW; END CATCH;
