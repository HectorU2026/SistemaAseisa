using Abstracciones.Modelos;
namespace Abstracciones.Interfaces.DA;
public interface IAnalisisVentasDA
{
 Task<AnalisisVentasResponse> Consultar(int empresa,AnalisisVentasFiltro filtro,bool exportar,bool soloCatalogos,CancellationToken ct);
}
