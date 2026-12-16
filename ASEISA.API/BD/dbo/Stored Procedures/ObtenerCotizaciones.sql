
CREATE PROCEDURE [dbo].[ObtenerCotizaciones]
    @id_empresa INT,
    @pagina INT = 1,
    @tamano_pagina INT = 10,
    @busqueda VARCHAR(150) = NULL,
    @id_estado_cotizacion INT = NULL,
    @solo_ordenes_facturables BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    SET @pagina = CASE
        WHEN @pagina IS NULL OR @pagina < 1 THEN 1
        ELSE @pagina
    END;

    SET @tamano_pagina = CASE
        WHEN @tamano_pagina IS NULL OR @tamano_pagina < 1 THEN 10
        WHEN @tamano_pagina > 100 THEN 100
        ELSE @tamano_pagina
    END;

    SET @busqueda = NULLIF(LTRIM(RTRIM(@busqueda)), '');

    DECLARE @Offset BIGINT =
        (CONVERT(BIGINT, @pagina) - 1) * @tamano_pagina;

    DECLARE @id_cancelada INT,
            @id_rechazada INT,
            @id_facturado INT;

    SELECT @id_cancelada = id_estado_cotizacion
    FROM dbo.ESTADO_COTIZACION
    WHERE nombre_estado = 'Cancelada';

    SELECT @id_rechazada = id_estado_cotizacion
    FROM dbo.ESTADO_COTIZACION
    WHERE nombre_estado = 'Rechazada';

    SELECT @id_facturado = id_estado_cotizacion
    FROM dbo.ESTADO_COTIZACION
    WHERE nombre_estado = 'Facturado';

    SELECT COUNT(*)
    FROM dbo.COTIZACION c WITH (NOLOCK)
    INNER JOIN dbo.CLIENTE cli WITH (NOLOCK)
        ON cli.id_cliente = c.id_cliente
        AND cli.id_empresa = c.id_empresa
    INNER JOIN dbo.ESTADO_COTIZACION e WITH (NOLOCK)
        ON e.id_estado_cotizacion = c.id_estado_cotizacion
    WHERE c.id_empresa = @id_empresa
      AND (@solo_ordenes_facturables=0 OR e.nombre_estado=N'Orden de Venta')
      AND (
          @id_estado_cotizacion IS NOT NULL
          OR (
              (@id_cancelada IS NULL OR c.id_estado_cotizacion <> @id_cancelada)
              AND (@id_rechazada IS NULL OR c.id_estado_cotizacion <> @id_rechazada)
              AND (@id_facturado IS NULL OR c.id_estado_cotizacion <> @id_facturado)
          )
      )
      AND (
          @busqueda IS NULL
          OR c.numero_cotizacion LIKE '%' + @busqueda + '%'
          OR cli.nombre_razon_social LIKE '%' + @busqueda + '%'
      )
      AND (
          @id_estado_cotizacion IS NULL
          OR c.id_estado_cotizacion = @id_estado_cotizacion
      );

    SELECT
        c.id_cotizacion AS IdCotizacion,
        c.id_empresa AS IdEmpresa,
        c.id_cliente AS IdCliente,
        cli.nombre_razon_social AS NombreCliente,
        c.numero_cotizacion AS NumeroCotizacion,
        c.fecha_emision AS FechaEmision,
        c.fecha_vencimiento AS FechaVencimiento,
        c.moneda AS Moneda,
        c.tipo_cambio AS TipoCambio,
        c.subtotal AS Subtotal,
        c.impuesto AS Impuesto,
        c.descuento AS Descuento,
        c.total AS Total,
        c.id_estado_cotizacion AS IdEstado,
        e.nombre_estado AS Estado
    FROM dbo.COTIZACION c WITH (NOLOCK)
    INNER JOIN dbo.CLIENTE cli WITH (NOLOCK)
        ON cli.id_cliente = c.id_cliente
        AND cli.id_empresa = c.id_empresa
    INNER JOIN dbo.ESTADO_COTIZACION e WITH (NOLOCK)
        ON e.id_estado_cotizacion = c.id_estado_cotizacion
    WHERE c.id_empresa = @id_empresa
      AND (@solo_ordenes_facturables=0 OR e.nombre_estado=N'Orden de Venta')
      AND (
          @id_estado_cotizacion IS NOT NULL
          OR (
              (@id_cancelada IS NULL OR c.id_estado_cotizacion <> @id_cancelada)
              AND (@id_rechazada IS NULL OR c.id_estado_cotizacion <> @id_rechazada)
              AND (@id_facturado IS NULL OR c.id_estado_cotizacion <> @id_facturado)
          )
      )
      AND (
          @busqueda IS NULL
          OR c.numero_cotizacion LIKE '%' + @busqueda + '%'
          OR cli.nombre_razon_social LIKE '%' + @busqueda + '%'
      )
      AND (
          @id_estado_cotizacion IS NULL
          OR c.id_estado_cotizacion = @id_estado_cotizacion
      )
    ORDER BY c.fecha_emision DESC, c.id_cotizacion DESC
    OFFSET @Offset ROWS
    FETCH NEXT @tamano_pagina ROWS ONLY;
END;