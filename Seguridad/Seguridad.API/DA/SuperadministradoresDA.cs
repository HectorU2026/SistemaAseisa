using Abstracciones.DA;
using ASEISA.Plataforma;
using DA.Repositorios;
using Dapper;
using System.Data;
using System.Data.SqlClient;
namespace DA;
public sealed class SuperadministradoresDA:ISuperadministradoresDA
{
    private readonly IRepositorioDapper repositorio;
    public SuperadministradoresDA(IRepositorioDapper repositorio){this.repositorio=repositorio;}
    private SqlConnection Conexion()=>new(repositorio.ObtenerRepositorioDapper().ConnectionString);
    private static CommandDefinition Comando(string sp,object p,CancellationToken ct)=>new("dbo."+sp,p,commandType:CommandType.StoredProcedure,cancellationToken:ct);
    public async Task<IEnumerable<SuperadministradorDetalle>> Consultar(int actor,int? usuario,CancellationToken ct){using var c=Conexion();return await c.QueryAsync<SuperadministradorDetalle>(Comando("ConsultarSuperadministradores",new{actor,usuario},ct));}
    public async Task Crear(int actor,byte[] sesion,byte[] hash,string datos,CancellationToken ct){using var c=Conexion();await c.ExecuteAsync(Comando("CrearConfirmacionPlataforma",new{actor,sesion,hash,datos},ct));}
    public async Task<string> Reservar(int actor,byte[] sesion,byte[] hash,string datos,CancellationToken ct){using var c=Conexion();return await c.QuerySingleAsync<string>(Comando("ReservarConfirmacionPlataforma",new{actor,sesion,hash,datos},ct));}
    public async Task Validar(int actor,byte[] sesion,byte[] hash,bool valida,CancellationToken ct){using var c=Conexion();await c.ExecuteAsync(Comando("ValidarConfirmacionPlataforma",new{actor,sesion,hash,valida},ct));}
    public async Task<ResultadoSuper> Gestionar(int actor,byte[] sesion,byte[]? hash,string datos,string? usuario,string? inicial,byte[]? enlace,string? sobre,CancellationToken ct){using var c=Conexion();return await c.QuerySingleAsync<ResultadoSuper>(Comando("GestionarSuperadministrador",new{actor,sesion,confirmacion=hash,datos,nombre_usuario=usuario,hash_inicial=inicial,hash_enlace=enlace,sobre},ct));}
}