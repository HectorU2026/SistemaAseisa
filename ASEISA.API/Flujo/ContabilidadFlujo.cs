using System.ComponentModel.DataAnnotations;
using Abstracciones.Interfaces.DA;
using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
namespace Flujo;
public sealed class ContabilidadFlujo(IContabilidadDA da):IContabilidadFlujo {
 private static void Validar(object d)=>Validator.ValidateObject(d,new(d),true);
 private static void Version(int? id,byte[]? v){if(id.HasValue&&(v is null||v.Length!=8))throw new ValidationException("Vuelva a consultar el registro antes de modificarlo.");}
 public async Task<CatalogosContabilidad> Catalogos(int e,int a){var datos=await da.Catalogos(e,a);datos.Diagnosticos=ReglasConfiguracionContable.Diagnosticar(datos);return datos;}
 public Task<PaginaAsientos> Asientos(int e,int a,FiltroAsientos f,int? id=null){if(f.Pagina<1||f.Pagina>100000||f.Busqueda?.Length>150)throw new ValidationException("Revise los filtros.");f.Busqueda=string.IsNullOrWhiteSpace(f.Busqueda)?null:f.Busqueda.Trim();f.Estado=string.IsNullOrWhiteSpace(f.Estado)?null:f.Estado;f.Origen=string.IsNullOrWhiteSpace(f.Origen)?null:f.Origen;return da.Asientos(e,a,f,id);}
 public Task<int> Impuesto(int e,int a,int? id,ImpuestoContable d){Validar(d);Version(id,d.Version);if(decimal.Round(d.Porcentaje.GetValueOrDefault(),4)!=d.Porcentaje)throw new ValidationException("El porcentaje admite cuatro decimales.");return da.Impuesto(e,a,id,d);}
 public Task<int> Diario(int e,int a,int? id,DiarioContable d){Validar(d);Version(id,d.Version);return da.Diario(e,a,id,d);}
 public Task<int> Periodo(int e,int a,int? id,int? anio,bool? cerrar,byte[]? v){Version(id,v);return da.Periodo(e,a,id,anio,cerrar,v);}
 public async Task<int> Configuracion(int e,int a,ConfiguracionContable d){Validar(d);var datos=await da.Catalogos(e,a);var errores=ReglasConfiguracionContable.Revisar(d,datos);if(errores.Count>0)throw new ValidationException(errores[0].ErrorMessage);return await da.Configuracion(e,a,d);}
 public Task<int> Asiento(int e,int a,int id,AsientoContable d){Validar(d);Version(id,d.Version);return da.Asiento(e,a,id,d);}
 public async Task<int> Accion(int e,int a,int id,AccionContable d){
 Version(id,d.Version);
 if(d.ClaveOperacion is null||d.ClaveOperacion==Guid.Empty)throw new ValidationException("Vuelva a abrir el formulario para obtener una clave de operación válida.");
 if(d.Accion is not("contabilizar" or "cancelar" or "revertir" or "corregir"))throw new ValidationException("La acción no está permitida.");
 if(d.Accion is "corregir" or "revertir" && d.Fecha is null)throw new ValidationException("Indique la fecha de la operación en un período abierto.");
 if(d.Accion=="corregir"){
 if(d.Correccion is null)throw new ValidationException("Revise las líneas correctivas antes de confirmar.");
 Validar(d.Correccion);
 if(d.Correccion.Fecha.Date!=d.Fecha!.Value.Date)throw new ValidationException("La fecha correctiva debe coincidir con la fecha confirmada.");
 }
 return await da.Accion(e,a,id,d);
}
}