using System.Data;
using System.Text.Json;
using Abstracciones.Interfaces.DA;
using Abstracciones.Modelos;
using Dapper;
using Microsoft.Data.SqlClient;
namespace DA;
public sealed class ContabilidadDA(IRepositorioDapper repositorio):IContabilidadDA {
 private readonly string cadena=repositorio.ObtenerRepositorio().ConnectionString;
 private static readonly JsonSerializerOptions json=new(){PropertyNamingPolicy=JsonNamingPolicy.CamelCase,PropertyNameCaseInsensitive=true};
 private async Task<int> Ejecutar(string sp,object datos){using var c=new SqlConnection(cadena);return await c.QuerySingleAsync<int>("dbo."+sp,datos,commandType:CommandType.StoredProcedure);}
 private async Task<T> Leer<T>(string sp,object datos){using var c=new SqlConnection(cadena);var texto=await c.QuerySingleAsync<string>("dbo."+sp,datos,commandType:CommandType.StoredProcedure);return JsonSerializer.Deserialize<T>(texto,json)??throw new InvalidOperationException("Respuesta contable inválida.");}
 public Task<CatalogosContabilidad> Catalogos(int empresa,int actor)=>Leer<CatalogosContabilidad>("ObtenerCatalogosContabilidad",new{empresa,actor});
 public Task<PaginaAsientos> Asientos(int empresa,int actor,FiltroAsientos f,int? id=null)=>Leer<PaginaAsientos>("ObtenerAsientosContables",new{empresa,actor,id,pagina=f.Pagina,busqueda=f.Busqueda,diario=f.Diario,estado=f.Estado,origen=f.Origen,desde=f.Desde,hasta=f.Hasta});
 public Task<int> Impuesto(int empresa,int actor,int? id,ImpuestoContable d)=>Ejecutar("GuardarImpuesto",new{empresa,actor,id,nombre=d.Nombre,porcentaje=d.Porcentaje,activo=d.Activo,version=d.Version});
 public Task<int> Diario(int empresa,int actor,int? id,DiarioContable d)=>Ejecutar("GuardarDiarioContable",new{empresa,actor,id,tipo=d.Tipo,nombre=d.Nombre,prefijo=d.Prefijo,efectivo=d.Efectivo,ganancia=d.Ganancia,perdida=d.Perdida,activo=d.Activo,version=d.Version});
 public Task<int> Periodo(int empresa,int actor,int? id,int? anio,bool? cerrar,byte[]? version)=>Ejecutar("GestionarPeriodoContable",new{empresa,actor,id,anio,cerrar,version});
 public Task<int> Configuracion(int empresa,int actor,ConfiguracionContable d)=>Ejecutar("GuardarConfiguracionContable",new{empresa,actor,clave=d.Clave,cuenta=d.Cuenta,diario=d.Diario,distribucion=d.Distribucion,version=d.Version});
 public Task<int> Asiento(int empresa,int actor,int id,AsientoContable d)=>Ejecutar("GuardarAsientoContable",new{empresa,actor,id,diario=d.Diario,fecha=d.Fecha,referencia=d.Referencia,contacto=d.Contacto,descripcion=d.Descripcion,lineas=JsonSerializer.Serialize(d.Lineas,json),version=d.Version});
 public Task<int> Accion(int empresa,int actor,int id,AccionContable d)=>Ejecutar("CambiarEstadoAsientoContable",new{empresa,actor,id,accion=d.Accion,version=d.Version,fecha_reversion=d.Fecha,clave_operacion=d.ClaveOperacion,lineas_correccion=d.Correccion is null?null:JsonSerializer.Serialize(d.Correccion.Lineas,json),diario_correccion=d.Correccion?.Diario,referencia_correccion=d.Correccion?.Referencia,contacto_correccion=d.Correccion?.Contacto,descripcion_correccion=d.Correccion?.Descripcion});
}