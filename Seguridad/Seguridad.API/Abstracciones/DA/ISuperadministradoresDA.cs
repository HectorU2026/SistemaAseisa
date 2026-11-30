using ASEISA.Plataforma;
namespace Abstracciones.DA;
public interface ISuperadministradoresDA
{
    Task<IEnumerable<SuperadministradorDetalle>> Consultar(int actor,int? usuario,CancellationToken ct);
    Task Crear(int actor,byte[] sesion,byte[] hash,string datos,CancellationToken ct);
    Task<string> Reservar(int actor,byte[] sesion,byte[] hash,string datos,CancellationToken ct);
    Task Validar(int actor,byte[] sesion,byte[] hash,bool valida,CancellationToken ct);
    Task<ResultadoSuper> Gestionar(int actor,byte[] sesion,byte[]? hash,string datos,string? usuario,string? inicial,byte[]? enlace,string? sobre,CancellationToken ct);
}