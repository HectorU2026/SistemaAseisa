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
var raiz=new DirectoryInfo(Environment.GetEnvironmentVariable("ASEISA_PRUEBA_RAIZ")??AppContext.BaseDirectory);
while(raiz!=null&&!File.Exists(Path.Combine(raiz.FullName,"ASEISA.Web/Web/wwwroot/css/Reportes.css")))raiz=raiz.Parent;
if(raiz==null)throw new InvalidOperationException("No se encontró la raíz de las pruebas.");
var builder=WebApplication.CreateBuilder(new WebApplicationOptions{EnvironmentName=Environment.GetEnvironmentVariable("ASEISA_PRUEBA_ENTORNO")??"Testing",WebRootPath=Path.Combine(raiz.FullName,"ASEISA.Web/Web/wwwroot")});
builder.Configuration.Sources.Clear();builder.Configuration.AddInMemoryCollection(new Dictionary<string,string?>{["ApiEndPoints:UrlBase"]="http://api-ficticia.invalid/api"});
builder.WebHost.UseUrls("http://127.0.0.1:0");builder.Logging.ClearProviders();
builder.Services.AddScoped(_=>new BitacoraOperacionesApiService(new HttpClient(transporte),builder.Configuration));
builder.Services.AddScoped(_=>new PanelPrincipalApiService(new HttpClient(transporte),builder.Configuration));
builder.Services.AddScoped(_=>new ReportesApiService(new HttpClient(transporte),builder.Configuration));
builder.Services.AddScoped(_=>new CuentaContableApiService(new HttpClient(transporte),builder.Configuration));
builder.Services.AddScoped(_=>new ContabilidadApiService(new HttpClient(transporte),builder.Configuration));
builder.Services.AddAuthentication("Prueba").AddScheme<AuthenticationSchemeOptions,Autenticacion>("Prueba",_=>{}).AddCookie();
builder.Services.AddHttpContextAccessor();builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationHandler,Web.Seguridad.ManejadorPermisoPagina>();builder.Services.AddAuthorization(o=>o.AddPolicy("SES008",p=>p.RequireAuthenticatedUser().AddRequirements(new Web.Seguridad.RequisitoPermisoPagina())));builder.Services.AddRazorPages(o=>o.Conventions.AuthorizeFolder("/Reportes","SES008")).AddApplicationPart(typeof(AnalisisVentasModel).Assembly);
await using var app=builder.Build();
app.Use(async(ctx,next)=>{try{await next();}catch(HttpRequestException e){ctx.Response.StatusCode=(int)(e.StatusCode??HttpStatusCode.ServiceUnavailable);}});
if(visual)app.Use(async(ctx,next)=>{ctx.Request.Headers["X-Rol"]="Administrador";transporte.Visuales.SinRegistros=ctx.Request.Query["escenario"]=="vacio";await next();});
app.Use(async(ctx,next)=>{var anterior=System.Globalization.CultureInfo.CurrentCulture;var ui=System.Globalization.CultureInfo.CurrentUICulture;try{if(ctx.Request.Headers["X-Cultura"].ToString() is "es-CR" or "en-US"){System.Globalization.CultureInfo.CurrentCulture=System.Globalization.CultureInfo.GetCultureInfo(ctx.Request.Headers["X-Cultura"].ToString());System.Globalization.CultureInfo.CurrentUICulture=System.Globalization.CultureInfo.CurrentCulture;}await next();}finally{System.Globalization.CultureInfo.CurrentCulture=anterior;System.Globalization.CultureInfo.CurrentUICulture=ui;}});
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
// REP-002: página real, transporte simulado, sin SQL ni datos de aplicaciones.
const string vendedorRuta="/Reportes/VentasVendedor";
using(var respuesta=await cliente.GetAsync(vendedorRuta+"?Desde=2026-01-01&Hasta=2026-12-31&IdVendedor=6&IncluirInactivos=true&Busqueda=Persona&Orden=operaciones&Descendente=false&Pagina=2")){
 var html=await respuesta.Content.ReadAsStringAsync();Check(respuesta.IsSuccessStatusCode,"REP002 página real disponible");
 Check(transporte.Ultima!.Query.Contains("IdVendedor=6")&&transporte.Ultima.Query.Contains("IncluirInactivos=True")&&transporte.Ultima.Query.Contains("Orden=operaciones"),"REP002 conserva vendedor, inactivos y orden");
 Check(html.Contains("Vendedor ficticio")&&html.Contains("USD")&&html.Contains("CRC"),"REP002 muestra grupos y monedas");
 Check(html.Contains("Página 2 de 2")&&html.Contains("handler=Exportar")&&html.Contains("IdVendedor=6"),"REP002 paginación y exportaciones conservan filtros");
}
int consultasVendedor=transporte.ConsultasVendedor;
using(var respuesta=await cliente.GetAsync(vendedorRuta+"?Desde=2026-12-31&Hasta=2026-01-01&Busqueda=Conservar")){
 var html=await respuesta.Content.ReadAsStringAsync();Check(System.Text.RegularExpressions.Regex.Matches(html,"fecha inicial no puede superar").Count==1,"REP002 rango inválido muestra un mensaje");
 Check(html.Contains("Conservar")&&transporte.ConsultasVendedor==consultasVendedor,"REP002 validación conserva filtros sin consultar operaciones");
}
transporte.VacioVendedor=true;Check((await cliente.GetStringAsync(vendedorRuta)).Contains("No existen ventas asociadas a los filtros seleccionados"),"REP002 vendedor sin ventas muestra aviso");transporte.VacioVendedor=false;
foreach(var formato in new[]{"Excel","Pdf"}){using var respuesta=await cliente.GetAsync(vendedorRuta+"?IdVendedor=6&IncluirInactivos=true&handler=Exportar&formato="+formato);Check(respuesta.IsSuccessStatusCode&&transporte.Ultima!.Query.Contains("IdVendedor=6"),"REP002 exporta "+formato+" conservando filtros");}
cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Vendedor");Check((await cliente.GetAsync(vendedorRuta)).StatusCode==HttpStatusCode.Forbidden,"REP002 Vendedor no accede por URL directa");
cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Contador");Check((await cliente.GetAsync(vendedorRuta)).IsSuccessStatusCode,"REP002 Contador autorizado en Razor");
const string existenciasRuta="/Reportes/Existencias";
cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Auxiliar");
var existenciasHtml=await cliente.GetStringAsync(existenciasRuta+"?IdProducto=1&IdBodega=2&Tipo=bienes&Orden=nombre");var existenciasTexto=WebUtility.HtmlDecode(existenciasHtml);
Check(existenciasTexto.Contains("Reporte de existencias")&&existenciasTexto.Contains("Sin costo registrado")&&existenciasTexto.Contains("No aplica"),"REP005 Razor real distingue costo desconocido y no inventariables");
Check(!existenciasHtml.Contains("type=\"date\"")&&existenciasHtml.Contains("rep-documento"),"REP005 sin filtro histórico y códigos sin salto");
Check(existenciasHtml.Contains("rep-estado-exito")&&existenciasHtml.Contains("rep-estado-peligro")&&existenciasHtml.Contains("rep-estado-neutro"),"REP005 disponibilidad con verde/rojo/gris");
Check(transporte.Ultima!.Query.Contains("IdProducto=1")&&transporte.Ultima.Query.Contains("IdBodega=2")&&transporte.Ultima.Query.Contains("Tipo=bienes"),"REP005 filtros combinados llegan tipados");
Check(existenciasHtml.Contains("Pagina=2")&&existenciasHtml.Contains("Orden=nombre"),"REP005 paginación conserva filtros");
Check(!System.Text.RegularExpressions.Regex.IsMatch(existenciasHtml,"href=\"[^\"]*handler=Exportar"),"Auxiliar no recibe enlaces de exportación en Razor");
var llamadasExistencias=transporte.ConsultasExistencias;
await cliente.GetAsync(existenciasRuta+"?Tipo=no-valido");Check(transporte.ConsultasExistencias==llamadasExistencias,"REP005 tipo inválido no consulta");
transporte.ExistenciasVacias=true;var noExistencias=await cliente.GetStringAsync(existenciasRuta);Check(noExistencias.Contains("No existen productos")&&!noExistencias.Contains("bi-file-earmark-excel"),"REP005 resultados vacíos informativos");transporte.ExistenciasVacias=false;
foreach(var f in new[]{"Excel","Pdf"})Check((await cliente.GetAsync(existenciasRuta+"?handler=Exportar&formato="+f)).StatusCode==HttpStatusCode.Forbidden,"Auxiliar no exporta "+f);
cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Contador");
foreach(var f in new[]{"Excel","Pdf"})Check((await cliente.GetAsync(existenciasRuta+"?IdProducto=1&SinExistencias=true&handler=Exportar&formato="+f)).IsSuccessStatusCode&&transporte.Ultima!.Query.Contains("SinExistencias=True"),"REP005 exportación con filtros "+f);
foreach(var rol in new[]{"Administrador","Contador","Auxiliar"}){cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol",rol);Check((await cliente.GetAsync(existenciasRuta)).IsSuccessStatusCode,"REP005 rol autorizado "+rol);}
Check((await cliente.GetAsync("/Reportes/AnalisisVentas")).StatusCode==HttpStatusCode.Forbidden&&(await cliente.GetAsync("/Reportes/AnalisisCompras")).StatusCode==HttpStatusCode.Forbidden,"Auxiliar no obtiene acceso a REP001/REP004");
foreach(var rol in new[]{"Vendedor","Cliente","Superadministrador"}){cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol",rol);foreach(var sufijo in new[]{"","?handler=Exportar&formato=Excel","?handler=Exportar&formato=Pdf"})Check((await cliente.GetAsync(existenciasRuta+sufijo)).StatusCode==HttpStatusCode.Forbidden,"REP005 URL restringida "+rol+sufijo);}
cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Auxiliar");transporte.Error=HttpStatusCode.ServiceUnavailable;Check((await cliente.GetAsync(existenciasRuta)).StatusCode==HttpStatusCode.ServiceUnavailable,"REP005 indisponibilidad no se muestra como inventario cero");transporte.Error=null;
const string comprasRuta="/Reportes/AnalisisCompras";
cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Administrador");
var comprasHtml=await cliente.GetStringAsync(comprasRuta+"?IdProveedor=1&Estados=74&Estados=76&Orden=numero&Descendente=false");
Check(comprasHtml.Contains("Análisis de compras")&&comprasHtml.Contains("Proveedor A")&&comprasHtml.Contains("Sin documentar"),"REP004 Razor presenta compras y limitación monetaria histórica");
var comprasTexto=WebUtility.HtmlDecode(comprasHtml);
Check(!comprasTexto.Contains("Monto comprado (facturado) · SIN DOCUMENTAR")&&!comprasTexto.Contains("(moneda sin documentar)")&&comprasTexto.Contains("documentos sin moneda histórica"),"REP004 omite tarjeta vacía y textos repetitivos, conserva indicador");
Check(comprasHtml.Contains("class=\"rep-documento\"")&&comprasHtml.Contains("rep-estado-info"),"REP004 consecutivo sin salto y orden en azul");
Check(transporte.Ultima!.Query.Contains("IdProveedor=1")&&transporte.Ultima.Query.Contains("Estados=74")&&transporte.Ultima.Query.Contains("Estados=76"),"REP004 proveedor y estados múltiples llegan a la API");
Check(comprasHtml.Contains("Solicitud enviada")&&comprasHtml.Contains("Proveedor sin operaciones"),"REP004 catálogos independientes de resultados");
Check(comprasHtml.Contains("Pagina=2")&&comprasHtml.Contains("Orden=numero"),"REP004 paginación conserva filtros y orden");
var comprasAntes=transporte.ConsultasCompras;
var comprasInvalidas=await cliente.GetStringAsync(comprasRuta+"?Desde=2026-12-31&Hasta=2026-01-01");
Check(transporte.ConsultasCompras==comprasAntes&&System.Net.WebUtility.HtmlDecode(comprasInvalidas).Contains("rango de fechas válido"),"REP004 impide consulta con fechas inválidas");
transporte.ComprasVacias=true;var comprasVaciasHtml=await cliente.GetStringAsync(comprasRuta);Check(comprasVaciasHtml.Contains("No existen operaciones")&&!comprasVaciasHtml.Contains("bi-file-earmark-excel"),"REP004 informa período vacío sin exportación");transporte.ComprasVacias=false;
foreach(var formato in new[]{"Excel","Pdf"})Check((await cliente.GetAsync(comprasRuta+"?IdProveedor=1&Estados=74&Pagina=2&handler=Exportar&formato="+formato)).IsSuccessStatusCode&&transporte.Ultima!.Query.Contains("IdProveedor=1")&&transporte.Ultima.Query.Contains("Estados=74"),"REP004 exporta "+formato+" con filtros");
foreach(var rol in new[]{"Cliente","Vendedor","Auxiliar","Superadministrador"}){cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol",rol);foreach(var sufijo in new[]{"","?handler=Exportar&formato=Excel","?handler=Exportar&formato=Pdf"})Check((await cliente.GetAsync(comprasRuta+sufijo)).StatusCode==HttpStatusCode.Forbidden,"REP004 URL restringida: "+rol+sufijo);}
cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Contador");Check((await cliente.GetAsync(comprasRuta)).IsSuccessStatusCode,"REP004 Contador accede");
transporte.Error=HttpStatusCode.ServiceUnavailable;Check((await cliente.GetAsync(comprasRuta)).StatusCode==HttpStatusCode.ServiceUnavailable,"REP004 indisponibilidad no es reporte vacío");transporte.Error=null;
const string clienteRuta="/Reportes/VentasCliente";
cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Administrador");
var antesCliente=transporte.ConsultasCliente;var paginaCliente=await cliente.GetStringAsync(clienteRuta+"?IdCliente=7&Orden=monto&Descendente=true");
Check(paginaCliente.Contains("Ventas por cliente")&&paginaCliente.Contains("Cliente inactivo")&&paginaCliente.Contains("Inactivo"),"REP003 Razor real muestra historial y vigencia actual");
Check(paginaCliente.Contains("Resultados por cliente y moneda")&&paginaCliente.Contains("CRC")&&paginaCliente.Contains("USD"),"REP003 separación por moneda y encabezado");
Check(transporte.Ultima!.Query.Contains("IdCliente=7")&&transporte.Ultima.Query.Contains("IncluirInactivos=True"),"REP003 incluye inactivos de forma predeterminada");
Check(paginaCliente.Contains("Pagina=2")&&paginaCliente.Contains("IdCliente=7"),"REP003 paginación conserva filtros");
var llamadasCliente=transporte.ConsultasCliente;var invalidoCliente=await cliente.GetStringAsync(clienteRuta+"?Desde=2026-12-31&Hasta=2026-01-01");
Check(transporte.ConsultasCliente==llamadasCliente&&System.Net.WebUtility.HtmlDecode(invalidoCliente).Contains("rango de fechas válido"),"REP003 valida rango antes de consultar");
foreach(var formato in new[]{"Excel","Pdf"}){using var respuesta=await cliente.GetAsync(clienteRuta+"?IdCliente=7&Orden=monto&Pagina=2&handler=Exportar&formato="+formato);Check(respuesta.IsSuccessStatusCode&&transporte.Ultima!.Query.Contains("IdCliente=7")&&transporte.Ultima.Query.Contains("Orden=monto"),"REP003 exporta "+formato+" con filtros y orden");}
transporte.VacioCliente=true;var vacioCliente=await cliente.GetStringAsync(clienteRuta+"?IdCliente=3");Check(vacioCliente.Contains("No hay operaciones vinculadas")&&!vacioCliente.Contains("bi-file-earmark-excel"),"REP003 informa cliente sin compras y no ofrece exportar");transporte.VacioCliente=false;
foreach(var rol in new[]{"Cliente","Vendedor","Auxiliar","Superadministrador"}){cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol",rol);foreach(var sufijo in new[]{"","?handler=Exportar&formato=Excel","?handler=Exportar&formato=Pdf"})Check((await cliente.GetAsync(clienteRuta+sufijo)).StatusCode==HttpStatusCode.Forbidden,"REP003 URL directa restringida: "+rol+sufijo);}
cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Contador");Check((await cliente.GetAsync(clienteRuta)).IsSuccessStatusCode,"REP003 Contador accede");
transporte.Error=HttpStatusCode.ServiceUnavailable;Check((await cliente.GetAsync(clienteRuta)).StatusCode==HttpStatusCode.ServiceUnavailable,"REP003 indisponibilidad API no se presenta como vacío");transporte.Error=null;
cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Administrador");transporte.Error=null;
var centroHtml=await cliente.GetStringAsync("/Reportes");
var enlacesCentro=System.Text.RegularExpressions.Regex.Matches(centroHtml,"<a href=\"(/Reportes/[^\"]+)\" class=\"text-decoration-none\">").Select(m=>m.Groups[1].Value).ToArray();
Check(enlacesCentro.Length==14&&enlacesCentro.Distinct().Count()==14,"Centro real sin enlaces duplicados ni reportes habilitados de más");
var ventasCentro=System.Text.RegularExpressions.Regex.Match(centroHtml,"<section id=\"reportes-ventas\"[\\s\\S]*?</section>").Value;
var comprasCentro=System.Text.RegularExpressions.Regex.Match(centroHtml,"<section id=\"reportes-compras\"[\\s\\S]*?</section>").Value;
Check(ventasCentro.Contains("/Reportes/ReporteCuentasPorCobrar")&&!ventasCentro.Contains("/Reportes/ReporteCuentasPorPagar"),"Centro real ubica CxC en Ventas");
Check(comprasCentro.Contains("/Reportes/ReporteCuentasPorPagar")&&!comprasCentro.Contains("/Reportes/ReporteCuentasPorCobrar"),"Centro real ubica CxP en Compras");
Check(System.Text.RegularExpressions.Regex.Matches(centroHtml,"Próximamente").Count==3,"Centro conserva tres opciones pendientes y Tablas Dinámicas implementada");
foreach(var pagina in new[]{"AnalisisVentas","VentasVendedor","VentasCliente","AnalisisCompras","Existencias"}){
 var html=await cliente.GetStringAsync("/Reportes/"+pagina);
 var volver=System.Text.RegularExpressions.Regex.Matches(html,"<a[^>]*class=\"[^\"]*rep-volver-centro[^\"]*\"[^>]*>");
 Check(volver.Count==1&&System.Text.RegularExpressions.Regex.IsMatch(volver[0].Value,"href=\"/Reportes(?:/Index)?\""),pagina+" regreso real único hacia el Centro");
}
cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Auxiliar");var centroAuxiliar=await cliente.GetStringAsync("/Reportes");
Check(centroAuxiliar.Contains("/Reportes/Existencias")&&!centroAuxiliar.Contains("href=\"/Reportes/AnalisisVentas\"")&&!centroAuxiliar.Contains("href=\"/Reportes/AnalisisCompras\""),"Centro conserva permisos de REP001-005 para Auxiliar");
cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Contador");
transporte.Error=HttpStatusCode.Forbidden;Check((await cliente.GetAsync(ruta)).StatusCode==HttpStatusCode.Forbidden,"API revoca permiso: Web no presenta datos");
transporte.Error=HttpStatusCode.ServiceUnavailable;Check((await cliente.GetAsync(ruta)).StatusCode==HttpStatusCode.ServiceUnavailable,"API indisponible no se presenta como reporte vacío");
// Panel y centro: páginas reales, API simulada, ninguna conexión SQL.
transporte.Error=null;
cliente.DefaultRequestHeaders.Remove("X-Rol");
Check((await cliente.GetAsync("/")).StatusCode==HttpStatusCode.Found,"Panel anónimo conserva redirección a login");
foreach(var rol in new[]{"Administrador","Contador","Auxiliar","Comprador","Vendedor","Cliente"}){
 cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol",rol);var home=await cliente.GetStringAsync("/");var visible=WebUtility.HtmlDecode(home);
 Check(home.Contains("panel-principal.js")&&home.Contains("panelEstado"),"Panel tiene carga diferida: "+rol);
 Check(home.Contains("id=\"ventasMes\"")==(rol is "Administrador" or "Contador"),"Web oculta finanzas sin permiso: "+rol);
 Check(home.Contains("aria-label=\"Acceder a Usuarios\"")==(rol=="Administrador"),"Usuarios enlazado sólo para administrador: "+rol);
 Check(!visible.Contains("Pendiente de integración")&&!visible.Contains("Plataforma en desarrollo")&&!visible.Contains("Entorno de desarrollo"),"no muestra mensajes obsoletos ni entorno falso: "+rol);
 using var cfg=await cliente.GetAsync("/Configuracion");var html=WebUtility.HtmlDecode(await cfg.Content.ReadAsStringAsync());var configuracion=rol is "Administrador" or "Contador" or "Auxiliar";
 Check(cfg.StatusCode==(rol=="Administrador"?HttpStatusCode.OK:configuracion?HttpStatusCode.Redirect:HttpStatusCode.Forbidden),"protección URL de configuración: "+rol);
 if(configuracion){
  Check(!html.Contains("href=\"/Plataforma/Empresa"),"empresa sigue reservada a plataforma: "+rol);
  var contabHtml=await cliente.GetStringAsync("/Contabilidad/Index_Contabilidad");
  Check(contabHtml.Contains("/Contabilidad/Catalogos/impuestos")&&contabHtml.Contains("/Contabilidad/Catalogos/periodos"),"catálogos accesibles en su módulo: "+rol);
  Check(html.Contains("/TerminoPago/Listado_TerminoPago")== (rol=="Administrador"),"términos conserva permiso actual: "+rol);
  Check(contabHtml.Contains("/Contabilidad/Catalogos/configuracion")== (rol is "Administrador" or "Contador"),"parámetros conserva permiso actual: "+rol);
 }
}
cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Administrador");
using(var r=await cliente.GetAsync("/?handler=Datos")){var d=await r.Content.ReadFromJsonAsync<PanelPrincipalResponse>();Check(r.IsSuccessStatusCode&&d!.Empresa=="Empresa simulada","handler consulta servicio real y JSON tipado");Check(r.Headers.CacheControl?.NoStore==true,"datos del panel no se almacenan en caché");}
foreach(var estado in new[]{HttpStatusCode.Unauthorized,HttpStatusCode.Forbidden,HttpStatusCode.ServiceUnavailable}){transporte.Error=estado;Check((await cliente.GetAsync("/?handler=Datos")).StatusCode==estado,"panel propaga "+estado+" sin HTML ni redirección");}transporte.Error=null;
cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Superadministrador");Check((await cliente.GetAsync("/")).Headers.Location?.OriginalString=="/Plataforma","superadministrador conserva panel de plataforma");Check((await cliente.GetAsync("/?handler=Datos")).StatusCode==HttpStatusCode.Forbidden,"superadministrador no usa datos empresariales");
// Segunda fase: navegación, bitácora y visibilidad de gráficos en páginas reales.
foreach(var rol in new[]{"Administrador","Contador","Auxiliar","Comprador","Vendedor","Cliente"}){
 cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol",rol);using var r=await cliente.GetAsync("/Sistema/Bitacora?Desde=2026-12-01&Hasta=2026-12-07&IdUsuario=17&Modulo=Contabilidad&Operacion=Registro&Busqueda=COM&Orden=referencia&Descendente=false");var texto=WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync());var autorizado=rol is "Administrador" or "Contador";
 Check(r.StatusCode==(autorizado?HttpStatusCode.OK:HttpStatusCode.Forbidden),"Bitácora Web protege URL: "+rol);
 if(autorizado){Check(texto.Contains("COM-14")&&texto.Contains("Usuario sintético")&&texto.Contains("Pagina=2"),"bitácora real con referencia, usuario y paginación: "+rol);Check(transporte.Ultima!.Query.Contains("IdUsuario=17")&&transporte.Ultima.Query.Contains("Orden=referencia"),"contrato completo de filtros: "+rol);Check(!texto.Contains("Eliminar")&&!texto.Contains("Guardar"),"bitácora sólo lectura: "+rol);}
 var home=await cliente.GetStringAsync("/");Check(home.Contains("Ver más")==autorizado,"Ver más sólo con acceso a bitácora: "+rol);Check(home.Contains("id=\"inventarioPanel\"")==(rol is "Administrador" or "Contador" or "Auxiliar"),"dona de inventario según permisos REP005: "+rol);Check(!home.Contains("dashboard-environment"),"sin chip de entorno en contenido: "+rol);
}
cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Administrador");
var invalida=WebUtility.HtmlDecode(await cliente.GetStringAsync("/Sistema/Bitacora?Desde=2026-12-10&Hasta=2026-12-01&Busqueda=Conservar"));Check(invalida.Contains("fecha inicial no puede superar")&&invalida.Contains("Conservar")&&!invalida.Contains("COM-14"),"fechas inválidas conservan formulario sin presentar resultados de otro rango");
foreach(var estado in new[]{HttpStatusCode.Forbidden,HttpStatusCode.ServiceUnavailable}){transporte.Error=estado;Check((await cliente.GetAsync("/Sistema/Bitacora")).StatusCode==estado,"bitácora propaga fallo: "+estado);}transporte.Error=null;
foreach(var pagina in new[]{"TablasDinamicas","ReporteAdHoc"}){
 foreach(var rol in new[]{"Auxiliar","Vendedor","Comprador","Cliente","Superadministrador","Administrador|Superadministrador"}){cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol",rol);Check((await cliente.GetAsync("/Reportes/"+pagina)).StatusCode==HttpStatusCode.Forbidden,"nuevo reporte denegado "+pagina+rol);foreach(var h in new[]{"ExportarExcel","ExportarPdf"})Check((await cliente.PostAsync("/Reportes/"+pagina+"?handler="+h,null)).StatusCode==HttpStatusCode.Forbidden,"exportación POST sin permiso "+pagina+h+rol);}
 foreach(var rol in new[]{"Administrador","Contador","Vendedor|Contador"}){cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol",rol);var html=await cliente.GetStringAsync("/Reportes/"+pagina);Check(html.Contains("VW_AdHoc_Prueba")&&html.Contains("__RequestVerificationToken"),"nuevo reporte renderiza fuente y antiforgery "+pagina+rol);}
 cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Contador");foreach(var estado in new[]{HttpStatusCode.Forbidden,HttpStatusCode.ServiceUnavailable}){transporte.Error=estado;Check((await cliente.GetAsync("/Reportes/"+pagina)).StatusCode==estado,"nuevo reporte conserva error central "+pagina+estado);}transporte.Error=null;
}
// Constructor Ad-Hoc: Razor real, antiforgery y binding, servicios externos simulados.
cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Contador");
string TokenAdHoc(string html){var m=System.Text.RegularExpressions.Regex.Match(html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");return WebUtility.HtmlDecode(m.Groups[1].Value);}
var inicioAdHoc=WebUtility.HtmlDecode(await cliente.GetStringAsync("/Reportes/ReporteAdHoc"));
Check(inicioAdHoc.Contains("Consulta todavía no ejecutada")&&!inicioAdHoc.Contains("id=\"exportacionesAdHoc\""),"AdHoc inicial sin exportaciones");
var tokenAdHoc=TokenAdHoc(inicioAdHoc);var columnaAdHoc=System.Text.Json.JsonSerializer.Serialize(new{Vista="VW_AdHoc_Prueba",Columna="Monto"});
async Task<string> EjecutarAdHoc(bool columnas=true){var pares=new List<KeyValuePair<string,string>>{new("__RequestVerificationToken",tokenAdHoc),new("Modulo","Ventas")};if(columnas)pares.Add(new("ColumnasSeleccionadasJson",columnaAdHoc));using var r=await cliente.PostAsync("/Reportes/ReporteAdHoc?handler=Ejecutar",new FormUrlEncodedContent(pares));Check(r.StatusCode==HttpStatusCode.OK,"AdHoc POST válido conserva página");return WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync());}
var resultadoAdHoc=await EjecutarAdHoc();
Check(resultadoAdHoc.Contains("1 registro · Ventas")&&!resultadoAdHoc.Contains("1 registros"),"AdHoc singular correcto");
Check(resultadoAdHoc.Contains("consulta-sintetica"),"Razor conserva el identificador de instantánea emitido por API");
Check(resultadoAdHoc.Contains("value=\"Ventas\" selected")&&resultadoAdHoc.Contains("VW_AdHoc_Prueba"),"AdHoc módulo/columnas conservados");
Check(System.Text.RegularExpressions.Regex.Matches(resultadoAdHoc,"Exportar a Excel").Count==1&&System.Text.RegularExpressions.Regex.Matches(resultadoAdHoc,"Exportar a PDF").Count==1,"AdHoc un botón por formato");
Check(resultadoAdHoc.Contains("reporte-adhoc.js")&&!resultadoAdHoc.Contains("reporte-adhoc.css"),"AdHoc scripts seguros y CSS existente");
transporte.AdHocVacio=true;var vacioAdHoc=await EjecutarAdHoc();Check(vacioAdHoc.Contains("Consulta ejecutada correctamente. No existen registros")&&vacioAdHoc.Contains("Exportar a Excel"),"AdHoc vacío válido exportable");transporte.AdHocVacio=false;
transporte.AdHocFalla=true;var fallidoAdHoc=await EjecutarAdHoc();Check(fallidoAdHoc.Contains("relación configurada")&&fallidoAdHoc.Contains("value=\"Ventas\" selected")&&!fallidoAdHoc.Contains("id=\"exportacionesAdHoc\""),"AdHoc error funcional conserva selección sin exportar");transporte.AdHocFalla=false;
var sinColumnasAdHoc=await EjecutarAdHoc(false);Check(sinColumnasAdHoc.Contains("Debe seleccionar al menos una columna"),"AdHoc selección mínima");
foreach(var formato in new[]{"Excel","Pdf"}){using var x=await cliente.PostAsync("/Reportes/ReporteAdHoc?handler=Exportar"+formato,new FormUrlEncodedContent(new Dictionary<string,string>{{"__RequestVerificationToken",tokenAdHoc},{"Modulo","Ventas"},{"columnasJson",System.Text.Json.JsonSerializer.Serialize(new[]{columnaAdHoc})}}));Check(x.IsSuccessStatusCode&&x.Content.Headers.ContentDisposition is not null,"AdHoc exporta selección con antiforgery "+formato);}
transporte.AdHocFalla=true;using(var x=await cliente.PostAsync("/Reportes/ReporteAdHoc?handler=ExportarPdf",new FormUrlEncodedContent(new Dictionary<string,string>{{"__RequestVerificationToken",tokenAdHoc},{"Modulo","Ventas"},{"columnasJson",System.Text.Json.JsonSerializer.Serialize(new[]{columnaAdHoc})}}))){var html=WebUtility.HtmlDecode(await x.Content.ReadAsStringAsync());Check(x.IsSuccessStatusCode&&html.Contains("value=\"Ventas\" selected")&&html.Contains("VW_AdHoc_Prueba"),"AdHoc exportación fallida conserva configuración sin redirección");}transporte.AdHocFalla=false;
using(var x=await cliente.PostAsync("/Reportes/ReporteAdHoc?handler=Ejecutar",new FormUrlEncodedContent(new Dictionary<string,string>{{"Modulo","Ventas"}})))Check(x.StatusCode==HttpStatusCode.BadRequest,"AdHoc antiforgery activo");
using(var x=await cliente.PostAsync("/Reportes/ReporteAdHoc?handler=Ejecutar",new FormUrlEncodedContent(new Dictionary<string,string>{{"__RequestVerificationToken",tokenAdHoc}}))){Check((await x.Content.ReadAsStringAsync()).Contains("Debe seleccionar al menos una columna"),"AdHoc constructor inicial conserva selección mínima sin módulo");}
var limpioAdHoc=await cliente.GetStringAsync("/Reportes/ReporteAdHoc");Check(limpioAdHoc.Contains("data-estado=\"inicial\""),"AdHoc Limpiar vuelve a estado inicial");
cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Contador");var cartera=WebUtility.HtmlDecode(await cliente.GetStringAsync("/Reportes/ReporteCuentasPorCobrar"));Check(cartera.Contains("CRC")&&cartera.Contains("USD")&&cartera.Contains(103000m.ToString("N2",System.Globalization.CultureInfo.GetCultureInfo("es-CR")))&&cartera.Contains("80,00"),"CxC real Razor separado por moneda");var idsCartera=System.Text.RegularExpressions.Regex.Matches(cartera,"id=\"(collapse-cli-[^\"]+)\"").Select(m=>m.Groups[1].Value).ToArray();Check(idsCartera.Length==2&&idsCartera.Distinct().Count()==2,"acordeones únicos para el mismo cliente en monedas distintas");
Check(cartera.Contains("no reconstruye saldos históricos"),"CxC real aclara fecha de referencia");
// Fechas CxC: páginas Razor reales, sin llamadas a una API real.
cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Administrador");
foreach(var fecha in new[]{"0002-12-08","1752-12-31","invalida","2026-12-",""}){
 var consultasAntesFecha=transporte.Solicitudes;using var respuesta=await cliente.GetAsync("/Reportes/ReporteCuentasPorCobrar?IdCliente=1&FechaCorte="+Uri.EscapeDataString(fecha));var html=await respuesta.Content.ReadAsStringAsync();
 Check(respuesta.IsSuccessStatusCode&&transporte.Solicitudes==consultasAntesFecha&&html.Contains("text-danger")&&html.Contains("Cliente seleccionado"),"CxC inválida no consulta API y mantiene formulario: "+fecha);
}
var futura=DateTime.Today.AddYears(1).ToString("yyyy-MM-dd");var antesFuturo=transporte.Solicitudes;var conFecha=await cliente.GetStringAsync("/Reportes/ReporteCuentasPorCobrar?FechaCorte="+futura+"&IdCliente=1&SoloVencidas=true");
Check(transporte.Solicitudes==antesFuturo+2&&transporte.UltimaCartera!.Query.Contains(futura)&&transporte.UltimaCartera.Query.Contains("SoloVencidas=true"),"fecha futura y filtros combinados llegan al servicio");
Check(conFecha.Contains("Aplicar filtros")&&!conFecha.Contains("onchange="),"filtros explícitos sin solicitudes durante edición");
var actual=await cliente.GetStringAsync("/Reportes/ReporteCuentasPorCobrar");Check(transporte.UltimaCartera!.Query.Contains(DateTime.Today.ToString("yyyy-MM-dd")),"fecha omitida conserva predeterminado actual");
var tokenInicio=actual.IndexOf("name="+(char)34+"__RequestVerificationToken"+(char)34);
var tokenValor=actual.IndexOf("value="+(char)34,tokenInicio)+7;
var tokenCartera=actual[tokenValor..actual.IndexOf((char)34,tokenValor)];
Check(!string.IsNullOrEmpty(tokenCartera),"antiforgery de exportación presente");
foreach(var handler in new[]{"ExportarExcel","ExportarPdf"}){
 var consultasAntesFecha=transporte.Solicitudes;using var resultado=await cliente.PostAsync("/Reportes/ReporteCuentasPorCobrar?handler="+handler,new FormUrlEncodedContent(new Dictionary<string,string>{{"__RequestVerificationToken",WebUtility.HtmlDecode(tokenCartera)},{"FechaCorte","0002-12-08"},{"IdCliente","1"}}));
 Check(resultado.IsSuccessStatusCode&&transporte.Solicitudes==consultasAntesFecha&&(await resultado.Content.ReadAsStringAsync()).Contains("1753"),"POST exportación inválida no consulta API: "+handler);
}
// CxP: propagación de referencia en la página y exportaciones, fixture sintética.
cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Administrador");
var pagar=WebUtility.HtmlDecode(await cliente.GetStringAsync("/Reportes/ReporteCuentasPorPagar?FechaCorte=2027-02-01&SoloVencidas=true&OrdenarPor=SaldoPendiente&Ascendente=false"));
Check(transporte.UltimaCxP!.Query.Contains("FechaCorte=2027-02-01")&&transporte.UltimaCxP.Query.Contains("soloVencidas=true"),"CxP transmite referencia futura y vencidas");
Check(pagar.Contains("01/02/2027")&&pagar.Contains(390302m.ToString("N2",System.Globalization.CultureInfo.GetCultureInfo("es-CR"))+" CRC")&&pagar.Contains("Proveedor sintético 1")&&pagar.Contains("Proveedor sintético 2"),"CxP muestra referencia y saldo de fixture de cinco facturas/dos proveedores");
Check(pagar.Contains("Aplicar filtros")&&!pagar.Contains("onchange=")&&pagar.Contains("no reconstruye saldos históricos"),"CxP filtros explícitos y semántica de saldos actuales");
var enlacesCxP=System.Text.RegularExpressions.Regex.Matches(pagar,"href="+(char)34+"([^"+(char)34+"]+)"+(char)34).Select(m=>m.Groups[1].Value).Where(u=>u.Contains("ordenarPor=",StringComparison.OrdinalIgnoreCase)).ToArray();
Check(enlacesCxP.Length==3&&enlacesCxP.All(u=>u.Contains("2027-02-01")&&u.Contains("soloVencidas=True",StringComparison.OrdinalIgnoreCase)),"CxP todos los enlaces de orden preservan fecha/vencidas");
foreach(var u in enlacesCxP){using var r=await cliente.GetAsync(u);Check(r.IsSuccessStatusCode&&transporte.UltimaCxP!.Query.Contains("2027-02-01"),"CxP navegación de orden conserva referencia");}
foreach(var fecha in new[]{"0002-12-08","1752-12-31","invalida","2027-02-",""}){var llamadasCxP=transporte.Solicitudes;var html=WebUtility.HtmlDecode(await cliente.GetStringAsync("/Reportes/ReporteCuentasPorPagar?FechaCorte="+fecha));Check(transporte.Solicitudes==llamadasCxP&&html.Contains("1753"),"CxP rechaza fecha sin consultar API: "+fecha);}
var indiceToken=pagar.IndexOf("name="+(char)34+"__RequestVerificationToken"+(char)34);var inicioToken=pagar.IndexOf("value="+(char)34,indiceToken)+7;var tokenPagar=pagar[inicioToken..pagar.IndexOf((char)34,inicioToken)];
foreach(var handler in new[]{"ExportarExcel","ExportarPdf"}){
 using var r=await cliente.PostAsync("/Reportes/ReporteCuentasPorPagar?handler="+handler,new FormUrlEncodedContent(new Dictionary<string,string>{{"__RequestVerificationToken",tokenPagar},{"FechaCorte","2027-02-01"},{"SoloVencidas","true"},{"OrdenarPor","SaldoPendiente"},{"Ascendente","false"}}));
 Check(r.IsSuccessStatusCode&&transporte.UltimaCxP!.Query.Contains("2027-02-01")&&transporte.UltimaCxP.Query.Contains("true"),"CxP POST exportación conserva fecha y filtro: "+handler);
 var llamadasCxP=transporte.Solicitudes;using var invalidoCxP=await cliente.PostAsync("/Reportes/ReporteCuentasPorPagar?handler="+handler,new FormUrlEncodedContent(new Dictionary<string,string>{{"__RequestVerificationToken",tokenPagar},{"FechaCorte","1752-01-01"}}));Check(invalidoCxP.IsSuccessStatusCode&&transporte.Solicitudes==llamadasCxP,"CxP POST inválido no exporta: "+handler);
}
await cliente.GetStringAsync("/Reportes/ReporteCuentasPorPagar");Check(transporte.UltimaCxP!.Query.Contains(DateTime.Today.ToString("yyyy-MM-dd"))&&transporte.UltimaCxP.Query.Contains("soloVencidas=false"),"CxP limpiar restablece hoy y vencidas desactivado");
await cliente.GetStringAsync("/Reportes/ReporteCuentasPorPagar?FechaCorte=2020-01-01");Check(transporte.UltimaCxP!.Query.Contains("2020-01-01"),"CxP permite referencia pasada");

// Regresión completa de retornos de exportación y fechas ISO con antiforgery real.
foreach(var cultura in new[]{"es-CR","en-US"}){
 cliente.DefaultRequestHeaders.Remove("X-Cultura");cliente.DefaultRequestHeaders.Add("X-Cultura",cultura);
 foreach(var nombre in new[]{"ReporteCuentasPorCobrar","ReporteCuentasPorPagar","BalanceGeneral","EstadoResultados","BalanceComprobacion"})foreach(var handler in new[]{"ExportarExcel","ExportarPdf"}){
  var page="/Reportes/"+nombre;var valores=new Dictionary<string,string>{{"__RequestVerificationToken",WebUtility.HtmlDecode(tokenCartera)}};
  var fechas=nombre switch{"BalanceGeneral"=>new[]{"FechaCorte1","FechaCorte2"},"EstadoResultados"=>new[]{"FechaInicio1","FechaFin1","FechaInicio2","FechaFin2"},"BalanceComprobacion"=>new[]{"FechaInicio","FechaFin"},_=>new[]{"FechaCorte"}};
  foreach(var campo in fechas)valores[campo]="2026-12-14";
  if(nombre=="ReporteCuentasPorCobrar"){valores["IdCliente"]="1";valores["SoloVencidas"]="true";valores["OrdenarPor"]="NombreCliente";valores["Ascendente"]="false";}
  transporte.Error=HttpStatusCode.ServiceUnavailable;
  using var fallo=await cliente.PostAsync(page+"?handler="+handler,new FormUrlEncodedContent(valores));
  Check(fallo.StatusCode==HttpStatusCode.Redirect,"fallo real exportación retorna al reporte "+nombre+" "+handler+" "+cultura);
  var location=fallo.Headers.Location!.ToString();var query=Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(new Uri(cliente.BaseAddress!,location).Query);
  foreach(var campo in fechas)Check(query[campo]=="2026-12-14","retorno ISO "+campo+" "+nombre+" "+cultura);
  if(nombre=="ReporteCuentasPorCobrar")Check(query["IdCliente"]=="1"&&query["SoloVencidas"].ToString().Equals("True",StringComparison.OrdinalIgnoreCase)&&query["OrdenarPor"]=="NombreCliente"&&query["Ascendente"].ToString().Equals("False",StringComparison.OrdinalIgnoreCase),"retorno CxC conserva todos los filtros y orden");
  transporte.Error=null;
  if(nombre=="ReporteCuentasPorCobrar"){var devuelto=await cliente.GetStringAsync(location);Check(devuelto.Contains("value=\"2026-12-14\"")&&!devuelto.Contains("value=\"12/14/2026"),"fecha visible al regresar a CxC "+cultura);}
 }
}
cliente.DefaultRequestHeaders.Remove("X-Cultura");


// Configuración simplificada: mismos permisos de función, sin mantenimientos duplicados.
foreach(var roles in new[]{"Administrador","Administrador|Vendedor","Administrador|Auxiliar","Contador","Auxiliar","Vendedor|Contador","Contador|Auxiliar","Comprador","Vendedor","Cliente","Superadministrador"}){
 cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol",roles);
 using var centroConfig=await cliente.GetAsync("/Configuracion");
 var admin=roles.Split('|').Contains("Administrador");var contable=roles.Split('|').Any(r=>r is "Contador" or "Auxiliar");
 if(admin){var html=WebUtility.HtmlDecode(await centroConfig.Content.ReadAsStringAsync());Check(centroConfig.IsSuccessStatusCode,"Configuración accesible "+roles);Check(html.Contains("/TerminoPago/Listado_TerminoPago")&&html.Contains("/MetodoPago/Listado_MetodoPago"),"dos catálogos conservados "+roles);Check(!html.Contains("Ámbito de plataforma")&&!html.Contains("<h3 class=\"h5 mt-3\">Impuestos")&&System.Text.RegularExpressions.Regex.Matches(html,"<article class=\"card h-100").Count==2,"sin tarjetas contables ni marcadores innecesarios "+roles);}
 else if(contable)Check(centroConfig.StatusCode==HttpStatusCode.Redirect&&centroConfig.Headers.Location!.ToString().Contains("/Contabilidad/Index_Contabilidad"),"marcador anterior conserva acceso por Contabilidad "+roles);
 else if(roles=="Superadministrador")Check(centroConfig.StatusCode==HttpStatusCode.Redirect&&centroConfig.Headers.Location!.ToString().StartsWith("/Plataforma"),"plataforma permanece separada");
 else Check(centroConfig.StatusCode==HttpStatusCode.Forbidden,"no se amplían permisos de catálogos "+roles);
 if(admin||contable){var contabilidad=await cliente.GetStringAsync("/Contabilidad/Index_Contabilidad");Check(contabilidad.Contains("/Contabilidad/Listado_CuentaContable")&&contabilidad.Contains("/Contabilidad/Listado_DistribucionAnalitica")&&contabilidad.Contains("/Contabilidad/Catalogos/impuestos")&&contabilidad.Contains("/Contabilidad/Catalogos/diarios")&&contabilidad.Contains("/Contabilidad/Catalogos/periodos"),"mantenimientos contables siguen accesibles "+roles);Check(contabilidad.Contains("/Contabilidad/Catalogos/configuracion")==roles.Split('|').Any(r=>r is "Administrador" or "Contador"),"parámetros contables conservan su autorización "+roles);if(!admin)Check(!contabilidad.Contains("href=\"/Configuracion\""),"menú sin grupo vacío de configuración "+roles);}
}
cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Administrador");

await PruebasCatalogosVisuales.Ejecutar(cliente,transporte.Visuales,Check);
await app.StopAsync();Console.WriteLine("TOTAL="+total);

public sealed class ApiSimulada:HttpMessageHandler
{
 public FixtureCatalogosVisuales Visuales { get; } = new();
 public bool AdHocVacio,AdHocFalla;
 public int Solicitudes; public Uri? UltimaCartera; public Uri? UltimaCxP;
 public int ConsultasExistencias;public bool ExistenciasVacias;public int ConsultasCompras;public bool ComprasVacias;public int ConsultasCliente;public bool VacioCliente;public Uri? Ultima;public int Consultas;public int ConsultasVendedor;public bool VacioVendedor;public bool Vacio;public HttpStatusCode? Error;
 protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct){
 var visual=Visuales.Responder(request);if(visual!=null)return Task.FromResult(visual);
 Solicitudes++; if(request.RequestUri!.AbsolutePath=="/api/CuentaContable")return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(Array.Empty<CuentaContableApiService.CuentaFila>())}); if(Error.HasValue)return Task.FromResult(new HttpResponseMessage(Error.Value)); if(request.RequestUri!.AbsolutePath.Contains("ObtenerReporteCuentaPorCobrar"))UltimaCartera=request.RequestUri;
  if(request.RequestUri!.AbsolutePath.Contains("CuentaPorPagar")||request.RequestUri.AbsolutePath.Contains("CuentasPorPagar")||request.RequestUri.Query.Contains("reporte=cuentasporpagar")){
   UltimaCxP=request.RequestUri;
   if(request.RequestUri.AbsolutePath.Contains("Exportar"))return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent([1,2,3])});
   var query=Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(request.RequestUri.Query);var referencia=DateTime.Parse(query["FechaCorte"].ToString(),System.Globalization.CultureInfo.InvariantCulture);
   var grupos=Enumerable.Range(1,2).Select(p=>new ReporteCuentaPorPagarProveedor{IdProveedor=p,NombreProveedor="Proveedor sintético "+p,Facturas=Enumerable.Range(p==1?1:4,p==1?3:2).Select(i=>new ReporteCuentaPorPagarDetalle{IdCuentaPagar=i,NumeroFacturaCompra="FC-"+i,FechaVencimiento=new(2026,12,i),MontoTotal=i<=3?100000:i==4?50000:40302,SaldoPendiente=i<=3?100000:i==4?50000:40302,EstadoVencimiento="Vencida",DiasAtraso=(referencia-new DateTime(2026,12,i)).Days}).ToList()}).ToList();foreach(var p in grupos){p.TotalAdeudado=p.Facturas.Sum(x=>x.SaldoPendiente);p.TotalVencido=p.TotalAdeudado;}
   return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(new ReporteCuentaPorPagarResponse{Moneda="CRC",Resumen=new(){FechaCorte=referencia,TotalPorPagar=390302,TotalVencido=390302,TotalPorVencer=0,CantidadFacturas=5},Proveedores=grupos})});
  }
  if(request.Headers.Authorization?.Parameter!="token-ficticio")throw new Exception("token no enviado");
  if(request.RequestUri!.AbsolutePath=="/api/BitacoraOperaciones"&&!Error.HasValue){Ultima=request.RequestUri;return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(new BitacoraResponse{Empresa="Empresa simulada",Usuarios=[new(){IdUsuario=17,Nombre="Usuario sintético"}],Modulos=["Contabilidad"],Operaciones=["Registro"],TotalRegistros=21,Filas=[new(){Fecha=new(2026,12,7,10,0,0),Usuario="Usuario sintético",Modulo="Contabilidad",Operacion="Registro",Descripcion="Registro en Contabilidad",Referencia="COM-14"}]})});}
  if(request.RequestUri!.AbsolutePath=="/api/PanelPrincipal"&&!Error.HasValue)return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(new PanelPrincipalResponse{Empresa="Empresa simulada",MesActual=new(2026,12,1),Permisos=new(){Finanzas=true,Productos=true,ActividadInventario=true},VentasMes=[new(){Moneda="CRC",Total=33900,Documentos=1},new(){Moneda="USD",Total=100,Documentos=1}],ComprasMes=[new(){Moneda="CRC",Total=113000,Documentos=1}],FacturasPendientes=2,ProductosActivos=7,FacturacionMes=new(){Pagadas=3,Pendientes=2},EstadoInventario=new(){ConExistencias=4,SinExistencias=2,NoInventariables=1},ComprasSemestre=Enumerable.Range(7,6).Select(m=>new MesVentaPanel{Moneda="CRC",Mes=new(2026,m,1),Total=m==12?113000:m==11?56000:0,Documentos=m>=11?1:0}).ToList(),VentasSemestre=(from moneda in new[]{"CRC","USD"} from mes in Enumerable.Range(7,6) select new MesVentaPanel{Moneda=moneda,Mes=new(2026,mes,1),Total=mes==12?(moneda=="CRC"?33900:100):0,Documentos=mes==12?1:0}).ToList(),Actividad=[new(){Modulo="Compras",Accion="Factura registrada",Referencia="OC-0000000014",Fecha=new(2026,12,7,10,0,0)}]})});
  if(!Error.HasValue&&request.RequestUri!.AbsolutePath=="/api/Reportes/Diccionario")return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(new[]{new DiccionarioVista{Vista="VW_AdHoc_Prueba",Modulo="Ventas",Columnas=[new(){Columna="Monto",NombreAmigable="Monto",TipoDato="decimal",EsMedida=true}]}})});
  if(!Error.HasValue&&request.RequestUri!.AbsolutePath=="/api/Reportes/ObtenerReporteCuentaPorCobrar")return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(ConsolidacionCuentasPorCobrar.Crear(new[]{new ReporteCuentaPorCobrarDetalle{IdCuentaCobrar=1,IdCliente=1,Cliente="Cliente multimoneda",NumeroFactura="FAC-CRC",Moneda="CRC",MontoOriginal=113000,SaldoPendiente=103000,EstadoVencimiento="Vigente"},new(){IdCuentaCobrar=2,IdCliente=1,Cliente="Cliente multimoneda",NumeroFactura="FAC-USD",Moneda="USD",MontoOriginal=100,SaldoPendiente=80,EstadoVencimiento="Vencida"}},DateTime.Today))});
  if(Error.HasValue)return Task.FromResult(new HttpResponseMessage(Error.Value));
  if(request.RequestUri!.AbsolutePath.StartsWith("/api/Reportes/")&&(request.RequestUri.AbsolutePath.EndsWith("/Ejecutar")||request.RequestUri.AbsolutePath.Contains("/ExportarAdHoc"))){
   if(AdHocFalla)return Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest){Content=JsonContent.Create(new{codigo="ADHOC_RELACION"})});
   if(request.RequestUri.AbsolutePath.EndsWith("/Ejecutar")){var consulta=new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(AdHocVacio?new object[]{}:new object[]{new{Monto=107350m}})};consulta.Headers.Add("X-AdHoc-Consulta","consulta-sintetica");consulta.Headers.Add("X-AdHoc-Truncado","false");return Task.FromResult(consulta);}
   var exportado=new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent([1,2,3])};exportado.Content.Headers.ContentDisposition=new("attachment"){FileNameStar="AdHoc-prueba.pdf"};return Task.FromResult(exportado);
  }

  if(request.RequestUri!.AbsolutePath.StartsWith("/api/Reportes/Existencias")){
   var existenciasDatos=new ExistenciasResponse{Empresa="Empresa Prueba",Catalogos=new(){Productos=[new(){IdProducto=1,Codigo="PROD-000000000001",Nombre="Bien de prueba"}],Bodegas=[new(){IdBodega=2,Nombre="Bodega principal"}],Tipos=["bienes","servicios","combo"]}};
   if(request.RequestUri.AbsolutePath.EndsWith("Catalogos"))return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(existenciasDatos.Catalogos)});
   Ultima=request.RequestUri;
   if(request.RequestUri.AbsolutePath.EndsWith("Excel")||request.RequestUri.AbsolutePath.EndsWith("Pdf")){var archivo=new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent([1,2,3])};archivo.Content.Headers.ContentDisposition=new("attachment"){FileNameStar="Existencias_EmpresaPrueba_20261207.pdf"};return Task.FromResult(archivo);}
   ConsultasExistencias++;if(!ExistenciasVacias){existenciasDatos.Resumen=new(){TotalFilas=25,TotalProductos=24,ConExistencias=1,SinExistencias=22,NoAplica=1};existenciasDatos.Filas=[new(){IdProducto=1,Codigo="PROD-000000000001",Nombre="Bien de prueba",Tipo="bienes",Inventariable=true,Disponible=10,Reservada=3,Costo=2.5m,OrigenCosto="Bodega",Bodega="Bodega principal"},new(){IdProducto=2,Codigo="PROD-2",Nombre="Bien sin registro",Tipo="bienes",Inventariable=true,Disponible=0,Reservada=0,Bodega="Sin registro",OrigenCosto="Catálogo"},new(){IdProducto=3,Codigo="SERV-1",Nombre="Servicio de prueba",Tipo="servicios",Bodega="No aplica",OrigenCosto="Catálogo"}];}return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(existenciasDatos)});
  }
  if(request.RequestUri!.AbsolutePath.StartsWith("/api/Reportes/AnalisisCompras")){
   var datosCompras=new AnalisisComprasResponse{Empresa="Empresa Prueba",Estados=[new(){IdEstado=72,Nombre="Solicitud de cotización"},new(){IdEstado=73,Nombre="Solicitud enviada"},new(){IdEstado=74,Nombre="Orden de compra"},new(){IdEstado=76,Nombre="Facturada"}],Proveedores=[new(){IdProveedor=1,Nombre="Proveedor A"},new(){IdProveedor=3,Nombre="Proveedor sin operaciones"}]};
   if(request.RequestUri.AbsolutePath.EndsWith("Catalogos"))return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(datosCompras)});
   Ultima=request.RequestUri;
   if(request.RequestUri.AbsolutePath.EndsWith("Excel")||request.RequestUri.AbsolutePath.EndsWith("Pdf")){var archivo=new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent([1,2,3])};archivo.Content.Headers.ContentDisposition=new("attachment"){FileNameStar="AnalisisCompras_EmpresaPrueba_20261206.pdf"};return Task.FromResult(archivo);}
   ConsultasCompras++;if(!ComprasVacias){datosCompras.TotalRegistros=25;datosCompras.TotalOrdenes=24;datosCompras.SinMoneda=1;datosCompras.Operaciones=[new(){Numero="OC-1",IdProveedor=1,Proveedor="Proveedor A",Fecha=new(2026,1,1),Estado="Orden de compra",IdEstado=74,Moneda="SIN DOCUMENTAR",Total=1000,Subtotal=1000,EsOrden=true}];datosCompras.Resumen=[new(){Moneda="CRC",Ordenes=23,Facturas=23,TotalComprado=113000,ImpuestoComprado=13000},new(){Moneda="SIN DOCUMENTAR",Ordenes=1}];}return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(datosCompras)});
  }
  if(request.RequestUri!.AbsolutePath.StartsWith("/api/Reportes/VentasCliente")){
   var personas=new List<ClienteReporteItem>{new(){IdCliente=6,Nombre="Cliente activo",Activo=true},new(){IdCliente=7,Nombre="Cliente inactivo",Activo=false},new(){IdCliente=3,Nombre="Cliente sin compras",Activo=true}};
   if(request.RequestUri.AbsolutePath.EndsWith("Catalogos"))return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(personas)});
   Ultima=request.RequestUri;
   if(request.RequestUri.AbsolutePath.EndsWith("Excel")||request.RequestUri.AbsolutePath.EndsWith("Pdf")){
    var archivo=new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent([1,2,3])};archivo.Content.Headers.ContentDisposition=new("attachment"){FileNameStar="VentasCliente_EmpresaPrueba_20261206.pdf"};return Task.FromResult(archivo);
   }
   ConsultasCliente++;var reporte=new VentasClienteResponse{Empresa="Empresa Prueba",Clientes=personas};
   if(!VacioCliente){reporte.TotalGrupos=25;reporte.TotalClientes=1;reporte.TotalOperaciones=2;reporte.Grupos=[new(){IdCliente=7,Cliente="Cliente inactivo",Activo=false,Moneda="CRC",Operaciones=1,Subtotal=30000,Impuesto=3900,TotalVendido=33900},new(){IdCliente=7,Cliente="Cliente inactivo",Activo=false,Moneda="USD",Operaciones=1,Subtotal=100,Impuesto=0,TotalVendido=100}];reporte.Resumen=[new(){Moneda="CRC",Clientes=1,Operaciones=1,TotalVendido=33900,Impuesto=3900},new(){Moneda="USD",Clientes=1,Operaciones=1,TotalVendido=100,Impuesto=0}];}
   return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(reporte)});
  }
  if(request.RequestUri!.AbsolutePath.StartsWith("/api/Reportes/VentasVendedor")){
   var personas=new List<ResponsableVentaItem>{new(){IdUsuario=6,Nombre="Vendedor ficticio",Activo=true},new(){IdUsuario=7,Nombre="Responsable inactivo",Activo=false}};
   if(request.RequestUri.AbsolutePath.EndsWith("Catalogos"))return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(personas)});
   Ultima=request.RequestUri;
   if(request.RequestUri.AbsolutePath.EndsWith("Excel")||request.RequestUri.AbsolutePath.EndsWith("Pdf")){
    var archivo=new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent([1,2,3])};archivo.Content.Headers.ContentDisposition=new("attachment"){FileNameStar="VentasVendedor_EmpresaPrueba_20260101.pdf"};return Task.FromResult(archivo);
   }
   ConsultasVendedor++;var reporte=new VentasVendedorResponse{Empresa="Empresa Prueba",Vendedores=personas};
   if(!VacioVendedor){reporte.TotalGrupos=25;reporte.TotalVendedores=1;reporte.TotalOperaciones=3;reporte.SinVendedor=1;reporte.Grupos=[new(){IdVendedor=6,Vendedor="Vendedor ficticio",Activo=true,Moneda="CRC",Operaciones=2,Subtotal=30000,Descuento=0,Impuesto=3900,TotalVendido=33900},new(){Vendedor="Sin vendedor identificado",Moneda="USD",Operaciones=1,Subtotal=100,Descuento=0,Impuesto=0,TotalVendido=100}];reporte.Resumen=[new(){Moneda="CRC",Operaciones=2,Vendedores=1,TotalVendido=33900,Impuesto=3900},new(){Moneda="USD",Operaciones=1,TotalVendido=100,Impuesto=0}];}
   return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(reporte)});
  }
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
  var identidad=new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,"17"),new Claim("Token","token-ficticio")}.Concat(rol.ToString().Split('|').Select(r=>new Claim(ClaimTypes.Role,r))),Scheme.Name);
  return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identidad),Scheme.Name)));
 }
}
