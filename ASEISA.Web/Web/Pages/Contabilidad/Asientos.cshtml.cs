using Abstracciones.Modelos;
using Microsoft.AspNetCore.Mvc;
using Web.Servicios;
namespace Web.Pages.Contabilidad;
public sealed class AsientosModel(ContabilidadApiService api):ContabilidadPageModel(api){
 [BindProperty(SupportsGet=true)]public FiltroAsientos Filtro{get;set;}=new();
 public PaginaAsientos Datos{get;set;}=new();public CatalogosContabilidad Catalogos{get;set;}=new();
 public async Task<IActionResult> OnGetAsync(){try{Catalogos=await Api.Catalogos(Token);Datos=await Api.Asientos(Filtro,Token);return Page();}catch(Exception e){return Fallo(e);}}
}