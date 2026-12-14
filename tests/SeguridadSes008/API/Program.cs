using ASEISA.Autorizacion;
using API.Controllers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ActionConstraints;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Net;
using System.Text.RegularExpressions;
int total=0;void Caso(bool ok,string nombre){if(!ok)throw new Exception(nombre);total++;}
var b=WebApplication.CreateBuilder(new WebApplicationOptions{EnvironmentName="Testing"});b.Configuration.Sources.Clear();b.Configuration.AddInMemoryCollection();b.WebHost.UseUrls("http://127.0.0.1:0");b.Logging.ClearProviders();
b.Services.AddAuthentication("Prueba").AddScheme<AuthenticationSchemeOptions,Identidad>("Prueba",_=>{});b.Services.AddAuthorization(o=>o.FallbackPolicy=new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
b.Services.AddControllers(o=>{o.Filters.Add(new FiltroPermisosApi());o.Filters.Add<Marcador>();}).AddApplicationPart(typeof(ActivoFijoController).Assembly);
await using var app=b.Build();app.UseRouting();app.UseAuthentication();app.UseAuthorization();app.MapControllers();await app.StartAsync();using var cliente=new HttpClient{BaseAddress=new Uri(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single())};
var acciones=app.Services.GetRequiredService<IActionDescriptorCollectionProvider>().ActionDescriptors.Items.OfType<ControllerActionDescriptor>().ToArray();
var inventario=new List<object>();
foreach(var a in acciones){
 var permiso=PermisosSistema.Api(a.ControllerName,a.ActionName);var publico=PermisosSistema.PublicoApi(a.ControllerName,a.ActionName,false);
 Caso(permiso!="denegado"||a.ControllerName is "Empresa" or "Bitacora","endpoint no clasificado: "+a.ControllerName+"/"+a.ActionName);
 var path="/"+Regex.Replace(a.AttributeRouteInfo!.Template!,@"\{[^}]+\}",m=>m.Value.Contains("guid")?"11111111-1111-1111-1111-111111111111":"1");
 var metodo=a.ActionConstraints?.OfType<HttpMethodActionConstraint>().SelectMany(c=>c.HttpMethods).FirstOrDefault()??"GET";
 inventario.Add(new{a.ControllerName,a.ActionName,Metodo=metodo,Ruta=a.AttributeRouteInfo.Template,Permiso=permiso});
 foreach(var rol in new[]{"","Administrador","Contador","Vendedor","Auxiliar","Comprador","Cliente","Superadministrador","Vendedor|Auxiliar","Vendedor|Comprador","Auxiliar|Contador","Administrador|Superadministrador"}){
  cliente.DefaultRequestHeaders.Remove("X-Roles");if(rol!="")cliente.DefaultRequestHeaders.Add("X-Roles",rol);
  var u=Identidad.Principal(rol);var permitido=publico||PermisosSistema.Tiene(u,permiso);if(u.IsInRole("Superadministrador")&&a.ControllerName is not("Plataforma" or "Superadministradores" or "Sesion"))permitido=false;
  var esperado=permitido?HttpStatusCode.OK:rol==""?HttpStatusCode.Unauthorized:HttpStatusCode.Forbidden;
  using var r=await cliente.SendAsync(new HttpRequestMessage(new HttpMethod(metodo),path));Caso(r.StatusCode==esperado,a.ControllerName+"/"+a.ActionName+" rol "+rol+" esperaba "+esperado+" recibió "+r.StatusCode);
 }
}
System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(),"ASEISA-SES008-Endpoints.json"),System.Text.Json.JsonSerializer.Serialize(inventario,new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));
foreach(var p in PermisosSistema.Matriz){var u=Identidad.Principal(string.Join('|',p.Value));Caso(PermisosSistema.Tiene(u,p.Key),"unión de roles: "+p.Key);Caso(!PermisosSistema.Tiene(Identidad.Principal("Cliente"),p.Key),"Cliente sin permiso empresarial: "+p.Key);}
Caso(!PermisosSistema.Tiene(Identidad.Principal("Superadministrador|Administrador"),"usuarios"),"prohibición de ámbito prevalece");
total+=await PruebasDatos.Ejecutar();
total+=await PruebasIntegracionMain.Ejecutar();
// Oráculo independiente de la matriz: decisiones oficiales y excepciones aprobadas.
foreach(var caso in new[]{("Vendedor|Comprador","compras.gestionar",true),("Vendedor|Comprador","ventas.gestionar",true),("Vendedor|Comprador","inventario.costos",true),("Vendedor|Comprador","reportes.exportar",false),("Auxiliar","compras.gestionar",false),("Comprador","compras.gestionar",true),("Cliente","compras.consultar",false),("Auxiliar","inventario.costos",false),("Vendedor","inventario.costos",false),("Auxiliar","reportes.existencias",true),("Auxiliar","reportes.exportar",false),("Vendedor|Contador","reportes.exportar",true),("Administrador","facturas.gestionar",false),("Administrador","bancos.cobrar",true),("Administrador|Superadministrador","compras.consultar",false)})Caso(PermisosSistema.Tiene(Identidad.Principal(caso.Item1),caso.Item2)==caso.Item3,"decisión oficial "+caso);
Console.WriteLine("ENDPOINTS="+acciones.Length);Console.WriteLine("TOTAL="+total);await app.StopAsync();
public sealed class Marcador:IAsyncResourceFilter{public Task OnResourceExecutionAsync(ResourceExecutingContext c,ResourceExecutionDelegate next){c.Result=new OkObjectResult(new{autorizado=true});return Task.CompletedTask;}}
public sealed class Identidad(IOptionsMonitor<AuthenticationSchemeOptions> o,ILoggerFactory l,UrlEncoder e):AuthenticationHandler<AuthenticationSchemeOptions>(o,l,e){
 public static ClaimsPrincipal Principal(string roles)=>new(new ClaimsIdentity(roles.Split('|',StringSplitOptions.RemoveEmptyEntries).Select(r=>new Claim(ClaimTypes.Role,r)).Concat(new[]{new Claim(ClaimTypes.NameIdentifier,"17"),new Claim("Empresa","23")}),roles==""?null:"Prueba"));
 protected override Task<AuthenticateResult> HandleAuthenticateAsync()=>Task.FromResult(Request.Headers.TryGetValue("X-Roles",out var r)?AuthenticateResult.Success(new AuthenticationTicket(Principal(r.ToString()),Scheme.Name)):AuthenticateResult.NoResult());
}
