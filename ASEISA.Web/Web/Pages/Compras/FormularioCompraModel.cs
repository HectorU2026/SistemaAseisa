using Abstracciones.Modelos;
using Microsoft.AspNetCore.Mvc;
using Web.Servicios;
using Web.Modelos;
namespace Web.Pages.Compras;
public abstract class FormularioCompraModel(ComprasApiService api):CompraPageModel(api)
{
    [BindProperty]public CompraRequest Formulario{get;set;}=new();
    [BindProperty(SupportsGet=true)]public string? Volver{get;set;}
    public CompraCatalogosResponse Catalogos{get;set;}=new();
    public CompraResponse? Original{get;set;}
    public abstract bool Editando{get;}
    public string Scope{get;set;}="";
    public async Task Preparar(int? id)
    {
        Catalogos=await Api.Catalogos(Token);Scope=await BorradorCompras.Scope(HttpContext);
        if(id.HasValue)Original=await Api.Obtener(id.Value,Token);
    }
    public async Task<IActionResult> Cargar(int? id)
    {
        try{
            await Preparar(id);
            if(Original!=null){if(!ComprasVista.Editable(Original))return StatusCode(409);Formulario=new(){IdProveedor=Original.IdProveedor,IdTerminoPago=Original.IdTerminoPago,IdEstado=Original.IdEstado,FechaRequerida=Original.FechaRequerida,PorcentajeDescuento=Original.PorcentajeDescuento??0,VersionEsperada=ComprasVista.Version(Original),Productos=Original.Productos.Select(p=>new CompraProductoRequest{IdProducto=p.IdProducto,Cantidad=p.Cantidad,PrecioUnitario=p.PrecioUnitario}).ToList()};}
            return Page();
        }catch(Exception e){return Fallo(e);}
    }
    public async Task<IActionResult> Guardar(int? id)
    {
        try{
            await Preparar(id);
            if(Original!=null&&!ComprasVista.Editable(Original)){Response.StatusCode=409;ModelState.AddModelError("","La compra no admite edición. Vuelva a consultarla.");return Page();}
            if(Formulario.Productos.Count==0)ModelState.AddModelError("Formulario.Productos","Ingrese al menos un producto.");
            try{ComprasVista.Calcular(Formulario,Catalogos,Original?.Productos);}catch(Exception e)when(e is System.ComponentModel.DataAnnotations.ValidationException or OverflowException){ModelState.AddModelError("Formulario.Productos",e is OverflowException?"Los importes exceden el límite permitido.":e.Message);}
            if(!ModelState.IsValid){Response.StatusCode=400;return Page();}
            await Api.Guardar(id,Formulario,Token);
            TempData["ExitoCompra"]=id.HasValue?"Compra modificada exitosamente":"Compra registrada exitosamente";
            TempData["LimpiarBorradorCompra"]=!id.HasValue;
            return LocalRedirect(Retorno(Volver));
        }catch(Exception e){return Fallo(e);}
    }
}