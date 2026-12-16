-- SES-008. Preparado para revisión; NO EJECUTADO por Codex.
-- Sólo definiciones. No inserta ni modifica registros ni catálogos.
-- Respaldar previamente y revisar en una copia aislada. Publicar API/Web/Seguridad después de sincronizar SQL.
USE [ASEISA_BD];
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @aprobar BIT=0;
IF CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))<>N'JACP-DESKTOP130' OR DB_NAME()<>N'ASEISA_BD' OR DB_ID()<>5
 THROW 51000,'Instancia o base inesperada.',1;
IF @@TRANCOUNT<>0 THROW 51000,'Cierre otras transacciones antes de continuar.',1;
IF @aprobar<>1
BEGIN
 SELECT N'Revisión sin cambios. Cambie @aprobar a 1 únicamente después de revisar y respaldar.' AS Resultado;
 RETURN;
END;
BEGIN TRY
 BEGIN TRANSACTION;

 -- dbo.ValidarActorCompra
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.ValidarActorCompra @empresa INT,@actor INT,@anular BIT=0 AS
BEGIN
 SET NOCOUNT ON;
 IF dbo.UsuarioVigente(@actor)<>1 OR NOT EXISTS(SELECT 1 FROM dbo.USUARIO WHERE id_usuario=@actor AND id_empresa=@empresa AND es_plataforma=0)
 THROW 51201,''La identidad empresarial no está autorizada.'',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.ROL_USUARIO ru JOIN dbo.ROL r ON r.id_rol=ru.id_rol
 JOIN dbo.ESTADO e ON e.id_estado=ru.id_estado JOIN dbo.ESTADO er ON er.id_estado=r.id_estado
 WHERE ru.id_usuario=@actor AND e.nombre_estado=''Activo'' AND er.nombre_estado=''Activo'' AND (r.nombre IN(''Administrador'',''Contador'') OR (@anular=0 AND r.nombre=''Comprador'')))
 THROW 51201,''No dispone del permiso para gestionar compras.'',1;
END;
';

 -- dbo.AgregarCompra
 EXEC sys.sp_executesql N'-- Ejecutar despues de 01_Compras_Estructura.sql. Requiere SQL Server 2016 SP1+
-- y compatibilidad 130+ por OPENJSON. Los lotes de instalacion son independientes.
CREATE OR ALTER PROCEDURE dbo.AgregarCompra
    @id_empresa INT,
    @id_usuario INT,
    @id_proveedor INT,
    @productos NVARCHAR(MAX),
    @id_termino_pago INT = NULL,
    @porcentaje_descuento DECIMAL(5,2) = 0,
    @confirmacion_llegada BIT = 0,
    @id_estado INT = NULL,
    @fecha_requerida DATETIME2(7) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
 EXEC dbo.ValidarActorCompra @empresa=@id_empresa,@actor=@id_usuario;
    IF @@TRANCOUNT <> 0
        THROW 51200, ''Ejecute este SP sin una transaccion externa.'', 1;
    IF @porcentaje_descuento IS NULL OR @porcentaje_descuento NOT BETWEEN 0 AND 100
        THROW 51202, ''El descuento debe ser un porcentaje entre 0 y 100.'', 1;
    IF @confirmacion_llegada IS NULL
        THROW 51203, ''Indique confirmacion de llegada.'', 1;
    IF @confirmacion_llegada = 1 THROW 51203, ''La recepción debe registrarse mediante el proceso de inventario.'', 1;
    -- JSON: [{"idProducto":1,"cantidad":2,"precioUnitario":1000.00}]
    IF @productos IS NULL OR ISJSON(@productos) <> 1
        THROW 51204, ''Ingrese una lista JSON valida de productos.'', 1;
    IF LEFT(LTRIM(REPLACE(REPLACE(REPLACE(@productos,CHAR(9),'' ''),CHAR(10),'' ''),CHAR(13),'' '')),1) <> ''[''
        THROW 51204, ''Productos debe ser un arreglo JSON.'', 1;
    IF (SELECT COUNT(*) FROM OPENJSON(@productos)) NOT BETWEEN 1 AND 500
        THROW 51205, ''La compra requiere entre 1 y 500 productos.'', 1;
    IF EXISTS (SELECT 1 FROM OPENJSON(@productos) WHERE type <> 5)
        THROW 51204, ''Cada producto debe ser un objeto JSON.'', 1;
    -- Exigir numeros JSON, sin propiedades repetidas ni conversiones desde textos.
    IF EXISTS (
        SELECT 1 FROM OPENJSON(@productos) j
        WHERE (SELECT COUNT(*) FROM OPENJSON(j.value)
               WHERE [key] IN (''idProducto'',''cantidad'',''precioUnitario'')) <> 3
           OR (SELECT COUNT(DISTINCT [key]) FROM OPENJSON(j.value)
               WHERE [key] IN (''idProducto'',''cantidad'',''precioUnitario'') AND type = 2) <> 3)
        THROW 51206, ''Cada linea requiere idProducto, cantidad y precioUnitario numericos.'', 1;

    DECLARE @entrada TABLE(id_producto INT, cantidad INT, precio_unitario DECIMAL(18,2));
    IF EXISTS (
        SELECT 1 FROM OPENJSON(@productos) j
        WHERE TRY_CONVERT(INT, JSON_VALUE(j.value,''$.idProducto'')) IS NULL
           OR TRY_CONVERT(INT, JSON_VALUE(j.value,''$.idProducto'')) <= 0
           OR TRY_CONVERT(INT, JSON_VALUE(j.value,''$.cantidad'')) IS NULL
           OR TRY_CONVERT(INT, JSON_VALUE(j.value,''$.cantidad'')) <= 0
           OR TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(j.value,''$.precioUnitario'')) IS NULL
           OR TRY_CONVERT(DECIMAL(28,10),JSON_VALUE(j.value,''$.precioUnitario'')) IS NULL
           OR TRY_CONVERT(DECIMAL(28,10),JSON_VALUE(j.value,''$.precioUnitario'')) < 0
           OR TRY_CONVERT(DECIMAL(28,10),JSON_VALUE(j.value,''$.precioUnitario'')) <>
              TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(j.value,''$.precioUnitario'')))
        THROW 51207, ''Use IDs positivos, cantidades enteras positivas y precios no negativos con hasta dos decimales.'', 1;
    INSERT @entrada
    SELECT CONVERT(INT,JSON_VALUE(value,''$.idProducto'')),
           CONVERT(INT,JSON_VALUE(value,''$.cantidad'')),
           CONVERT(DECIMAL(18,2),JSON_VALUE(value,''$.precioUnitario''))
    FROM OPENJSON(@productos);
    IF EXISTS (SELECT id_producto FROM @entrada GROUP BY id_producto HAVING COUNT(*) > 1)
        THROW 51208, ''No repita un producto; consolide su cantidad en una linea.'', 1;

    BEGIN TRY
        BEGIN TRANSACTION;
    IF NOT EXISTS (
        SELECT 1 FROM dbo.USUARIO u
        INNER JOIN dbo.ESTADO e ON e.id_estado = u.id_estado
        WHERE u.id_usuario = @id_usuario AND u.id_empresa = @id_empresa
          AND LTRIM(RTRIM(e.nombre_estado)) = ''Activo'')
        THROW 51201, ''El usuario no esta activo o no pertenece a la empresa.'', 1;
        DECLARE @id_compra INT, @anterior VARCHAR(MAX) = NULL;
        IF @id_estado IS NULL
        BEGIN
            IF (SELECT COUNT(*) FROM dbo.ESTADO WITH (HOLDLOCK)
                WHERE LTRIM(RTRIM(nombre_estado)) = ''Solicitud de cotizacion'') <> 1
                THROW 51212, ''Debe existir un unico estado Solicitud de cotizacion.'', 1;
            SELECT @id_estado = id_estado FROM dbo.ESTADO
            WHERE LTRIM(RTRIM(nombre_estado)) = ''Solicitud de cotizacion'';
        END;
        IF NOT EXISTS (SELECT 1 FROM dbo.ESTADO WITH (HOLDLOCK)
                       WHERE id_estado = @id_estado AND LTRIM(RTRIM(nombre_estado)) IN
                       (''Solicitud de cotizacion'',''Orden de compra'',''Solicitud enviada''))
            THROW 51213, ''Seleccione un estado de compra valido. Para cancelar use AnularCompra.'', 1;

        DECLARE @id_contacto INT;
        IF NOT EXISTS (SELECT 1 FROM dbo.PROVEEDOR pr WITH (HOLDLOCK)
                       INNER JOIN dbo.ESTADO e ON e.id_estado = pr.id_estado
                       WHERE pr.id_proveedor = @id_proveedor AND pr.id_empresa = @id_empresa
                         AND LTRIM(RTRIM(e.nombre_estado)) = ''Activo'')
            THROW 51214, ''Seleccione un proveedor activo de la empresa.'', 1;
        SELECT @id_contacto = id_contacto FROM dbo.PROVEEDOR
        WHERE id_proveedor = @id_proveedor AND id_empresa = @id_empresa;
        IF @id_contacto IS NOT NULL AND NOT EXISTS (
            SELECT 1 FROM dbo.CONTACTO c WITH (HOLDLOCK)
            INNER JOIN dbo.ESTADO e ON e.id_estado = c.id_estado
            WHERE c.id_contacto = @id_contacto AND c.id_empresa = @id_empresa
              AND c.rol_contacto IN (''Proveedor'',''Ambos'')
              AND LTRIM(RTRIM(e.nombre_estado)) = ''Activo'')
            THROW 51214, ''El contacto del proveedor no esta habilitado para compras.'', 1;

        DECLARE @termino_nombre NVARCHAR(100), @dias INT;
        IF @id_termino_pago IS NULL
            SELECT @id_termino_pago = id_termino_pago_compras
            FROM dbo.CONTACTO WHERE id_contacto = @id_contacto AND id_empresa = @id_empresa;
        SELECT @termino_nombre = nombre, @dias = dias_credito
        FROM dbo.TERMINO_PAGO WITH (HOLDLOCK)
        WHERE id_termino_pago = @id_termino_pago AND id_empresa = @id_empresa AND activo = 1;
        IF @termino_nombre IS NULL
            THROW 51215, ''Seleccione un termino de pago activo de la empresa o configure el predeterminado del proveedor.'', 1;
        IF EXISTS (SELECT 1 FROM @entrada x WHERE NOT EXISTS (
            SELECT 1 FROM dbo.PRODUCTO p WITH (HOLDLOCK)
            INNER JOIN dbo.ESTADO e ON e.id_estado = p.id_estado
            WHERE p.id_producto = x.id_producto AND p.id_empresa = @id_empresa
              AND LTRIM(RTRIM(e.nombre_estado)) = ''Activo''))
            THROW 51216, ''Todos los productos deben estar activos y pertenecer a la empresa.'', 1;

        DECLARE @lineas TABLE (
            id_producto INT PRIMARY KEY, cantidad INT, precio_unitario DECIMAL(18,2),
            subtotal DECIMAL(18,2), porcentaje_iva DECIMAL(8,4),
            descuento DECIMAL(18,2), impuesto DECIMAL(18,2), total DECIMAL(18,2),
            fraccion DECIMAL(10,4));
        IF EXISTS(SELECT 1 FROM @entrada WHERE TRY_CONVERT(DECIMAL(18,2),CONVERT(DECIMAL(10,0),cantidad)*precio_unitario) IS NULL)
            THROW 51218, ''El importe de una línea excede el límite permitido.'', 1;
        INSERT @lineas(id_producto,cantidad,precio_unitario,subtotal,porcentaje_iva)
        SELECT x.id_producto,x.cantidad,x.precio_unitario,
               CONVERT(DECIMAL(18,2),CONVERT(DECIMAL(10,0),x.cantidad)*x.precio_unitario),
               p.porcentaje_impuesto_compra
        FROM @entrada x INNER JOIN dbo.PRODUCTO p WITH (HOLDLOCK)
            ON p.id_producto = x.id_producto AND p.id_empresa = @id_empresa
        ;
        IF EXISTS (SELECT 1 FROM @lineas WHERE porcentaje_iva IS NULL OR porcentaje_iva < 0)
            THROW 51217, ''El producto requiere un porcentaje de IVA de compra no negativo.'', 1;

        DECLARE @subtotal DECIMAL(18,2), @descuento DECIMAL(18,2),
                @impuesto DECIMAL(18,2), @total DECIMAL(18,2), @centavos INT;
        SELECT @subtotal = TRY_CONVERT(DECIMAL(18,2),SUM(subtotal)) FROM @lineas;
        IF @subtotal IS NULL THROW 51218, ''El subtotal excede el limite permitido.'', 1;
        SET @descuento = CONVERT(DECIMAL(18,2),ROUND(@subtotal*@porcentaje_descuento/100,2));
        -- En centavos, el descuento exacto de cada linea es subtotal * porcentaje.
        -- Distribucion por mayor resto, con desempate por ID de producto.
        UPDATE @lineas SET
            descuento = CONVERT(DECIMAL(18,2),CONVERT(DECIMAL(24,0),FLOOR(subtotal*@porcentaje_descuento))/100.0),
            fraccion = subtotal*@porcentaje_descuento-CONVERT(DECIMAL(24,0),FLOOR(subtotal*@porcentaje_descuento));
        SELECT @centavos = CONVERT(INT,(@descuento-CONVERT(DECIMAL(18,2),SUM(descuento)))*100) FROM @lineas;
        ;WITH reparto AS (
            SELECT id_producto,ROW_NUMBER() OVER(ORDER BY fraccion DESC,id_producto) AS posicion
            FROM @lineas)
        UPDATE l SET descuento = l.descuento+0.01
        FROM @lineas l INNER JOIN reparto r ON r.id_producto = l.id_producto
        WHERE r.posicion <= @centavos;
        IF EXISTS(SELECT 1 FROM @lineas WHERE TRY_CONVERT(DECIMAL(18,2),ROUND((subtotal-descuento)*porcentaje_iva/100,2)) IS NULL)
            THROW 51218, ''El impuesto de una línea excede el límite permitido.'', 1;
        UPDATE @lineas SET impuesto =
            CONVERT(DECIMAL(18,2),ROUND((subtotal-descuento)*porcentaje_iva/100,2));
        IF EXISTS(SELECT 1 FROM @lineas WHERE TRY_CONVERT(DECIMAL(18,2),subtotal-descuento+impuesto) IS NULL)
            THROW 51218, ''El total de una línea excede el límite permitido.'', 1;
        UPDATE @lineas SET total = subtotal-descuento+impuesto;
        SELECT @impuesto = TRY_CONVERT(DECIMAL(18,2),SUM(impuesto)),
               @total = TRY_CONVERT(DECIMAL(18,2),SUM(total)) FROM @lineas;
        IF @impuesto IS NULL OR @total IS NULL
            THROW 51218, ''Los importes exceden el limite permitido.'', 1;
        INSERT dbo.ORDEN_COMPRA
            (id_empresa,id_proveedor,id_usuario_solicitante,numero_orden,fecha_emision,
             fecha_requerida,subtotal,impuesto,total,id_estado,id_termino_pago,
             termino_pago_nombre,dias_credito,porcentaje_descuento,monto_descuento,
             confirmacion_llegada,fecha_creacion)
        VALUES (@id_empresa,@id_proveedor,@id_usuario,''PENDIENTE'',SYSDATETIME(),
                @fecha_requerida,@subtotal,@impuesto,@total,@id_estado,@id_termino_pago,
                @termino_nombre,@dias,@porcentaje_descuento,@descuento,
                @confirmacion_llegada,SYSDATETIME());
        SET @id_compra = CONVERT(INT,SCOPE_IDENTITY());
        UPDATE dbo.ORDEN_COMPRA
        SET numero_orden = CONCAT(''OC-'',RIGHT(CONCAT(''0000000000'',@id_compra),10))
        WHERE id_orden_compra = @id_compra;
        INSERT dbo.DETALLE_ORDEN_COMPRA
            (id_orden_compra,id_producto,cantidad,precio_unitario,subtotal,
             porcentaje_iva,monto_descuento,impuesto,total)
        SELECT @id_compra,id_producto,cantidad,precio_unitario,subtotal,
               porcentaje_iva,descuento,impuesto,total FROM @lineas;
        DECLARE @nuevo VARCHAR(MAX) = (SELECT o.*,
            JSON_QUERY((SELECT dc.* FROM dbo.DETALLE_ORDEN_COMPRA dc
                        WHERE dc.id_orden_compra = o.id_orden_compra
                        ORDER BY dc.id_producto FOR JSON PATH)) AS detalle
         FROM dbo.ORDEN_COMPRA o WHERE o.id_orden_compra = @id_compra
           AND o.id_empresa = @id_empresa FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
        INSERT dbo.BITACORA(id_usuario,id_empresa,tabla_afectada,registro_id,
                            accion,valor_anterior,valor_nuevo)
        VALUES (@id_usuario,@id_empresa,''ORDEN_COMPRA'',CONVERT(VARCHAR(100),@id_compra),
                ''AGREGAR'',@anterior,@nuevo);
        COMMIT TRANSACTION;
        SELECT id_orden_compra AS IdCompra,numero_orden AS NumeroOrden,
               subtotal AS Subtotal,porcentaje_descuento AS PorcentajeDescuento,
               monto_descuento AS MontoDescuento,impuesto AS IVA,total AS Total
        FROM dbo.ORDEN_COMPRA WHERE id_orden_compra = @id_compra AND id_empresa = @id_empresa;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;';

 -- dbo.EditarCompra
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.EditarCompra
    @id_empresa INT,
    @id_usuario INT,
    @id_compra INT,
    @id_proveedor INT,
    @productos NVARCHAR(MAX),
    @id_termino_pago INT = NULL,
    @porcentaje_descuento DECIMAL(5,2) = 0,
    @confirmacion_llegada BIT = 0,
    @id_estado INT = NULL,
    @fecha_requerida DATETIME2(7) = NULL,
    @version_esperada DATETIME2(7) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
 EXEC dbo.ValidarActorCompra @empresa=@id_empresa,@actor=@id_usuario;
    IF @@TRANCOUNT <> 0
        THROW 51200, ''Ejecute este SP sin una transaccion externa.'', 1;
    IF @porcentaje_descuento IS NULL OR @porcentaje_descuento NOT BETWEEN 0 AND 100
        THROW 51202, ''El descuento debe ser un porcentaje entre 0 y 100.'', 1;
    IF @confirmacion_llegada IS NULL
        THROW 51203, ''Indique confirmacion de llegada.'', 1;
    IF @confirmacion_llegada = 1 THROW 51203, ''No modifique una recepción desde la edición de compras.'', 1;
    -- JSON: [{"idProducto":1,"cantidad":2,"precioUnitario":1000.00}]
    IF @productos IS NULL OR ISJSON(@productos) <> 1
        THROW 51204, ''Ingrese una lista JSON valida de productos.'', 1;
    IF LEFT(LTRIM(REPLACE(REPLACE(REPLACE(@productos,CHAR(9),'' ''),CHAR(10),'' ''),CHAR(13),'' '')),1) <> ''[''
        THROW 51204, ''Productos debe ser un arreglo JSON.'', 1;
    IF (SELECT COUNT(*) FROM OPENJSON(@productos)) NOT BETWEEN 1 AND 500
        THROW 51205, ''La compra requiere entre 1 y 500 productos.'', 1;
    IF EXISTS (SELECT 1 FROM OPENJSON(@productos) WHERE type <> 5)
        THROW 51204, ''Cada producto debe ser un objeto JSON.'', 1;
    -- Exigir numeros JSON, sin propiedades repetidas ni conversiones desde textos.
    IF EXISTS (
        SELECT 1 FROM OPENJSON(@productos) j
        WHERE (SELECT COUNT(*) FROM OPENJSON(j.value)
               WHERE [key] IN (''idProducto'',''cantidad'',''precioUnitario'')) <> 3
           OR (SELECT COUNT(DISTINCT [key]) FROM OPENJSON(j.value)
               WHERE [key] IN (''idProducto'',''cantidad'',''precioUnitario'') AND type = 2) <> 3)
        THROW 51206, ''Cada linea requiere idProducto, cantidad y precioUnitario numericos.'', 1;

    DECLARE @entrada TABLE(id_producto INT, cantidad INT, precio_unitario DECIMAL(18,2));
    IF EXISTS (
        SELECT 1 FROM OPENJSON(@productos) j
        WHERE TRY_CONVERT(INT, JSON_VALUE(j.value,''$.idProducto'')) IS NULL
           OR TRY_CONVERT(INT, JSON_VALUE(j.value,''$.idProducto'')) <= 0
           OR TRY_CONVERT(INT, JSON_VALUE(j.value,''$.cantidad'')) IS NULL
           OR TRY_CONVERT(INT, JSON_VALUE(j.value,''$.cantidad'')) <= 0
           OR TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(j.value,''$.precioUnitario'')) IS NULL
           OR TRY_CONVERT(DECIMAL(28,10),JSON_VALUE(j.value,''$.precioUnitario'')) IS NULL
           OR TRY_CONVERT(DECIMAL(28,10),JSON_VALUE(j.value,''$.precioUnitario'')) < 0
           OR TRY_CONVERT(DECIMAL(28,10),JSON_VALUE(j.value,''$.precioUnitario'')) <>
              TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(j.value,''$.precioUnitario'')))
        THROW 51207, ''Use IDs positivos, cantidades enteras positivas y precios no negativos con hasta dos decimales.'', 1;
    INSERT @entrada
    SELECT CONVERT(INT,JSON_VALUE(value,''$.idProducto'')),
           CONVERT(INT,JSON_VALUE(value,''$.cantidad'')),
           CONVERT(DECIMAL(18,2),JSON_VALUE(value,''$.precioUnitario''))
    FROM OPENJSON(@productos);
    IF EXISTS (SELECT id_producto FROM @entrada GROUP BY id_producto HAVING COUNT(*) > 1)
        THROW 51208, ''No repita un producto; consolide su cantidad en una linea.'', 1;

    BEGIN TRY
        BEGIN TRANSACTION;
 DECLARE @bloqueo_recepcion INT;SELECT @bloqueo_recepcion=id_orden_compra FROM dbo.ORDEN_COMPRA WITH(UPDLOCK,HOLDLOCK) WHERE id_orden_compra=@id_compra AND id_empresa=@id_empresa;
 IF EXISTS(SELECT 1 FROM dbo.INGRESO_PRODUCTO WHERE id_orden_compra=@id_compra AND id_empresa=@id_empresa)
 THROW 51211,''La compra tiene recepciones vinculadas y no admite cambios desde Compras.'',1;
    IF NOT EXISTS (
        SELECT 1 FROM dbo.USUARIO u
        INNER JOIN dbo.ESTADO e ON e.id_estado = u.id_estado
        WHERE u.id_usuario = @id_usuario AND u.id_empresa = @id_empresa
          AND LTRIM(RTRIM(e.nombre_estado)) = ''Activo'')
        THROW 51201, ''El usuario no esta activo o no pertenece a la empresa.'', 1;
        DECLARE @version_actual DATETIME2(7), @recibida BIT;
        DECLARE @estado_anterior INT, @proveedor_anterior INT, @termino_anterior INT,
                @termino_nombre_anterior NVARCHAR(100), @dias_anteriores INT;
        SELECT @version_actual = COALESCE(fecha_modificacion,fecha_creacion,fecha_emision), @recibida = confirmacion_llegada,
               @estado_anterior = id_estado, @proveedor_anterior = id_proveedor,
               @termino_anterior = id_termino_pago,
               @termino_nombre_anterior = termino_pago_nombre, @dias_anteriores = dias_credito
        FROM dbo.ORDEN_COMPRA WITH (UPDLOCK,HOLDLOCK)
        WHERE id_orden_compra = @id_compra AND id_empresa = @id_empresa;
        IF @estado_anterior IS NULL
            THROW 51209, ''La compra no existe en esta empresa.'', 1;
        IF EXISTS (SELECT 1 FROM dbo.ESTADO WHERE id_estado = @estado_anterior
                   AND LTRIM(RTRIM(nombre_estado)) = ''Cancelada'')
            THROW 51210, ''No se puede editar una compra cancelada.'', 1;
        IF @version_esperada IS NULL OR @version_actual <> @version_esperada
            THROW 51210, ''La compra fue modificada. Vuelva a consultar antes de guardar.'', 1;
        IF @recibida = 1 THROW 51211, ''La compra tiene recepción confirmada y no puede editarse desde este formulario.'', 1;
        -- Evitar cambiar la compra dejando una cuenta por pagar inconsistente.
        IF EXISTS (SELECT 1 FROM dbo.CUENTA_POR_PAGAR WITH (UPDLOCK,HOLDLOCK)
                   WHERE id_orden_compra = @id_compra)
            THROW 51211, ''La compra tiene una cuenta por pagar vinculada; requiere el proceso financiero correspondiente.'', 1;
        DECLARE @anterior VARCHAR(MAX) = (SELECT o.*,
            JSON_QUERY((SELECT dc.* FROM dbo.DETALLE_ORDEN_COMPRA dc
                        WHERE dc.id_orden_compra = o.id_orden_compra
                        ORDER BY dc.id_producto FOR JSON PATH)) AS detalle
         FROM dbo.ORDEN_COMPRA o WHERE o.id_orden_compra = @id_compra
           AND o.id_empresa = @id_empresa FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
        SET @id_estado = COALESCE(@id_estado, @estado_anterior);
        IF NOT EXISTS (SELECT 1 FROM dbo.ESTADO WITH (HOLDLOCK)
                       WHERE id_estado = @id_estado AND LTRIM(RTRIM(nombre_estado)) IN
                       (''Solicitud de cotizacion'',''Orden de compra'',''Solicitud enviada''))
            THROW 51213, ''Seleccione un estado de compra valido. Para cancelar use AnularCompra.'', 1;

        IF @id_estado <> @estado_anterior
            THROW 51210, ''Utilice las acciones del detalle para cambiar el estado.'', 1;
        DECLARE @id_contacto INT;
        IF NOT EXISTS (SELECT 1 FROM dbo.PROVEEDOR pr WITH (HOLDLOCK)
                       INNER JOIN dbo.ESTADO e ON e.id_estado = pr.id_estado
                       WHERE pr.id_proveedor = @id_proveedor AND pr.id_empresa = @id_empresa
                         AND (LTRIM(RTRIM(e.nombre_estado)) = ''Activo'' OR @id_proveedor = @proveedor_anterior))
            THROW 51214, ''Seleccione un proveedor activo de la empresa.'', 1;
        SELECT @id_contacto = id_contacto FROM dbo.PROVEEDOR
        WHERE id_proveedor = @id_proveedor AND id_empresa = @id_empresa;
        IF @id_proveedor <> @proveedor_anterior AND @id_contacto IS NOT NULL AND NOT EXISTS (
            SELECT 1 FROM dbo.CONTACTO c WITH (HOLDLOCK)
            INNER JOIN dbo.ESTADO e ON e.id_estado = c.id_estado
            WHERE c.id_contacto = @id_contacto AND c.id_empresa = @id_empresa
              AND c.rol_contacto IN (''Proveedor'',''Ambos'')
              AND (LTRIM(RTRIM(e.nombre_estado)) = ''Activo'' OR @id_proveedor = @proveedor_anterior))
            THROW 51214, ''El contacto del proveedor no esta habilitado para compras.'', 1;

        DECLARE @termino_nombre NVARCHAR(100), @dias INT;
        -- NULL conserva la condicion anterior si no se cambio el proveedor.
        IF @id_termino_pago IS NULL AND @id_proveedor = @proveedor_anterior
            SET @id_termino_pago = @termino_anterior;
        IF @id_termino_pago IS NULL
            SELECT @id_termino_pago = id_termino_pago_compras
            FROM dbo.CONTACTO WHERE id_contacto = @id_contacto AND id_empresa = @id_empresa;
        IF @id_proveedor = @proveedor_anterior AND @id_termino_pago = @termino_anterior
           AND @termino_nombre_anterior IS NOT NULL AND @dias_anteriores IS NOT NULL
        BEGIN
            SET @termino_nombre = @termino_nombre_anterior;
            SET @dias = @dias_anteriores;
        END
        ELSE
        BEGIN
        SELECT @termino_nombre = nombre, @dias = dias_credito
        FROM dbo.TERMINO_PAGO WITH (HOLDLOCK)
        WHERE id_termino_pago = @id_termino_pago AND id_empresa = @id_empresa AND activo = 1;
        IF @termino_nombre IS NULL
            THROW 51215, ''Seleccione un termino de pago activo de la empresa o configure el predeterminado del proveedor.'', 1;
        END;
        IF EXISTS (SELECT 1 FROM @entrada x WHERE NOT EXISTS (
            SELECT 1 FROM dbo.PRODUCTO p WITH (HOLDLOCK)
            INNER JOIN dbo.ESTADO e ON e.id_estado = p.id_estado
            WHERE p.id_producto = x.id_producto AND p.id_empresa = @id_empresa
              AND (LTRIM(RTRIM(e.nombre_estado)) = ''Activo'' OR EXISTS (SELECT 1 FROM dbo.DETALLE_ORDEN_COMPRA h WHERE h.id_orden_compra=@id_compra AND h.id_producto=x.id_producto))))
            THROW 51216, ''Todos los productos deben estar activos y pertenecer a la empresa.'', 1;

        DECLARE @lineas TABLE (
            id_producto INT PRIMARY KEY, cantidad INT, precio_unitario DECIMAL(18,2),
            subtotal DECIMAL(18,2), porcentaje_iva DECIMAL(8,4),
            descuento DECIMAL(18,2), impuesto DECIMAL(18,2), total DECIMAL(18,2),
            fraccion DECIMAL(10,4));
        IF EXISTS(SELECT 1 FROM @entrada WHERE TRY_CONVERT(DECIMAL(18,2),CONVERT(DECIMAL(10,0),cantidad)*precio_unitario) IS NULL)
            THROW 51218, ''El importe de una línea excede el límite permitido.'', 1;
        INSERT @lineas(id_producto,cantidad,precio_unitario,subtotal,porcentaje_iva)
        SELECT x.id_producto,x.cantidad,x.precio_unitario,
               CONVERT(DECIMAL(18,2),CONVERT(DECIMAL(10,0),x.cantidad)*x.precio_unitario),
               COALESCE(dc.porcentaje_iva,p.porcentaje_impuesto_compra)
        FROM @entrada x INNER JOIN dbo.PRODUCTO p WITH (HOLDLOCK)
            ON p.id_producto = x.id_producto AND p.id_empresa = @id_empresa
        LEFT JOIN dbo.DETALLE_ORDEN_COMPRA dc
            ON dc.id_orden_compra = @id_compra AND dc.id_producto = x.id_producto
        ;
        IF EXISTS (SELECT 1 FROM @lineas WHERE porcentaje_iva IS NULL OR porcentaje_iva < 0)
            THROW 51217, ''El producto requiere un porcentaje de IVA de compra no negativo.'', 1;

        DECLARE @subtotal DECIMAL(18,2), @descuento DECIMAL(18,2),
                @impuesto DECIMAL(18,2), @total DECIMAL(18,2), @centavos INT;
        SELECT @subtotal = TRY_CONVERT(DECIMAL(18,2),SUM(subtotal)) FROM @lineas;
        IF @subtotal IS NULL THROW 51218, ''El subtotal excede el limite permitido.'', 1;
        SET @descuento = CONVERT(DECIMAL(18,2),ROUND(@subtotal*@porcentaje_descuento/100,2));
        -- En centavos, el descuento exacto de cada linea es subtotal * porcentaje.
        -- Distribucion por mayor resto, con desempate por ID de producto.
        UPDATE @lineas SET
            descuento = CONVERT(DECIMAL(18,2),CONVERT(DECIMAL(24,0),FLOOR(subtotal*@porcentaje_descuento))/100.0),
            fraccion = subtotal*@porcentaje_descuento-CONVERT(DECIMAL(24,0),FLOOR(subtotal*@porcentaje_descuento));
        SELECT @centavos = CONVERT(INT,(@descuento-CONVERT(DECIMAL(18,2),SUM(descuento)))*100) FROM @lineas;
        ;WITH reparto AS (
            SELECT id_producto,ROW_NUMBER() OVER(ORDER BY fraccion DESC,id_producto) AS posicion
            FROM @lineas)
        UPDATE l SET descuento = l.descuento+0.01
        FROM @lineas l INNER JOIN reparto r ON r.id_producto = l.id_producto
        WHERE r.posicion <= @centavos;
        IF EXISTS(SELECT 1 FROM @lineas WHERE TRY_CONVERT(DECIMAL(18,2),ROUND((subtotal-descuento)*porcentaje_iva/100,2)) IS NULL)
            THROW 51218, ''El impuesto de una línea excede el límite permitido.'', 1;
        UPDATE @lineas SET impuesto =
            CONVERT(DECIMAL(18,2),ROUND((subtotal-descuento)*porcentaje_iva/100,2));
        IF EXISTS(SELECT 1 FROM @lineas WHERE TRY_CONVERT(DECIMAL(18,2),subtotal-descuento+impuesto) IS NULL)
            THROW 51218, ''El total de una línea excede el límite permitido.'', 1;
        UPDATE @lineas SET total = subtotal-descuento+impuesto;
        SELECT @impuesto = TRY_CONVERT(DECIMAL(18,2),SUM(impuesto)),
               @total = TRY_CONVERT(DECIMAL(18,2),SUM(total)) FROM @lineas;
        IF @impuesto IS NULL OR @total IS NULL
            THROW 51218, ''Los importes exceden el limite permitido.'', 1;
        UPDATE dbo.ORDEN_COMPRA SET id_proveedor = @id_proveedor,
            id_termino_pago = @id_termino_pago, termino_pago_nombre = @termino_nombre,
            dias_credito = @dias, porcentaje_descuento = @porcentaje_descuento,
            monto_descuento = @descuento, confirmacion_llegada = @confirmacion_llegada,
            fecha_requerida = @fecha_requerida, fecha_modificacion = SYSDATETIME(),
            subtotal = @subtotal, impuesto = @impuesto, total = @total, id_estado = @id_estado
        WHERE id_orden_compra = @id_compra AND id_empresa = @id_empresa;
        DELETE FROM dbo.DETALLE_ORDEN_COMPRA WHERE id_orden_compra = @id_compra;
        INSERT dbo.DETALLE_ORDEN_COMPRA
            (id_orden_compra,id_producto,cantidad,precio_unitario,subtotal,
             porcentaje_iva,monto_descuento,impuesto,total)
        SELECT @id_compra,id_producto,cantidad,precio_unitario,subtotal,
               porcentaje_iva,descuento,impuesto,total FROM @lineas;
        DECLARE @nuevo VARCHAR(MAX) = (SELECT o.*,
            JSON_QUERY((SELECT dc.* FROM dbo.DETALLE_ORDEN_COMPRA dc
                        WHERE dc.id_orden_compra = o.id_orden_compra
                        ORDER BY dc.id_producto FOR JSON PATH)) AS detalle
         FROM dbo.ORDEN_COMPRA o WHERE o.id_orden_compra = @id_compra
           AND o.id_empresa = @id_empresa FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
        INSERT dbo.BITACORA(id_usuario,id_empresa,tabla_afectada,registro_id,
                            accion,valor_anterior,valor_nuevo)
        VALUES (@id_usuario,@id_empresa,''ORDEN_COMPRA'',CONVERT(VARCHAR(100),@id_compra),
                ''EDITAR'',@anterior,@nuevo);
        COMMIT TRANSACTION;
        SELECT id_orden_compra AS IdCompra,numero_orden AS NumeroOrden,
               subtotal AS Subtotal,porcentaje_descuento AS PorcentajeDescuento,
               monto_descuento AS MontoDescuento,impuesto AS IVA,total AS Total
        FROM dbo.ORDEN_COMPRA WHERE id_orden_compra = @id_compra AND id_empresa = @id_empresa;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;';

 -- dbo.CambiarEstadoCompra
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.CambiarEstadoCompra
 @id_empresa INT,@id_usuario INT,@id_compra INT,@id_estado INT,@version_esperada DATETIME2(7)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 EXEC dbo.ValidarActorCompra @empresa=@id_empresa,@actor=@id_usuario;
 IF @@TRANCOUNT<>0 THROW 51200,''Ejecute sin una transacción externa.'',1;
 BEGIN TRY
  BEGIN TRANSACTION;
 DECLARE @bloqueo_recepcion INT;SELECT @bloqueo_recepcion=id_orden_compra FROM dbo.ORDEN_COMPRA WITH(UPDLOCK,HOLDLOCK) WHERE id_orden_compra=@id_compra AND id_empresa=@id_empresa;
 IF EXISTS(SELECT 1 FROM dbo.INGRESO_PRODUCTO WHERE id_orden_compra=@id_compra AND id_empresa=@id_empresa)
 THROW 51211,''La compra tiene recepciones vinculadas y no admite cambios desde Compras.'',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.USUARIO u JOIN dbo.ESTADO e ON e.id_estado=u.id_estado WHERE u.id_usuario=@id_usuario AND u.id_empresa=@id_empresa AND e.nombre_estado=''Activo'' AND u.estado_aprobacion=''Aprobado'')
   THROW 51201,''Identidad empresarial no válida.'',1;
  DECLARE @origen NVARCHAR(100),@destino NVARCHAR(100),@version DATETIME2(7),@recibida BIT;
  SELECT @origen=e.nombre_estado,@version=COALESCE(o.fecha_modificacion,o.fecha_creacion,o.fecha_emision),@recibida=o.confirmacion_llegada
  FROM dbo.ORDEN_COMPRA o WITH(UPDLOCK,HOLDLOCK) JOIN dbo.ESTADO e ON e.id_estado=o.id_estado WHERE o.id_orden_compra=@id_compra AND o.id_empresa=@id_empresa;
  IF @origen IS NULL THROW 51209,''La compra no existe en esta empresa.'',1;
  IF @version_esperada IS NULL OR @version<>@version_esperada THROW 51210,''La compra cambió. Vuelva a consultarla.'',1;
  SELECT @destino=nombre_estado FROM dbo.ESTADO WITH(HOLDLOCK) WHERE id_estado=@id_estado;
  IF NOT((@origen COLLATE Latin1_General_CI_AI=''Solicitud de cotizacion'' AND @destino IN(''Solicitud enviada'',''Orden de compra'')) OR (@origen=''Solicitud enviada'' AND @destino=''Orden de compra'')) OR @destino IS NULL
   THROW 51210,''La transición de estado no está permitida.'',1;
  IF @recibida=1 OR EXISTS(SELECT 1 FROM dbo.CUENTA_POR_PAGAR WITH(UPDLOCK,HOLDLOCK) WHERE id_orden_compra=@id_compra)
   THROW 51211,''La compra tiene operaciones asociadas y no puede cambiar de estado.'',1;
  UPDATE dbo.ORDEN_COMPRA SET id_estado=@id_estado,fecha_modificacion=SYSDATETIME() WHERE id_orden_compra=@id_compra AND id_empresa=@id_empresa;
  INSERT dbo.BITACORA(id_usuario,id_empresa,tabla_afectada,registro_id,accion,valor_anterior,valor_nuevo)
  VALUES(@id_usuario,@id_empresa,''ORDEN_COMPRA'',CONVERT(VARCHAR(100),@id_compra),''CAMBIAR_ESTADO'',@origen,@destino);
  COMMIT; SELECT @id_compra;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK; THROW;
 END CATCH;
END;';

 -- dbo.AnularCompra
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.AnularCompra
    @id_empresa INT,
    @id_usuario INT,
    @id_compra INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
 EXEC dbo.ValidarActorCompra @empresa=@id_empresa,@actor=@id_usuario,@anular=1;
    IF @@TRANCOUNT <> 0 THROW 51200, ''Ejecute sin una transaccion externa.'', 1;
    BEGIN TRY
        BEGIN TRANSACTION;
 DECLARE @bloqueo_recepcion INT;SELECT @bloqueo_recepcion=id_orden_compra FROM dbo.ORDEN_COMPRA WITH(UPDLOCK,HOLDLOCK) WHERE id_orden_compra=@id_compra AND id_empresa=@id_empresa;
 IF EXISTS(SELECT 1 FROM dbo.INGRESO_PRODUCTO WHERE id_orden_compra=@id_compra AND id_empresa=@id_empresa)
 THROW 51211,''La compra tiene recepciones vinculadas y no admite cambios desde Compras.'',1;
    IF NOT EXISTS (
        SELECT 1 FROM dbo.USUARIO u
        INNER JOIN dbo.ESTADO e ON e.id_estado = u.id_estado
        WHERE u.id_usuario = @id_usuario AND u.id_empresa = @id_empresa
          AND LTRIM(RTRIM(e.nombre_estado)) = ''Activo'')
        THROW 51201, ''El usuario no esta activo o no pertenece a la empresa.'', 1;

        DECLARE @actual INT, @cancelada INT;
        SELECT @actual = id_estado FROM dbo.ORDEN_COMPRA WITH (UPDLOCK,HOLDLOCK)
        WHERE id_orden_compra = @id_compra AND id_empresa = @id_empresa;
        IF @actual IS NULL THROW 51209, ''La compra no existe en esta empresa.'', 1;
        IF (SELECT COUNT(*) FROM dbo.ESTADO WITH (HOLDLOCK)
            WHERE LTRIM(RTRIM(nombre_estado)) = ''Cancelada'') <> 1
            THROW 51219, ''Debe existir un unico estado Cancelada.'', 1;
        SELECT @cancelada = id_estado FROM dbo.ESTADO
        WHERE LTRIM(RTRIM(nombre_estado)) = ''Cancelada'';
        IF @actual = @cancelada
        BEGIN
            THROW 51210, ''La compra ya está cancelada.'', 1;
        END;
        IF NOT EXISTS(SELECT 1 FROM dbo.ESTADO WHERE id_estado=@actual AND nombre_estado COLLATE Latin1_General_CI_AI IN(''Solicitud de cotizacion'',''Solicitud enviada'',''Orden de compra''))
            THROW 51210, ''El estado actual no admite anulación desde Compras.'', 1;
        IF EXISTS (SELECT 1 FROM dbo.ORDEN_COMPRA WHERE id_orden_compra=@id_compra AND confirmacion_llegada=1)
            THROW 51211, ''La compra tiene recepción confirmada; requiere el proceso de inventario correspondiente.'', 1;
        IF EXISTS (SELECT 1 FROM dbo.CUENTA_POR_PAGAR WITH (UPDLOCK,HOLDLOCK)
                   WHERE id_orden_compra = @id_compra)
            THROW 51211, ''La compra tiene una cuenta por pagar vinculada; requiere el proceso financiero correspondiente.'', 1;
        DECLARE @anterior VARCHAR(MAX) = (SELECT o.*,
            JSON_QUERY((SELECT dc.* FROM dbo.DETALLE_ORDEN_COMPRA dc
                        WHERE dc.id_orden_compra = o.id_orden_compra
                        ORDER BY dc.id_producto FOR JSON PATH)) AS detalle
         FROM dbo.ORDEN_COMPRA o WHERE o.id_orden_compra = @id_compra
           AND o.id_empresa = @id_empresa FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
        UPDATE dbo.ORDEN_COMPRA SET id_estado = @cancelada,fecha_modificacion = SYSDATETIME()
        WHERE id_orden_compra = @id_compra AND id_empresa = @id_empresa;
        DECLARE @nuevo VARCHAR(MAX) = (SELECT o.*,
            JSON_QUERY((SELECT dc.* FROM dbo.DETALLE_ORDEN_COMPRA dc
                        WHERE dc.id_orden_compra = o.id_orden_compra
                        ORDER BY dc.id_producto FOR JSON PATH)) AS detalle
         FROM dbo.ORDEN_COMPRA o WHERE o.id_orden_compra = @id_compra
           AND o.id_empresa = @id_empresa FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
        INSERT dbo.BITACORA(id_usuario,id_empresa,tabla_afectada,registro_id,
                            accion,valor_anterior,valor_nuevo)
        VALUES (@id_usuario,@id_empresa,''ORDEN_COMPRA'',CONVERT(VARCHAR(100),@id_compra),
                ''ANULAR'',@anterior,@nuevo);
        COMMIT TRANSACTION;
        SELECT @id_compra AS IdCompra;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;';

 -- dbo.ObtenerCotizaciones
 EXEC sys.sp_executesql N'
CREATE OR ALTER PROCEDURE [dbo].[ObtenerCotizaciones]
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

    SET @busqueda = NULLIF(LTRIM(RTRIM(@busqueda)), '''');

    DECLARE @Offset BIGINT =
        (CONVERT(BIGINT, @pagina) - 1) * @tamano_pagina;

    DECLARE @id_cancelada INT,
            @id_rechazada INT,
            @id_facturado INT;

    SELECT @id_cancelada = id_estado_cotizacion
    FROM dbo.ESTADO_COTIZACION
    WHERE nombre_estado = ''Cancelada'';

    SELECT @id_rechazada = id_estado_cotizacion
    FROM dbo.ESTADO_COTIZACION
    WHERE nombre_estado = ''Rechazada'';

    SELECT @id_facturado = id_estado_cotizacion
    FROM dbo.ESTADO_COTIZACION
    WHERE nombre_estado = ''Facturado'';

    SELECT COUNT(*)
    FROM dbo.COTIZACION c WITH (NOLOCK)
    INNER JOIN dbo.CLIENTE cli WITH (NOLOCK)
        ON cli.id_cliente = c.id_cliente
        AND cli.id_empresa = c.id_empresa
    INNER JOIN dbo.ESTADO_COTIZACION e WITH (NOLOCK)
        ON e.id_estado_cotizacion = c.id_estado_cotizacion
    WHERE c.id_empresa = @id_empresa
      AND (@solo_ordenes_facturables=0 OR e.nombre_estado=N''Orden de Venta'')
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
          OR c.numero_cotizacion LIKE ''%'' + @busqueda + ''%''
          OR cli.nombre_razon_social LIKE ''%'' + @busqueda + ''%''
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
      AND (@solo_ordenes_facturables=0 OR e.nombre_estado=N''Orden de Venta'')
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
          OR c.numero_cotizacion LIKE ''%'' + @busqueda + ''%''
          OR cli.nombre_razon_social LIKE ''%'' + @busqueda + ''%''
      )
      AND (
          @id_estado_cotizacion IS NULL
          OR c.id_estado_cotizacion = @id_estado_cotizacion
      )
    ORDER BY c.fecha_emision DESC, c.id_cotizacion DESC
    OFFSET @Offset ROWS
    FETCH NEXT @tamano_pagina ROWS ONLY;
END;';

 -- dbo.RegistrarActivoFijo
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE [dbo].[RegistrarActivoFijo]
    @id_empresa INT,
    @codigo VARCHAR(50),
    @nombre VARCHAR(150),
    @descripcion VARCHAR(500) = NULL,
    @fecha_adquisicion DATE,
    @costo_adquisicion DECIMAL(18,2),
    @valor_residual DECIMAL(18,2),
    @vida_util_meses INT,
    @metodo_depreciacion VARCHAR(100),
    @id_cuenta_activo INT,
    @id_cuenta_depreciacion INT,
    @id_estado INT,
    @id_usuario INT
AS
BEGIN
    SET NOCOUNT ON;
    EXEC dbo.ValidarActorContable @id_empresa,@id_usuario,1;

    BEGIN TRY
        BEGIN TRANSACTION;

        -- Validar que la cuenta de activo exista para la empresa
        IF NOT EXISTS (SELECT 1 FROM CUENTA_CONTABLE WHERE id_cuenta_contable = @id_cuenta_activo AND id_empresa = @id_empresa)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 4; -- Código 4: Cuenta inválida
            RETURN;
        END;

        -- Validar que la cuenta de depreciación exista
        IF NOT EXISTS (SELECT 1 FROM CUENTA_CONTABLE WHERE id_cuenta_contable = @id_cuenta_depreciacion AND id_empresa = @id_empresa)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 4;
            RETURN;
        END;

        INSERT INTO ACTIVO_FIJO
        (
            id_empresa, codigo, nombre, descripcion, fecha_adquisicion,
            costo_adquisicion, valor_residual, vida_util_meses,
            metodo_depreciacion, id_cuenta_activo, id_cuenta_depreciacion, id_estado
        )
        VALUES
        (
            @id_empresa, @codigo, @nombre, @descripcion, @fecha_adquisicion,
            @costo_adquisicion, @valor_residual, @vida_util_meses,
            @metodo_depreciacion, @id_cuenta_activo, @id_cuenta_depreciacion, @id_estado
        );

        DECLARE @id_activo INT = SCOPE_IDENTITY();

        -- Registro en Bitácora
        DECLARE @nuevo VARCHAR(MAX) = (SELECT * FROM ACTIVO_FIJO WHERE id_activo_fijo = @id_activo FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
        
        INSERT INTO BITACORA (id_usuario, id_empresa, tabla_afectada, registro_id, accion, valor_anterior, valor_nuevo)
        VALUES (@id_usuario, @id_empresa, ''ACTIVO_FIJO'', @id_activo, ''CREAR_ACTIVO'', NULL, @nuevo);

        COMMIT TRANSACTION;
        SELECT 1; -- Código 1: Éxito
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;';

 -- dbo.CalcularDepreciacionActivo
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE [dbo].[CalcularDepreciacionActivo]
    @id_empresa INT,
    @id_activo_fijo INT,
    @periodo VARCHAR(20), 
    @id_estado INT,
    @id_usuario INT
AS
BEGIN
    SET NOCOUNT ON;
    EXEC dbo.ValidarActorContable @id_empresa,@id_usuario,1;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @costo DECIMAL(18,2), @residual DECIMAL(18,2), @vida_util INT;
        
        -- 1. Validar que el activo exista y pertenezca a la empresa
        SELECT 
            @costo = costo_adquisicion, 
            @residual = valor_residual, 
            @vida_util = vida_util_meses
        FROM dbo.ACTIVO_FIJO WITH (UPDLOCK)
        WHERE id_activo_fijo = @id_activo_fijo AND id_empresa = @id_empresa;

        IF @costo IS NULL
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 3; -- Código 3: Activo no encontrado
            RETURN;
        END;

        IF @vida_util <= 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 4; -- Código 4: Vida útil inválida
            RETURN;
        END;

        -- 2. Validar que no se haya calculado ya para este periodo
        IF EXISTS (SELECT 1 FROM dbo.DEPRECIACION WHERE id_activo_fijo = @id_activo_fijo AND periodo = @periodo)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 5; -- Código 5: Ya existe depreciación para este periodo
            RETURN;
        END;

        -- 3. Calcular montos
        DECLARE @monto_depreciacion DECIMAL(18,2) = (@costo - @residual) / @vida_util;
        
        DECLARE @depreciacion_acumulada_anterior DECIMAL(18,2) = 
            ISNULL((SELECT SUM(monto_despreciacion) FROM dbo.DEPRECIACION WHERE id_activo_fijo = @id_activo_fijo), 0);
            
        DECLARE @nueva_acumulada DECIMAL(18,2) = @depreciacion_acumulada_anterior + @monto_depreciacion;
        DECLARE @valor_en_libros DECIMAL(18,2) = @costo - @nueva_acumulada;

        -- Evitar depreciar por debajo del valor residual (si ya cumplió su vida útil)
        IF @valor_en_libros < @residual
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 6; -- Código 6: El activo ya está totalmente depreciado
            RETURN;
        END;

        -- 4. Insertar la depreciación
        INSERT INTO dbo.DEPRECIACION 
        (
            id_activo_fijo, id_asiento, periodo, monto_despreciacion, 
            depreciacion_acumulada, valor_en_libros, fecha_calculo, id_estado
        )
        VALUES 
        (
            @id_activo_fijo, NULL, @periodo, @monto_depreciacion, 
            @nueva_acumulada, @valor_en_libros, SYSDATETIME(), @id_estado
        );

        DECLARE @id_depreciacion INT = SCOPE_IDENTITY();

        -- 5. Registrar en la bitácora
        DECLARE @nuevo VARCHAR(MAX) = (SELECT * FROM dbo.DEPRECIACION WHERE id_depreciacion = @id_depreciacion FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
        
        INSERT INTO dbo.BITACORA (id_usuario, id_empresa, tabla_afectada, registro_id, accion, valor_anterior, valor_nuevo)
        VALUES (@id_usuario, @id_empresa, ''DEPRECIACION'', @id_depreciacion, ''CALCULAR_DEPRECIACION'', NULL, @nuevo);

        COMMIT TRANSACTION;
        SELECT 1; -- Código 1: Éxito
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;';

 -- dbo.RegistrarCuentaBancaria
 EXEC sys.sp_executesql N'
CREATE OR ALTER PROCEDURE dbo.RegistrarCuentaBancaria
    @id_empresa         INT,
    @numero_cuenta      VARCHAR(100),
    @id_tipo_cuenta     INT,
    @moneda             VARCHAR(10),
    @saldo_actual       DECIMAL(18,2),
    @id_cuenta_contable INT,
    @id_estado          INT,
    @actor              INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        EXEC dbo.ValidarActorContable @empresa=@id_empresa,@actor=@actor,@administrar=1;
        IF NOT EXISTS(SELECT 1 FROM dbo.CUENTA_CONTABLE c JOIN dbo.ESTADO e ON e.id_estado=c.id_estado
                      WHERE c.id_cuenta_contable=@id_cuenta_contable AND c.id_empresa=@id_empresa
                        AND e.nombre_estado=''Activo'' AND c.permite_movimientos=1)
            THROW 51502,''Seleccione una cuenta contable activa de su empresa que permita movimientos.'',1;

        IF @saldo_actual < 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS IdCuentaBancaria, ''El saldo inicial no puede ser negativo.'' AS Mensaje;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM CUENTA_BANCARIA WHERE numero_cuenta = @numero_cuenta AND id_empresa = @id_empresa)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS IdCuentaBancaria, ''Ya existe una cuenta bancaria con este número en la empresa.'' AS Mensaje;
            RETURN;
        END

        INSERT INTO CUENTA_BANCARIA (
            id_empresa, 
            numero_cuenta, 
            id_tipo_cuenta, 
            moneda, 
            saldo_actual, 
            id_cuenta_contable, 
            id_estado
        )
        VALUES (
            @id_empresa, 
            @numero_cuenta, 
            @id_tipo_cuenta, 
            @moneda, 
            @saldo_actual, 
            @id_cuenta_contable, 
            @id_estado
        );

        DECLARE @nueva_cuenta_id INT = CAST(SCOPE_IDENTITY() AS INT);

        COMMIT TRANSACTION;

        SELECT @nueva_cuenta_id AS IdCuentaBancaria, ''Cuenta bancaria registrada correctamente.'' AS Mensaje;

    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;';

 -- dbo.RegistrarPagoCliente
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE [dbo].[RegistrarPagoCliente]
    @id_empresa INT,
    @id_usuario INT,
    @id_cuenta_cobrar INT,
    @id_cuenta_bancaria INT,
    @fecha_pago DATETIME2,
    @monto DECIMAL(18,2),
    @metodo_pago VARCHAR(50),
    @referencia VARCHAR(150) = NULL,
    @id_estado INT,
    @clave_operacion UNIQUEIDENTIFIER=NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF @clave_operacion IS NULL OR @clave_operacion=''00000000-0000-0000-0000-000000000000'' THROW 51502,''La clave de operación no es válida.'',1;
    IF @monto IS NULL OR @monto<=0 THROW 51502,''El pago requiere un monto positivo.'',1;
    SET @id_estado=(SELECT id_estado FROM dbo.ESTADO WHERE nombre_estado=''Activo'');
    IF @id_estado IS NULL THROW 51508,''Configure el estado Activo.'',1;

    BEGIN TRY
        BEGIN TRANSACTION;
        EXEC dbo.ValidarActorContable @empresa=@id_empresa,@actor=@id_usuario,@administrar=1;
        IF @clave_operacion IS NOT NULL BEGIN
        DECLARE @lock_cobro INT,@recurso_cobro NVARCHAR(255)=CONCAT(''COBRO-'',CONVERT(VARCHAR(36),@clave_operacion));
        EXEC @lock_cobro=sys.sp_getapplock @Resource=@recurso_cobro,@LockMode=''Exclusive'',@LockOwner=''Transaction'',@LockTimeout=8000;
        IF @lock_cobro<0 THROW 51509,''No fue posible bloquear el cobro.'',1;
        IF EXISTS(SELECT 1 FROM dbo.PAGO_CLIENTE WHERE clave_operacion=@clave_operacion) BEGIN
        IF NOT EXISTS(SELECT 1 FROM dbo.PAGO_CLIENTE p JOIN dbo.CUENTA_POR_COBRAR c ON c.id_cuenta_cobrar=p.id_cuenta_cobrar JOIN dbo.VENTAS v ON v.id_venta=c.id_venta WHERE p.clave_operacion=@clave_operacion AND v.id_empresa=@id_empresa AND p.id_cuenta_cobrar=@id_cuenta_cobrar AND p.id_cuenta_bancaria=@id_cuenta_bancaria AND p.monto=@monto AND p.metodo_pago=@metodo_pago AND ISNULL(p.referencia,'''')=ISNULL(@referencia,'''') AND CONVERT(DATE,p.fecha_pago)=CONVERT(DATE,@fecha_pago))THROW 51506,''La clave ya fue utilizada para otra operación.'',1;
        COMMIT;SELECT 1;RETURN;END;END;

        -- Bloquear primero la factura para serializar cobros desde Bancos y Facturación.
        DECLARE @id_factura INT,@saldo_factura DECIMAL(18,2),@estado_factura VARCHAR(100),
            @estado_emitida INT,@estado_pagada INT,@id_venta INT;
        SELECT @id_venta=c.id_venta FROM dbo.CUENTA_POR_COBRAR c
        JOIN dbo.VENTAS v ON v.id_venta=c.id_venta
        JOIN dbo.CLIENTE cl ON cl.id_cliente=c.id_cliente AND cl.id_cliente=v.id_cliente AND cl.id_empresa=v.id_empresa
        WHERE c.id_cuenta_cobrar=@id_cuenta_cobrar AND v.id_empresa=@id_empresa;
        IF @id_venta IS NULL THROW 51502,''La cuenta por cobrar no pertenece a la empresa.'',1;
        IF (SELECT COUNT(*) FROM dbo.FACTURA WHERE id_venta=@id_venta)<>1
            THROW 51506,''La venta debe tener una única factura.'',1;
        SELECT @id_factura=f.id_factura,@saldo_factura=f.saldo_pendiente,@estado_factura=e.nombre_estado
        FROM dbo.FACTURA f WITH(UPDLOCK,HOLDLOCK)
        JOIN dbo.ESTADO_FACTURA e ON e.id_estado_factura=f.id_estado_factura
        WHERE f.id_venta=@id_venta AND f.id_empresa=@id_empresa;
        IF @id_factura IS NULL OR @estado_factura<>''Emitida'' OR @saldo_factura<=0
            THROW 51502,''El cobro requiere una factura emitida con saldo pendiente.'',1;
        IF (SELECT COUNT(*) FROM dbo.ESTADO_FACTURA WHERE nombre_estado=''Emitida'')<>1
            OR (SELECT COUNT(*) FROM dbo.ESTADO_FACTURA WHERE nombre_estado=''Pagada'')<>1
            THROW 51508,''Configure los estados Emitida y Pagada.'',1;
        SELECT @estado_emitida=id_estado_factura FROM dbo.ESTADO_FACTURA WHERE nombre_estado=''Emitida'';
        SELECT @estado_pagada=id_estado_factura FROM dbo.ESTADO_FACTURA WHERE nombre_estado=''Pagada'';

        -- 1. Validar que la cuenta bancaria exista y pertenezca a la empresa
        IF NOT EXISTS (SELECT 1 FROM dbo.CUENTA_BANCARIA WITH (UPDLOCK) WHERE id_cuenta_bancaria = @id_cuenta_bancaria AND id_empresa = @id_empresa)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 4; -- Código 4: Cuenta bancaria inválida
            RETURN;
        END;

        IF NOT EXISTS(SELECT 1 FROM dbo.CUENTA_BANCARIA b
            JOIN dbo.ESTADO e ON e.id_estado=b.id_estado
            JOIN dbo.FACTURA f ON f.id_factura=@id_factura AND f.id_empresa=b.id_empresa
            WHERE b.id_cuenta_bancaria=@id_cuenta_bancaria AND b.id_empresa=@id_empresa
                AND e.nombre_estado=''Activo'' AND NULLIF(TRIM(b.moneda),'''') IS NOT NULL
                AND UPPER(TRIM(b.moneda))=UPPER(TRIM(f.moneda)))
            THROW 51502,''Seleccione una cuenta bancaria activa de la misma moneda de la factura.'',1;

        -- 2. Validar que la cuenta por cobrar exista y el monto no supere el saldo
        DECLARE @saldo_pendiente DECIMAL(18,2);
        
        SELECT @saldo_pendiente = cpc.saldo_pendiente
        FROM dbo.CUENTA_POR_COBRAR cpc WITH (UPDLOCK)
        INNER JOIN dbo.VENTAS v ON cpc.id_venta = v.id_venta
        WHERE cpc.id_cuenta_cobrar = @id_cuenta_cobrar AND v.id_empresa = @id_empresa;

        IF @saldo_pendiente IS NULL
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 5; -- Código 5: Cuenta por cobrar no encontrada
            RETURN;
        END;

        IF @saldo_pendiente<>@saldo_factura
            THROW 51506,''El saldo de la cuenta por cobrar no coincide con la factura.'',1;

        IF @monto > @saldo_pendiente
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 6; -- Código 6: El pago supera el saldo pendiente de la factura
            RETURN;
        END;

        -- 3. Insertar el pago
        INSERT INTO dbo.PAGO_CLIENTE (id_cuenta_cobrar, id_cuenta_bancaria, fecha_pago, monto, metodo_pago, referencia, id_estado, clave_operacion)
        VALUES (@id_cuenta_cobrar, @id_cuenta_bancaria, @fecha_pago, @monto, @metodo_pago, @referencia, @id_estado, @clave_operacion);
        
        DECLARE @id_pago INT = SCOPE_IDENTITY();

        -- 4. Actualizar saldo de la cuenta por cobrar
        UPDATE dbo.CUENTA_POR_COBRAR
        SET saldo_pendiente = saldo_pendiente - @monto
        WHERE id_cuenta_cobrar = @id_cuenta_cobrar;

        UPDATE dbo.FACTURA
        SET saldo_pendiente=@saldo_pendiente-@monto,
            id_estado_factura=CASE WHEN @saldo_pendiente-@monto=0 THEN @estado_pagada ELSE @estado_emitida END,
            fecha_modificacion=SYSDATETIME()
        WHERE id_factura=@id_factura AND id_empresa=@id_empresa;

        -- 5. Actualizar saldo del banco
        UPDATE dbo.CUENTA_BANCARIA
        SET saldo_actual = saldo_actual + @monto
        WHERE id_cuenta_bancaria = @id_cuenta_bancaria;

        -- 6. Generar el movimiento bancario automático
        INSERT INTO dbo.MOVIMIENTO_BANCARIO (id_cuenta_bancaria, fecha_movimiento, descripcion, referencia, tipo_movimiento, monto, origen, id_estado)
        VALUES (@id_cuenta_bancaria, CAST(@fecha_pago AS DATE), ''Pago de cliente por factura'', @referencia, ''Ingreso'', @monto, ''PAGO_CLIENTE'', @id_estado);

        DECLARE @asiento_contable INT;
        EXEC dbo.GenerarAsientoOperacion @empresa=@id_empresa,@actor=@id_usuario,@tipo=''CobroVenta'',@origen=@id_pago,@asiento=@asiento_contable OUTPUT;
        -- 7. Registrar en bitácora
        DECLARE @nuevo VARCHAR(MAX) = (SELECT * FROM dbo.PAGO_CLIENTE WHERE id_pago_cliente = @id_pago FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
        INSERT INTO dbo.BITACORA (id_usuario, id_empresa, tabla_afectada, registro_id, accion, valor_anterior, valor_nuevo)
        VALUES (@id_usuario, @id_empresa, ''PAGO_CLIENTE'', @id_pago, ''REGISTRAR_PAGO'', NULL, @nuevo);

        COMMIT TRANSACTION;
        SELECT 1; -- Éxito
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;
