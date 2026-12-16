using Microsoft.AspNetCore.Routing;
using ASEISA.Errores;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Mvc.ModelBinding;
namespace Web.Errores;
public sealed class RenderizadorErrores
{
    private readonly ICompositeViewEngine vistas;private readonly ITempDataDictionaryFactory temp;private readonly IModelMetadataProvider metadata;
    public RenderizadorErrores(ICompositeViewEngine vistas,ITempDataDictionaryFactory temp,IModelMetadataProvider metadata){this.vistas=vistas;this.temp=temp;this.metadata=metadata;}
    public async Task Escribir(HttpContext context,int estado,bool sesion=false,string? retorno=null)
    {
        if(context.Response.HasStarted)return;
        if(estado==401&&!sesion){await NavegacionAutenticacion.PrepararRespuesta401(context,retorno);if(!RutasError.EsJson(context.Request))return;}
        var error=sesion?MensajesErrores.Codigo("SESION_NO_VERIFICADA",503):MensajesErrores.Estado(estado);
        if(!sesion && !HttpMethods.IsGet(context.Request.Method) && error.Estado>=500)error=error with{Mensaje=MensajesErrores.ParaEscritura(error.Estado)};
        context.Response.StatusCode=error.Estado;context.Response.Headers.CacheControl="no-store";
        context.Response.Headers["Referrer-Policy"]="no-referrer";context.Response.Headers["X-Correlation-ID"]=context.TraceIdentifier;
        if(RutasError.EsJson(context.Request)){
            await context.Response.WriteAsJsonAsync(new{type="about:blank",title=error.Titulo,status=error.Estado,detail=error.Mensaje,codigo=error.Codigo,mensaje=error.Mensaje,traceId=context.TraceIdentifier},context.RequestAborted);return;
        }
        context.Response.ContentType="text/html; charset=utf-8";
        var vista=vistas.GetView(null,"/Pages/Shared/_PantallaError.cshtml",false);
        if(!vista.Success)throw new InvalidOperationException("Plantilla de error no disponible.");
        using var writer=new StringWriter();var action=new ActionContext(context,context.GetRouteData(),new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor());
        var datos=new ViewDataDictionary<ErrorPaginaVista>(metadata,new ModelStateDictionary()){Model=new(){Error=error,Sesion=sesion,Retorno=RutasError.Local(retorno),Referencia=context.TraceIdentifier,Consulta=HttpMethods.IsGet(context.Request.Method)}};
        await vista.View.RenderAsync(new ViewContext(action,vista.View,datos,temp.GetTempData(context),writer,new HtmlHelperOptions()));
        if(!HttpMethods.IsHead(context.Request.Method))await context.Response.WriteAsync(writer.ToString(),context.RequestAborted);
    }
}