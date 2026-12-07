using Abstracciones.Interfaces.DA;
using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using API.Controllers;
using ClosedXML.Excel;
using Dapper;
using System.Data;
using Flujo;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Security.Claims;
using System.Text.Encodings.Web;

QuestPDF.Settings.License=QuestPDF.Infrastructure.LicenseType.Community;
var total=0;
var artefactos=Path.Combine(Path.GetTempPath(),"ASEISA-REP001-Visual");Directory.CreateDirectory(artefactos);
void Check(bool condicion,string nombre){if(!condicion)throw new Exception(nombre);total++;Console.WriteLine("OK "+nombre);}
var da=new Datos();
var builder=WebApplication.CreateBuilder(new WebApplicationOptions{EnvironmentName="Testing"});
builder.Configuration.Sources.Clear();builder.Configuration.AddInMemoryCollection();builder.WebHost.UseUrls("http://127.0.0.1:0");builder.Logging.ClearProviders();
builder.Services.AddSingleton<IAnalisisVentasDA>(da);builder.Services.AddScoped<IAnalisisVentasFlujo,AnalisisVentasFlujo>();
builder.Services.AddSingleton(DispatchProxy.Create<IUsuarioFlujo,Usuarios>());
builder.Services.AddAuthentication("Prueba").AddScheme<AuthenticationSchemeOptions,Autenticacion>("Prueba",_=>{});
builder.Services.AddAuthorization();builder.Services.AddControllers().AddApplicationPart(typeof(AnalisisVentasController).Assembly);
await using var app=builder.Build();app.UseAuthentication();app.UseAuthorization();app.MapControllers();await app.StartAsync();
using var cliente=new HttpClient{BaseAddress=new Uri(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single())};
const string ruta="/api/Reportes/AnalisisVentas";
const string filtro="?Desde=2026-01-01&Hasta=2026-12-31&Estados=C%3A7&Estados=F%3A9&Busqueda=Cliente&Orden=total&Descendente=false&Pagina=2&TamanoPagina=20";
Check((await cliente.GetAsync(ruta)).StatusCode==HttpStatusCode.Unauthorized,"sin identidad: 401");
foreach(var rol in new[]{"Vendedor","Auxiliar","Cliente","Superadministrador"}){
 cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol",rol);
 foreach(var sufijo in new[]{"","/Catalogos","/Excel","/Pdf"})Check((await cliente.GetAsync(ruta+sufijo)).StatusCode==HttpStatusCode.Forbidden,rol+" sin acceso a "+sufijo);
}
Check(da.Llamadas==0,"no se consulta DA ante denegación");
foreach(var rol in new[]{"Administrador","Contador"}){
 cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol",rol);
 Check((await cliente.GetAsync(ruta+"/Catalogos")).IsSuccessStatusCode,rol+" puede consultar catálogo");
 using var consulta=await cliente.GetAsync(ruta+filtro+"&id_empresa=999");
 Check(consulta.IsSuccessStatusCode,rol+" puede consultar reporte");
 var datos=await consulta.Content.ReadFromJsonAsync<AnalisisVentasResponse>();
 Check(datos!.Operaciones.Count==20&&datos.TotalRegistros==45,"contrato de paginación");
 Check(da.Empresa==23,"empresa proviene del actor, se ignora id_empresa del navegador");
 Check(da.Filtro!.Estados.SequenceEqual(new[]{"C:7","F:9"})&&da.Filtro.Busqueda=="Cliente"&&da.Filtro.Orden=="total"&&!da.Filtro.Descendente,"filtros combinados y estados múltiples llegan a DA");
 Check(da.Filtro.Desde==new DateTime(2026,1,1)&&da.Filtro.Hasta==new DateTime(2026,12,31),"contrato de fechas");
}
int antes=da.Llamadas;
foreach(var query in new[]{"?Desde=2026-12-31&Hasta=2026-01-01","?Orden=inventado","?Pagina=0","?TamanoPagina=101","?Desde=abc","?Busqueda="+new string('a',151)}){
 Check((await cliente.GetAsync(ruta+query)).StatusCode==HttpStatusCode.BadRequest,"validación HTTP "+query[..Math.Min(query.Length,60)]);
}
Check(da.Llamadas==antes,"filtros inválidos no ejecutan DA");
cliente.DefaultRequestHeaders.Add("X-Usuario","999");
Check((await cliente.GetAsync(ruta)).StatusCode==HttpStatusCode.Unauthorized,"actor sin empresa: 401");cliente.DefaultRequestHeaders.Remove("X-Usuario");
using(var archivo=await cliente.GetAsync(ruta+"/Excel"+filtro)){
 Check(archivo.IsSuccessStatusCode,"exportación Excel HTTP");Check(da.Exportar,"exportación solicita todos los registros");
 Check(archivo.Content.Headers.ContentDisposition!.FileNameStar!.Contains("EmpresaPrueba"),"archivo incluye empresa");
 var contenido=await archivo.Content.ReadAsByteArrayAsync();File.WriteAllBytes(Path.Combine(artefactos,"AnalisisVentas.xlsx"),contenido);
 using var libro=new XLWorkbook(new MemoryStream(contenido));
 Check(libro.Worksheet("Reporte").LastRowUsed()!.RowNumber()==49,"Excel contiene 45 registros y no sólo la página");
 Check(libro.Worksheet("Resumen").Cell(5,1).GetString()=="CRC"&&libro.Worksheet("Resumen").Cell(6,1).GetString()=="USD","resúmenes separados por moneda");
 Check(libro.Worksheet("Resumen").Cell(5,4).GetValue<decimal>()==33900m,"Excel conserva total tipado");
 Check(Enumerable.Range(5,45).Sum(f=>libro.Worksheet("Reporte").Cell(f,13).GetValue<decimal>())==libro.Worksheet("Resumen").Cell(5,4).GetValue<decimal>(),"detalle vendido de Excel concilia con resumen");
 Check(libro.Worksheet("Filtros").CellsUsed().Any(c=>c.GetString().Contains("ascendente")),"Excel documenta ordenamiento");
 Check(libro.Worksheet("Reporte").Cell(5,2).GetString()=="COT-2026-001"&&libro.Worksheet("Reporte").Cell(7,2).GetString()=="—","Excel usa consecutivo comercial o guion, nunca la clave técnica");
 Check(libro.Worksheet("Reporte").Cell(5,12).DataType==XLDataType.Number&&libro.Worksheet("Reporte").Cell(5,3).DataType==XLDataType.DateTime,"importes numéricos y fechas reales de Excel");
 Check(libro.Worksheet("Reporte").Cell(5,12).Style.NumberFormat.Format.Contains("₡")&&libro.Worksheet("Reporte").Cell(49,12).Style.NumberFormat.Format.Contains("$"),"Excel aplica símbolo por moneda de cada operación");
 Check(libro.Worksheet("Reporte").AutoFilter.IsEnabled&&libro.Worksheet("Reporte").SheetView.SplitRow==4,"Excel conserva filtros y filas inmovilizadas");
 Check(libro.Worksheet("Resumen").Cell(5,4).Style.Font.Bold&&libro.Worksheet("Resumen").Column(4).Width>=25,"Resumen destaca los totales y permite leerlos");
}
using(var pdf=await cliente.GetAsync(ruta+"/Pdf"+filtro)){
 Check(pdf.IsSuccessStatusCode,"PDF HTTP");var bytes=await pdf.Content.ReadAsByteArrayAsync();
 Check(System.Text.Encoding.ASCII.GetString(bytes,0,4)=="%PDF","PDF real generado");
 File.WriteAllBytes(Path.Combine(artefactos,"AnalisisVentas.pdf"),bytes);
 Check(System.Text.RegularExpressions.Regex.IsMatch(System.Text.Encoding.Latin1.GetString(bytes),@"/Subtype\s*/Image"),"PDF incorpora logo como imagen");
 Check(pdf.Content.Headers.ContentDisposition!.FileNameStar!.EndsWith(".pdf"),"nombre PDF");
 Check(System.Text.RegularExpressions.Regex.Matches(System.Text.Encoding.Latin1.GetString(bytes),@"/Type\s*/Page\b").Count>1,"PDF pagina resultados extensos");
}
da.Vacio=true;
var vacio=await cliente.GetFromJsonAsync<AnalisisVentasResponse>(ruta);
Check(vacio!.TotalRegistros==0&&vacio.Operaciones.Count==0,"sin resultados devuelve colección vacía");
foreach(var formato in new[]{"Excel","Pdf"})Check((await cliente.GetAsync(ruta+"/"+formato)).StatusCode==HttpStatusCode.BadRequest,"sin datos no genera "+formato);
Check(PresentacionReporteVentas.Importe(33900,"CRC").StartsWith("CRC ₡")&&PresentacionReporteVentas.Importe(100,"USD").StartsWith("USD $"),"formato monetario explícito con símbolo e ISO");
Check(typeof(AnalisisVentasController).GetCustomAttribute<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>()!.Roles=="Administrador,Contador","restricción central del controlador");
Check(PresentacionReporteVentas.Importe(null,"SIN DOCUMENTAR")=="Sin moneda documentada","importe sin moneda no se presenta como cero");
// Mapeo Dapper sin conexión SQL: verificar alias, precisión y valores nulos del contrato.
var tabla=new DataTable();tabla.Columns.Add("Clave",typeof(string));tabla.Columns.Add("Fecha",typeof(DateTime));tabla.Columns.Add("Total",typeof(decimal));tabla.Columns.Add("TipoCambio",typeof(decimal));tabla.Columns.Add("EsFacturada",typeof(bool));
tabla.Rows.Add("F:1",new DateTime(2026,12,6),33900.25m,1m,true);tabla.Rows.Add("C:2",new DateTime(2026,12,6),100m,DBNull.Value,false);
using(var lector=tabla.CreateDataReader()){
 var mapear=lector.GetRowParser<OperacionReporteVentas>();lector.Read();var fila=mapear(lector);
 Check(fila.Clave=="F:1"&&fila.Fecha==new DateTime(2026,12,6)&&fila.Total==33900.25m&&fila.EsFacturada,"Dapper conserva alias e importes decimales");
 lector.Read();Check(mapear(lector).TipoCambio==null,"Dapper admite tipo de cambio histórico nulo");
}
var resumenTabla=new DataTable();resumenTabla.Columns.Add("Moneda",typeof(string));resumenTabla.Columns.Add("TotalVendido",typeof(decimal));resumenTabla.Rows.Add("SIN DOCUMENTAR",DBNull.Value);
using(var lector=resumenTabla.CreateDataReader()){var mapear=lector.GetRowParser<ResumenVentasMoneda>();lector.Read();Check(mapear(lector).TotalVendido==null,"Dapper conserva total no consolidable como nulo");}
Check(typeof(AnalisisVentasController).GetCustomAttribute<Microsoft.AspNetCore.Mvc.ResponseCacheAttribute>()!.NoStore,"reporte API no permite caché");
var validaciones=new List<System.ComponentModel.DataAnnotations.ValidationResult>();
var rangoInvalido=new AnalisisVentasFiltro{Desde=new(2026,12,1),Hasta=new(2026,1,1)};
System.ComponentModel.DataAnnotations.Validator.TryValidateObject(rangoInvalido,new System.ComponentModel.DataAnnotations.ValidationContext(rangoInvalido),validaciones,true);
Check(validaciones.Count==1&&!validaciones[0].MemberNames.Any(),"rango inválido genera un único mensaje de modelo, también en API");
var documento=new OperacionReporteVentas{Operacion="C:6",Referencia=null};
Check(documento.OrigenComercial=="—"&&documento.Operacion=="C:6","origen visual no expone ni altera la clave interna");
da.Vacio=false;var original=await da.Consultar(23,new(),true,false,default);
var antesExportar=System.Text.Json.JsonSerializer.Serialize(original);
Servicio.ExportadorAnalisisVentas.Excel(original,new());Servicio.ExportadorAnalisisVentas.Pdf(original,new());
Check(antesExportar==System.Text.Json.JsonSerializer.Serialize(original),"exportaciones no modifican operaciones, resúmenes ni filtros");
var extenso=System.Text.Json.JsonSerializer.Deserialize<AnalisisVentasResponse>(antesExportar)!;
extenso.Empresa="Empresa ficticia para revisión de presentación y exportaciones con nombres comerciales extensos";
foreach(var fila in extenso.Operaciones){fila.Cliente="Cliente ficticio con nombre extenso para verificar el ajuste de líneas, la alineación de columnas y la conservación de cada fila completa al cambiar de página.";}
var pdfExtenso=Servicio.ExportadorAnalisisVentas.Pdf(extenso,new());File.WriteAllBytes(Path.Combine(artefactos,"AnalisisVentas-extenso.pdf"),pdfExtenso);
Check(System.Text.RegularExpressions.Regex.Matches(System.Text.Encoding.Latin1.GetString(pdfExtenso),@"/Type\s*/Page\b").Count>5,"PDF con nombres extensos se pagina sin errores de distribución");
Check(PresentacionReportes.FormatoExcel("CRC").Contains("₡")&&PresentacionReportes.FormatoExcel("USD").Contains("$"),"formato monetario reutilizable por moneda");
await app.StopAsync();total+=await PruebasVentasVendedor.Ejecutar();total+=await PruebasVentasCliente.Ejecutar();total+=await PruebasAnalisisCompras.Ejecutar();total+=await PruebasExistencias.Ejecutar();total+=await PruebasPanelPrincipal.Ejecutar();total+=await PruebasBitacoraOperaciones.Ejecutar();Console.WriteLine("TOTAL="+total);

public class Usuarios:DispatchProxy
{
 protected override object? Invoke(MethodInfo? metodo,object?[]? argumentos)=>metodo!.Name=="ObtenerEmpresaUsuarioActivo"?Task.FromResult<int?>(argumentos![0] is 999?null:23):throw new NotSupportedException();
}
public sealed class Autenticacion(IOptionsMonitor<AuthenticationSchemeOptions> opciones,ILoggerFactory logger,UrlEncoder encoder):AuthenticationHandler<AuthenticationSchemeOptions>(opciones,logger,encoder)
{
 protected override Task<AuthenticateResult> HandleAuthenticateAsync(){
  if(!Request.Headers.TryGetValue("X-Rol",out var rol))return Task.FromResult(AuthenticateResult.NoResult());
  var usuario=Request.Headers["X-Usuario"].FirstOrDefault()??"17";
  var identidad=new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,usuario),new Claim(ClaimTypes.Role,rol.ToString())},Scheme.Name);
  return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identidad),Scheme.Name)));
 }
}
public sealed class Datos:IAnalisisVentasDA
{
 public int Llamadas,Empresa; public bool Exportar,Vacio;public AnalisisVentasFiltro? Filtro;
 public Task<AnalisisVentasResponse> Consultar(int empresa,AnalisisVentasFiltro filtro,bool exportar,bool soloCatalogos,CancellationToken ct){
  Llamadas++;Empresa=empresa;Filtro=filtro;Exportar=exportar;
  var datos=new AnalisisVentasResponse{Empresa="Empresa Prueba",Estados=[new(){Clave="C:7",Catalogo="Cotización",Nombre="Orden de Venta"},new(){Clave="F:9",Catalogo="Factura",Nombre="Emitida"}]};
  if(!Vacio&&!soloCatalogos){
   datos.TotalRegistros=45;datos.TotalOrdenes=44;datos.Resumen=[new(){Moneda="CRC",Ordenes=43,Facturas=2,TotalVendido=33900,ImpuestoVendido=3900},new(){Moneda="USD",Ordenes=1,TotalVendido=0,ImpuestoVendido=0}];
   var filas=Enumerable.Range(1,45).Select(i=>new OperacionReporteVentas{Clave="F:"+i,Operacion="C:"+(i==2?1:i),Numero="FAC-"+i,Referencia=i<=2?"COT-2026-001":null,Cliente="Cliente",Fecha=new(2026,1,1),Etapa=i<=2?"Facturada":"Orden de venta",Estado=i<=2?"Emitida":"Orden de Venta",Moneda=i==45?"USD":"CRC",Subtotal=i==1?10000:i==2?20000:100,Impuesto=i==2?3900:0,Total=i==1?10000:i==2?23900:100,EsFacturada=i<=2,EsOrden=true});
   datos.Operaciones=(exportar?filas:filas.Skip((filtro.Pagina-1)*filtro.TamanoPagina).Take(filtro.TamanoPagina)).ToList();
  }
  return Task.FromResult(datos);
 }
}
