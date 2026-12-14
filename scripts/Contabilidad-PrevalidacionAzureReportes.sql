-- SOLO LECTURA. Ejecutar manualmente en SSMS; no llama procedimientos ni corrige datos.
DECLARE @empresa INT=1;
SELECT CONVERT(nvarchar(128),SERVERPROPERTY('ServerName')) Servidor,DB_NAME() BaseDatos,CONVERT(INT,SERVERPROPERTY('EngineEdition')) EngineEdition,SYSUTCDATETIME() HoraUTC;
SELECT id_empresa,razon_social,cedula_juridica,moneda_base FROM dbo.EMPRESA WHERE id_empresa=@empresa;
SELECT e.nombre_estado,COUNT(*) Asientos,SUM(a.total_debe) Debe,SUM(a.total_haber) Haber FROM dbo.ASIENTO_CONTABLE a JOIN dbo.ESTADO e ON e.id_estado=a.id_estado WHERE a.id_empresa=@empresa GROUP BY e.nombre_estado;
SELECT a.id_asiento,a.numero_asiento,a.tipo_origen,a.origen_id,a.id_diario,a.moneda_documento,a.tipo_cambio_historico,a.es_vigente,a.total_debe,a.total_haber FROM dbo.ASIENTO_CONTABLE a WHERE a.id_empresa=@empresa ORDER BY a.id_asiento;
SELECT c.id_cuenta_contable,c.codigo,c.nombre,c.tipo_cuenta,c.naturaleza,c.id_cuenta_principal,c.nivel FROM dbo.CUENTA_CONTABLE c WHERE c.id_empresa=@empresa AND c.id_cuenta_contable IN(2,11,12);
SELECT c.clave,c.id_cuenta_contable,c.id_diario,d.tipo TipoDiario,d.activo DiarioActivo,c.id_distribucion_analitica,e.nombre_estado EstadoDistribucion FROM dbo.CONFIGURACION_CONTABLE c LEFT JOIN dbo.DIARIO_CONTABLE d ON d.id_diario=c.id_diario AND d.id_empresa=c.id_empresa LEFT JOIN dbo.DISTRIBUCION_ANALITICA da ON da.id_distribucion_analitica=c.id_distribucion_analitica AND da.id_empresa=c.id_empresa LEFT JOIN dbo.ESTADO e ON e.id_estado=da.id_estado WHERE c.id_empresa=@empresa ORDER BY c.clave;
SELECT u.id_usuario,u.id_empresa,u.es_plataforma,eu.nombre_estado EstadoUsuario,r.nombre Rol,er.nombre_estado EstadoRol,eru.nombre_estado EstadoAsignacion FROM dbo.USUARIO u JOIN dbo.ESTADO eu ON eu.id_estado=u.id_estado JOIN dbo.ROL_USUARIO ru ON ru.id_usuario=u.id_usuario JOIN dbo.ROL r ON r.id_rol=ru.id_rol JOIN dbo.ESTADO er ON er.id_estado=r.id_estado JOIN dbo.ESTADO eru ON eru.id_estado=ru.id_estado WHERE u.id_empresa=@empresa AND r.nombre IN('Administrador','Contador');
SELECT id_factura,numero_factura,moneda,total,saldo_pendiente FROM dbo.FACTURA WHERE id_empresa=@empresa AND numero_factura='FAC-000001';
SELECT id_cuenta_bancaria,numero_cuenta,moneda,saldo_actual FROM dbo.CUENTA_BANCARIA WHERE id_empresa=@empresa AND numero_cuenta='000-000001-0';
SELECT name,is_disabled,is_not_trusted FROM sys.foreign_keys WHERE is_disabled=1 OR is_not_trusted=1;
SELECT name,is_disabled,is_not_trusted FROM sys.check_constraints WHERE is_disabled=1 OR is_not_trusted=1;
SELECT OBJECT_SCHEMA_NAME(object_id) Esquema,OBJECT_NAME(object_id) Objeto,definition FROM sys.sql_modules WHERE object_id IN(OBJECT_ID('dbo.FacturarOrdenDeVenta'),OBJECT_ID('dbo.GuardarConfiguracionContable'),OBJECT_ID('dbo.GenerarAsientoOperacion'));
