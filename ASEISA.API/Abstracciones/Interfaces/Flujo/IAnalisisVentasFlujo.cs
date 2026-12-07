using Abstracciones.Modelos;
namespace Abstracciones.Interfaces.Flujo;
public interface IAnalisisVentasFlujo
{
 Task<AnalisisVentasResponse> Consultar(int empresa,AnalisisVentasFiltro filtro,bool exportar,CancellationToken ct);
 Task<List<EstadoReporteVentas>> Catalogos(int empresa,CancellationToken ct);
}
