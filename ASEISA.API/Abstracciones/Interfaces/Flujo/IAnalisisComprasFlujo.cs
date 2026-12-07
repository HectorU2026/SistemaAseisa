using Abstracciones.Modelos;
namespace Abstracciones.Interfaces.Flujo;
public interface IAnalisisComprasFlujo
{
 Task<AnalisisComprasResponse> Consultar(int empresa,AnalisisComprasFiltro filtro,bool exportar,CancellationToken ct);
 Task<CatalogosComprasReporte> Catalogos(int empresa,CancellationToken ct);
}
