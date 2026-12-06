using Abstracciones.Modelos;
namespace Abstracciones.Interfaces.Flujo;
public interface IContabilidadFlujo {
 Task<CatalogosContabilidad> Catalogos(int empresa,int actor);
 Task<PaginaAsientos> Asientos(int empresa,int actor,FiltroAsientos filtro,int? id=null);
 Task<int> Impuesto(int empresa,int actor,int? id,ImpuestoContable datos);
 Task<int> Diario(int empresa,int actor,int? id,DiarioContable datos);
 Task<int> Periodo(int empresa,int actor,int? id,int? anio,bool? cerrar,byte[]? version);
 Task<int> Configuracion(int empresa,int actor,ConfiguracionContable datos);
 Task<int> Asiento(int empresa,int actor,int id,AsientoContable datos);
 Task<int> Accion(int empresa,int actor,int id,AccionContable datos);
}