
CREATE   PROCEDURE dbo.ObtenerReporteAdHoc
    @columnas    NVARCHAR(MAX),
    @id_empresa  INT,
    @limite      INT = 1000,
    @col_empresa SYSNAME = 'IdEmpresa'
AS
BEGIN
    SET NOCOUNT ON;
    IF @id_empresa IS NULL OR @id_empresa<=0 THROW 50004,'Contexto empresarial no válido.',1;
    IF @limite IS NULL OR @limite NOT BETWEEN 1 AND 10000 THROW 50002,'El límite debe estar entre 1 y 10000.',1;
    IF @col_empresa NOT IN ('IdEmpresa','id_empresa') OR @col_empresa IS NULL THROW 50004,'Columna de aislamiento no válida.',1;

    IF @columnas IS NULL OR ISJSON(@columnas) <> 1
        THROW 50002, 'Debe enviar un JSON válido con las columnas seleccionadas.', 1;

    CREATE TABLE #sel (
        orden INT, vista VARCHAR(100), columna VARCHAR(100),
        alias_tabla VARCHAR(10), alias_col NVARCHAR(200)
    );

    INSERT INTO #sel (orden, vista, columna)
    SELECT CAST([key] AS INT), JSON_VALUE(value, '$.vista'), JSON_VALUE(value, '$.columna')
    FROM OPENJSON(@columnas);

    IF (SELECT COUNT(*) FROM #sel)>64 THROW 50002,'Seleccione como máximo 64 columnas.',1;
    IF NOT EXISTS (SELECT 1 FROM #sel)
        THROW 50002, 'Debe seleccionar al menos una columna.', 1;

    IF EXISTS (SELECT 1 FROM #sel s
               WHERE NOT EXISTS (SELECT 1 FROM dbo.DICCIONARIO_DATOS d
                                 WHERE d.vista = s.vista AND d.columna = s.columna))
        THROW 50001, 'Una o más columnas/vistas seleccionadas no son válidas.', 1;

    CREATE TABLE #vistas (
        idx INT IDENTITY(1,1), vista VARCHAR(100), esquema SYSNAME, alias VARCHAR(10),
        unida BIT NOT NULL DEFAULT 0, orden_union INT NULL, condicion NVARCHAR(MAX) NULL,
        tiene_empresa BIT NULL, columna_empresa SYSNAME NULL
    );

    INSERT INTO #vistas (vista, esquema)
    SELECT s.vista, sc.name
    FROM (SELECT vista, MIN(orden) AS o FROM #sel GROUP BY vista) s
    JOIN sys.views   sv ON sv.name = s.vista
    JOIN sys.schemas sc ON sc.schema_id = sv.schema_id AND sc.name='dbo'
    ORDER BY s.o;

    IF (SELECT COUNT(DISTINCT vista) FROM #sel) <> (SELECT COUNT(*) FROM #vistas)
        THROW 50001, 'Alguna de las vistas seleccionadas no existe en la base de datos.', 1;

    IF EXISTS (SELECT 1 FROM #sel s JOIN #vistas v ON v.vista = s.vista
               WHERE COL_LENGTH(QUOTENAME(v.esquema) + '.' + QUOTENAME(v.vista), s.columna) IS NULL)
        THROW 50001, 'Alguna de las columnas seleccionadas no existe en su vista.', 1;

    UPDATE #vistas
    SET alias = 'v' + CAST(idx AS VARCHAR(5)),
        columna_empresa = CASE
          WHEN COL_LENGTH(QUOTENAME(esquema)+'.'+QUOTENAME(vista),'IdEmpresa') IS NOT NULL THEN 'IdEmpresa'
          WHEN COL_LENGTH(QUOTENAME(esquema)+'.'+QUOTENAME(vista),'id_empresa') IS NOT NULL THEN 'id_empresa' END;
    UPDATE #vistas SET tiene_empresa=CASE WHEN columna_empresa IS NOT NULL THEN 1 ELSE 0 END;
    IF EXISTS(SELECT 1 FROM #vistas WHERE tiene_empresa=0)
        THROW 50004,'Todas las fuentes deben permitir aislamiento empresarial.',1;

    UPDATE #vistas SET unida = 1, orden_union = 0 WHERE idx = 1;
    UPDATE s SET alias_tabla = v.alias FROM #sel s JOIN #vistas v ON v.vista = s.vista;

    UPDATE s
    SET alias_col = CASE WHEN (SELECT COUNT(*) FROM #sel s2
                               JOIN dbo.DICCIONARIO_DATOS d2 ON d2.vista = s2.vista AND d2.columna = s2.columna
                               WHERE d2.nombre_amigable = d.nombre_amigable) > 1
                         THEN d.nombre_amigable + ' (' + RIGHT(s.vista, CHARINDEX('_', REVERSE(s.vista)) - 1) + ')'
                         ELSE d.nombre_amigable END
    FROM #sel s
    JOIN dbo.DICCIONARIO_DATOS d ON d.vista = s.vista AND d.columna = s.columna;

    DECLARE @n INT = 1, @ni INT, @ji INT, @cond NVARCHAR(MAX);

    WHILE EXISTS (SELECT 1 FROM #vistas WHERE unida = 0)
    BEGIN
        SET @ni = NULL; SET @ji = NULL; SET @cond = NULL;

        SELECT TOP (1) @ni = n.idx, @ji = j.idx
        FROM #vistas n
        JOIN #vistas j ON j.unida = 1
        JOIN dbo.DICCIONARIO_DATOS dn ON dn.vista = n.vista AND dn.llave IS NOT NULL
        JOIN dbo.DICCIONARIO_DATOS dj ON dj.vista = j.vista AND dj.llave = dn.llave
        WHERE n.unida = 0
        ORDER BY n.idx, j.idx;

        IF @ni IS NULL
            THROW 50003, 'Las vistas seleccionadas no tienen una relación definida entre sí.', 1;

        SELECT @cond = STRING_AGG(
                   CAST(j.alias + '.' + QUOTENAME(dj.columna) + ' = ' + n.alias + '.' + QUOTENAME(dn.columna)
                        AS NVARCHAR(MAX)), ' AND ')
        FROM #vistas n
        JOIN #vistas j ON j.idx = @ji
        JOIN dbo.DICCIONARIO_DATOS dn ON dn.vista = n.vista AND dn.llave IS NOT NULL
        JOIN dbo.DICCIONARIO_DATOS dj ON dj.vista = j.vista AND dj.llave = dn.llave
        WHERE n.idx = @ni;

        UPDATE #vistas SET unida = 1, orden_union = @n, condicion = @cond WHERE idx = @ni;
        SET @n += 1;
    END

    DECLARE @select NVARCHAR(MAX), @from NVARCHAR(MAX), @joins NVARCHAR(MAX), @sql NVARCHAR(MAX);

    SELECT @select = STRING_AGG(
               CAST(alias_tabla + '.' + QUOTENAME(columna) + ' AS ' + QUOTENAME(alias_col) AS NVARCHAR(MAX)), ', ')
               WITHIN GROUP (ORDER BY orden)
    FROM #sel;

    SELECT @from = QUOTENAME(esquema) + '.' + QUOTENAME(vista) + ' ' + alias
    FROM #vistas WHERE orden_union = 0;

    SELECT @joins = STRING_AGG(
               CAST('LEFT JOIN ' + QUOTENAME(esquema) + '.' + QUOTENAME(vista) + ' ' + alias
                    + ' ON ' + condicion
                    + CASE WHEN tiene_empresa = 1
                           THEN ' AND ' + alias + '.' + QUOTENAME(columna_empresa) + ' = @id_empresa'
                           ELSE '' END AS NVARCHAR(MAX)), CHAR(10))
               WITHIN GROUP (ORDER BY orden_union)
    FROM #vistas WHERE orden_union > 0;

    DECLARE @columna_base SYSNAME=(SELECT columna_empresa FROM #vistas WHERE orden_union=0);
    SET @sql = N'SELECT TOP (@limite) ' + @select + CHAR(10)
             + N'FROM ' + @from + CHAR(10)
             + ISNULL(@joins, N'') + CHAR(10)
             + N'WHERE v1.' + QUOTENAME(@columna_base) + N' = @id_empresa;';

    EXEC sp_executesql @sql, N'@limite INT, @id_empresa INT',
         @limite = @limite, @id_empresa = @id_empresa;
END