using Abstracciones.Modelos;
using Microsoft.AspNetCore.Mvc;
using Web.Servicios;
namespace Web.Pages.Compras;
public sealed class DetalleModel(ComprasApiService api):CompraPageModel(api)
{
    [BindProperty(SupportsGet=true)]public int Id{get;set;}
    [BindProperty(SupportsGet=true)]public string? Volver{get;set;}
    [BindProperty(Name="Factura")]public FacturarCompraFormulario Factura{get;set;}=new();
    public bool PuedeFacturar=>User.IsInRole("Administrador")||User.IsInRole("Contador")||User.IsInRole("Comprador");
    public CompraResponse Compra{get;set;}=new();
    public CompraCatalogosResponse Catalogos{get;set;}=new();
    public async Task<IActionResult> OnGetAsync(){try{Compra=await Api.Obtener(Id,Token);Catalogos=await Api.Catalogos(Token);return Page();}catch(Exception e){return Fallo(e);}}
    public async Task<IActionResult> OnPostFacturarAsync(){
        if(!PuedeFacturar)return Forbid();
        try{
            Compra=await Api.Obtener(Id,Token);Catalogos=await Api.Catalogos(Token);
            foreach(var key in ModelState.Keys.Where(k=>!k.StartsWith("Factura.",StringComparison.Ordinal)).ToList())ModelState.Remove(key);
            if(!ModelState.IsValid){Response.StatusCode=400;return Page();}
            // Server performs authoritative receipt/credit/period/duplicate checks even on a stale page.
            await Api.Facturar(new(){IdOrdenCompra=Id,FechaFactura=Factura.Fecha!.Value,NumeroFacturaProveedor=Factura.Numero},Token);
            TempData["ExitoCompra"]="Factura del proveedor registrada. Se generaron la obligación y el asiento en borrador.";
            return RedirectToPage(new{Id,Volver});
        }catch(Exception e){var resultado=Fallo(e);return resultado;}
    }
    public async Task<IActionResult> OnPostEstadoAsync(int idEstado,DateTime? versionEsperada)
    {
        try{await Api.Estado(Id,new(){IdEstado=idEstado,VersionEsperada=versionEsperada},Token);TempData["ExitoCompra"]="Estado de la compra actualizado";return RedirectToPage(new{Id,Volver});}
        catch(Exception e){var error=Fallo(e);if(error is not Microsoft.AspNetCore.Mvc.RazorPages.PageResult)return error;try{Compra=await Api.Obtener(Id,Token);Catalogos=await Api.Catalogos(Token);}catch(Exception carga){return Fallo(carga);}return Page();}
    }
}
public sealed class FacturarCompraFormulario {
 [System.ComponentModel.DataAnnotations.Required(ErrorMessage="Ingrese el número de factura del proveedor."),System.ComponentModel.DataAnnotations.StringLength(50,ErrorMessage="El número de factura admite hasta 50 caracteres.")]
 public string Numero{get;set;}="";
 [System.ComponentModel.DataAnnotations.Required(ErrorMessage="Indique la fecha de la factura del proveedor.")]
 public DateTime? Fecha{get;set;}=DateTime.Today;
}
