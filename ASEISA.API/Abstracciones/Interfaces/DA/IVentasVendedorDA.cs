using Abstracciones.Modelos;
namespace Abstracciones.Interfaces.DA;
public interface IVentasVendedorDA
{
 Task<VentasVendedorResponse> Consultar(int empresa,VentasVendedorFiltro filtro,bool exportar,bool soloCatalogo,CancellationToken ct);
 Task<List<ResponsableVentaItem>> Asignables(int empresa,int actor,CancellationToken ct);
}
