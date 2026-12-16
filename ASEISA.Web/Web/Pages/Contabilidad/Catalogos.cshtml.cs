using Abstracciones.Modelos;
using Microsoft.AspNetCore.Mvc;
using Web.Servicios;
namespace Web.Pages.Contabilidad;
public sealed class CatalogosModel(ContabilidadApiService api):ContabilidadPageModel(api){
 [BindProperty(SupportsGet=true)]public string Apartado{get;set;}="impuestos";
 [BindProperty(SupportsGet=true)]public int? Id{get;set;}
 [BindProperty(SupportsGet=true)]public bool Nuevo{get;set;}
 [BindProperty(SupportsGet=true)]public bool Editar{get;set;}
 [BindProperty(SupportsGet=true)]public string? Busqueda{get;set;}
 [BindProperty(SupportsGet=true)]public bool? Activo{get;set;}
 [BindProperty(SupportsGet=true)]public int Anio{get;set;}=DateTime.Today.Year;
 [BindProperty(SupportsGet=true)]public int Pagina{get;set;}=1;
 [BindProperty(Name="Impuesto")]public ImpuestoContable Impuesto{get;set;}=new();
 [BindProperty(Name="Diario")]public DiarioContable Diario{get;set;}=new();
 [BindProperty(Name="Configuracion")]public ConfiguracionContable Configuracion{get;set;}=new();
 public CatalogosContabilidad Datos{get;set;}=new();
 public string Titulo=>Apartado switch{"impuestos"=>"Impuestos","diarios"=>"Diarios contables","periodos"=>"Períodos contables",_=>"Configuración contable"};
 public bool Formulario=>(Nuevo||Id.HasValue)&&Apartado!="periodos";
 public bool SoloLectura=>Id.HasValue&&!Editar;
 public static readonly string[] Claves=ReglasConfiguracionContable.Claves;
 private bool Valido=>Apartado is "impuestos" or "diarios" or "periodos" or "configuracion";
 private async Task Cargar(){Datos=await Api.Catalogos(Token);Datos.Diagnosticos=ReglasConfiguracionContable.Diagnosticar(Datos);}
 public async Task<IActionResult> OnGetAsync(){if(!Valido)return NotFound();if(Pagina<1||Pagina>100000)return BadRequest();if(Apartado=="configuracion"&&!Administrar)return Forbid();try{await Cargar();if(Id.HasValue){switch(Apartado){case "impuestos":Impuesto=Datos.Impuestos.SingleOrDefault(x=>x.Id==Id)??throw new ErrorContableHttp("No existe.",System.Net.HttpStatusCode.NotFound);break;case "diarios":Diario=Datos.Diarios.SingleOrDefault(x=>x.Id==Id)??throw new ErrorContableHttp("No existe.",System.Net.HttpStatusCode.NotFound);break;case "configuracion":Configuracion=Datos.Configuraciones.SingleOrDefault(x=>x.Id==Id)??throw new ErrorContableHttp("No existe.",System.Net.HttpStatusCode.NotFound);break;}}return Page();}catch(Exception e){return Fallo(e);}}
 public async Task<IActionResult> OnPostAsync(){if(!Valido||Apartado=="periodos")return NotFound();if(Apartado=="configuracion"&&!Administrar)return Forbid();try{await Cargar();foreach(var key in ModelState.Keys.Where(k=>!k.StartsWith((Apartado=="impuestos"?"Impuesto":Apartado=="diarios"?"Diario":"Configuracion")+".",StringComparison.Ordinal)).ToList())ModelState.Remove(key);foreach(var entrada in ModelState.Where(x=>x.Value?.Errors.Any(e=>e.Exception!=null||e.ErrorMessage.StartsWith("The ",StringComparison.Ordinal))==true).ToList()){
 var campo=entrada.Key.Split('.').Last();var mensaje=campo switch{"Porcentaje"=>"Ingrese un porcentaje válido entre 0 y 100.","Version"=>"Vuelva a consultar el registro antes de modificarlo.","Efectivo"=>"Seleccione una cuenta de efectivo válida.","Ganancia"=>"Seleccione una cuenta de ganancias válida.","Perdida"=>"Seleccione una cuenta de pérdidas válida.","Cuenta"=>"Seleccione una cuenta contable válida.","Diario"=>"Seleccione un diario contable válido.","Distribucion"=>"Seleccione una distribución analítica válida.",_=>"Revise el valor de este campo."};
 entrada.Value!.Errors.Clear();ModelState.AddModelError(entrada.Key,mensaje);
}
if(Apartado=="configuracion"){foreach(var error in ReglasConfiguracionContable.Revisar(Configuracion,Datos))foreach(var campo in error.MemberNames)if(!ModelState.TryGetValue("Configuracion."+campo,out var entrada)||entrada.Errors.Count==0)ModelState.AddModelError("Configuracion."+campo,error.ErrorMessage!);}
if(!ModelState.IsValid){Response.StatusCode=400;return Page();}object d=Apartado switch{"impuestos"=>Impuesto,"diarios"=>Diario,_=>Configuracion};await Api.Guardar(Apartado,Id,d,Token);TempData["MensajeExito"]="Registro guardado con éxito.";return RedirectToPage(new{Apartado,Busqueda,Activo,Pagina});}catch(Exception e){return Fallo(e);}}
 public async Task<IActionResult> OnPostActividadAsync(int registro,bool? habilitar,byte[] version){if(!Administrar)return Forbid();if(Apartado is not("impuestos" or "diarios"))return NotFound();try{
 foreach(var key in ModelState.Keys.Where(k=>new[]{nameof(Impuesto),nameof(Diario),nameof(Configuracion)}.Any(p=>k==p||k.StartsWith(p+".",StringComparison.Ordinal))).ToArray())ModelState.Remove(key);
 if(!habilitar.HasValue)ModelState.AddModelError(nameof(habilitar),"Indique si desea habilitar o inhabilitar el registro.");
 if(registro<=0)ModelState.AddModelError(nameof(registro),"Seleccione un registro válido.");
 if(version is null||version.Length!=8){ModelState.Remove(nameof(version));ModelState.AddModelError(nameof(version),"Vuelva a consultar el registro para obtener su versión vigente.");}
 if(!ModelState.IsValid){Response.StatusCode=400;return Page();}
 await Cargar();if(Apartado=="impuestos"){var d=Datos.Impuestos.SingleOrDefault(x=>x.Id==registro);if(d==null)return NotFound();d.Version=version;d.Activo=habilitar.Value;await Api.Guardar(Apartado,registro,d,Token);}else{var d=Datos.Diarios.SingleOrDefault(x=>x.Id==registro);if(d==null)return NotFound();d.Version=version;d.Activo=habilitar.Value;await Api.Guardar(Apartado,registro,d,Token);}TempData["MensajeExito"]="Estado actualizado con éxito.";return RedirectToPage(new{Apartado,Busqueda,Activo,Pagina});}catch(Exception e){return Fallo(e);}}
 public async Task<IActionResult> OnPostPeriodoAsync(int? registro,string? accion,byte[]? version){if(!Administrar||Apartado!="periodos")return Forbid();try{await Cargar();foreach(var key in ModelState.Keys.Where(k=>k!=nameof(Anio)).ToList())ModelState.Remove(key);if(!registro.HasValue&&(Anio<1900||Anio>9998||!ModelState.IsValid)){ModelState.Remove(nameof(Anio));ModelState.AddModelError(nameof(Anio),"Ingrese un año entre 1900 y 9998.");Response.StatusCode=400;return Page();}if(registro.HasValue)await Api.Accion("periodos",registro.Value,new(){Accion=accion??"",Version=version},Token);else await Api.Generar(Anio,Token);TempData["MensajeExito"]="Períodos actualizados con éxito.";return RedirectToPage(new{Apartado,Anio});}catch(Exception e){return Fallo(e);}}
}