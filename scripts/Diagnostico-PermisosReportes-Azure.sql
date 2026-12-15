-- Sólo lectura. Ejecutar manualmente conectado a ASEISA_BD de Azure.
-- No ejecutado por Codex. No modifica permisos ni configura la aplicación.
SELECT SERVERPROPERTY('ServerName') AS Servidor,
       DB_NAME() AS BaseDatos,
       SERVERPROPERTY('EngineEdition') AS EngineEdition;

-- Esperado: siete asignaciones activas (Administrador 3, Contador 3, Auxiliar 1).
SELECT r.nombre AS Rol, er.nombre_estado AS EstadoRol,
       p.modulo AS Modulo, p.accion AS Accion,
       ep.nombre_estado AS EstadoPermiso,
       ea.nombre_estado AS EstadoAsignacion
FROM dbo.ROL_PERMISO AS rp
JOIN dbo.ROL AS r ON r.id_rol = rp.id_rol
JOIN dbo.PERMISO AS p ON p.id_permiso = rp.id_permiso
LEFT JOIN dbo.ESTADO AS er ON er.id_estado = r.id_estado
LEFT JOIN dbo.ESTADO AS ep ON ep.id_estado = p.id_estado
LEFT JOIN dbo.ESTADO AS ea ON ea.id_estado = rp.id_estado
WHERE p.modulo = N'reportes'
ORDER BY r.nombre, p.accion;

-- Esperado: sin asignaciones de Reportes para Vendedor ni Cliente.
-- Se muestran todos sus permisos para evitar confundir ausencia de Reportes
-- con ausencia del rol. No consulta datos personales de usuarios.
SELECT r.nombre AS Rol, p.modulo AS Modulo, p.accion AS Accion,
       ea.nombre_estado AS EstadoAsignacion
FROM dbo.ROL AS r
LEFT JOIN dbo.ROL_PERMISO AS rp ON rp.id_rol = r.id_rol
LEFT JOIN dbo.PERMISO AS p ON p.id_permiso = rp.id_permiso
LEFT JOIN dbo.ESTADO AS ea ON ea.id_estado = rp.id_estado
WHERE r.nombre IN (N'Vendedor', N'Cliente')
ORDER BY r.nombre, p.modulo, p.accion;
