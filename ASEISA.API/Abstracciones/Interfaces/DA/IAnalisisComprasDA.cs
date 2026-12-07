using Abstracciones.Modelos;
namespace Abstracciones.Interfaces.DA;
public interface IAnalisisComprasDA
{
 Task<AnalisisComprasResponse> Consultar(int empresa,AnalisisComprasFiltro filtro,bool exportar,bool soloCatalogos,CancellationToken ct);
}
