using ASEISA.Autorizacion;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
namespace Web.TagHelpers;
[HtmlTargetElement(Attributes="permiso-requerido"),HtmlTargetElement("a"),HtmlTargetElement("form"),HtmlTargetElement("button",Attributes="asp-page-handler")]
public sealed class PermisoTagHelper:TagHelper{
 [ViewContext,HtmlAttributeNotBound]public ViewContext Vista{get;set;}=null!;
 public override int Order=>10000;
 public override void Process(TagHelperContext c,TagHelperOutput o){
  var permiso=c.AllAttributes["permiso-requerido"]?.Value?.ToString();o.Attributes.RemoveAll("permiso-requerido");if(permiso!=null&&!PermisosSistema.Tiene(Vista.HttpContext.User,permiso)){o.SuppressOutput();return;}
  if(permiso!=null&&o.TagName!="a"&&o.TagName!="form"&&c.AllAttributes["asp-page-handler"]==null)return;
  if(Vista.View.Path.EndsWith("/_PantallaError.cshtml",StringComparison.OrdinalIgnoreCase))return;
  var pagina=c.AllAttributes["asp-page"]?.Value?.ToString();
  var metodo=o.TagName=="a"?"GET":(c.AllAttributes["method"]?.Value?.ToString()??"POST");
  var h=c.AllAttributes["asp-page-handler"]?.Value?.ToString()??"";
  var apartado=c.AllAttributes["asp-route-apartado"]?.Value?.ToString();
  if(string.IsNullOrEmpty(pagina)){
   var url=o.Attributes[o.TagName=="a"?"href":"action"]?.Value?.ToString();
   if(!string.IsNullOrEmpty(url)&&url.Contains('?')){var query=Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(System.Net.WebUtility.HtmlDecode(url)[(url.IndexOf('?')+1)..]);if(query.TryGetValue("handler",out var valor))h=valor.ToString();}
   if(!string.IsNullOrEmpty(url)&&url.StartsWith('/')&&!url.StartsWith("//")){pagina=url.Split('?','#')[0];if(pagina=="/")pagina="/Index";}
   else if(o.TagName!="a")pagina=Vista.RouteData.Values["page"]?.ToString();
  }
  if(!string.IsNullOrEmpty(pagina)&&!pagina.StartsWith('/')){var actual=Vista.RouteData.Values["page"]?.ToString()??"/Index";pagina=actual[..(actual.LastIndexOf('/')+1)]+pagina;}
  if(string.IsNullOrEmpty(pagina))return;
  if((pagina=="/Index"||pagina=="/")&&metodo=="GET"&&string.IsNullOrEmpty(h))return;
  if(pagina.StartsWith("/Seguridad/")||pagina=="/Error")return;
  if(!PermisosSistema.PuedePagina(Vista.HttpContext.User,pagina,metodo,h,apartado))o.SuppressOutput();
 }
}
