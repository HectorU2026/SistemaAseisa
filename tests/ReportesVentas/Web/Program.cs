using Abstracciones.Modelos;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Web.Pages.Reportes;
using Web.Servicios;
var visual=args.Contains("--visual");
var total=0;
void Check(bool c,string n){if(!c)throw new Exception(n);total++;Console.WriteLine("OK "+n);}
var transporte=new ApiSimulada();
var raiz=new DirectoryInfo(AppContext.BaseDirectory);
while(raiz!=null&&!File.Exists(Path.Combine(raiz.FullName,"ASEISA.Web/Web/wwwroot/css/Reportes.css")))raiz=raiz.Parent;
if(raiz==null)throw new InvalidOperationException("No se encontró la raíz de las pruebas.");
var builder=WebApplication.CreateBuilder(new WebApplicationOptions{EnvironmentName="Testing",WebRootPath=Path.Combine(raiz.FullName,"ASEISA.Web/Web/wwwroot")});
builder.Configuration.Sources.Clear();builder.Configuration.AddInMemoryCollection(new Dictionary<string,string?>{["ApiEndPoints:UrlBase"]="http://api-ficticia.invalid/api"});
builder.WebHost.UseUrls("http://127.0.0.1:0");builder.Logging.ClearProviders();
builder.Services.AddScoped(_=>new ReportesApiService(new HttpClient(transporte),builder.Configuration));
builder.Services.AddAuthentication("Prueba").AddScheme<AuthenticationSchemeOptions,Autenticacion>("Prueba",_=>{}).AddCookie();
builder.Services.AddAuthorization();builder.Services.AddRazorPages().AddApplicationPart(typeof(AnalisisVentasModel).Assembly);
await using var app=builder.Build();
app.Use(async(ctx,next)=>{try{await next();}catch(HttpRequestException e){ctx.Response.StatusCode=(int)(e.StatusCode??HttpStatusCode.ServiceUnavailable);}});
if(visual)app.Use(async(ctx,next)=>{ctx.Request.Headers["X-Rol"]="Administrador";await next();});
app.UseStaticFiles(new StaticFileOptions{FileProvider=new Microsoft.Extensions.FileProviders.PhysicalFileProvider(Path.Combine(raiz.FullName,"ASEISA.Web/Web/wwwroot"))});app.UseRouting();app.UseAuthentication();app.UseAuthorization();app.MapRazorPages();await app.StartAsync();
if(visual){Console.WriteLine("VISTA FICTICIA: "+app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single()+"/Reportes/AnalisisVentas");await app.WaitForShutdownAsync();return;}
using var cliente=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){BaseAddress=new Uri(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single())};
const string ruta="/Reportes/AnalisisVentas";
Check((await cliente.GetAsync(ruta)).StatusCode==HttpStatusCode.Unauthorized,"URL directa sin sesión: 401");
foreach(var rol in new[]{"Vendedor","Auxiliar","Cliente","Superadministrador"}){cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol",rol);Check((await cliente.GetAsync(ruta)).StatusCode==HttpStatusCode.Forbidden,rol+" no accede a Razor");}
cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Administrador");
const string filtros="?Desde=2026-01-03&Hasta=2026-03-15&Estados=C%3A8&Estados=F%3A10&Busqueda=Ana%20%26%20Luis&Orden=cliente&Descendente=false&Pagina=2&TamanoPagina=20";
using(var respuesta=await cliente.GetAsync(ruta+filtros)){
 var html=await respuesta.Content.ReadAsStringAsync();Check(respuesta.IsSuccessStatusCode,"Razor real devuelve 200");
 Check(transporte.Ultima?.Query.Contains("Desde=2026-01-03")==true&&transporte.Ultima.Query.Contains("Hasta=2026-03-15"),"binding real conserva fechas sin prefijo");
 Check(transporte.Ultima!.Query.Contains("Estados=C%3A8")&&transporte.Ultima.Query.Contains("Estados=F%3A10"),"binding real conserva estados múltiples");
 Check(transporte.Ultima.Query.Contains("Busqueda=Ana%20%26%20Luis")&&transporte.Ultima.Query.Contains("Pagina=2"),"búsqueda y paginación se transmiten correctamente");
 Check(html.Contains("Monto total vendido")&&html.Contains("CRC")&&html.Contains("USD"),"resúmenes por moneda renderizados");
 Check(html.Contains("handler=Exportar")&&html.Contains("formato=Pdf")&&html.Contains("Estados=C%3A8"),"exportaciones conservan filtros en URL");
 Check(html.Contains("Página 2 de 3")&&html.Contains("Pagina=3"),"navegación entre páginas conserva filtros");
 Check(html.Contains("""value="C:8" checked"""),"estado seleccionado se mantiene marcado");
 var visible=WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Replace(html,"<[^>]*>",""));
 Check(visible.Contains("Cotizaciones y órdenes")&&visible.Contains("Facturas")&&!visible.Contains("Factura: Emitida"),"estados agrupados sin prefijo repetido");
 Check(!visible.Contains("C:6")&&!visible.Contains("C:2")&&visible.Contains("Origen: —"),"Razor no expone claves internas como origen");
 Check(visible.Contains("₡")&&visible.Contains("$"),"Razor presenta símbolos CRC y USD");
}
int antes=transporte.Consultas;
using(var respuesta=await cliente.GetAsync(ruta+"?Desde=2026-03-02&Hasta=2026-01-01&Estados=C%3A8&Estados=F%3A10&Busqueda=Conservar")){
 var html=await respuesta.Content.ReadAsStringAsync();
 Check(System.Text.RegularExpressions.Regex.Matches(html,"fecha inicial no puede superar").Count==1,"rango inválido muestra exactamente un mensaje");
 Check(html.Contains("2026-03-02")&&html.Contains("2026-01-01"),"fechas inválidas se conservan en formulario");
 Check(transporte.Consultas==antes,"fecha inválida no consulta operaciones");
 Check(html.Contains("Conservar")&&html.Contains("""value="F:10" checked"""),"validación conserva búsqueda y selección múltiple");
}
transporte.Vacio=true;
Check((await cliente.GetStringAsync(ruta)).Contains("No existen operaciones para los filtros seleccionados"),"escenario sin resultados informa al usuario");
transporte.Vacio=false;
foreach(var formato in new[]{"Excel","Pdf"}){
 using var respuesta=await cliente.GetAsync(ruta+filtros+"&handler=Exportar&formato="+formato);
 Check(respuesta.IsSuccessStatusCode&&respuesta.Content.Headers.ContentDisposition?.FileNameStar?.Contains("EmpresaPrueba")==true,"descarga "+formato+" desde Razor");
 Check(transporte.Ultima!.Query.Contains("Estados=F%3A10"),"exportación "+formato+" mantiene estados");
}
transporte.Error=HttpStatusCode.Forbidden;Check((await cliente.GetAsync(ruta)).StatusCode==HttpStatusCode.Forbidden,"API revoca permiso: Web no presenta datos");
transporte.Error=HttpStatusCode.ServiceUnavailable;Check((await cliente.GetAsync(ruta)).StatusCode==HttpStatusCode.ServiceUnavailable,"API indisponible no se presenta como reporte vacío");
await app.StopAsync();Console.WriteLine("TOTAL="+total);

public sealed class ApiSimulada:HttpMessageHandler
{
 public Uri? Ultima;public int Consultas;public bool Vacio;public HttpStatusCode? Error;
 protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct){
  if(request.Headers.Authorization?.Parameter!="token-ficticio")throw new Exception("token no enviado");
  if(Error.HasValue)return Task.FromResult(new HttpResponseMessage(Error.Value));
  var estados=new List<EstadoReporteVentas>{new(){Clave="C:8",Catalogo="Cotización",Nombre="Orden de Venta"},new(){Clave="F:10",Catalogo="Factura",Nombre="Emitida"},new(){Clave="C:11",Catalogo="Cotización",Nombre="Cotización"},new(){Clave="C:12",Catalogo="Cotización",Nombre="Cotización Enviada"},new(){Clave="C:13",Catalogo="Cotización",Nombre="Facturado"},new(){Clave="C:14",Catalogo="Cotización",Nombre="Cancelada"},new(){Clave="C:15",Catalogo="Cotización",Nombre="Rechazada"},new(){Clave="F:16",Catalogo="Factura",Nombre="Pagada"}};
  if(request.RequestUri!.AbsolutePath.EndsWith("Catalogos"))return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(estados)});
  Ultima=request.RequestUri;
  if(request.RequestUri.AbsolutePath.EndsWith("Excel")||request.RequestUri.AbsolutePath.EndsWith("Pdf")){
   var response=new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent([1,2,3])};
   response.Content.Headers.ContentDisposition=new("attachment"){FileNameStar="AnalisisVentas_EmpresaPrueba_20260101.pdf"};return Task.FromResult(response);
  }
  Consultas++;
  var datos=new AnalisisVentasResponse{Empresa="Empresa Prueba",Estados=estados};
  if(!Vacio){datos.TotalRegistros=45;datos.TotalOrdenes=45;datos.Resumen=[new(){Moneda="CRC",Ordenes=44,Facturas=1,TotalVendido=33900,ImpuestoVendido=3900},new(){Moneda="USD",Ordenes=1,Facturas=1,TotalVendido=100,ImpuestoVendido=0}];datos.Operaciones=[new(){Numero="FAC-000001",Operacion="C:6",Cliente="Cliente de ejemplo",Fecha=new(2026,12,5),TipoCambio=1,Subtotal=30000,Impuesto=3900,Moneda="CRC",Etapa="Facturada",Estado="Emitida",Total=33900,EsFacturada=true}];}
  return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(datos)});
 }
}
public sealed class Autenticacion(IOptionsMonitor<AuthenticationSchemeOptions> opciones,ILoggerFactory logger,UrlEncoder encoder):AuthenticationHandler<AuthenticationSchemeOptions>(opciones,logger,encoder)
{
 protected override Task<AuthenticateResult> HandleAuthenticateAsync(){
  if(!Request.Headers.TryGetValue("X-Rol",out var rol))return Task.FromResult(AuthenticateResult.NoResult());
  var identidad=new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,"17"),new Claim(ClaimTypes.Role,rol.ToString()),new Claim("Token","token-ficticio")},Scheme.Name);
  return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identidad),Scheme.Name)));
 }
}
