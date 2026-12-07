CREATE PROCEDURE dbo.ObtenerCatalogosContabilidad @empresa INT,@actor INT AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.ValidarActorContable @empresa,@actor;
 SELECT (
 SELECT
 JSON_QUERY((SELECT id_impuesto Id,nombre Nombre,porcentaje Porcentaje,activo Activo,version_fila Version FROM dbo.IMPUESTO WHERE id_empresa=@empresa ORDER BY nombre FOR JSON PATH)) Impuestos,
 JSON_QUERY((SELECT id_diario Id,tipo Tipo,nombre Nombre,prefijo Prefijo,id_cuenta_efectivo Efectivo,id_cuenta_ganancia Ganancia,id_cuenta_perdida Perdida,activo Activo,version_fila Version FROM dbo.DIARIO_CONTABLE WHERE id_empresa=@empresa ORDER BY nombre FOR JSON PATH)) Diarios,
 JSON_QUERY((SELECT p.id_periodo Id,p.anio Anio,p.mes Mes,p.fecha_inicio Inicio,p.fecha_fin Fin,e.nombre_estado Estado,p.fecha_cierre Cierre,p.version_fila Version FROM dbo.PERIODO_CONTABLE p JOIN dbo.ESTADO e ON e.id_estado=p.id_estado WHERE p.id_empresa=@empresa ORDER BY p.anio DESC,p.mes FOR JSON PATH)) Periodos,
 JSON_QUERY((SELECT id_configuracion Id,clave Clave,id_cuenta_contable Cuenta,id_diario Diario,id_distribucion_analitica Distribucion,version_fila Version FROM dbo.CONFIGURACION_CONTABLE WHERE id_empresa=@empresa ORDER BY clave FOR JSON PATH)) Configuraciones,
 JSON_QUERY((SELECT c.id_cuenta_contable Id,CONCAT(c.codigo,' — ',c.nombre) Nombre,CAST(CASE WHEN e.nombre_estado='Activo' THEN 1 ELSE 0 END AS BIT) Activo,c.permite_movimientos Movimientos FROM dbo.CUENTA_CONTABLE c JOIN dbo.ESTADO e ON e.id_estado=c.id_estado WHERE c.id_empresa=@empresa ORDER BY c.codigo FOR JSON PATH)) Cuentas,
 JSON_QUERY((SELECT d.id_distribucion_analitica Id,CONCAT(d.id_distribucion_analitica,' — ',COALESCE(d.descripcion,d.referencia,'')) Nombre,CAST(CASE WHEN e.nombre_estado='Activo' THEN 1 ELSE 0 END AS BIT) Activo FROM dbo.DISTRIBUCION_ANALITICA d JOIN dbo.ESTADO e ON e.id_estado=d.id_estado WHERE d.id_empresa=@empresa ORDER BY d.id_distribucion_analitica FOR JSON PATH)) Distribuciones,
 JSON_QUERY((SELECT id_estado Id,nombre_estado Nombre,CAST(1 AS BIT) Activo FROM dbo.ESTADO WHERE nombre_estado IN('Activo','Inactivo') FOR JSON PATH)) Estados
 FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) Datos;
END;