using Abstracciones.Modelos;
using Microsoft.AspNetCore.Mvc;
using Web.Servicios;
namespace Web.Pages.Compras;
public sealed class ListadoModel(ComprasApiService api):CompraPageModel(api)
{
    [BindProperty(SupportsGet=true)]public CompraFiltro Filtro{get;set;}=new();
    public CompraPaginaResponse Datos{get;set;}=new();
    public CompraCatalogosResponse Catalogos{get;set;}=new();
    public string UrlActual=>"/Compras/Listado?Filtro.Busqueda="+Uri.EscapeDataString(Filtro.Busqueda??"")+"&Filtro.Pagina="+Filtro.Pagina+(Filtro.IdEstado.HasValue?"&Filtro.IdEstado="+Filtro.IdEstado:"");
    public async Task<IActionResult> OnGetAsync(){if(!ModelState.IsValid){Response.StatusCode=400;return Page();}try{Catalogos=await Api.Catalogos(Token);Datos=await Api.Listar(Filtro,Token);return Page();}catch(Exception e){return Fallo(e);}}
    public async Task<IActionResult> OnPostAnularAsync(int id,string? retorno)
    {
        if(!PuedeAnular)return Forbid();
        try{await Api.Anular(id,Token);TempData["ExitoCompra"]="Compra anulada exitosamente";return LocalRedirect(Retorno(retorno));}
        catch(Exception e){var error=Fallo(e);if(error is not Microsoft.AspNetCore.Mvc.RazorPages.PageResult)return error;try{Catalogos=await Api.Catalogos(Token);Datos=await Api.Listar(Filtro,Token);}catch(Exception carga){return Fallo(carga);}return Page();}
    }
}