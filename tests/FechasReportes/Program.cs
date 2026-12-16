using Abstracciones.Modelos;
using Abstracciones.Interfaces.DA;
using Abstracciones.Interfaces.Flujo;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Net;
using ClosedXML.Excel;
using System.Reflection;
using System.ComponentModel.DataAnnotations;
using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging.Abstractions;
using ASEISA.Errores;
using ASEISA.Errores.Api;
var total=0;
void Check(bool ok,string nombre){if(!ok)throw new Exception(nombre);total++;Console.WriteLine("OK "+nombre);}
var proxy=DispatchProxy.Create<IReportesDA,Datos>();var datos=(Datos)(object)proxy;var flujo=new Flujo.ReportesFlujo(proxy);
foreach(var fecha in new DateTime?[]{null,new(1753,1,1),DateTime.Today,DateTime.Today.AddYears(1),new(9999,12,31)}){
 await flujo.ObtenerReporteCuentaPorCobrar(1,new(){FechaCorte=fecha,IdCliente=7,SoloVencidas=true});
 Check(datos.Ultimo is ReporteCuentaPorCobrarRequest r&&r.FechaCorte==fecha&&r.IdCliente==7&&r.SoloVencidas,"CxC conserva fecha/filtros "+fecha);
 await flujo.ObtenerReporteCuentaPorPagar(1,new(){FechaCorte=fecha});Check(datos.Ultimo is ReporteCuentaPorPagarRequest p&&p.FechaCorte==fecha,"CxP permite referencia "+fecha);
}
foreach(var fecha in new[]{DateTime.MinValue,new DateTime(2,12,8),new DateTime(1752,12,31)}){
 foreach(var cobrar in new[]{true,false}){var antes=datos.Llamadas;try{if(cobrar)await flujo.ObtenerReporteCuentaPorCobrar(1,new(){FechaCorte=fecha});else await flujo.ObtenerReporteCuentaPorPagar(1,new(){FechaCorte=fecha});throw new Exception("Aceptó fecha inválida");}catch(ValidationException){Check(datos.Llamadas==antes,"fecha inferior rechazada antes de DA "+fecha+" "+cobrar);}}
}
try{await flujo.ObtenerReporteCuentaPorCobrar(0,new());throw new Exception("empresa inválida");}catch(UnauthorizedAccessException){Check(true,"contexto empresarial sigue requerido");}
try{await flujo.ObtenerBalanceGeneral(1,new(){FechaCorte1=DateTime.Today.AddDays(1)});throw new Exception("futuro Balance");}catch(ValidationException){Check(true,"Balance conserva prohibición de futuro");}
foreach(var fecha in new[]{new DateTime(1752,1,1),new DateTime(2026,12,8,13,14,15)}){
 var metodo=typeof(DA.ReportesDA).GetMethod("ParametrosFecha",BindingFlags.Static|BindingFlags.NonPublic)!;
 var parametros=(DynamicParameters)metodo.Invoke(null,new object[]{new{id_empresa=23},new (string,DateTime?)[]{("fecha",fecha),("opcional",null)}})!;
 using var conexion=new SqlConnection();using var cmd=conexion.CreateCommand();
 var identity=(SqlMapper.Identity)Activator.CreateInstance(typeof(SqlMapper.Identity),BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,new object?[]{"prueba",CommandType.StoredProcedure,conexion,typeof(object),typeof(object)},null)!;
 ((SqlMapper.IDynamicParameters)parametros).AddParameters(cmd,identity);
 Check(cmd.Parameters["fecha"].SqlDbType==SqlDbType.Date&&((DateTime)cmd.Parameters["fecha"].Value)==fecha.Date,"Dapper real envía DATE sin hora ni overflow, sin conexión");
 Check(cmd.Parameters["opcional"].SqlDbType==SqlDbType.Date&&cmd.Parameters["opcional"].Value==DBNull.Value,"DATE nullable explícito");
 Check((int)cmd.Parameters["id_empresa"].Value==23,"parámetro empresa conservado");
}
var log=new Registro();var cts=new CancellationTokenSource();cts.Cancel();var contexto=new DefaultHttpContext();contexto.RequestAborted=cts.Token;contexto.Response.Body=new MemoryStream();
await RespuestaErrorApi.Escribir(contexto,MensajesErrores.Estado(500));Check(contexto.Response.Body.Length==0,"no escribe si cliente ya canceló");
cts=new();contexto=new DefaultHttpContext();contexto.RequestAborted=cts.Token;contexto.Response.Body=new CancelarEscritura(cts);
await new MiddlewareErroresApi(_=>throw new InvalidOperationException("original"),log).InvokeAsync(contexto);
Check(cts.IsCancellationRequested&&log.Tipos.Any(t=>t.Contains("InvalidOperationException")),"cancelación durante escritura conserva registro de excepción original");
contexto=new DefaultHttpContext();contexto.Response.Body=new MemoryStream();await new MiddlewareErroresApi(_=>throw new InvalidOperationException("original"),log).InvokeAsync(contexto);Check(contexto.Response.StatusCode==500&&contexto.Response.Body.Length>0,"error real sin desconexión conserva respuesta 500");
try{await RespuestaErrorApi.Escribir(new DefaultHttpContext{RequestAborted=new CancellationTokenSource().Token,Response={Body=new FalloEscritura()}},MensajesErrores.Estado(500));throw new Exception("ocultó error");}catch(OperationCanceledException){Check(true,"no oculta cancelación ajena a RequestAborted");}
// HTTP real de API, con contexto y DA sintéticos: no abre conexiones SQL.
QuestPDF.Settings.License=QuestPDF.Infrastructure.LicenseType.Community;
var builder=WebApplication.CreateBuilder();builder.Configuration.Sources.Clear();builder.Configuration.AddInMemoryCollection();builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Services.AddSingleton<IReportesFlujo>(flujo);builder.Services.AddSingleton(DispatchProxy.Create<IUsuarioFlujo,Usuarios>());
builder.Services.AddAuthentication("Prueba").AddScheme<AuthenticationSchemeOptions,Autenticacion>("Prueba",_=>{});builder.Services.AddAuthorization();builder.Services.AddControllers().AddApplicationPart(typeof(API.Controllers.ReportesController).Assembly);
await using var app=builder.Build();app.UseAuthentication();app.UseAuthorization();app.MapControllers();await app.StartAsync();
using var http=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){BaseAddress=new Uri(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single())};http.DefaultRequestHeaders.Add("Rol","Administrador");
foreach(var ruta in new[]{"ObtenerReporteCuentaPorCobrar","ObtenerReporteCuentaPorPagar","ExportarCuentasPorCobrarPdf","ExportarCuentasPorPagarPdf"}){
 foreach(var fecha in new[]{"0002-12-08","1752-12-31","2026-12-","invalida",""}){var antes=datos.Llamadas;using var respuesta=await http.GetAsync("/api/Reportes/"+ruta+"?FechaCorte="+fecha);Check(respuesta.StatusCode==HttpStatusCode.BadRequest&&datos.Llamadas==antes,"HTTP 400 antes de DA: "+ruta+" "+fecha);}
}
var futura=DateTime.Today.AddYears(1).ToString("yyyy-MM-dd");
foreach(var ruta in new[]{"ObtenerReporteCuentaPorCobrar","ObtenerReporteCuentaPorPagar"}){using var respuesta=await http.GetAsync("/api/Reportes/"+ruta+"?FechaCorte="+futura+"&idEmpresa=999");Check(respuesta.IsSuccessStatusCode&&datos.Empresa==23,"HTTP futuro usa empresa del actor, no manipulada: "+ruta);}
foreach(var fecha in new[]{"0002-12-08","2026-12-",""}){var antes=datos.Llamadas;try{await flujo.ExportarExcelAsync("cuentasporcobrar",23,new(){{"fecha_corte",fecha}});throw new Exception("fecha Excel inválida");}catch(ValidationException){Check(datos.Llamadas==antes,"Excel rechaza fecha antes de DA: "+fecha);}}
var excel=await flujo.ExportarExcelAsync("cuentasporcobrar",23,new(){{"fecha_corte",futura},{"solo_vencidas","true"},{"id_cliente","7"}});
using(var libro=new XLWorkbook(new MemoryStream(excel))){Check(libro.Worksheet("Filtros").CellsUsed().Any(c=>c.GetString().Contains(futura)),"Excel conserva referencia futura");Check(libro.Worksheets.Contains("Resumen")&&libro.Worksheets.Contains("Reporte"),"Excel conserva hojas y resumen");}
Check(datos.Ultimo is ReporteCuentaPorCobrarRequest filtro&&filtro.IdCliente==7&&filtro.SoloVencidas&&filtro.FechaCorte==DateTime.Parse(futura),"Excel respeta filtros combinados");
using(var respuesta=await http.GetAsync("/api/Reportes/ExportarCuentasPorCobrarPdf?FechaCorte="+futura+"&IdCliente=7&SoloVencidas=true")){
 var pdf=await respuesta.Content.ReadAsByteArrayAsync();Check(respuesta.IsSuccessStatusCode&&System.Text.Encoding.ASCII.GetString(pdf,0,4)=="%PDF","PDF real admite fecha futura");Check(datos.Ultimo is ReporteCuentaPorCobrarRequest pdfFiltro&&pdfFiltro.FechaCorte==DateTime.Parse(futura)&&pdfFiltro.IdCliente==7&&pdfFiltro.SoloVencidas,"PDF conserva referencia y filtros de Web/Excel");
}
// CxP: fixture sintética independiente de ASEISA_BD, misma referencia en consulta/XLSX/PDF.
datos.CxPConDatos=true;
using(var r=await http.GetAsync("/api/Reportes/ObtenerReporteCuentaPorPagar?FechaCorte=2027-02-01&SoloVencidas=true")){
 var d=await System.Net.Http.Json.HttpContentJsonExtensions.ReadFromJsonAsync<ReporteCuentaPorPagarResponse>(r.Content);Check(r.IsSuccessStatusCode&&d!.Resumen.TotalPorPagar==390302&&d.Resumen.TotalVencido==390302&&d.Resumen.TotalPorVencer==0&&d.Resumen.CantidadFacturas==5&&d.Proveedores.Count==2,"CxP fixture: 390302, cinco facturas, dos proveedores");
}
var libroPagar=await flujo.ExportarExcelAsync("cuentasporpagar",23,new(){{"fecha_corte","2027-02-01"},{"solo_vencidas","true"},{"ordenar_por","SaldoPendiente"},{"ascendente","false"}});
using(var libro=new XLWorkbook(new MemoryStream(libroPagar))){Check(libro.Worksheet("Filtros").CellsUsed().Any(c=>c.GetString().Contains("2027-02-01")),"CxP Excel conserva fecha seleccionada");Check(libro.Worksheet("Resumen").CellsUsed().Any(c=>c.TryGetValue<decimal>(out var n)&&n==390302),"CxP Excel conserva total de fixture");Check(libro.Worksheet("Reporte").RowsUsed().Count()>=6,"CxP Excel incluye las cinco facturas");}
Check(datos.Ultimo is ReporteCuentaPorPagarRequest fechaPagar&&fechaPagar.FechaCorte==new DateTime(2027,2,1)&&fechaPagar.SoloVencidas,"CxP Excel traslada referencia y vencidas al Flujo");
using(var r=await http.GetAsync("/api/Reportes/ExportarCuentasPorPagarPdf?FechaCorte=2027-02-01&SoloVencidas=true")){var pdfPagar=await r.Content.ReadAsByteArrayAsync();Check(r.IsSuccessStatusCode&&System.Text.Encoding.ASCII.GetString(pdfPagar,0,4)=="%PDF","CxP PDF compacto genera documento con fecha futura");Check(datos.Ultimo is ReporteCuentaPorPagarRequest fPagar&&fPagar.FechaCorte==new DateTime(2027,2,1)&&fPagar.SoloVencidas,"CxP PDF recibe misma referencia y filtro");}
datos.CxPConDatos=false;
var vacioPagar=await flujo.ExportarExcelAsync("cuentasporpagar",23,new(){{"fecha_corte","2027-02-01"}});Check(vacioPagar.Length>0,"CxP Excel sin registros continúa habilitado");
using(var r=await http.GetAsync("/api/Reportes/ExportarCuentasPorPagarPdf?FechaCorte=2027-02-01")){Check(r.IsSuccessStatusCode&&r.Content.Headers.ContentType?.MediaType=="application/pdf","CxP PDF sin registros continúa habilitado");}

// CxC vacío es un resultado válido en ambos formatos, con y sin moneda base documentada.
var salidaCxc=Environment.GetEnvironmentVariable("ASEISA_PRUEBA_SALIDA_CXC");
datos.CxCVacia=true;
foreach(var moneda in new string?[]{null,"CRC"}){
 datos.MonedaVacia=moneda;
 using var r=await http.GetAsync("/api/Reportes/ExportarCuentasPorCobrarPdf?FechaCorte=2026-12-14");var bytes=await r.Content.ReadAsByteArrayAsync();Check(r.IsSuccessStatusCode&&r.Content.Headers.ContentType?.MediaType=="application/pdf"&&bytes.Length>1000,"CxC PDF vacío válido, moneda "+(moneda??"no documentada"));
 if(salidaCxc!=null){Directory.CreateDirectory(salidaCxc);await File.WriteAllBytesAsync(Path.Combine(salidaCxc,"CxC-vacio-"+(moneda??"sin-moneda")+".pdf"),bytes);}
 var xlsx=await flujo.ExportarExcelAsync("cuentasporcobrar",23,new(){{"fecha_corte","2026-12-14"}});using var wbVacio=new XLWorkbook(new MemoryStream(xlsx));Check(wbVacio.Worksheets.Contains("Reporte")&&wbVacio.Worksheets.Contains("Filtros")&&wbVacio.Worksheet("Filtros").CellsUsed().Any(c=>c.GetString().Contains("2026-12-14")),"CxC Excel vacío válido con filtros y fecha");
}
datos.CxCVacia=false;

foreach(var rol in new[]{"Vendedor","Auxiliar","Comprador","Cliente"}){http.DefaultRequestHeaders.Remove("Rol");http.DefaultRequestHeaders.Add("Rol",rol);using var respuesta=await http.GetAsync("/api/Reportes/ObtenerReporteCuentaPorCobrar?FechaCorte="+futura);Check(respuesta.StatusCode==HttpStatusCode.Forbidden,"API mantiene roles: "+rol);}
await app.StopAsync();
Console.WriteLine("TOTAL="+total);
public class Datos:DispatchProxy{public bool CxCVacia;public string? MonedaVacia;
 public bool CxPConDatos;public int Llamadas;public int Empresa;public object? Ultimo;
 protected override object? Invoke(MethodInfo? m,object?[]? args){Llamadas++;Empresa=(int)args![0]!;Ultimo=args![1];if(m!.Name=="ObtenerReporteCuentaPorCobrar"&&CxCVacia){var vacio=ConsolidacionCuentasPorCobrar.Crear(Array.Empty<ReporteCuentaPorCobrarDetalle>(),((ReporteCuentaPorCobrarRequest)Ultimo).FechaCorte??DateTime.Today);vacio.Resumen.MonedaBase=MonedaVacia;return Task.FromResult(vacio);}if(m!.Name=="ObtenerReporteCuentaPorCobrar")return Task.FromResult(ConsolidacionCuentasPorCobrar.Crear(new[]{new ReporteCuentaPorCobrarDetalle{IdCuentaCobrar=1,IdFactura=1,IdCliente=7,Cliente="Cliente sintético",NumeroFactura="PRUEBA",Moneda="CRC",MontoOriginal=113000,MontoPagado=10000,SaldoPendiente=103000,FechaEmision=new(2026,1,1),FechaVencimiento=new(2026,1,31),EstadoVencimiento="Vencida",DiasAtraso=10}},((ReporteCuentaPorCobrarRequest)Ultimo).FechaCorte??DateTime.Today));if(m.Name=="ObtenerReporteCuentaPorPagar")return Task.FromResult(CxPConDatos?CarteraPagar((ReporteCuentaPorPagarRequest)Ultimo):new ReporteCuentaPorPagarResponse());throw new Exception("DA inesperado "+m.Name);}
 private static ReporteCuentaPorPagarResponse CarteraPagar(ReporteCuentaPorPagarRequest filtro){
 var fecha=(filtro.FechaCorte??DateTime.Today).Date;
 var lineas=Enumerable.Range(1,5).Select(i=>new ReporteCuentaPorPagarDetalle{IdCuentaPagar=i,IdProveedor=i<=3?1:2,Proveedor="Proveedor sintético "+(i<=3?1:2),NumeroFacturaCompra="FC-"+i,FechaEmision=new(2026,11,1),FechaVencimiento=new(2026,12,i),MontoTotal=i<=3?100000:i==4?50000:40302,SaldoPendiente=i<=3?100000:i==4?50000:40302,EstadoVencimiento=new DateTime(2026,12,i)<fecha?"Vencida":"Por Vencer",DiasAtraso=Math.Max(0,(fecha-new DateTime(2026,12,i)).Days)}).Where(x=>!filtro.SoloVencidas||x.EstadoVencimiento=="Vencida").ToList();
 return new(){Resumen=new(){FechaCorte=fecha,TotalPorPagar=lineas.Sum(x=>x.SaldoPendiente),TotalVencido=lineas.Where(x=>x.EstadoVencimiento=="Vencida").Sum(x=>x.SaldoPendiente),TotalPorVencer=lineas.Where(x=>x.EstadoVencimiento=="Por Vencer").Sum(x=>x.SaldoPendiente),CantidadFacturas=lineas.Count},Proveedores=lineas.GroupBy(x=>x.IdProveedor).Select(g=>new ReporteCuentaPorPagarProveedor{IdProveedor=g.Key,NombreProveedor=g.First().Proveedor,TotalAdeudado=g.Sum(x=>x.SaldoPendiente),TotalVencido=g.Where(x=>x.EstadoVencimiento=="Vencida").Sum(x=>x.SaldoPendiente),Facturas=g.ToList()}).ToList()};
 }

}
public class Registro:ILogger{public List<string> Tipos=new();public IDisposable? BeginScope<TState>(TState s)where TState:notnull=>null;public bool IsEnabled(LogLevel l)=>true;public void Log<TState>(LogLevel l,EventId id,TState state,Exception? ex,Func<TState,Exception?,string> formatter){Tipos.Add(formatter(state,ex));}}
public class FalloEscritura:Stream{
 public override bool CanRead=>false;public override bool CanSeek=>false;public override bool CanWrite=>true;
 public override long Length=>0;public override long Position{get=>0;set=>throw new NotSupportedException();}
 public override void Flush(){} public override int Read(byte[] b,int o,int c)=>throw new NotSupportedException();
 public override long Seek(long o,SeekOrigin s)=>throw new NotSupportedException();public override void SetLength(long v)=>throw new NotSupportedException();
 public override void Write(byte[] b,int o,int c)=>throw new OperationCanceledException();
 public override Task WriteAsync(byte[] b,int o,int c,CancellationToken ct)=>Task.FromException(new OperationCanceledException());
 public override ValueTask WriteAsync(ReadOnlyMemory<byte> b,CancellationToken ct=default)=>ValueTask.FromException(new OperationCanceledException());
}
public class CancelarEscritura(CancellationTokenSource cts):MemoryStream{public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer,CancellationToken ct=default){cts.Cancel();return ValueTask.FromCanceled(cts.Token);}}

public class Usuarios:DispatchProxy{protected override object? Invoke(MethodInfo? m,object?[]? a)=>Task.FromResult<int?>(23);}
public class Autenticacion(IOptionsMonitor<AuthenticationSchemeOptions> opciones,ILoggerFactory log,UrlEncoder encoder):AuthenticationHandler<AuthenticationSchemeOptions>(opciones,log,encoder){protected override Task<AuthenticateResult> HandleAuthenticateAsync(){var identidad=new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,"17"),new Claim(ClaimTypes.Role,Request.Headers["Rol"].ToString())},Scheme.Name);return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identidad),Scheme.Name)));}}
