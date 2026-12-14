// Prueba con escrituras: únicamente una instancia LocalDB PRIVADA y una base sintética VACÍA.
using Abstracciones.DA;
using Abstracciones.Reglas;
using ASEISA.Plataforma;
using Dapper;
using Flujo;
using Reglas;
using System.Data;
using System.Data.SqlClient;
using System.Security.Cryptography;
if(args.Length!=2||args[0]!="--conexion-aislada")throw new InvalidOperationException("Indique una conexión explícita de LocalDB aislada. Nunca use Azure ni bases operativas.");
var cs=new SqlConnectionStringBuilder(args[1]);
if(!cs.DataSource.StartsWith(@"np:\\.\pipe\LOCALDB#",StringComparison.OrdinalIgnoreCase)||!cs.DataSource.EndsWith(@"\tsql\query",StringComparison.OrdinalIgnoreCase)||(cs.InitialCatalog!="ASEISA_AdminEmpresa_Pruebas"&&!System.Text.RegularExpressions.Regex.IsMatch(cs.InitialCatalog,@"^ASEISA_AdminEmpresa_Pruebas_[0-9]{14}$"))||!cs.IntegratedSecurity)
 throw new InvalidOperationException("Destino rechazado: se exige pipe local privado, base sintética exacta y autenticación integrada.");
using var c=new SqlConnection(cs.ConnectionString);await c.OpenAsync();
if(!await c.ExecuteScalarAsync<bool>("SELECT CAST(CASE WHEN CONVERT(int,SERVERPROPERTY('IsLocalDB'))=1 AND DB_NAME()=@base AND NOT EXISTS(SELECT 1 FROM dbo.USUARIO) AND NOT EXISTS(SELECT 1 FROM dbo.EMPRESA) THEN 1 ELSE 0 END AS bit)",new{ @base=cs.InitialCatalog}))throw new InvalidOperationException("No se permite reutilizar una base poblada ni una instancia externa.");
int total=0;void Caso(bool ok,string n){if(!ok)throw new Exception(n);total++;Console.WriteLine("OK SQL aislado: "+n);}
await c.ExecuteAsync("INSERT dbo.ESTADO(nombre_estado) VALUES('Activo'),('Inactivo'); INSERT dbo.ROL(nombre,id_estado) VALUES('Administrador',1),('Contador',1),('Vendedor',1),('Auxiliar',1),('Comprador',1),('Cliente',1),('Superadministrador',1);");
using var repo=new Repositorio(cs.ConnectionString);var cfg=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{["CorreoEnlaces:EnviosHabilitados"]="false",["CorreoEnlaces:ClaveCifrado"]=Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))}).Build();
var entrega=new Entrega();var protector=new ProtectorEnlaces(cfg);var credenciales=new CredencialesFlujo(new DA.CredencialesDA(repo),entrega,protector);var flujo=new PlataformaCredencialesFlujo(new DA.PlataformaCredencialesDA(repo),credenciales,protector,entrega);
PersonaPlataforma Persona(string correo)=>new(){Nombre="Persona Sintética",PrimerApellido="Prueba",Correo=correo,Identificacion=correo.StartsWith("super")?"1-2345-6780":correo.StartsWith("rollback")?"1-2345-6782":"1-2345-6781",Telefono="12345678"};
var destino=await c.QuerySingleAsync<string>("SELECT CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))+'/'+DB_NAME()");
var actor=await flujo.InicializarConContrasena(Persona("super@example.invalid"),destino,Convert.ToHexString(RandomNumberGenerator.GetBytes(24)),default);
async Task<int> Empresa(string cedula,bool activo)=>await c.QuerySingleAsync<int>(new CommandDefinition("dbo.GuardarEmpresaPlataforma",new{actor,razon_social="Empresa sintética",cedula_juridica=cedula,moneda_base="CRC",activo},commandType:CommandType.StoredProcedure));
var empresa=await Empresa("3101123456",true);var inactiva=await Empresa("3101123457",false);
async Task<string> Snapshot()=>await c.QuerySingleAsync<string>("SELECT CONCAT((SELECT COUNT(*) FROM dbo.USUARIO),'|',(SELECT COUNT(*) FROM dbo.ROL_USUARIO),'|',(SELECT COUNT(*) FROM dbo.SOLICITUD_CONTRASENA),'|',(SELECT COUNT(*) FROM dbo.CORREO_ENLACE),'|',(SELECT COUNT(*) FROM dbo.BITACORA))");
var r=await flujo.Registrar(actor,empresa,Persona("admin@example.invalid"),default);
Caso(r.IdUsuario>0&&r.EnvioProgramado,"alta con correo deshabilitado persiste invitación");
Caso(await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.USUARIO u JOIN dbo.ROL_USUARIO ru ON ru.id_usuario=u.id_usuario JOIN dbo.ROL r ON r.id_rol=ru.id_rol JOIN dbo.ESTADO e ON e.id_estado=u.id_estado WHERE u.id_usuario=@id AND u.id_empresa=@empresa AND u.es_plataforma=0 AND u.estado_aprobacion='Aprobado' AND e.nombre_estado='Activo' AND r.nombre='Administrador'",new{id=r.IdUsuario,empresa})==1,"empresa y rol determinados por el servidor");
Caso(await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.SOLICITUD_CONTRASENA s JOIN dbo.CORREO_ENLACE ce ON ce.id_solicitud=s.id_solicitud WHERE s.id_usuario=@id AND s.id_empresa=@empresa AND s.proposito='Invitacion' AND s.fecha_consumo IS NULL AND ce.estado='Pendiente' AND ce.token_cifrado IS NOT NULL",new{id=r.IdUsuario,empresa})==1,"única solicitud y correo pendientes, no entregados");
Caso(await c.ExecuteScalarAsync<bool>("SELECT CAST(CASE WHEN contrasena_hash LIKE 'PBKDF2-SHA256$600000$%' THEN 1 ELSE 0 END AS bit) FROM dbo.USUARIO WHERE id_usuario=@id",new{id=r.IdUsuario}),"hash seguro sin contraseña conocida ni fija");
Caso(await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.CLIENTE WHERE id_usuario=@id",new{id=r.IdUsuario})==0,"el administrador no se convierte en cliente");
var antes=await Snapshot();try{await flujo.Registrar(actor,empresa,Persona("admin@example.invalid"),default);throw new Exception("Duplicidad admitida");}catch(SqlException e)when(e.Number==51032){Caso(await Snapshot()==antes,"duplicidad no deja registros adicionales");}
await c.ExecuteAsync("CREATE TRIGGER dbo.TR_PruebaRollbackAdministrador ON dbo.SOLICITUD_CONTRASENA AFTER INSERT AS BEGIN THROW 51990,N'Fallo sintético de invitación para verificar rollback',1; END;");
antes=await Snapshot();try{await flujo.Registrar(actor,empresa,Persona("rollback@example.invalid"),default);throw new Exception("No se indujo el fallo");}catch(SqlException e)when(e.Number==51990){Caso(await Snapshot()==antes,"fallo de invitación revierte usuario, roles, solicitud, correo y auditoría");}
await c.ExecuteAsync("DROP TRIGGER dbo.TR_PruebaRollbackAdministrador;");
Caso(await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.USUARIO WHERE correo='rollback@example.invalid'")==0,"sin usuario parcial tras rollback");
var recuperada=await flujo.Registrar(actor,empresa,Persona("rollback@example.invalid"),default);Caso(recuperada.IdUsuario>0,"reintento posterior exitoso sin reparación manual");
antes=await Snapshot();try{await flujo.Registrar(actor,inactiva,Persona("inactiva@example.invalid"),default);throw new Exception("Empresa inactiva admitida");}catch(SqlException e)when(e.Number==51015){Caso(await Snapshot()==antes,"empresa inactiva no crea registros");}
try{await flujo.Registrar(r.IdUsuario,empresa,Persona("sin-permiso@example.invalid"),default);throw new Exception("Actor no autorizado admitido");}catch(SqlException e)when(e.Number==51025){Caso(await Snapshot()==antes,"actor empresarial no sustituye al superadministrador");}
Caso(entrega.Envios==0&&!cfg.GetValue<bool>("CorreoEnlaces:EnviosHabilitados"),"cero envíos SMTP");
Caso(await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.BITACORA WHERE accion='REGISTRAR_USUARIO' AND id_empresa_objetivo=@empresa",new{empresa})==2,"auditoría de las dos altas confirmadas, sin alta fallida");
Caso(await c.ExecuteScalarAsync<int>("SELECT @@TRANCOUNT")==0,"sin transacción pendiente en conexión de verificación");
Console.WriteLine("TOTAL="+total);
public sealed class Repositorio(string cadena):IRepositorioDapper,IDisposable{private readonly SqlConnection cerrada=new(cadena);public SqlConnection ObtenerRepositorioDapper()=>cerrada;public void Dispose()=>cerrada.Dispose();}
public sealed class Entrega:IEntregaEnlace{public int Envios;public void ValidarConfiguracion(){}public Task<bool> Enviar(Abstracciones.Modelos.DestinatarioContrasena d,string t){Envios++;throw new InvalidOperationException("SMTP prohibido en pruebas");}}

