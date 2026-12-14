using Abstracciones.Modelos;
using DA; using DA.Repositorio; using Flujo; using Servicio;
using Microsoft.Data.SqlClient; using Microsoft.Extensions.Configuration;
using Dapper; using System.Data; using System.Text.RegularExpressions;
using ClosedXML.Excel; using System.Security.Cryptography; using System.Text.Json;
QuestPDF.Settings.License=QuestPDF.Infrastructure.LicenseType.Community;
int n=0; void Caso(bool ok,string msg){if(!ok)throw new Exception(msg); n++; Console.WriteLine("OK "+msg);}
var source=File.ReadAllText("ASEISA.API/DA/ReportesDA.cs");
Caso(!source.Contains("_sqlConnection.ConnectionString")&&!source.Contains("new SqlConnection"),"reportes no reconstruyen conexiones ni copian credenciales");
Caso(!source.Contains("Persist Security Info=true",StringComparison.OrdinalIgnoreCase)&&!source.Contains("MultipleActiveResultSets=true",StringComparison.OrdinalIgnoreCase),"sin habilitar persistencia de secretos ni MARS");
var text=Environment.GetEnvironmentVariable("ASEISA_PRUEBA_CONEXION_REPORTES");
if(string.IsNullOrWhiteSpace(text)){Console.WriteLine("Integración no ejecutada: requiere conexión sintética explícita en variable de entorno.");Console.WriteLine("TOTAL="+n);return;}
var b=new SqlConnectionStringBuilder(text);
var localdb=b.DataSource.StartsWith(@"np:\\.\pipe\LOCALDB#",StringComparison.OrdinalIgnoreCase);
var loopback=new[]{"localhost","127.0.0.1","."}.Any(x=>b.DataSource.Equals(x,StringComparison.OrdinalIgnoreCase)||b.DataSource.StartsWith(x+",",StringComparison.OrdinalIgnoreCase));
if(!Regex.IsMatch(b.InitialCatalog,@"^ASEISA_Cobros_Pruebas_[0-9]{14}$")||(!localdb&&!loopback)||b.PersistSecurityInfo||b.MultipleActiveResultSets)throw new Exception("Destino o condiciones de conexión sintética rechazados");
if(localdb&&!b.IntegratedSecurity)throw new Exception("LocalDB no reproduce autenticación SQL; use servidor sintético independiente");
Console.WriteLine(b.IntegratedSecurity?"LIMITACIÓN: autenticación integrada, no login SQL real.":"Modo de integración: autenticación SQL real con PersistSecurityInfo=false.");
// Credencial ficticia ignorada por autenticación integrada: comprueba ocultación sin usar secretos reales.
if(b.IntegratedSecurity){b.UserID="sintetico_ignorado";b.Password=Convert.ToHexString(RandomNumberGenerator.GetBytes(24));}
using var check=new SqlConnection(b.ConnectionString);await check.OpenAsync();
Caso(await check.ExecuteScalarAsync<int>("SELECT CASE WHEN DB_NAME() LIKE 'ASEISA[_]Cobros[_]Pruebas[_]%' THEN 1 ELSE 0 END")==1,"base sintética confirmada");
async Task<string> Huella(){var json=await check.QuerySingleAsync<string>("SELECT (SELECT id_asiento,total_debe,total_haber,id_estado,es_vigente FROM dbo.ASIENTO_CONTABLE ORDER BY id_asiento FOR JSON PATH) a,(SELECT id_factura,saldo_pendiente FROM dbo.FACTURA ORDER BY id_factura FOR JSON PATH) f,(SELECT COUNT(*) FROM dbo.PAGO_CLIENTE) p,(SELECT COUNT(*) FROM dbo.MOVIMIENTO_BANCARIO) m FOR JSON PATH,WITHOUT_ARRAY_WRAPPER");return Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(json)));}
var before=await Huella();
var conf=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{{"ConnectionStrings:BD",b.ConnectionString}}).Build();
var repo=new RepositorioDapper(conf);using var cn=repo.ObtenerRepositorio();var flujo=new ReportesFlujo(new ReportesDA(repo));
var inicio=new DateTime(2026,12,1);var fin=new DateTime(2026,12,13);
var lm=new LibroMayorRequest{IdCuentaContable=3,FechaInicio=inicio,FechaFin=fin};var ff=new FlujoEfectivoRequest{FechaInicio=inicio,FechaFin=fin};var cp=new ReporteCuentaPorPagarRequest{FechaCorte=fin};
foreach(bool abierta in new[]{false,true}){
 if(abierta)await cn.OpenAsync();else await cn.CloseAsync();
 for(int vuelta=0;vuelta<3;vuelta++){
  var mayor=await flujo.ObtenerLibroMayor(1,lm);Caso(mayor.Moneda=="CRC"&&mayor.Cuenta.SaldoFinal==0,"Mayor CxC saldo cero y CRC, ciclo "+vuelta+" abierta="+abierta);
  var bancos=await flujo.ObtenerLibroMayor(1,new(){IdCuentaContable=2,FechaInicio=inicio,FechaFin=fin});Caso(bancos.Cuenta.SaldoFinal==107350&&bancos.Moneda=="CRC","Mayor Bancos 107350");
  var fe=await flujo.ObtenerFlujoEfectivo(1,ff);Caso(fe.Moneda=="CRC"&&fe.Resumen.SaldoFinal==107350,"Flujo Efectivo y moneda después de cerrar lector");
  var cxp=await flujo.ObtenerReporteCuentaPorPagar(1,cp);Caso(cxp.Moneda=="CRC","CxP conserva moneda y consulta consecutiva");
  var bc=await flujo.ObtenerBalanceComprobacion(1,new(){FechaInicio=inicio,FechaFin=fin});Caso(bc.Moneda=="CRC"&&bc.Resumen.TotalDebitos==299450&&bc.Detalle.Count==7,"regresión Balance de Comprobación");
  var er=await flujo.ObtenerEstadoResultados(1,new(){FechaInicio1=inicio,FechaFin1=fin});Caso(er.Moneda=="CRC"&&er.Resumen.TotalIngresosActual==95000,"regresión Estado de Resultados");
  var bg=await flujo.ObtenerBalanceGeneral(1,new(){FechaCorte1=fin});Caso(bg.Moneda=="CRC"&&bg.Totales.Single(x=>x.Clasificacion=="Activo").SaldoActual==117100,"regresión Balance General");
  Caso(cn.State==(abierta?ConnectionState.Open:ConnectionState.Closed),"se conserva propiedad del ciclo de vida de conexión");
 }
}
Caso(new SqlConnectionStringBuilder(cn.ConnectionString).Password.Length==0,"SqlClient oculta la credencial después de abrir; reportes siguen operando");
Caso(!new SqlConnectionStringBuilder(cn.ConnectionString).PersistSecurityInfo&&!new SqlConnectionStringBuilder(cn.ConnectionString).MultipleActiveResultSets,"persistencia y MARS permanecen desactivados");
try{await flujo.ObtenerLibroMayor(2,lm);throw new Exception("Cuenta de otra empresa aceptada");}catch(SqlException ex)when(ex.Number==50003){Caso(true,"cuenta de otra empresa rechazada");}
Caso((await flujo.ObtenerBalanceComprobacion(2,new(){FechaInicio=inicio,FechaFin=fin})).Detalle.Count==0,"empresa 2 sin movimientos de empresa 1");
var output=Environment.GetEnvironmentVariable("ASEISA_PRUEBA_SALIDA_REPORTES")??throw new Exception("Salida temporal obligatoria");Directory.CreateDirectory(output);
foreach(var tipo in new[]{"libromayor","flujoefectivo","cuentasporpagar"}){
 var filtros=new Dictionary<string,string>{{"fecha_inicio","2026-12-01"},{"fecha_fin","2026-12-13"},{"fecha_corte","2026-12-13"},{"id_cuenta_contable","3"}};
 if(tipo=="cuentasporpagar"){filtros.Remove("fecha_inicio");filtros.Remove("fecha_fin");filtros.Remove("id_cuenta_contable");}else{filtros.Remove("fecha_corte");if(tipo=="flujoefectivo")filtros.Remove("id_cuenta_contable");}
 var bytes=await flujo.ExportarExcelAsync(tipo,1,filtros);await File.WriteAllBytesAsync(Path.Combine(output,tipo+".xlsx"),bytes);
 using var wb=new XLWorkbook(new MemoryStream(bytes));Caso(wb.Worksheets.Count==3&&wb.Worksheets.SelectMany(x=>x.CellsUsed()).Any(x=>x.GetString().Contains("CRC")),"Excel real "+tipo+" conserva moneda y hojas");
 var pdf=tipo switch{"libromayor"=>ExportadorLibroMayor.Pdf(await flujo.ObtenerLibroMayor(1,lm),lm),"flujoefectivo"=>ExportadorFlujoEfectivo.Pdf(await flujo.ObtenerFlujoEfectivo(1,ff),ff),_=>ExportadorCuentasPorPagar.Pdf(await flujo.ObtenerReporteCuentaPorPagar(1,cp),cp)};
 await File.WriteAllBytesAsync(Path.Combine(output,tipo+".pdf"),pdf);Caso(pdf.Length>1000&&System.Text.Encoding.ASCII.GetString(pdf,0,4)=="%PDF","PDF real "+tipo);
}
var api=Environment.GetEnvironmentVariable("ASEISA_PRUEBA_API_DIRECTORIO");
if(!string.IsNullOrEmpty(api))await HttpChecks.Run(api,b,Caso,output);
Caso(await Huella()==before,"sin cambios en asientos, facturas, cobros ni movimientos durante consultas/exportaciones");
Console.WriteLine("TOTAL="+n);
