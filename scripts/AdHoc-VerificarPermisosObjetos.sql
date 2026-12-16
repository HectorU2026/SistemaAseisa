-- Sólo lectura. Ejecutar manualmente con visibilidad completa de metadatos.
IF DB_NAME()<>N'ASEISA_BD' OR CONVERT(int,SERVERPROPERTY('EngineEdition'))<>5
 OR LOWER(CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))) NOT IN(N'aseisa-sql-server',N'aseisa-sql-server.database.windows.net')
 THROW 51920,'Destino inesperado.',1;
SELECT N'01 Contexto' Seccion,DB_NAME() BaseDatos,USER_NAME() UsuarioActual,
 HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','VIEW DEFINITION') PuedeVerDefiniciones,
 SESSIONPROPERTY('ANSI_NULLS') ANSI_NULLS_Sesion,SESSIONPROPERTY('QUOTED_IDENTIFIER') QUOTED_IDENTIFIER_Sesion;
-- Deben aparecer once objetos y ANSI/QUOTED=1, execute_as NULL (CALLER), schema_bound=0.
SELECT N'02 Objetos y opciones' Seccion,e.nombre,o.object_id,o.type_desc,
 m.uses_ansi_nulls,m.uses_quoted_identifier,m.is_schema_bound,m.execute_as_principal_id,
 CASE WHEN m.execute_as_principal_id IS NULL THEN N'CALLER' WHEN m.execute_as_principal_id=-2 THEN N'OWNER' ELSE USER_NAME(m.execute_as_principal_id) END EjecutaComo,
 USER_NAME(o.principal_id) PropietarioExplicito,USER_NAME(s.principal_id) PropietarioEsquema
FROM (VALUES('VW_AdHoc_Asientos'),('VW_AdHoc_Compras'),('VW_AdHoc_CuentasPorCobrar'),('VW_AdHoc_CuentasPorPagar'),('VW_AdHoc_DetalleFacturas'),('VW_AdHoc_Facturas'),('VW_AdHoc_Inventario'),('VW_AdHoc_MovimientosInventario'),('VW_AdHoc_Ventas'),('ObtenerReporteAdHoc'),('ObtenerDiccionarioDatos')) e(nombre)
LEFT JOIN sys.objects o ON o.name=e.nombre AND o.schema_id=SCHEMA_ID('dbo')
LEFT JOIN sys.schemas s ON s.schema_id=o.schema_id LEFT JOIN sys.sql_modules m ON m.object_id=o.object_id;
-- Permisos específicos de objeto Y columna; cero filas sólo es concluyente con visibilidad completa.
SELECT N'03 Permisos explicitos de objeto/columna' Seccion,OBJECT_SCHEMA_NAME(p.major_id) Esquema,
 OBJECT_NAME(p.major_id) Objeto,p.minor_id,COL_NAME(p.major_id,p.minor_id) Columna,
 p.state_desc,p.permission_name,USER_NAME(p.grantee_principal_id) Beneficiario,
 USER_NAME(p.grantor_principal_id) Otorgante
FROM sys.database_permissions p WHERE p.class=1 AND p.major_id IN
(SELECT object_id FROM sys.objects WHERE schema_id=SCHEMA_ID('dbo') AND name IN
('VW_AdHoc_Asientos','VW_AdHoc_Compras','VW_AdHoc_CuentasPorCobrar','VW_AdHoc_CuentasPorPagar','VW_AdHoc_DetalleFacturas','VW_AdHoc_Facturas','VW_AdHoc_Inventario','VW_AdHoc_MovimientosInventario','VW_AdHoc_Ventas','ObtenerReporteAdHoc','ObtenerDiccionarioDatos'))
ORDER BY Objeto,Beneficiario,p.minor_id,p.permission_name;
-- Revisar permisos heredados de esquema/base y roles: los permisos de roles fijos no siempre son filas aquí.
SELECT N'04 Permisos de esquema/base' Seccion,p.class_desc,p.state_desc,p.permission_name,
 USER_NAME(p.grantee_principal_id) Beneficiario,USER_NAME(p.grantor_principal_id) Otorgante
FROM sys.database_permissions p WHERE p.class=0 OR (p.class=3 AND p.major_id=SCHEMA_ID('dbo'))
ORDER BY Beneficiario,p.class,p.permission_name;
SELECT N'05 Pertenencias a roles' Seccion,r.name Rol,m.name Miembro,m.type_desc
FROM sys.database_role_members rm JOIN sys.database_principals r ON r.principal_id=rm.role_principal_id
JOIN sys.database_principals m ON m.principal_id=rm.member_principal_id ORDER BY Rol,Miembro;
-- ALTER puede invalidar firmas de módulos. Si aparecen firmas, detener actualización para preparar su conservación.
SELECT N'06 Firmas: esperado cero' Seccion,OBJECT_SCHEMA_NAME(cp.major_id) Esquema,
 OBJECT_NAME(cp.major_id) Objeto,cp.crypt_type_desc,CONVERT(varchar(130),cp.thumbprint,1) HuellaCertificado
FROM sys.crypt_properties cp WHERE cp.class=1 AND cp.major_id IN
(SELECT object_id FROM sys.objects WHERE schema_id=SCHEMA_ID('dbo') AND name IN
('VW_AdHoc_Asientos','VW_AdHoc_Compras','VW_AdHoc_CuentasPorCobrar','VW_AdHoc_CuentasPorPagar','VW_AdHoc_DetalleFacturas','VW_AdHoc_Facturas','VW_AdHoc_Inventario','VW_AdHoc_MovimientosInventario','VW_AdHoc_Ventas','ObtenerReporteAdHoc','ObtenerDiccionarioDatos'));
-- Guardar resultados privados y repetir 02/03/04 después. No cambiar permisos automáticamente.