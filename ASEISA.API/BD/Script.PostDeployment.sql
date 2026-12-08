/*
Post-Deployment: catálogo ESTADO_FACTURA.
Idempotente por nombre_estado. No fija ids ni usa IDENTITY_INSERT.
*/
SET NOCOUNT ON;

IF NOT EXISTS
(
    SELECT 1
    FROM dbo.ESTADO_FACTURA
    WHERE nombre_estado = N'Borrador'
)
    INSERT dbo.ESTADO_FACTURA (nombre_estado)
    VALUES (N'Borrador');

IF NOT EXISTS
(
    SELECT 1
    FROM dbo.ESTADO_FACTURA
    WHERE nombre_estado = N'Emitida'
)
    INSERT dbo.ESTADO_FACTURA (nombre_estado)
    VALUES (N'Emitida');

IF NOT EXISTS
(
    SELECT 1
    FROM dbo.ESTADO_FACTURA
    WHERE nombre_estado = N'Inactiva'
)
    INSERT dbo.ESTADO_FACTURA (nombre_estado)
    VALUES (N'Inactiva');

IF NOT EXISTS
(
    SELECT 1
    FROM dbo.ESTADO_FACTURA
    WHERE nombre_estado = N'Pagada'
)
    INSERT dbo.ESTADO_FACTURA (nombre_estado)
    VALUES (N'Pagada');

-- Catálogos contables: sin identificadores fijos ni configuraciones empresariales ficticias.
INSERT dbo.ESTADO(nombre_estado)
SELECT n.nombre FROM(VALUES('Abierto'),('Cerrado'),('Borrador'),('Contabilizado'),('Cancelado')) n(nombre)
WHERE NOT EXISTS(SELECT 1 FROM dbo.ESTADO e WHERE e.nombre_estado=n.nombre);
-- Integración de compras: no asignar identificadores ni asociar recepciones históricas.
INSERT dbo.ESTADO(nombre_estado) SELECT n.nombre FROM(VALUES('Facturada'),('Pendiente'),('Listo')) n(nombre) WHERE NOT EXISTS(SELECT 1 FROM dbo.ESTADO e WHERE e.nombre_estado=n.nombre);

-- Ventas: estados usados por las transiciones existentes; no fijar identificadores.
INSERT dbo.ESTADO_COTIZACION(nombre_estado) SELECT n.nombre FROM(VALUES(N'Cotización'),(N'Cotización Enviada'),(N'Orden de Venta'),(N'Facturado'),(N'Cancelada'),(N'Rechazada')) n(nombre) WHERE NOT EXISTS(SELECT 1 FROM dbo.ESTADO_COTIZACION e WHERE e.nombre_estado=n.nombre);
INSERT dbo.ESTADO(nombre_estado) SELECT 'Emitida' WHERE NOT EXISTS(SELECT 1 FROM dbo.ESTADO WHERE nombre_estado='Emitida');

-- Catálogo bancario: conservar identificadores y no reactivar tipos existentes silenciosamente.
BEGIN TRY
 BEGIN TRANSACTION;
 DECLARE @bloqueo_tipo INT,@estado_activo_banco INT;
 SELECT @bloqueo_tipo=COUNT(*) FROM dbo.ESTADO WITH(TABLOCKX,HOLDLOCK);
 SELECT @bloqueo_tipo=COUNT(*) FROM dbo.TIPO_CUENTA WITH(TABLOCKX,HOLDLOCK);
 IF NOT EXISTS(SELECT 1 FROM dbo.ESTADO WHERE nombre_estado='Activo')
     INSERT dbo.ESTADO(nombre_estado) VALUES('Activo');
 IF (SELECT COUNT(*) FROM dbo.ESTADO WHERE nombre_estado='Activo')<>1
     THROW 51508,'El catálogo requiere un único estado Activo.',1;
 SELECT @estado_activo_banco=id_estado FROM dbo.ESTADO WHERE nombre_estado='Activo';
 IF EXISTS(SELECT nombre FROM dbo.TIPO_CUENTA WHERE nombre IN('Cuenta corriente','Cuenta de ahorros') GROUP BY nombre HAVING COUNT(*)>1)
     THROW 51508,'Hay tipos de cuenta duplicados. Revise el catálogo.',1;
 IF EXISTS(SELECT 1 FROM dbo.TIPO_CUENTA WHERE nombre IN('Cuenta corriente','Cuenta de ahorros') AND id_estado<>@estado_activo_banco)
     THROW 51508,'Un tipo de cuenta inicial está inactivo; revise antes de continuar.',1;
 INSERT dbo.TIPO_CUENTA(nombre,id_estado)
 SELECT n.nombre,@estado_activo_banco FROM(VALUES('Cuenta corriente'),('Cuenta de ahorros')) n(nombre)
 WHERE NOT EXISTS(SELECT 1 FROM dbo.TIPO_CUENTA t WHERE t.nombre=n.nombre);
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;

-- Versiones históricas: mantenerlas en los reportes, pero no tratarlas como origen vigente.
UPDATE a SET es_vigente=0 FROM dbo.ASIENTO_CONTABLE a JOIN dbo.ESTADO e ON e.id_estado=a.id_estado
WHERE a.es_vigente=1 AND (e.nombre_estado='Cancelado' OR EXISTS(SELECT 1 FROM dbo.ASIENTO_CONTABLE r WHERE r.id_asiento_revertido=a.id_asiento));

-- SES008-COMPRADOR-INICIO
-- Semilla de catálogo: no asigna permisos a usuarios ni reactiva roles existentes.
SET XACT_ABORT ON;
BEGIN TRY
 BEGIN TRANSACTION;
 DECLARE @activo_rol_comprador INT,@cantidad_rol_comprador INT,@bloqueo_rol_comprador INT;
 -- ROL no tiene unicidad por nombre: serializar comprobación e inserción del catálogo.
 SELECT @bloqueo_rol_comprador=COUNT(*) FROM dbo.ESTADO WITH(TABLOCKX,HOLDLOCK);
 SELECT @bloqueo_rol_comprador=COUNT(*) FROM dbo.ROL WITH(TABLOCKX,HOLDLOCK);
 IF (SELECT COUNT(*) FROM dbo.ESTADO WHERE LTRIM(RTRIM(nombre_estado))='Activo')<>1
  THROW 51508,'Configure un único estado Activo antes de inicializar Comprador.',1;
 SELECT @activo_rol_comprador=id_estado FROM dbo.ESTADO WHERE LTRIM(RTRIM(nombre_estado))='Activo';
 SELECT @cantidad_rol_comprador=COUNT(*) FROM dbo.ROL
 WHERE LTRIM(RTRIM(nombre)) COLLATE Latin1_General_100_CI_AI='Comprador';
 IF @cantidad_rol_comprador>1
  THROW 51508,'Hay roles Comprador duplicados; revise el catálogo sin reasignar usuarios automáticamente.',1;
 IF EXISTS(SELECT 1 FROM dbo.ROL WHERE LTRIM(RTRIM(nombre)) COLLATE Latin1_General_100_CI_AI='Comprador'
           AND (id_estado<>@activo_rol_comprador OR CONVERT(VARBINARY(100),nombre)<>CONVERT(VARBINARY(100),'Comprador')))
  THROW 51508,'El rol Comprador existente no está activo o su nombre no es canónico; revíselo expresamente.',1;
 IF @cantidad_rol_comprador=0
  INSERT dbo.ROL(nombre,id_estado) VALUES('Comprador',@activo_rol_comprador);
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;
-- SES008-COMPRADOR-FIN
