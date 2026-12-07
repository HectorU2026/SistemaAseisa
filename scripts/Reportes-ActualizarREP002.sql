/* REP-002. PREPARADO, NO EJECUTADO.
 Respaldar con CHECKSUM y verificar el respaldo; detener escrituras de las API durante la sincronización.
 No mezcla Schema Compare y este script sin revisar primero las diferencias. No rellena responsables históricos.
 Para probar en una copia aislada: ajustar explícitamente instancia, nombre e identificador esperados.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
DECLARE @instancia_esperada SYSNAME=N'JACP-DESKTOP130',@base_esperada SYSNAME=N'ASEISA_BD',@id_base_esperada INT=5,
 @confirmar_respaldo BIT=0;
IF CONVERT(SYSNAME,SERVERPROPERTY('ServerName'))<>@instancia_esperada OR DB_NAME()<>@base_esperada OR DB_ID()<>@id_base_esperada
 THROW 51790,N'Instancia o base inesperada. No se realizó ninguna modificación.',1;
IF @confirmar_respaldo<>1 THROW 51790,N'Confirme el respaldo y la revisión del script antes de habilitar su ejecución.',1;
IF @@TRANCOUNT<>0 THROW 51790,N'Cierre otras transacciones antes de continuar.',1;
IF HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','VIEW DEFINITION')<>1 THROW 51790,N'Se requiere visibilidad del esquema para comprobar sus definiciones.',1;
IF OBJECT_ID(N'dbo.COTIZACION',N'U') IS NULL OR OBJECT_ID(N'dbo.VENTAS',N'U') IS NULL OR OBJECT_ID(N'dbo.USUARIO',N'U') IS NULL
 THROW 51790,N'Faltan tablas del esquema esperado.',1;
BEGIN TRY
 BEGIN TRANSACTION;
 DECLARE @bloqueo INT;
 EXEC @bloqueo=sys.sp_getapplock @Resource=N'ASEISA-REP002-Sincronizacion',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
 IF @bloqueo<0 THROW 51790,N'No se pudo reservar la sincronización.',1;

 IF COL_LENGTH(N'dbo.COTIZACION',N'id_vendedor_responsable') IS NULL
  EXEC sys.sp_executesql N'ALTER TABLE dbo.COTIZACION ADD id_vendedor_responsable INT NULL;';
 IF EXISTS(SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.COTIZACION') AND name=N'id_vendedor_responsable'
 AND (TYPE_NAME(system_type_id)<>N'int' OR is_nullable<>1 OR is_computed=1 OR default_object_id<>0))
 THROW 51790,N'La columna responsable de COTIZACION no coincide con el contrato esperado.',1;

 IF COL_LENGTH(N'dbo.VENTAS',N'id_vendedor_responsable') IS NULL
  EXEC sys.sp_executesql N'ALTER TABLE dbo.VENTAS ADD id_vendedor_responsable INT NULL;';
 IF EXISTS(SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.VENTAS') AND name=N'id_vendedor_responsable'
 AND (TYPE_NAME(system_type_id)<>N'int' OR is_nullable<>1 OR is_computed=1 OR default_object_id<>0))
 THROW 51790,N'La columna responsable de VENTAS no coincide con el contrato esperado.',1;

 -- Unicidad auxiliar: id_usuario ya es PK. No se cambia el contenido ni el ámbito de los usuarios.
 IF NOT EXISTS(SELECT 1 FROM sys.indexes i WHERE i.object_id=OBJECT_ID(N'dbo.USUARIO') AND i.is_unique=1 AND i.is_disabled=0 AND i.has_filter=0 AND i.is_hypothetical=0
 AND (SELECT COUNT(*) FROM sys.index_columns c WHERE c.object_id=i.object_id AND c.index_id=i.index_id AND c.key_ordinal>0)=2
 AND EXISTS(SELECT 1 FROM sys.index_columns c JOIN sys.columns col ON col.object_id=c.object_id AND col.column_id=c.column_id WHERE c.object_id=i.object_id AND c.index_id=i.index_id AND c.key_ordinal=1 AND col.name='id_usuario')
 AND EXISTS(SELECT 1 FROM sys.index_columns c JOIN sys.columns col ON col.object_id=c.object_id AND col.column_id=c.column_id WHERE c.object_id=i.object_id AND c.index_id=i.index_id AND c.key_ordinal=2 AND col.name='id_empresa'))
 BEGIN
  IF OBJECT_ID(N'dbo.UQ_USUARIO_ID_EMPRESA') IS NOT NULL THROW 51790,N'Existe un objeto incompatible con la clave auxiliar esperada.',1;
  EXEC sys.sp_executesql N'ALTER TABLE dbo.USUARIO ADD CONSTRAINT UQ_USUARIO_ID_EMPRESA UNIQUE NONCLUSTERED(id_usuario,id_empresa);';
 END;

 -- Reutilizar una FK equivalente; detenerse si está deshabilitada o no es confiable.
 DECLARE @fk_COTIZACION SYSNAME;
 SELECT @fk_COTIZACION=fk.name FROM sys.foreign_keys fk
 WHERE fk.parent_object_id=OBJECT_ID(N'dbo.COTIZACION') AND fk.referenced_object_id=OBJECT_ID(N'dbo.USUARIO')
 AND (SELECT COUNT(*) FROM sys.foreign_key_columns c WHERE c.constraint_object_id=fk.object_id)=2
 AND EXISTS(SELECT 1 FROM sys.foreign_key_columns c JOIN sys.columns p ON p.object_id=c.parent_object_id AND p.column_id=c.parent_column_id JOIN sys.columns r ON r.object_id=c.referenced_object_id AND r.column_id=c.referenced_column_id WHERE c.constraint_object_id=fk.object_id AND p.name='id_vendedor_responsable' AND r.name='id_usuario')
 AND EXISTS(SELECT 1 FROM sys.foreign_key_columns c JOIN sys.columns p ON p.object_id=c.parent_object_id AND p.column_id=c.parent_column_id JOIN sys.columns r ON r.object_id=c.referenced_object_id AND r.column_id=c.referenced_column_id WHERE c.constraint_object_id=fk.object_id AND p.name='id_empresa' AND r.name='id_empresa');
 IF @fk_COTIZACION IS NULL
 BEGIN
  IF OBJECT_ID(N'dbo.FK_COTIZACION_RESPONSABLE_EMPRESA') IS NOT NULL THROW 51790,N'Existe una FK incompatible en COTIZACION.',1;
  EXEC sys.sp_executesql N'ALTER TABLE dbo.COTIZACION WITH CHECK ADD CONSTRAINT FK_COTIZACION_RESPONSABLE_EMPRESA FOREIGN KEY(id_vendedor_responsable,id_empresa) REFERENCES dbo.USUARIO(id_usuario,id_empresa);';
 END
 ELSE IF EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.COTIZACION') AND name=@fk_COTIZACION AND (is_disabled=1 OR is_not_trusted=1 OR delete_referential_action<>0 OR update_referential_action<>0))
 THROW 51790,N'Revise manualmente la FK existente de COTIZACION.',1;

 -- Reutilizar una FK equivalente; detenerse si está deshabilitada o no es confiable.
 DECLARE @fk_VENTAS SYSNAME;
 SELECT @fk_VENTAS=fk.name FROM sys.foreign_keys fk
 WHERE fk.parent_object_id=OBJECT_ID(N'dbo.VENTAS') AND fk.referenced_object_id=OBJECT_ID(N'dbo.USUARIO')
 AND (SELECT COUNT(*) FROM sys.foreign_key_columns c WHERE c.constraint_object_id=fk.object_id)=2
 AND EXISTS(SELECT 1 FROM sys.foreign_key_columns c JOIN sys.columns p ON p.object_id=c.parent_object_id AND p.column_id=c.parent_column_id JOIN sys.columns r ON r.object_id=c.referenced_object_id AND r.column_id=c.referenced_column_id WHERE c.constraint_object_id=fk.object_id AND p.name='id_vendedor_responsable' AND r.name='id_usuario')
 AND EXISTS(SELECT 1 FROM sys.foreign_key_columns c JOIN sys.columns p ON p.object_id=c.parent_object_id AND p.column_id=c.parent_column_id JOIN sys.columns r ON r.object_id=c.referenced_object_id AND r.column_id=c.referenced_column_id WHERE c.constraint_object_id=fk.object_id AND p.name='id_empresa' AND r.name='id_empresa');
 IF @fk_VENTAS IS NULL
 BEGIN
  IF OBJECT_ID(N'dbo.FK_VENTAS_RESPONSABLE_EMPRESA') IS NOT NULL THROW 51790,N'Existe una FK incompatible en VENTAS.',1;
  EXEC sys.sp_executesql N'ALTER TABLE dbo.VENTAS WITH CHECK ADD CONSTRAINT FK_VENTAS_RESPONSABLE_EMPRESA FOREIGN KEY(id_vendedor_responsable,id_empresa) REFERENCES dbo.USUARIO(id_usuario,id_empresa);';
 END
 ELSE IF EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.VENTAS') AND name=@fk_VENTAS AND (is_disabled=1 OR is_not_trusted=1 OR delete_referential_action<>0 OR update_referential_action<>0))
 THROW 51790,N'Revise manualmente la FK existente de VENTAS.',1;

 -- Fuente autoritativa: ASEISA.API/BD/dbo/Functions/EsResponsableComercialVigente.sql
 EXEC sys.sp_executesql N'CREATE OR ALTER FUNCTION dbo.EsResponsableComercialVigente(@usuario INT) RETURNS BIT AS
BEGIN
 IF dbo.UsuarioVigente(@usuario)=1 AND EXISTS(SELECT 1 FROM dbo.ROL_USUARIO ru JOIN dbo.ROL r ON r.id_rol=ru.id_rol
 JOIN dbo.ESTADO ea ON ea.id_estado=ru.id_estado JOIN dbo.ESTADO er ON er.id_estado=r.id_estado
 WHERE ru.id_usuario=@usuario AND r.nombre IN(''Administrador'',''Vendedor'') AND ea.nombre_estado=''Activo'' AND er.nombre_estado=''Activo'') RETURN 1;
 RETURN 0;
END;';

 -- Fuente autoritativa: ASEISA.API/BD/dbo/Stored Procedures/ValidarResponsableVenta.sql
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.ValidarResponsableVenta
 @empresa INT,@actor INT,@responsable INT OUTPUT,@anterior INT=NULL,@preservar BIT=0
AS
BEGIN
 SET NOCOUNT ON;
 IF dbo.UsuarioVigente(@actor)<>1 OR NOT EXISTS(SELECT 1 FROM dbo.USUARIO WITH(HOLDLOCK) WHERE id_usuario=@actor AND id_empresa=@empresa AND es_plataforma=0)
  THROW 51701,N''No dispone de una identidad empresarial vigente.'',1;
 DECLARE @administrador BIT=0,@vendedor BIT=0;
 SELECT @administrador=MAX(CASE WHEN r.nombre=''Administrador'' THEN 1 ELSE 0 END),@vendedor=MAX(CASE WHEN r.nombre=''Vendedor'' THEN 1 ELSE 0 END)
 FROM dbo.ROL_USUARIO ru WITH(HOLDLOCK) JOIN dbo.ROL r WITH(HOLDLOCK) ON r.id_rol=ru.id_rol
 JOIN dbo.ESTADO eu WITH(HOLDLOCK) ON eu.id_estado=ru.id_estado JOIN dbo.ESTADO er WITH(HOLDLOCK) ON er.id_estado=r.id_estado
 WHERE ru.id_usuario=@actor AND eu.nombre_estado=''Activo'' AND er.nombre_estado=''Activo'';
 IF ISNULL(@administrador,0)=0 AND ISNULL(@vendedor,0)=0 THROW 51701,N''No dispone del permiso comercial requerido.'',1;
 IF @preservar=1 BEGIN SET @responsable=@anterior;RETURN;END;
 -- Mantener la misma atribución no constituye una asignación nueva, aunque el responsable haya sido desactivado.
 IF @anterior IS NOT NULL AND @responsable=@anterior RETURN;
 IF @administrador=0 BEGIN
  IF @responsable IS NOT NULL AND @responsable<>@actor THROW 51701,N''Un vendedor sólo puede asignarse a sí mismo.'',1;
  SET @responsable=@actor;
 END;
 IF @responsable IS NULL THROW 51702,N''Seleccione al responsable comercial, incluida su propia cuenta si realiza la gestión.'',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.USUARIO u WITH(HOLDLOCK)
 JOIN dbo.ESTADO e WITH(HOLDLOCK) ON e.id_estado=u.id_estado
 WHERE u.id_usuario=@responsable AND u.id_empresa=@empresa AND u.es_plataforma=0 AND u.estado_aprobacion=''Aprobado'' AND e.nombre_estado=''Activo''
 AND EXISTS(SELECT 1 FROM dbo.ROL_USUARIO ru WITH(HOLDLOCK) JOIN dbo.ROL r WITH(HOLDLOCK) ON r.id_rol=ru.id_rol
 JOIN dbo.ESTADO ea WITH(HOLDLOCK) ON ea.id_estado=ru.id_estado JOIN dbo.ESTADO er WITH(HOLDLOCK) ON er.id_estado=r.id_estado
 WHERE ru.id_usuario=u.id_usuario AND ea.nombre_estado=''Activo'' AND er.nombre_estado=''Activo''
 AND (r.nombre=''Vendedor'' OR (r.nombre=''Administrador'' AND u.id_usuario=@actor AND @administrador=1))))
 THROW 51702,N''El responsable debe estar activo, aprobado y autorizado en la misma empresa.'',1;
END;';

 -- Fuente autoritativa: ASEISA.API/BD/dbo/Stored Procedures/ObtenerResponsablesVenta.sql
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.ObtenerResponsablesVenta @empresa INT,@actor INT AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @comprobacion INT=NULL;
 EXEC dbo.ValidarResponsableVenta @empresa,@actor,@comprobacion OUTPUT,@preservar=1;
 DECLARE @admin BIT=CASE WHEN EXISTS(SELECT 1 FROM dbo.ROL_USUARIO ru JOIN dbo.ROL r ON r.id_rol=ru.id_rol
 JOIN dbo.ESTADO ea ON ea.id_estado=ru.id_estado JOIN dbo.ESTADO er ON er.id_estado=r.id_estado
 WHERE ru.id_usuario=@actor AND r.nombre=''Administrador'' AND ea.nombre_estado=''Activo'' AND er.nombre_estado=''Activo'') THEN 1 ELSE 0 END;
 SELECT u.id_usuario IdUsuario,CONCAT(u.nombre,'' '',u.primer_apellido,'' '',u.segundo_apellido,
 CASE WHEN @admin=1 AND u.id_usuario=@actor THEN '' (Mi cuenta)'' ELSE '''' END) Nombre,CAST(1 AS BIT) Activo
 FROM dbo.USUARIO u JOIN dbo.ESTADO e ON e.id_estado=u.id_estado
 WHERE u.id_empresa=@empresa AND u.es_plataforma=0 AND u.estado_aprobacion=''Aprobado'' AND e.nombre_estado=''Activo''
 AND (@admin=1 OR u.id_usuario=@actor)
 AND EXISTS(SELECT 1 FROM dbo.ROL_USUARIO ru JOIN dbo.ROL r ON r.id_rol=ru.id_rol
 JOIN dbo.ESTADO ea ON ea.id_estado=ru.id_estado JOIN dbo.ESTADO er ON er.id_estado=r.id_estado
 WHERE ru.id_usuario=u.id_usuario AND ea.nombre_estado=''Activo'' AND er.nombre_estado=''Activo''
 AND (r.nombre=''Vendedor'' OR (r.nombre=''Administrador'' AND u.id_usuario=@actor))) ORDER BY Nombre,u.id_usuario;
END;';

 -- Fuente autoritativa: ASEISA.API/BD/dbo/Stored Procedures/RegistrarCotizacion.sql
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE [dbo].[RegistrarCotizacion]
    @id_empresa         INT,
    @id_cliente         INT,
    @numero_cotizacion  VARCHAR(50),
    @fecha_emision      DATETIME2,
    @fecha_vencimiento  DATETIME2 = NULL,
    @moneda             VARCHAR(10) = NULL,
    @tipo_cambio        DECIMAL(18,6) = NULL,
    @subtotal           DECIMAL(18,2),
    @impuesto           DECIMAL(18,2),
    @descuento          DECIMAL(18,2),
    @total              DECIMAL(18,2),
    @id_estado          INT = 1,
    @id_usuario         INT,
    @detalles_json      NVARCHAR(MAX),
    @id_vendedor_responsable INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @@TRANCOUNT <> 0
        THROW 51000, ''RegistrarCotizacion debe ejecutarse sin una transaccion externa.'', 1;

    -- Asegurar un estado válido (1 = Pendiente) si C# envía 0, NULL o un ID inexistente
    IF @id_estado IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.ESTADO_COTIZACION WHERE id_estado_cotizacion = @id_estado)
    BEGIN
        SELECT TOP 1 @id_estado = id_estado_cotizacion
        FROM dbo.ESTADO_COTIZACION
        WHERE nombre_estado = ''Cotización''
        ORDER BY id_estado_cotizacion ASC;

        IF @id_estado IS NULL
            SET @id_estado = 1;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        EXEC dbo.ValidarResponsableVenta @id_empresa,@id_usuario,@id_vendedor_responsable OUTPUT;

        -- 1. Insertar la cabecera de la cotización
        INSERT INTO dbo.COTIZACION
        (
            id_empresa, id_cliente, id_vendedor_responsable, numero_cotizacion, fecha_emision,
            fecha_vencimiento, moneda, tipo_cambio, subtotal, 
            impuesto, descuento, total, id_estado_cotizacion
        )
        VALUES
        (
            @id_empresa, @id_cliente, @id_vendedor_responsable, @numero_cotizacion, @fecha_emision,
            @fecha_vencimiento, @moneda, @tipo_cambio, @subtotal, 
            @impuesto, @descuento, @total, @id_estado
        );

        DECLARE @nueva_cotizacion_id INT = CAST(SCOPE_IDENTITY() AS INT);

        -- 2. Insertar los detalles deserializando el JSON recibido
        INSERT INTO dbo.DETALLE_COTIZACION
        (
            id_cotizacion, id_producto, cantidad, precio_unitario, 
            porcentaje_descuento, porcentaje_impuesto, subtotal
        )
        SELECT 
            @nueva_cotizacion_id,
            j.id_producto,
            j.cantidad,
            j.precio_unitario,
            j.porcentaje_descuento,
            j.porcentaje_impuesto,
            j.subtotal
        FROM OPENJSON(@detalles_json) 
        WITH (
            id_producto             INT             ''$.IdProducto'',
            cantidad                DECIMAL(18,4)   ''$.Cantidad'',
            precio_unitario         DECIMAL(18,2)   ''$.PrecioUnitario'',
            porcentaje_descuento    DECIMAL(8,4)    ''$.PorcentajeDescuento'',
            porcentaje_impuesto     DECIMAL(8,4)    ''$.PorcentajeImpuesto'',
            subtotal                DECIMAL(18,2)   ''$.Subtotal''
        ) AS j;

        -- 3. Registrar en la Bitácora el estado nuevo
        DECLARE @nuevo VARCHAR(MAX);
        SET @nuevo = (SELECT * FROM dbo.COTIZACION WHERE id_cotizacion = @nueva_cotizacion_id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);

        INSERT INTO dbo.BITACORA
            (id_usuario, id_empresa, tabla_afectada, registro_id, accion, valor_anterior, valor_nuevo)
        VALUES 
            (@id_usuario, @id_empresa, ''COTIZACION'', @nueva_cotizacion_id, ''CREAR'', NULL, @nuevo);

        COMMIT TRANSACTION;

        -- Retornar el ID de la cotización creada
        SELECT @nueva_cotizacion_id;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;';

 -- Fuente autoritativa: ASEISA.API/BD/dbo/Stored Procedures/EditarCotizacion.sql
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE [dbo].[EditarCotizacion]
    @id_cotizacion      INT,
    @id_empresa         INT,
    @id_cliente         INT,
    @fecha_vencimiento  DATETIME2 = NULL,
    @moneda             VARCHAR(10) = NULL,
    @tipo_cambio        DECIMAL(18,6) = NULL,
    @subtotal           DECIMAL(18,2),
    @impuesto           DECIMAL(18,2),
    @descuento          DECIMAL(18,2),
    @total              DECIMAL(18,2),
    @id_usuario         INT, 
    @detalles_json      NVARCHAR(MAX),
    @id_vendedor_responsable INT = NULL,
    @cambiar_vendedor BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    
    IF @@TRANCOUNT <> 0
        THROW 51000, ''EditarCotizacion debe ejecutarse sin una transaccion externa.'', 1;

    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @estado_actual INT, @id_estado_cotizacion INT, @responsable_anterior INT;
        DECLARE @anterior VARCHAR(MAX), @nuevo VARCHAR(MAX);

        -- 1. Verificar que la cotización existe en la empresa
        SELECT @estado_actual = id_estado_cotizacion,@responsable_anterior=id_vendedor_responsable
        FROM dbo.COTIZACION WITH (UPDLOCK, HOLDLOCK)
        WHERE id_cotizacion = @id_cotizacion AND id_empresa = @id_empresa;

        IF @estado_actual IS NULL
            THROW 51015, ''La cotizacion no existe en la empresa indicada.'', 1;

        -- 2. Validar estado ''Cotización''
        SELECT @id_estado_cotizacion = id_estado_cotizacion FROM dbo.ESTADO_COTIZACION WHERE LTRIM(RTRIM(nombre_estado)) = ''Cotización'';
        
        IF @estado_actual <> @id_estado_cotizacion
            THROW 51009, ''Solo se pueden editar cotizaciones que se encuentren en estado "Cotización".'', 1;

        IF EXISTS(SELECT 1 FROM dbo.VENTAS WITH(HOLDLOCK) WHERE id_cotizacion=@id_cotizacion AND id_empresa=@id_empresa)
            THROW 51703,N''No se puede modificar una operación ya facturada.'',1;
        DECLARE @preservar BIT=CASE WHEN @cambiar_vendedor=0 OR @id_vendedor_responsable IS NULL THEN 1 ELSE 0 END;
        EXEC dbo.ValidarResponsableVenta @id_empresa,@id_usuario,@id_vendedor_responsable OUTPUT,@responsable_anterior,@preservar;

        -- 3. Capturar el estado anterior completo para la bitácora
        SET @anterior = (SELECT * FROM dbo.COTIZACION WHERE id_cotizacion = @id_cotizacion FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);

        -- 4. Actualizar la cabecera de la cotización
        UPDATE dbo.COTIZACION
        SET id_cliente = @id_cliente,
            id_vendedor_responsable=@id_vendedor_responsable,
            fecha_vencimiento = @fecha_vencimiento,
            moneda = @moneda,
            tipo_cambio = @tipo_cambio,
            subtotal = @subtotal,
            impuesto = @impuesto,
            descuento = @descuento,
            total = @total
        WHERE id_cotizacion = @id_cotizacion AND id_empresa = @id_empresa;

        -- 5. Sincronizar los detalles: Eliminar los detalles anteriores e insertar los nuevos actualizados
        DELETE FROM dbo.DETALLE_COTIZACION WHERE id_cotizacion = @id_cotizacion;

        INSERT INTO dbo.DETALLE_COTIZACION
        (
            id_cotizacion, id_producto, cantidad, precio_unitario, 
            porcentaje_descuento, porcentaje_impuesto, subtotal
        )
        SELECT 
            @id_cotizacion,
            j.id_producto,
            j.cantidad,
            j.precio_unitario,
            j.porcentaje_descuento,
            j.porcentaje_impuesto,
            j.subtotal
        FROM OPENJSON(@detalles_json) 
        WITH (
            id_producto             INT             ''$.IdProducto'',
            cantidad                DECIMAL(18,4)   ''$.Cantidad'',
            precio_unitario         DECIMAL(18,2)   ''$.PrecioUnitario'',
            porcentaje_descuento    DECIMAL(8,4)    ''$.PorcentajeDescuento'',
            porcentaje_impuesto     DECIMAL(8,4)    ''$.PorcentajeImpuesto'',
            subtotal                DECIMAL(18,2)   ''$.Subtotal''
        ) AS j;

        -- 6. Capturar el estado nuevo para la bitácora
        SET @nuevo = (SELECT * FROM dbo.COTIZACION WHERE id_cotizacion = @id_cotizacion FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);

        -- 7. Registrar en la BITACORA
        INSERT INTO dbo.BITACORA
            (id_usuario, id_empresa, tabla_afectada, registro_id, accion, valor_anterior, valor_nuevo)
        VALUES 
            (@id_usuario, @id_empresa, ''COTIZACION'', @id_cotizacion, ''EDITAR'', @anterior, @nuevo);

        COMMIT TRANSACTION;
        SELECT @id_cotizacion;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;';

 -- Fuente autoritativa: ASEISA.API/BD/dbo/Stored Procedures/ObtenerCotizacionPorId.sql
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE [dbo].[ObtenerCotizacionPorId]
    @id_cotizacion INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @id_estado_cotizacion INT;
    SELECT @id_estado_cotizacion = id_estado_cotizacion 
    FROM ESTADO_COTIZACION 
    WHERE nombre_estado = ''Cotización'';

    SELECT
        c.id_cotizacion         AS IdCotizacion,
        c.id_empresa            AS IdEmpresa,
        c.id_cliente            AS IdCliente,
        c.id_vendedor_responsable AS IdVendedorResponsable,
        (SELECT CONCAT(u.nombre,'' '',u.primer_apellido,'' '',u.segundo_apellido) FROM dbo.USUARIO u WHERE u.id_usuario=c.id_vendedor_responsable AND u.id_empresa=c.id_empresa) AS NombreVendedorResponsable,
        c.numero_cotizacion     AS NumeroCotizacion,
        c.fecha_emision         AS FechaEmision,
        c.fecha_vencimiento     AS FechaVencimiento,
        c.moneda                AS Moneda,
        c.tipo_cambio           AS TipoCambio,
        c.subtotal              AS Subtotal,
        c.impuesto              AS Impuesto,
        c.descuento             AS Descuento,
        c.total                 AS Total,
        c.id_estado_cotizacion  AS IdEstado, -- Mantenemos el alias
        ec.nombre_estado        AS NombreEstado,
        -- El estado es válido si está en "Cotización"
        CAST(CASE WHEN c.id_estado_cotizacion = @id_estado_cotizacion THEN 1 ELSE 0 END AS BIT) AS EstadoValido
    FROM COTIZACION c
    INNER JOIN ESTADO_COTIZACION ec ON ec.id_estado_cotizacion = c.id_estado_cotizacion
    WHERE c.id_cotizacion = @id_cotizacion;

    SELECT
        emp.nombre_comercial AS NombreComercial,
        emp.razon_social     AS RazonSocial,
        emp.cedula_juridica  AS CedulaJuridica,
        emp.correo           AS Correo,
        emp.telefono         AS Telefono,
        emp.direccion        AS Direccion
    FROM COTIZACION c
    INNER JOIN EMPRESA emp ON emp.id_empresa = c.id_empresa
    WHERE c.id_cotizacion = @id_cotizacion;

    -- 3. Cliente
    SELECT
        cli.nombre_razon_social AS NombreRazonSocial,
        cli.identificacion      AS Identificacion,
        cli.correo              AS Correo,
        cli.telefono            AS Telefono,
        cli.direccion           AS Direccion
    FROM COTIZACION c
    INNER JOIN CLIENTE cli ON cli.id_cliente = c.id_cliente
    WHERE c.id_cotizacion = @id_cotizacion;

    SELECT
        d.id_detalle_cotizacion AS IdDetalleCotizacion,
        d.id_cotizacion         AS IdCotizacion,
        d.id_producto           AS IdProducto,
        p.codigo                AS CodigoProducto,
        p.nombre                AS NombreProducto,
        p.descripcion           AS DescripcionProducto,
        p.unidad_medida         AS UnidadMedida,
        d.cantidad              AS Cantidad,
        d.precio_unitario       AS PrecioUnitario,
        d.porcentaje_descuento  AS PorcentajeDescuento,
        d.porcentaje_impuesto   AS PorcentajeImpuesto,
        d.subtotal              AS Subtotal
    FROM DETALLE_COTIZACION d
    INNER JOIN PRODUCTO p ON p.id_producto = d.id_producto
    WHERE d.id_cotizacion = @id_cotizacion;
END;';

 -- Fuente autoritativa: ASEISA.API/BD/dbo/Stored Procedures/FacturarOrdenDeVenta.sql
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
            SET @numero_asiento = CONCAT(''AST-FAC-'', CONVERT(VARCHAR(11), @id_factura));
            
            INSERT INTO ASIENTO_CONTABLE (id_empresa, numero_asiento, fecha_asiento, descripcion, tipo_origen, total_debe, total_haber, id_estado, id_usuario)
            VALUES (@id_empresa, @numero_asiento, CAST(SYSDATETIME() AS DATE), CONCAT(''Factura '', @numero_generado), ''Factura'', @total, @total, @id_estado_borrador, @id_usuario);
            
            SET @id_asiento = CAST(SCOPE_IDENTITY() AS INT);

            -- Cargo a CxC
            INSERT INTO DETALLE_ASIENTO (id_asiento, id_cuenta_contable, id_distribucion_analitica, descripcion, debe, haber)
            VALUES (@id_asiento, @id_cuenta_cxc, NULL, CONCAT(''CXC factura '', @numero_generado), @total, 0);

            -- Abono a Cuentas de Ingreso
            INSERT INTO DETALLE_ASIENTO (id_asiento, id_cuenta_contable, id_distribucion_analitica, descripcion, debe, haber)
            SELECT @id_asiento, COALESCE(p.id_cuenta_ingreso, @id_cuenta_ingreso_defecto), NULL, CONCAT(''Ingreso factura '', @numero_generado), 0, SUM(df.subtotal)
            FROM DETALLE_FACTURA df
            INNER JOIN PRODUCTO p ON p.id_producto = df.id_producto
            WHERE df.id_factura = @id_factura AND COALESCE(p.id_cuenta_ingreso, @id_cuenta_ingreso_defecto) IS NOT NULL
            GROUP BY COALESCE(p.id_cuenta_ingreso, @id_cuenta_ingreso_defecto)
            HAVING SUM(df.subtotal) <> 0;

            -- Abono a IVA
            IF @impuesto > 0 AND @id_cuenta_impuesto_ventas IS NOT NULL
            BEGIN
                INSERT INTO DETALLE_ASIENTO (id_asiento, id_cuenta_contable, id_distribucion_analitica, descripcion, debe, haber)
                VALUES (@id_asiento, @id_cuenta_impuesto_ventas, NULL, CONCAT(''Impuesto factura '', @numero_generado), 0, @impuesto);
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

 -- Fuente autoritativa: ASEISA.API/BD/dbo/Stored Procedures/ObtenerVentasPorVendedor.sql
 EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.ObtenerVentasPorVendedor
 @empresa INT,@desde DATE,@hasta DATE,@id_vendedor INT=NULL,@sin_vendedor BIT=0,@incluir_inactivos BIT=0,
 @busqueda NVARCHAR(150)=NULL,@orden VARCHAR(20)=''monto'',@descendente BIT=1,
 @pagina INT=1,@tamano_pagina INT=20,@exportar BIT=0,@solo_catalogo BIT=0
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.EMPRESA WHERE id_empresa=@empresa) THROW 51701,N''Empresa no autorizada.'',1;
 SELECT u.id_usuario IdUsuario,CONCAT(u.nombre,'' '',u.primer_apellido,'' '',u.segundo_apellido) Nombre,
 dbo.EsResponsableComercialVigente(u.id_usuario) Activo INTO #vendedores
 FROM dbo.USUARIO u WHERE u.id_empresa=@empresa AND u.es_plataforma=0
 AND (dbo.EsResponsableComercialVigente(u.id_usuario)=1 OR EXISTS(SELECT 1 FROM dbo.VENTAS v WHERE v.id_empresa=@empresa AND v.id_vendedor_responsable=u.id_usuario));
 IF @solo_catalogo=1 BEGIN SELECT * FROM #vendedores WHERE @incluir_inactivos=1 OR Activo=1 ORDER BY Nombre,IdUsuario; RETURN; END;
 IF @desde IS NULL OR @hasta IS NULL OR @desde>@hasta OR @hasta=''99991231'' OR @pagina<1 OR @pagina IS NULL OR @tamano_pagina NOT BETWEEN 1 AND 100 OR @tamano_pagina IS NULL
 OR @orden NOT IN(''monto'',''operaciones'',''nombre'') OR @orden IS NULL OR (@sin_vendedor=1 AND @id_vendedor IS NOT NULL)
 THROW 51702,N''Revise las fechas y los filtros del reporte.'',1;
 IF @id_vendedor IS NOT NULL AND NOT EXISTS(SELECT 1 FROM #vendedores WHERE IdUsuario=@id_vendedor)
 THROW 51702,N''Seleccione un responsable de su empresa.'',1;
 SET @busqueda=NULLIF(LTRIM(RTRIM(@busqueda)),N'''');
 -- Una fila por factura vigente. El vendedor procede de la venta, jamás del facturador o del contacto actual.
 SELECT f.id_factura,v.id_vendedor_responsable IdVendedor,
 COALESCE(u.Nombre,N''Sin vendedor identificado'') Vendedor,ISNULL(u.Activo,0) Activo,
 COALESCE(NULLIF(UPPER(LTRIM(RTRIM(f.moneda))),''''),''SIN DOCUMENTAR'') Moneda,
 f.subtotal,f.descuento,f.impuesto,f.total INTO #base
 FROM dbo.FACTURA f JOIN dbo.VENTAS v ON v.id_venta=f.id_venta AND v.id_empresa=f.id_empresa
 JOIN dbo.ESTADO_FACTURA e ON e.id_estado_factura=f.id_estado_factura
 JOIN dbo.CLIENTE c ON c.id_cliente=v.id_cliente AND c.id_empresa=@empresa
 LEFT JOIN #vendedores u ON u.IdUsuario=v.id_vendedor_responsable
 WHERE f.id_empresa=@empresa AND e.nombre_estado IN(N''Emitida'',N''Pagada'')
 AND (@id_vendedor IS NULL OR v.id_vendedor_responsable=@id_vendedor)
 AND (@sin_vendedor=0 OR v.id_vendedor_responsable IS NULL)
 AND (@incluir_inactivos=1 OR u.Activo=1 OR v.id_vendedor_responsable IS NULL)
 AND f.fecha_emision>=@desde AND f.fecha_emision<DATEADD(DAY,1,@hasta)
 AND (@busqueda IS NULL OR CHARINDEX(@busqueda,COALESCE(u.Nombre,N''Sin vendedor identificado''))>0);
 SELECT IdVendedor,Vendedor,Activo,Moneda,COUNT(*) Operaciones,
 CASE WHEN Moneda=''SIN DOCUMENTAR'' THEN NULL ELSE SUM(subtotal) END Subtotal,
 CASE WHEN Moneda=''SIN DOCUMENTAR'' THEN NULL ELSE SUM(descuento) END Descuento,
 CASE WHEN Moneda=''SIN DOCUMENTAR'' THEN NULL ELSE SUM(impuesto) END Impuesto,
 CASE WHEN Moneda=''SIN DOCUMENTAR'' THEN NULL ELSE SUM(total) END TotalVendido INTO #grupos
 FROM #base GROUP BY IdVendedor,Vendedor,Activo,Moneda;
 SELECT * FROM #vendedores WHERE @incluir_inactivos=1 OR Activo=1 ORDER BY Nombre,IdUsuario;
 SELECT COALESCE(NULLIF(razon_social,''''),nombre_comercial) FROM dbo.EMPRESA WHERE id_empresa=@empresa;
 SELECT *,ROW_NUMBER() OVER(ORDER BY Moneda ASC,
CASE WHEN @orden=''monto'' AND @descendente=0 THEN TotalVendido END ASC,CASE WHEN @orden=''monto'' AND @descendente=1 THEN TotalVendido END DESC,
CASE WHEN @orden=''operaciones'' AND @descendente=0 THEN Operaciones END ASC,CASE WHEN @orden=''operaciones'' AND @descendente=1 THEN Operaciones END DESC,
CASE WHEN @orden=''nombre'' AND @descendente=0 THEN Vendedor END ASC,CASE WHEN @orden=''nombre'' AND @descendente=1 THEN Vendedor END DESC,
Vendedor ASC,IdVendedor ASC) Fila INTO #ordenadas FROM #grupos;
 DECLARE @inicio BIGINT=(CONVERT(BIGINT,@pagina)-1)*@tamano_pagina;
 SELECT IdVendedor,Vendedor,Activo,Moneda,Operaciones,Subtotal,Descuento,Impuesto,TotalVendido FROM #ordenadas
 WHERE @exportar=1 OR Fila BETWEEN @inicio+1 AND @inicio+@tamano_pagina ORDER BY Fila;
 SELECT Moneda,COUNT(*) Operaciones,COUNT(DISTINCT IdVendedor) Vendedores,
 CASE WHEN Moneda=''SIN DOCUMENTAR'' THEN NULL ELSE SUM(total) END TotalVendido,
 CASE WHEN Moneda=''SIN DOCUMENTAR'' THEN NULL ELSE SUM(impuesto) END Impuesto FROM #base GROUP BY Moneda ORDER BY Moneda;
 SELECT (SELECT COUNT(*) FROM #grupos) TotalGrupos,COUNT(DISTINCT IdVendedor) TotalVendedores,COUNT(*) TotalOperaciones,
 COALESCE(SUM(CASE WHEN IdVendedor IS NULL THEN 1 ELSE 0 END),0) SinVendedor FROM #base;
END;';

 -- Fuente autoritativa: ASEISA.API/BD/dbo/Triggers/ProtegerResponsableCotizacion.sql
 EXEC sys.sp_executesql N'CREATE OR ALTER TRIGGER dbo.ProtegerResponsableCotizacion ON dbo.COTIZACION AFTER UPDATE AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM inserted i JOIN deleted d ON d.id_cotizacion=i.id_cotizacion
 WHERE EXISTS(SELECT i.id_vendedor_responsable EXCEPT SELECT d.id_vendedor_responsable)
 AND EXISTS(SELECT 1 FROM dbo.VENTAS v WITH(HOLDLOCK) WHERE v.id_cotizacion=i.id_cotizacion AND v.id_empresa=i.id_empresa))
 THROW 51703,N''No se puede reasignar una cotización ya facturada.'',1;
END;';

 -- Fuente autoritativa: ASEISA.API/BD/dbo/Triggers/ProtegerResponsableVenta.sql
 EXEC sys.sp_executesql N'CREATE OR ALTER TRIGGER dbo.ProtegerResponsableVenta ON dbo.VENTAS AFTER UPDATE AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM inserted i JOIN deleted d ON d.id_venta=i.id_venta
 WHERE EXISTS(SELECT i.id_vendedor_responsable EXCEPT SELECT d.id_vendedor_responsable))
 THROW 51703,N''La atribución de una venta facturada es histórica y no admite modificación ordinaria.'',1;
END;';

 COMMIT TRANSACTION;
 SELECT N'REP-002 sincronizado. No se actualizaron responsables históricos ni documentos comerciales.' Resultado;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;
