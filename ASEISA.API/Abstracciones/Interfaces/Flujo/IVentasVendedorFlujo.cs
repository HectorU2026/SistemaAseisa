using Abstracciones.Modelos;
namespace Abstracciones.Interfaces.Flujo;
public interface IVentasVendedorFlujo
{
 Task<VentasVendedorResponse> Consultar(int empresa,VentasVendedorFiltro filtro,bool exportar,CancellationToken ct);
 Task<List<ResponsableVentaItem>> Catalogo(int empresa,bool inactivos,CancellationToken ct);
 Task<List<ResponsableVentaItem>> Asignables(int empresa,int actor,CancellationToken ct);
}
