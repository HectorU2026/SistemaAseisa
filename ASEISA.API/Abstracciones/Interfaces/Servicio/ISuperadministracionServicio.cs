using ASEISA.Plataforma;
namespace Abstracciones.Interfaces.Servicio;
public interface ISuperadministracionServicio
{
    Task<List<SuperadministradorDetalle>> Consultar(int? usuario,CancellationToken ct);
    Task<ConfirmacionSuper> Confirmar(OperacionSuper datos,CancellationToken ct);
    Task<ResultadoSuper> Ejecutar(EjecucionSuper datos,CancellationToken ct);
    Task<ResultadoSuper> Editar(OperacionSuper datos,CancellationToken ct);
}