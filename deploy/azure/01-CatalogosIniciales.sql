-- PREPARADO. NO EJECUTADO. Sólo catálogos globales para la base Azure nueva.
-- Esquema sin PostDeploy primero. No contiene usuarios, hashes, empresas ni operaciones.
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @aprobar BIT = 0;
IF DB_NAME()<>N'ASEISA_BD' OR CONVERT(INT,SERVERPROPERTY('EngineEdition'))<>5
 OR LOWER(CONVERT(NVARCHAR(128),SERVERPROPERTY('ServerName'))) NOT IN
 (N'aseisa-sql-server',N'aseisa-sql-server.database.windows.net')
 THROW 51900,'Destino Azure inesperado; revise servidor y base.',1;
IF @@TRANCOUNT<>0 THROW 51900,'Ejecute sin una transacción exterior.',1;
IF @aprobar IS NULL OR @aprobar<>1
BEGIN
 SELECT N'Sólo revisión. Cambie @aprobar a 1 después de revisar el destino vacío.' AS Resultado;
 RETURN;
END;
IF OBJECT_ID('dbo.ESTADO','U') IS NULL OR OBJECT_ID('dbo.ROL','U') IS NULL
 OR OBJECT_ID('dbo.DICCIONARIO_DATOS','U') IS NULL
 THROW 51900,'Publique primero el esquema Azure sin PostDeploy.',1;
BEGIN TRY
 BEGIN TRANSACTION;
 DECLARE @bloqueo INT;
 EXEC @bloqueo=sys.sp_getapplock @Resource=N'ASEISA:CatalogosAzureIniciales',
  @LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
 IF @bloqueo<0 THROW 51900,'Otra inicialización está en curso.',1;
 -- Sólo instalación inicial; no mezclar con una base operativa ni reparar identidades.
 IF EXISTS(SELECT 1 FROM dbo.EMPRESA) OR EXISTS(SELECT 1 FROM dbo.USUARIO)
  THROW 51900,'El destino ya tiene empresas o usuarios; no es una instalación vacía.',1;
 IF EXISTS(SELECT LTRIM(RTRIM(nombre_estado)) FROM dbo.ESTADO GROUP BY LTRIM(RTRIM(nombre_estado)) HAVING COUNT(*)>1)
  OR EXISTS(SELECT LTRIM(RTRIM(nombre)) FROM dbo.ROL GROUP BY LTRIM(RTRIM(nombre)) HAVING COUNT(*)>1)
  THROW 51900,'Catálogos ambiguos; no se eligen ni corrigen registros automáticamente.',1;
 DECLARE @estados TABLE(orden INT PRIMARY KEY,nombre NVARCHAR(100));
 INSERT @estados VALUES
(1,N'Activo'),
(2,N'Inactivo'),
(3,N'Abierto'),
(4,N'Cerrado'),
(5,N'Borrador'),
(6,N'Contabilizado'),
(7,N'Cancelado'),
(8,N'Facturada'),
(9,N'Pendiente'),
(10,N'Listo'),
(11,N'Emitida'),
(12,N'Solicitud de cotizacion'),
(13,N'Solicitud enviada'),
(14,N'Orden de compra'),
(15,N'Cancelada'),
(16,N'Pagada'),
(17,N'Pagada Parcial'),
(18,N'Rechazada');
 DECLARE @i INT=1,@nombre NVARCHAR(100),@activo INT;
 WHILE @i<=(SELECT COUNT(*) FROM @estados)
 BEGIN
  SELECT @nombre=nombre FROM @estados WHERE orden=@i;
  IF NOT EXISTS(SELECT 1 FROM dbo.ESTADO WHERE nombre_estado=@nombre)
   INSERT dbo.ESTADO(nombre_estado) VALUES(@nombre);
  SET @i+=1;
 END;
 SELECT @activo=id_estado FROM dbo.ESTADO WHERE nombre_estado='Activo';
 -- Compatibilidad heredada: existen consumidores con Activo=1. No usar IDENTITY_INSERT.
 IF @activo<>1 OR (SELECT id_estado FROM dbo.ESTADO WHERE nombre_estado='Inactivo')<>2
  THROW 51900,'IDs heredados incompatibles: se esperaba una base nueva sin PostDeploy. No reasignar IDs.',1;
 DECLARE @roles TABLE(nombre NVARCHAR(100) PRIMARY KEY);
 INSERT @roles VALUES(N'Administrador'),(N'Contador'),(N'Vendedor'),(N'Auxiliar'),(N'Comprador'),(N'Cliente'),(N'Superadministrador');
 IF EXISTS(SELECT 1 FROM dbo.ROL r JOIN @roles s ON s.nombre=r.nombre WHERE r.id_estado<>@activo)
  THROW 51900,'Un rol inicial está inactivo; revisión expresa requerida.',1;
 INSERT dbo.ROL(nombre,id_estado) SELECT s.nombre,@activo FROM @roles s
 WHERE NOT EXISTS(SELECT 1 FROM dbo.ROL r WHERE r.nombre=s.nombre);
 DECLARE @factura TABLE(orden INT PRIMARY KEY,nombre NVARCHAR(100));
 INSERT @factura VALUES(1,N'Borrador'),(2,N'Emitida'),(3,N'Inactiva'),(4,N'Pagada'),(5,N'Pagada Parcial');
 IF EXISTS(SELECT nombre_estado FROM dbo.ESTADO_FACTURA GROUP BY nombre_estado HAVING COUNT(*)>1)
  THROW 51900,'Estados de factura duplicados.',1;
 SET @i=1;
 WHILE @i<=(SELECT COUNT(*) FROM @factura)
 BEGIN
  SELECT @nombre=nombre FROM @factura WHERE orden=@i;
  IF NOT EXISTS(SELECT 1 FROM dbo.ESTADO_FACTURA WHERE nombre_estado=@nombre)
   INSERT dbo.ESTADO_FACTURA(nombre_estado) VALUES(@nombre);
  SET @i+=1;
 END;
 DECLARE @cotizacion TABLE(orden INT PRIMARY KEY,nombre NVARCHAR(100));
 INSERT @cotizacion VALUES(1,N'Cotización'),(2,N'Cotización Enviada'),(3,N'Orden de Venta'),(4,N'Facturado'),(5,N'Cancelada'),(6,N'Rechazada');
 IF EXISTS(SELECT nombre_estado FROM dbo.ESTADO_COTIZACION GROUP BY nombre_estado HAVING COUNT(*)>1)
  THROW 51900,'Estados de cotización duplicados.',1;
 SET @i=1;
 WHILE @i<=(SELECT COUNT(*) FROM @cotizacion)
 BEGIN
  SELECT @nombre=nombre FROM @cotizacion WHERE orden=@i;
  IF NOT EXISTS(SELECT 1 FROM dbo.ESTADO_COTIZACION WHERE nombre_estado=@nombre)
   INSERT dbo.ESTADO_COTIZACION(nombre_estado) VALUES(@nombre);
  SET @i+=1;
 END;
 IF (SELECT id_estado_cotizacion FROM dbo.ESTADO_COTIZACION WHERE nombre_estado=N'Cotización')<>1
  THROW 51900,'Cotización inicial incompatible con un consumidor heredado. No reasignar IDs.',1;
 IF EXISTS(SELECT nombre FROM dbo.TIPO_CUENTA GROUP BY nombre HAVING COUNT(*)>1)
  OR EXISTS(SELECT 1 FROM dbo.TIPO_CUENTA WHERE nombre IN('Cuenta corriente','Cuenta de ahorros') AND id_estado<>@activo)
  THROW 51900,'Tipos de cuenta ambiguos o inactivos.',1;
 INSERT dbo.TIPO_CUENTA(nombre,id_estado)
 SELECT n.nombre,@activo FROM(VALUES(N'Cuenta corriente'),(N'Cuenta de ahorros')) n(nombre)
 WHERE NOT EXISTS(SELECT 1 FROM dbo.TIPO_CUENTA t WHERE t.nombre=n.nombre);
 INSERT dbo.ESTADO_CUENTA_POR_COBRAR(nombre_estado,id_estado_general)
 SELECT n.nombre,@activo FROM(VALUES(N'Pendiente'),(N'Vencida'),(N'Pagada Parcial'),(N'Pagada')) n(nombre)
 WHERE NOT EXISTS(SELECT 1 FROM dbo.ESTADO_CUENTA_POR_COBRAR e WHERE e.nombre_estado=n.nombre);
 -- Misma matriz que Compartido/Seguridad/PermisosSistema.cs. Runtime SES-008 sigue siendo autoritativo.
 DECLARE @permisos TABLE(modulo NVARCHAR(100),accion NVARCHAR(100),clave NVARCHAR(150));
 INSERT @permisos VALUES
(N'usuarios',N'acceder',N'usuarios'),
(N'contactos',N'acceder',N'contactos'),
(N'configuracion',N'acceder',N'configuracion'),
(N'pagos',N'configurar',N'pagos.configurar'),
(N'ventas',N'consultar',N'ventas.consultar'),
(N'ventas',N'gestionar',N'ventas.gestionar'),
(N'ventas',N'facturar',N'ventas.facturar'),
(N'ventas',N'detalle.facturar',N'ventas.detalle.facturar'),
(N'facturas',N'consultar',N'facturas.consultar'),
(N'facturas',N'gestionar',N'facturas.gestionar'),
(N'compras',N'consultar',N'compras.consultar'),
(N'compras',N'gestionar',N'compras.gestionar'),
(N'compras',N'anular',N'compras.anular'),
(N'compras',N'facturar',N'compras.facturar'),
(N'inventario',N'consultar',N'inventario.consultar'),
(N'inventario',N'gestionar',N'inventario.gestionar'),
(N'inventario',N'estado',N'inventario.estado'),
(N'inventario',N'costos',N'inventario.costos'),
(N'activos',N'consultar',N'activos.consultar'),
(N'activos',N'gestionar',N'activos.gestionar'),
(N'bancos',N'consultar',N'bancos.consultar'),
(N'bancos',N'gestionar',N'bancos.gestionar'),
(N'bancos',N'cobrar',N'bancos.cobrar'),
(N'cxc',N'consultar',N'cxc.consultar'),
(N'cxp',N'consultar',N'cxp.consultar'),
(N'contabilidad',N'consultar',N'contabilidad.consultar'),
(N'contabilidad',N'gestionar',N'contabilidad.gestionar'),
(N'contabilidad',N'administrar',N'contabilidad.administrar'),
(N'reportes',N'exportar',N'reportes.exportar'),
(N'reportes',N'consultar',N'reportes.consultar'),
(N'reportes',N'existencias',N'reportes.existencias'),
(N'bitacora',N'acceder',N'bitacora'),
(N'plataforma',N'acceder',N'plataforma');
 IF EXISTS(SELECT p.modulo,p.accion FROM dbo.PERMISO p JOIN @permisos s ON s.modulo=p.modulo AND s.accion=p.accion GROUP BY p.modulo,p.accion HAVING COUNT(*)>1)
  OR EXISTS(SELECT 1 FROM dbo.PERMISO p JOIN @permisos s ON s.modulo=p.modulo AND s.accion=p.accion WHERE p.id_estado<>@activo)
  THROW 51900,'Permisos iniciales duplicados o inactivos.',1;
 INSERT dbo.PERMISO(modulo,accion,pantalla,descripcion,id_estado)
 SELECT s.modulo,s.accion,s.clave,N'Matriz central SES-008',@activo FROM @permisos s
 WHERE NOT EXISTS(SELECT 1 FROM dbo.PERMISO p WHERE p.modulo=s.modulo AND p.accion=s.accion);
 DECLARE @asignaciones TABLE(rol NVARCHAR(100),modulo NVARCHAR(100),accion NVARCHAR(100));
 INSERT @asignaciones VALUES
(N'Administrador',N'usuarios',N'acceder'),
(N'Administrador',N'contactos',N'acceder'),
(N'Administrador',N'configuracion',N'acceder'),
(N'Contador',N'configuracion',N'acceder'),
(N'Auxiliar',N'configuracion',N'acceder'),
(N'Administrador',N'pagos',N'configurar'),
(N'Administrador',N'ventas',N'consultar'),
(N'Vendedor',N'ventas',N'consultar'),
(N'Administrador',N'ventas',N'gestionar'),
(N'Vendedor',N'ventas',N'gestionar'),
(N'Vendedor',N'ventas',N'facturar'),
(N'Contador',N'ventas',N'facturar'),
(N'Administrador',N'ventas',N'detalle.facturar'),
(N'Vendedor',N'ventas',N'detalle.facturar'),
(N'Contador',N'ventas',N'detalle.facturar'),
(N'Vendedor',N'facturas',N'consultar'),
(N'Contador',N'facturas',N'consultar'),
(N'Contador',N'facturas',N'gestionar'),
(N'Administrador',N'compras',N'consultar'),
(N'Contador',N'compras',N'consultar'),
(N'Auxiliar',N'compras',N'consultar'),
(N'Comprador',N'compras',N'consultar'),
(N'Administrador',N'compras',N'gestionar'),
(N'Contador',N'compras',N'gestionar'),
(N'Comprador',N'compras',N'gestionar'),
(N'Administrador',N'compras',N'anular'),
(N'Contador',N'compras',N'anular'),
(N'Administrador',N'compras',N'facturar'),
(N'Contador',N'compras',N'facturar'),
(N'Comprador',N'compras',N'facturar'),
(N'Administrador',N'inventario',N'consultar'),
(N'Contador',N'inventario',N'consultar'),
(N'Auxiliar',N'inventario',N'consultar'),
(N'Comprador',N'inventario',N'consultar'),
(N'Vendedor',N'inventario',N'consultar'),
(N'Administrador',N'inventario',N'gestionar'),
(N'Contador',N'inventario',N'gestionar'),
(N'Comprador',N'inventario',N'gestionar'),
(N'Administrador',N'inventario',N'estado'),
(N'Contador',N'inventario',N'estado'),
(N'Administrador',N'inventario',N'costos'),
(N'Contador',N'inventario',N'costos'),
(N'Comprador',N'inventario',N'costos'),
(N'Administrador',N'activos',N'consultar'),
(N'Contador',N'activos',N'consultar'),
(N'Auxiliar',N'activos',N'consultar'),
(N'Administrador',N'activos',N'gestionar'),
(N'Contador',N'activos',N'gestionar'),
(N'Administrador',N'bancos',N'consultar'),
(N'Contador',N'bancos',N'consultar'),
(N'Auxiliar',N'bancos',N'consultar'),
(N'Administrador',N'bancos',N'gestionar'),
(N'Contador',N'bancos',N'gestionar'),
(N'Administrador',N'bancos',N'cobrar'),
(N'Contador',N'bancos',N'cobrar'),
(N'Contador',N'cxc',N'consultar'),
(N'Administrador',N'cxp',N'consultar'),
(N'Contador',N'cxp',N'consultar'),
(N'Auxiliar',N'cxp',N'consultar'),
(N'Administrador',N'contabilidad',N'consultar'),
(N'Contador',N'contabilidad',N'consultar'),
(N'Auxiliar',N'contabilidad',N'consultar'),
(N'Administrador',N'contabilidad',N'gestionar'),
(N'Contador',N'contabilidad',N'gestionar'),
(N'Auxiliar',N'contabilidad',N'gestionar'),
(N'Administrador',N'contabilidad',N'administrar'),
(N'Contador',N'contabilidad',N'administrar'),
(N'Administrador',N'reportes',N'exportar'),
(N'Contador',N'reportes',N'exportar'),
(N'Administrador',N'reportes',N'consultar'),
(N'Contador',N'reportes',N'consultar'),
(N'Administrador',N'reportes',N'existencias'),
(N'Contador',N'reportes',N'existencias'),
(N'Auxiliar',N'reportes',N'existencias'),
(N'Administrador',N'bitacora',N'acceder'),
(N'Contador',N'bitacora',N'acceder'),
(N'Superadministrador',N'plataforma',N'acceder');
 IF EXISTS(SELECT 1 FROM @asignaciones s JOIN dbo.ROL r ON r.nombre=s.rol
  JOIN dbo.PERMISO p ON p.modulo=s.modulo AND p.accion=s.accion
  JOIN dbo.ROL_PERMISO rp ON rp.id_rol=r.id_rol AND rp.id_permiso=p.id_permiso WHERE rp.id_estado<>@activo)
  THROW 51900,'Una asignación inicial está inactiva; no reactivarla automáticamente.',1;
 INSERT dbo.ROL_PERMISO(id_rol,id_permiso,id_estado)
 SELECT r.id_rol,p.id_permiso,@activo FROM @asignaciones s JOIN dbo.ROL r ON r.nombre=s.rol
 JOIN dbo.PERMISO p ON p.modulo=s.modulo AND p.accion=s.accion
 WHERE NOT EXISTS(SELECT 1 FROM dbo.ROL_PERMISO rp WHERE rp.id_rol=r.id_rol AND rp.id_permiso=p.id_permiso);
 -- Sólo fuentes comprobables del modelo. Sin llaves inventadas ni joins de empresa que multipliquen importes.
 DECLARE @vistas TABLE(vista SYSNAME PRIMARY KEY,modulo NVARCHAR(50));
 INSERT @vistas VALUES(N'VW_AdHoc_Asientos',N'Contabilidad'),(N'VW_AdHoc_Compras',N'Compras'),
 (N'VW_AdHoc_CuentasPorCobrar',N'Finanzas'),(N'VW_AdHoc_CuentasPorPagar',N'Finanzas'),
 (N'VW_AdHoc_DetalleFacturas',N'Ventas'),(N'VW_AdHoc_Facturas',N'Ventas'),
 (N'VW_AdHoc_Inventario',N'Inventario'),(N'VW_AdHoc_MovimientosInventario',N'Inventario'),(N'VW_AdHoc_Ventas',N'Ventas');
 IF EXISTS(SELECT 1 FROM @vistas WHERE OBJECT_ID(N'dbo.'+vista,'V') IS NULL)
  THROW 51900,'Faltan vistas del esquema autoritativo.',1;
 IF EXISTS(SELECT vista,columna FROM dbo.DICCIONARIO_DATOS GROUP BY vista,columna HAVING COUNT(*)>1)
  THROW 51900,'Diccionario duplicado; no modificar automáticamente.',1;
 INSERT dbo.DICCIONARIO_DATOS(vista,columna,nombre_amigable,tipo_dato,es_medida,modulo,llave)
 SELECT v.vista,c.name,c.name,t.name,
  CASE WHEN t.name IN('decimal','numeric','money','smallmoney','float','real','int','bigint','smallint','tinyint')
        AND c.name NOT LIKE 'Id%' AND c.name NOT LIKE 'id[_]%' THEN 1 ELSE 0 END,v.modulo,NULL
 FROM @vistas v JOIN sys.columns c ON c.object_id=OBJECT_ID(N'dbo.'+v.vista)
 JOIN sys.types t ON t.user_type_id=c.user_type_id
 WHERE c.name NOT IN('IdEmpresa','id_empresa') AND c.name NOT LIKE 'AdHoc%'
 AND NOT EXISTS(SELECT 1 FROM dbo.DICCIONARIO_DATOS d WHERE d.vista=v.vista AND d.columna=c.name);
 COMMIT TRANSACTION;
 SELECT N'Catálogos iniciales listos. Sin usuarios, empresas ni operaciones comerciales.' AS Resultado;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;
