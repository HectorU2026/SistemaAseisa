

CREATE   PROCEDURE dbo.ObtenerFlujoEfectivo
    @id_empresa         INT,
    @fecha_inicio       DATE,
    @fecha_fin          DATE,
    @incluir_pendientes BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
 DECLARE @limite_moneda DATE=@fecha_fin; EXEC dbo.ValidarMonedaReporteContable @empresa=@id_empresa,@hasta=@limite_moneda;


    IF @id_empresa IS NULL OR @fecha_inicio IS NULL OR @fecha_fin IS NULL OR @fecha_inicio > @fecha_fin
        THROW 50001, 'Rango de fechas inválido.', 1;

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
           CASE WHEN x.estado_conciliacion = 'Pendiente' AND @incluir_pendientes = 0 THEN 0 ELSE 1 END
    FROM (
        SELECT ac.id_asiento,
               ac.fecha_asiento AS fecha,
               SUM(da.debe - da.haber) AS neto,
               CASE WHEN MAX(CASE WHEN cb.id_cuenta_bancaria IS NOT NULL THEN 1 ELSE 0 END) = 0 THEN 'No aplica'
                    WHEN EXISTS (SELECT 1 FROM dbo.DETALLE_CONCILIACION dc WHERE dc.id_asiento = ac.id_asiento) THEN 'Conciliado'
                    ELSE 'Pendiente' END AS estado_conciliacion
        FROM dbo.DETALLE_ASIENTO da
        INNER JOIN dbo.VW_AsientosReconocidos ac ON ac.id_asiento = da.id_asiento
        INNER JOIN dbo.ESTADO e            ON e.id_estado = ac.id_estado
        INNER JOIN dbo.CUENTA_CONTABLE cc  ON cc.id_cuenta_contable = da.id_cuenta_contable AND cc.id_empresa = @id_empresa
                                          AND cc.categoria_flujo = 'Efectivo'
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
               COALESCE(cc.categoria_flujo, 'Sin clasificar') AS categoria,
               CASE WHEN e.neto > 0 THEN da.haber ELSE da.debe END AS peso
        FROM @efectivo e
        INNER JOIN dbo.DETALLE_ASIENTO da ON da.id_asiento = e.id_asiento
        INNER JOIN dbo.CUENTA_CONTABLE cc ON cc.id_cuenta_contable = da.id_cuenta_contable AND cc.id_empresa = @id_empresa
        WHERE e.incluido = 1 AND e.neto <> 0
          AND e.fecha BETWEEN @fecha_inicio AND @fecha_fin
          AND (cc.categoria_flujo IS NULL OR cc.categoria_flujo <> 'Efectivo')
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
    SELECT e.id_asiento, 'Sin clasificar', e.neto - ISNULL(f.total, 0)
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
    FROM (VALUES (1, 'Operacion'), (2, 'Inversion'), (3, 'Financiamiento'), (4, 'Sin clasificar')) cat (Orden, Categoria)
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
        CASE WHEN @hay_movimientos = 0 THEN 'No hay movimientos de efectivo en el período seleccionado.' END AS Mensaje,
        @incluir_pendientes            AS IncluyePendientes;

    SELECT
        s.Estado                                   AS EstadoConciliacion,
        COUNT(e.id_asiento)                        AS Movimientos,
        ISNULL(SUM(e.neto), 0)                     AS Neto,
        CAST(CASE WHEN s.Estado = 'Pendiente' AND @incluir_pendientes = 0 THEN 0 ELSE 1 END AS BIT) AS Incluido
    FROM (VALUES ('Conciliado'), ('Pendiente'), ('No aplica')) s (Estado)
    LEFT JOIN @efectivo e ON e.estado_conciliacion = s.Estado AND e.fecha >= @fecha_inicio
    GROUP BY s.Estado;
END;
