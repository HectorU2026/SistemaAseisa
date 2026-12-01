using Abstracciones.Modelos;
using Microsoft.AspNetCore.Mvc;
using Web.Servicios;
namespace Web.Pages.Compras;
public sealed class DetalleModel(ComprasApiService api):CompraPageModel(api)
{
    [BindProperty(SupportsGet=true)]public int Id{get;set;}
    [BindProperty(SupportsGet=true)]public string? Volver{get;set;}
    public CompraResponse Compra{get;set;}=new();
    public CompraCatalogosResponse Catalogos{get;set;}=new();
    public async Task<IActionResult> OnGetAsync(){try{Compra=await Api.Obtener(Id,Token);Catalogos=await Api.Catalogos(Token);return Page();}catch(Exception e){return Fallo(e);}}
    public async Task<IActionResult> OnPostEstadoAsync(int idEstado,DateTime? versionEsperada)
    {
        try{await Api.Estado(Id,new(){IdEstado=idEstado,VersionEsperada=versionEsperada},Token);TempData["ExitoCompra"]="Estado de la compra actualizado";return RedirectToPage(new{Id,Volver});}
        catch(Exception e){var error=Fallo(e);if(error is not Microsoft.AspNetCore.Mvc.RazorPages.PageResult)return error;try{Compra=await Api.Obtener(Id,Token);Catalogos=await Api.Catalogos(Token);}catch(Exception carga){return Fallo(carga);}return Page();}
    }
}