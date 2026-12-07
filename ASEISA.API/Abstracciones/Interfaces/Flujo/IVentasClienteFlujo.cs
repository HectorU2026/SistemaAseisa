using Abstracciones.Modelos;
namespace Abstracciones.Interfaces.Flujo;
public interface IVentasClienteFlujo
{
 Task<VentasClienteResponse> Consultar(int empresa,VentasClienteFiltro filtro,bool exportar,CancellationToken ct);
 Task<List<ClienteReporteItem>> Catalogo(int empresa,bool inactivos,CancellationToken ct);
}
