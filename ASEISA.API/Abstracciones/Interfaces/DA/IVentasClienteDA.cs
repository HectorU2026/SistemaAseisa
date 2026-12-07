using Abstracciones.Modelos;
namespace Abstracciones.Interfaces.DA;
public interface IVentasClienteDA
{
 Task<VentasClienteResponse> Consultar(int empresa,VentasClienteFiltro filtro,bool exportar,bool soloCatalogo,CancellationToken ct);
}
