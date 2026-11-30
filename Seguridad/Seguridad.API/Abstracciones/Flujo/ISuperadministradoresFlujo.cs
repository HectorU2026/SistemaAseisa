using ASEISA.Plataforma;
namespace Abstracciones.Flujo;
public interface ISuperadministradoresFlujo
{
    Task<IEnumerable<SuperadministradorDetalle>> Consultar(int actor,int? usuario,CancellationToken ct);
    Task<ConfirmacionSuper> Crear(int actor,byte[] sesion,OperacionSuper datos,CancellationToken ct);
    Task<ResultadoSuper> Ejecutar(int actor,byte[] sesion,EjecucionSuper datos,CancellationToken ct);
    Task<ResultadoSuper> Editar(int actor,byte[] sesion,OperacionSuper datos,CancellationToken ct);
}
public interface ICredencialesSuperadministracion
{
    Task<ResultadoSuper> Gestionar(int actor,byte[] sesion,byte[]? confirmacion,OperacionSuper datos,CancellationToken ct);
}