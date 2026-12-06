using Abstracciones.Modelos;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using Web.Servicios;
namespace Web.Pages.Contabilidad;
public sealed class Detalle_AsientoModel(ContabilidadApiService api):ContabilidadPageModel(api){
 [BindProperty(SupportsGet=true)]public int Id{get;set;}
 [BindProperty(SupportsGet=true)]public bool Editar{get;set;}
 [BindProperty(SupportsGet=true)]public bool Corregir{get;set;}
 [BindProperty(Name=nameof(Datos))]public AsientoContable Datos{get;set;}=new();
 [BindProperty]public Guid ClaveOperacion{get;set;}=Guid.NewGuid();
 public AsientoContable Original{get;set;}=new();public CatalogosContabilidad Catalogos{get;set;}=new();
 public bool Editando=>Editar||Corregir;
 public bool PuedeEditar=>Original.PuedeEditar;
 public bool PuedeRevertir=>Administrar&&Original.PuedeRevertir;
 public bool PuedeCorregir=>Administrar&&Original.PuedeCorregir;
 private async Task Cargar(){Catalogos=await Api.Catalogos(Token);Original=await Api.Asiento(Id,Token);}
 public async Task<IActionResult> OnGetAsync(){try{
 await Cargar();if((Editar&&!PuedeEditar)||(Corregir&&!PuedeCorregir)||(Editar&&Corregir))return StatusCode(409);
 Datos=JsonSerializer.Deserialize<AsientoContable>(JsonSerializer.Serialize(Original))!;
 if(Corregir)Datos.Fecha=DateTime.Today;
 return Page();}catch(Exception e){return Fallo(e);}}
 public async Task<IActionResult> OnPostAsync(){try{await Cargar();if(!PuedeEditar)return StatusCode(409);if(!ModelState.IsValid)return Page();await Api.Guardar("asientos",Id,Datos,Token);TempData["MensajeExito"]="Asiento contable editado con éxito";return RedirectToPage("Asientos");}catch(Exception e){return Fallo(e);}}
 public async Task<IActionResult> OnPostCorreccionAsync(){
 Corregir=true;
 try{await Cargar();if(!Administrar)return Forbid();if(!ModelState.IsValid)return Page();
 var resultado=await Api.Accion("asientos",Id,new(){Accion="corregir",Version=Datos.Version,Fecha=Datos.Fecha,ClaveOperacion=ClaveOperacion,Correccion=Datos},Token);
 TempData["MensajeExito"]="Reversión y asiento correctivo contabilizados con éxito.";
 return RedirectToPage(new{id=resultado});}catch(Exception e){return Fallo(e);}}
 public async Task<IActionResult> OnPostEstadoAsync(string accion,byte[] version,DateTime? fecha){try{
 // El editor es otro formulario: no se envían diario, fecha ni líneas en este POST.
 // Mantener los errores reales de acción, versión, clave y fecha de reversión.
 foreach(var campo in ModelState.Keys.Where(k=>k==nameof(Datos)||k.StartsWith(nameof(Datos)+".",StringComparison.Ordinal)).ToArray())ModelState.Remove(campo);
 await Cargar();Datos=Original;
 if(accion is not("cancelar" or "contabilizar" or "revertir"))ModelState.AddModelError(nameof(accion),"Seleccione una acción contable válida.");
 if(version is null||version.Length!=8){ModelState.Remove(nameof(version));ModelState.AddModelError(nameof(version),"Vuelva a consultar el asiento para obtener su versión vigente.");}
 if(ClaveOperacion==Guid.Empty||ModelState.TryGetValue(nameof(ClaveOperacion),out var clave)&&clave.Errors.Count>0){ModelState.Remove(nameof(ClaveOperacion));ModelState.AddModelError(nameof(ClaveOperacion),"Vuelva a abrir el formulario para obtener una clave de operación válida.");}
 if(accion=="revertir"&&fecha is null){ModelState.Remove(nameof(fecha));ModelState.AddModelError(nameof(fecha),"Indique la fecha de reversión en un período abierto.");}
 if(!ModelState.IsValid){Response.StatusCode=400;return Page();}
 // SQL vuelve a comprobar permisos, versión, origen y disponibilidad dentro de la transacción.
 var resultado=await Api.Accion("asientos",Id,new(){Accion=accion,Version=version,Fecha=fecha,ClaveOperacion=ClaveOperacion},Token);
 TempData["MensajeExito"]=accion=="cancelar"&&resultado!=Id?"Borrador cancelado y reemplazo generado con éxito.":"Operación contable confirmada con éxito.";
 return RedirectToPage(new{id=resultado});}catch(Exception e){
 var estado=e is HttpRequestException h?(int)(h.StatusCode??System.Net.HttpStatusCode.ServiceUnavailable):503;
 HttpContext.RequestServices.GetRequiredService<ILogger<Detalle_AsientoModel>>().Log(
 estado>=500?LogLevel.Error:LogLevel.Warning,new EventId(1020,"AccionContableFallida"),
 "Acción contable no confirmada. Asiento {Asiento}; acción {Accion}; estado {Estado}; tipo {Tipo}; referencia {Referencia}.",
 Id,accion,estado,e.GetType().Name,HttpContext.TraceIdentifier);
 return Fallo(e);}}
}
