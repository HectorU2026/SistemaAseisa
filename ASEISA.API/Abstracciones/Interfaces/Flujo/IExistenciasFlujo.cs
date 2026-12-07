using Abstracciones.Modelos;
namespace Abstracciones.Interfaces.Flujo;
public interface IExistenciasFlujo{
 Task<ExistenciasResponse> Consultar(int empresa,ExistenciasFiltro filtro,bool exportar,CancellationToken ct);
 Task<CatalogosExistencias> Catalogos(int empresa,CancellationToken ct);
}
