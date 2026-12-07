using Abstracciones.Modelos;
namespace Abstracciones.Interfaces.DA;
public interface IExistenciasDA{
 Task<ExistenciasResponse> Consultar(int empresa,ExistenciasFiltro filtro,bool exportar,bool soloCatalogos,CancellationToken ct);
 
}
