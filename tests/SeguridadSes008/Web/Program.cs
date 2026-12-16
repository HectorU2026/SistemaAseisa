using ASEISA.Autorizacion;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Net;
using System.Text.RegularExpressions;
int total=0;void Caso(bool ok,string nombre){if(!ok)throw new Exception(nombre);total++;}
var b=WebApplication.CreateBuilder(new WebApplicationOptions{EnvironmentName="Testing"});b.Configuration.Sources.Clear();b.Configuration.AddInMemoryCollection();b.WebHost.UseUrls("http://127.0.0.1:0");b.Logging.ClearProviders();
b.Services.AddScoped<Web.Errores.RenderizadorErrores>();b.Services.AddHttpContextAccessor();b.Services.AddSingleton<IAuthorizationHandler,Web.Seguridad.ManejadorPermisoPagina>();
b.Services.AddAuthentication("Prueba").AddScheme<AuthenticationSchemeOptions,Identidad>("Prueba",_=>{});
b.Services.AddAuthorization(o=>o.AddPolicy("SES008",p=>p.RequireAuthenticatedUser().AddRequirements(new Web.Seguridad.RequisitoPermisoPagina())));
// Sólo la fixture detiene la solicitud antes del PageModel/servicios y omite CSRF para probar los permisos HTTP.
b.Services.AddRazorPages(o=>{o.Conventions.AuthorizeFolder("/","SES008");o.Conventions.AllowAnonymousToPage("/Error");}).AddApplicationPart(typeof(Web.Pages.Reportes.AnalisisVentasModel).Assembly).AddMvcOptions(o=>{o.Filters.Add(new IgnoreAntiforgeryTokenAttribute{Order=int.MaxValue});o.Filters.Add<Marcador>();});
await using var app=b.Build();app.UseRouting();app.UseAuthentication();app.UseAuthorization();app.MapRazorPages();app.MapGet("/error-consulta/{codigo:int}",async(HttpContext c,int codigo,Web.Errores.RenderizadorErrores r)=>await r.Escribir(c,codigo,retorno:"/Compras/Listado")).AllowAnonymous();await app.StartAsync();using var cliente=new HttpClient{BaseAddress=new Uri(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single())};
var paginas=app.Services.GetRequiredService<IActionDescriptorCollectionProvider>().ActionDescriptors.Items.OfType<PageActionDescriptor>().ToArray();
foreach(var p in paginas){
 if(p.ViewEnginePath.StartsWith("/Seguridad/")||p.ViewEnginePath=="/Error")continue;
 var ruta="/"+Regex.Replace(p.AttributeRouteInfo!.Template!,@"{[^}]+}","1");
 foreach(var verbo in new[]{"GET","POST"})foreach(var rol in new[]{"","Administrador","Contador","Vendedor","Auxiliar","Comprador","Cliente","Superadministrador","Vendedor|Auxiliar","Vendedor|Comprador","Auxiliar|Contador","Administrador|Superadministrador"}){
  cliente.DefaultRequestHeaders.Remove("X-Roles");if(rol!="")cliente.DefaultRequestHeaders.Add("X-Roles",rol);
  var permiso=PermisosSistema.Pagina(p.ViewEnginePath,verbo,"","1");var esperado=PermisosSistema.Tiene(Identidad.Principal(rol),permiso)?HttpStatusCode.OK:rol==""?HttpStatusCode.Unauthorized:HttpStatusCode.Forbidden;
  using var r=await cliente.SendAsync(new HttpRequestMessage(new HttpMethod(verbo),ruta));
  // Una página sin handler POST puede devolver 400/405 sólo después de superar la autorización.
  Caso(r.StatusCode==esperado,p.ViewEnginePath+" "+verbo+" "+rol+": "+r.StatusCode+" esperado "+esperado);
 }
}
foreach(var pagina in new[]{"/Reportes/Existencias","/Reportes/AnalisisVentas","/Reportes/VentasVendedor","/Reportes/VentasCliente","/Reportes/AnalisisCompras"})foreach(var rol in new[]{"Auxiliar","Comprador","Vendedor","Cliente","Superadministrador","Administrador","Contador","Vendedor|Contador"}){
 cliente.DefaultRequestHeaders.Remove("X-Roles");cliente.DefaultRequestHeaders.Add("X-Roles",rol);
 foreach(var formato in new[]{"Excel","Pdf"}){using var r=await cliente.GetAsync(pagina+"?handler=Exportar&formato="+formato);Caso(r.StatusCode==(rol is "Administrador" or "Contador" or "Vendedor|Contador"?HttpStatusCode.OK:HttpStatusCode.Forbidden),"exportación directa "+pagina+rol+formato);}
}
foreach(var caso in new[]{("/Compras/Detalle/1?handler=Estado","Auxiliar",403),("/Compras/Detalle/1?handler=Anular","Comprador",403),("/Compras/Detalle/1?handler=Anular","Contador",200),("/Contabilidad/Catalogos/impuestos?handler=Actividad","Auxiliar",403),("/Contabilidad/Detalle_Asiento/1?handler=Correccion","Auxiliar",403),("/Ventas/Ventas?handler=Aceptar","Contador",403),("/Ventas/Ventas?handler=Facturar","Contador",200)}){
 cliente.DefaultRequestHeaders.Remove("X-Roles");cliente.DefaultRequestHeaders.Add("X-Roles",caso.Item2);using var r=await cliente.PostAsync(caso.Item1,null);Caso((int)r.StatusCode==caso.Item3,"handler manipulado "+caso);
}
foreach(var pagina in new[]{"BalanceGeneral","BalanceComprobacion","EstadoResultados","ReporteLibroMayor","ReporteFlujoEfectivo","ReporteCuentasPorCobrar","ReporteCuentasPorPagar","ReporteAdHoc","TablasDinamicas"})foreach(var rol in new[]{"Auxiliar","Vendedor","Comprador","Vendedor|Comprador","Cliente","Administrador","Contador","Vendedor|Contador","Administrador|Superadministrador"}){
 cliente.DefaultRequestHeaders.Remove("X-Roles");cliente.DefaultRequestHeaders.Add("X-Roles",rol);foreach(var handler in new[]{"ExportarExcel","ExportarPdf"}){using var r=await cliente.PostAsync("/Reportes/"+pagina+"?handler="+handler,null);Caso(r.StatusCode==(rol is "Administrador" or "Contador" or "Vendedor|Contador"?HttpStatusCode.OK:HttpStatusCode.Forbidden),"exportación incorporada de main "+pagina+handler+rol);}
}
cliente.DefaultRequestHeaders.Remove("X-Roles");
foreach(var codigo in new[]{400,401,403,404,405,409,429,500,503,504}){
 using var r=await cliente.GetAsync("/Error/"+codigo);var html=System.Net.WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync());
 Caso((int)r.StatusCode==codigo&&html.Contains("logo-aseisa.png")&&html.Contains("Referencia:")&&html.Contains("error-titulo"),"pantalla institucional "+codigo);
 Caso(!html.Contains("StackTrace")&&!html.Contains("SqlException")&&!html.Contains("C:\\Users"),"sin datos técnicos "+codigo);
}
foreach(var codigo in new[]{409,500,503,504}){using var r=await cliente.GetAsync("/error-consulta/"+codigo);var html=System.Net.WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync());Caso((int)r.StatusCode==codigo&&html.Contains("Consultar nuevamente")&&html.Contains("href=\"/Compras/Listado\""),"recuperación GET segura "+codigo);}
Console.WriteLine("PAGINAS="+paginas.Length);Console.WriteLine("TOTAL="+total);await app.StopAsync();
public sealed class Marcador:IAsyncResourceFilter{public async Task OnResourceExecutionAsync(ResourceExecutingContext c,ResourceExecutionDelegate next){if(c.ActionDescriptor is PageActionDescriptor p&&p.ViewEnginePath=="/Error"){await next();return;}c.Result=new OkObjectResult(new{autorizado=true});}}
public sealed class Identidad(IOptionsMonitor<AuthenticationSchemeOptions> o,ILoggerFactory l,UrlEncoder e):AuthenticationHandler<AuthenticationSchemeOptions>(o,l,e){
 public static ClaimsPrincipal Principal(string roles)=>new(new ClaimsIdentity(roles.Split('|',StringSplitOptions.RemoveEmptyEntries).Select(r=>new Claim(ClaimTypes.Role,r)).Concat(new[]{new Claim(ClaimTypes.NameIdentifier,"17"),new Claim("Empresa","23")}),roles==""?null:"Prueba"));
 protected override Task<AuthenticateResult> HandleAuthenticateAsync()=>Task.FromResult(Request.Headers.TryGetValue("X-Roles",out var r)?AuthenticateResult.Success(new AuthenticationTicket(Principal(r.ToString()),Scheme.Name)):AuthenticateResult.NoResult());
}
