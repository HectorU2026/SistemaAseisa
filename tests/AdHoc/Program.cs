using Abstracciones.Modelos;
using Abstracciones.Interfaces.DA;
using ClosedXML.Excel;
using System.Globalization;
using System.Reflection;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Servicio;
QuestPDF.Settings.License=QuestPDF.Infrastructure.LicenseType.Community;
int total=0;void Check(bool v,string n){if(!v)throw new Exception(n);Console.WriteLine("OK "+n);total++;}
var origen="VW_AdHoc_Facturas";
var nombres=new[]{"NumeroFactura","FechaEmision","FechaVencimiento","TipoFactura","CondicionVenta","TerminoPago","Cliente","IdentificacionCliente","Estado","Usuario","Moneda","Subtotal","IVA","Descuento","Total","SaldoPendiente"};
var dict=new List<DiccionarioVista>{new(){Vista=origen,Modulo="Ventas",Columnas=nombres.Select(n=>new DiccionarioColumna{Columna=n,NombreAmigable=n,TipoDato=n.StartsWith("Fecha")?"datetime2":n is "Total" or "IVA" or "Subtotal" or "Descuento" or "SaldoPendiente"?"decimal":"varchar"}).ToList()}};
var r=new AdHocRequest{Columnas=nombres.Select(n=>new AdHocColumnaRequest{Vista=origen,Columna=n}).ToList()};
var meta=PresentacionAdHoc.Columnas(r,dict);
var fila=nombres.ToDictionary(n=>n,n=>(object)"dato");fila["IdentificacionCliente"]="001234567";fila["NumeroFactura"]="FAC-000001";fila["Estado"]="Pagada";fila["Moneda"]="CRC";fila["FechaEmision"]=new DateTime(2026,12,8,23,14,11);fila["FechaVencimiento"]=new DateTime(2027,1,7);fila["Subtotal"]=95000m;fila["IVA"]=12350m;fila["Total"]=107350m;fila["SaldoPendiente"]=0m;fila["Descuento"]=null!;
var rows=new List<Dictionary<string,object>>{fila};
var salida=Path.Combine(Path.GetTempPath(),"ASEISA-AdHoc-Pruebas-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(salida);Console.WriteLine("ARTEFACTOS="+salida);
foreach(var cultura in new[]{"es-CR","en-US"}){
 CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo(cultura);
 var excel=ExportadorReporteAdHoc.Excel(rows,r,"Empresa sintética",dict);File.WriteAllBytes(Path.Combine(salida,cultura+".xlsx"),excel);
 using var libro=new XLWorkbook(new MemoryStream(excel));var h=libro.Worksheet("Reporte");
 Check(h.Row(3).CellsUsed().Count()==16,"16 columnas Excel "+cultura);
 for(int i=0;i<16;i++)Check(h.Cell(3,i+1).GetString()==meta[i].Titulo,"orden/encabezado "+i+cultura);
 Check(h.Cell(4,8).DataType==XLDataType.Text&&h.Cell(4,8).GetString()=="001234567","identificador con ceros "+cultura);
 Check(h.Cell(4,12).DataType==XLDataType.Number&&h.Cell(4,12).GetValue<decimal>()==95000,"subtotal numérico "+cultura);
 Check(h.Cell(4,2).DataType==XLDataType.DateTime,"fecha real Excel "+cultura);
 Check(h.Cell(4,14).GetString()=="—"&&h.Cell(4,16).GetValue<decimal>()==0,"nulo diferente de cero "+cultura+" descuento=["+h.Cell(4,14).GetString()+"] saldo=["+h.Cell(4,16).GetString()+"] formato="+meta[15].Formato);
 Check(h.Cell(1,1).GetString().Contains("Empresa sintética"),"empresa real parámetro "+cultura);
 Check(PresentacionAdHoc.Mostrar(JsonSerializer.SerializeToElement(107350m),meta[14],"CRC").Contains("CRC"),"importe JSON con moneda "+cultura);
 Check(!PresentacionAdHoc.Mostrar(107350m,meta[14]).Contains("CRC"),"no inventa moneda "+cultura);
 var pdf=ExportadorReporteAdHoc.Pdf(rows,r,"Empresa sintética",dict);File.WriteAllBytes(Path.Combine(salida,cultura+".pdf"),pdf);Check(pdf.Length>1000&&System.Text.Encoding.ASCII.GetString(pdf,0,4)=="%PDF","PDF 16 columnas en bloques "+cultura);
}
foreach(var vacio in new[]{true,false}){
 var datos=vacio?new List<Dictionary<string,object>>():rows;
 using var x=new XLWorkbook(new MemoryStream(ExportadorReporteAdHoc.Excel(datos,r,"Empresa sintética",dict)));
 Check(x.Worksheet("Reporte").Row(3).CellsUsed().Count()==16,"metadatos sin dependencia de filas "+vacio);
 var pdf=ExportadorReporteAdHoc.Pdf(datos,r,"Empresa sintética",dict);File.WriteAllBytes(Path.Combine(salida,vacio?"vacio.pdf":"con-datos.pdf"),pdf);Check(pdf.Length>1000,"PDF vacío válido "+vacio);
}
Check(PresentacionAdHoc.Mostrar(13m,new("p","","PorcentajeImpuesto","","decimal","porcentaje"))=="13 %","porcentaje sin multiplicar");
Check(PresentacionAdHoc.Mostrar(23.0000m,new("c","","Cantidad","","decimal","cantidad"))=="23","cantidad sin ceros innecesarios");
Check(PresentacionAdHoc.Mostrar(23.1250m,new("c","","Cantidad","","decimal","cantidad"))=="23,125","cantidad fraccionaria preservada");
Check(PresentacionAdHoc.Mostrar(new DateTime(2026,12,8,23,14,11),new("f","","FechaActualizacion","","datetime2","fechaHora"))=="08/12/2026 23:14","hora sin conversión de zona");
Check(PresentacionAdHoc.Titulo("NumeroFactura","VW_AdHoc_Ventas")=="Número de venta","semántica número venta");
Check(PresentacionAdHoc.Titulo("Estado","VW_AdHoc_CuentasPorCobrar")=="Estado del registro","estado administrativo");
var otra=new ColumnaAdHoc("Total (Ventas)","VW_AdHoc_Ventas","Total","Total venta","decimal","importe");
Check(PresentacionAdHoc.Moneda(fila,otra,meta)=="","moneda de factura no se atribuye a otra fuente");
var monedasMeta=new List<ColumnaAdHoc>{otra,new("Moneda (Ventas)","VW_AdHoc_Ventas","Moneda","Moneda","varchar","texto"),new("Moneda (Facturas)",origen,"Moneda","Moneda","varchar","texto")};
var monedasFila=new Dictionary<string,object>{{"Moneda (Ventas)","USD"},{"Moneda (Facturas)","CRC"}};
Check(PresentacionAdHoc.Moneda(monedasFila,otra,monedasMeta)=="USD","moneda por origen sin mezclar monedas");
// Referencias sintéticas informadas desde Azure: no se consultan ni alteran esos registros.
var referencias=new Dictionary<string,decimal[][]>{
 ["Contabilidad"]=[ [75000,0],[9750,0],[0,84750],[107350,0],[0,95000],[0,12350],[50000,0],[0,50000],[57350,0],[0,57350] ],
 ["Inventario"]=[ [23,15000,345000],[27,8000,216000] ],
 ["DetalleFacturas"]=[ [2,25000,50000],[3,15000,45000] ],
 ["MovimientosInventario"]=[ [5,15000,75000] ],
 ["CuentasPorCobrar"]=[ [107350,0] ], ["CuentasPorPagar"]=[ [84750,84750] ]};
foreach(var refDatos in referencias){
 var campos=refDatos.Key=="Contabilidad"?new[]{"Debe","Haber"}:refDatos.Key.Contains("Cuentas")?new[]{"MontoOriginal","SaldoPendiente"}:new[]{"Cantidad","PrecioUnitario","Total"};
 var v="VW_AdHoc_"+refDatos.Key;var req=new AdHocRequest{Columnas=campos.Select(c=>new AdHocColumnaRequest{Vista=v,Columna=c}).ToList()};
 var d=new List<DiccionarioVista>{new(){Vista=v,Modulo=refDatos.Key,Columnas=campos.Select(c=>new DiccionarioColumna{Columna=c,NombreAmigable=c,TipoDato="decimal"}).ToList()}};
 var datos=refDatos.Value.Select(a=>campos.Select((c,i)=>(c,i)).ToDictionary(x=>x.c,x=>(object)a[x.i])).ToList();
 using var libro=new XLWorkbook(new MemoryStream(ExportadorReporteAdHoc.Excel(datos,req,"Empresa sintética",d)));
 Check(libro.Worksheet("Reporte").RowsUsed().Count()-2==datos.Count,"filas conservadas "+refDatos.Key);
 for(int c=0;c<campos.Length;c++)Check(Enumerable.Range(4,datos.Count).Sum(f=>libro.Worksheet("Reporte").Cell(f,c+1).GetValue<decimal>())==refDatos.Value.Sum(a=>a[c]),"importes/cantidades sin alterar "+refDatos.Key+campos[c]);
}
Check(referencias["Contabilidad"].Sum(a=>a[0])==299450&&referencias["Contabilidad"].Sum(a=>a[1])==299450,"referencia Debe/Haber 299450");
Check(referencias["DetalleFacturas"].Sum(a=>a[2])==95000,"referencia detalle 95000");
int llamadas=0;var da=DispatchProxy.Create<IReportesDA,Proxy>();((Proxy)(object)da).Accion=(m,a)=>m.Name switch {"ObtenerDiccionarioAsync"=>Task.FromResult(dict),"EmpresaAdHoc"=>Task.FromResult("Empresa sintética"),"EjecutarAsync"=>Ejecutar((int)a![0]!),_=>throw new NotSupportedException(m.Name)};
Task<List<Dictionary<string,object>>> Ejecutar(int empresa){llamadas++;Check(empresa==23,"empresa pasa íntegra a DA");return Task.FromResult(rows);}
var flujo=new Flujo.ReportesFlujo(da);Check((await flujo.EjecutarReporteAsync(23,r)).Count==1,"flujo válido");
async Task Invalido(AdHocRequest req,string n){var prev=llamadas;try{await flujo.EjecutarReporteAsync(23,req);throw new Exception(n);}catch(ValidationException){Check(llamadas==prev,n+" antes de DA");}}
await Invalido(new(),"sin columnas");await Invalido(new(){Columnas=[r.Columnas[0],r.Columnas[0]]},"duplicada");await Invalido(new(){Columnas=[new(){Vista="dbo.USUARIO; DROP",Columna="Total"}]},"fuente manipulada");await Invalido(new(){Columnas=[new(){Vista=origen,Columna="Password"}]},"columna no permitida");await Invalido(new(){Limite=10001,Columnas=r.Columnas},"límite máximo");await Invalido(new(){Limite=0,Columnas=r.Columnas},"límite mínimo");
try{await flujo.EjecutarReporteAsync(0,r);throw new Exception("empresa");}catch(UnauthorizedAccessException){Check(true,"empresa inválida");}
var col=origen;dict[0].Columnas[0].NombreAmigable="Repetido";dict[0].Columnas[1].NombreAmigable="Repetido";await Invalido(new(){Columnas=[r.Columnas[0],r.Columnas[1]]},"alias colisionados en misma vista");
foreach(var codigo in new[]{"ADHOC_RELACION","ADHOC_DUPLICADA","ADHOC_ALIAS","ADHOC_CONFIGURACION"}){using var res=new HttpResponseMessage(System.Net.HttpStatusCode.BadRequest){Content=System.Net.Http.Json.JsonContent.Create(new{codigo})};var msg=await ASEISA.Errores.MensajesErrores.Leer(res);Check(msg!=ASEISA.Errores.MensajesErrores.Estado(400).Mensaje,"código funcional "+codigo);}
// Instantánea real en memoria: sin SQL y sin filas confiadas al navegador.
var reloj=new Reloj();var cache=new InstantaneasAdHoc(reloj);var reqSnap=new AdHocRequest{Columnas=[new(){Vista=origen,Columna="Total"}]};var datosSnap=new InstantaneasAdHoc.Datos(rows,dict,"Empresa sintética",false);
reqSnap.ConsultaId=cache.Guardar(23,17,reqSnap,datosSnap);
var capturada=cache.Leer(23,17,reqSnap);fila["Total"]=999m;
Check(PresentacionAdHoc.Valor(capturada.Filas[0]["Total"])?.ToString()=="107350","instantánea no cambia al cambiar datos de origen");
fila["Total"]=107350m;
foreach(var identidad in new[]{(24,17),(23,18)}){try{cache.Leer(identidad.Item1,identidad.Item2,reqSnap);throw new Exception("aislamiento");}catch(ValidationException){Check(true,"instantánea aislada de otro usuario/empresa");}}
reqSnap.Columnas[0].Columna="Subtotal";try{cache.Leer(23,17,reqSnap);throw new Exception("firma");}catch(ValidationException){Check(true,"configuración alterada invalida exportación");}reqSnap.Columnas[0].Columna="Total";
var identidadSnap=reqSnap.ConsultaId;reqSnap.ConsultaId="manipulado";try{cache.Leer(23,17,reqSnap);throw new Exception("token");}catch(ValidationException){Check(true,"identificador manipulado rechazado");}reqSnap.ConsultaId=identidadSnap;
using(var reserva1=cache.Exportar())using(var reserva2=cache.Exportar()){try{cache.Exportar();throw new Exception("cupo");}catch(ValidationException){Check(true,"dos exportaciones simultáneas y tercera rechazada");}}
Check(cache.Leer(23,17,reqSnap).Filas.Count==1,"lecturas simultáneas no consumen instantánea");
reloj.Ahora=reloj.Ahora.AddMinutes(6);try{cache.Leer(23,17,reqSnap);throw new Exception("caducidad");}catch(ValidationException){Check(true,"caducidad real sin reconsulta");}
try{new InstantaneasAdHoc().Leer(23,17,reqSnap);throw new Exception("reinicio");}catch(ValidationException){Check(true,"reinicio exige nueva consulta");}
var enorme=new InstantaneasAdHoc.Datos([new(){{"Texto",new string('x',InstantaneasAdHoc.MaximoEntrada+1)}}],dict,"Empresa",false);try{cache.Guardar(23,17,reqSnap,enorme);throw new Exception("memoria");}catch(ValidationException){Check(true,"límite por entrada");}
var vacia=cache.Guardar(23,17,reqSnap,new([],dict,"Empresa",false));reqSnap.ConsultaId=vacia;Check(cache.Leer(23,17,reqSnap).Filas.Count==0,"instantánea vacía exportable");
var par=new AdHocRequest{Columnas=[new(){Vista="VW_AdHoc_Facturas",Columna="Total"},new(){Vista="VW_AdHoc_DetalleFacturas",Columna="Cantidad"}]};var dpar=new List<DiccionarioVista>{new(){Vista="VW_AdHoc_Facturas",Modulo="Ventas",Columnas=[new(){Columna="Total",NombreAmigable="Total",TipoDato="decimal"}]},new(){Vista="VW_AdHoc_DetalleFacturas",Modulo="Ventas",Columnas=[new(){Columna="Cantidad",NombreAmigable="Cantidad",TipoDato="decimal"}]}};
Check(PresentacionAdHoc.Columnas(par,dpar)[0].Titulo.Contains("no sumable"),"encabezado de factura marcado no sumable por línea");
// Recorrido de controlador real: ejecutar, cambiar el origen y exportar sin volver a consultar.
foreach(var d in dict[0].Columnas)d.NombreAmigable=d.Columna;
var usuarios=DispatchProxy.Create<Abstracciones.Interfaces.Flujo.IUsuarioFlujo,Proxy>();((Proxy)(object)usuarios).Accion=(m,a)=>m.Name=="ObtenerEmpresaUsuarioActivo"?Task.FromResult<int?>(23):throw new NotSupportedException();
var http=new Microsoft.AspNetCore.Http.DefaultHttpContext{User=new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity([new(System.Security.Claims.ClaimTypes.NameIdentifier,"17"),new(System.Security.Claims.ClaimTypes.Role,"Contador")],"Prueba"))};
var controller=new API.Controllers.ReportesController(flujo,usuarios,new InstantaneasAdHoc()){ControllerContext=new(){HttpContext=http}};
var rq=new AdHocRequest{Columnas=r.Columnas};var resultado=await controller.Ejecutar(rq);Check(resultado is Microsoft.AspNetCore.Mvc.OkObjectResult,"consulta produce respuesta y cabecera de instantánea");rq.ConsultaId=http.Response.Headers["X-AdHoc-Consulta"].ToString();Check(!string.IsNullOrWhiteSpace(rq.ConsultaId),"identificador opaco generado por API");var consultasAntes=llamadas;fila["Total"]=999m;
var exportacion=(Microsoft.AspNetCore.Mvc.FileContentResult)await controller.ExportarAdHoc(rq);using(var libro=new XLWorkbook(new MemoryStream(exportacion.FileContents))){Check(libro.Worksheet("Reporte").Cell(4,15).GetValue<decimal>()==107350,"Excel conserva monto visualizado antes del cambio");}
var pdfSnapshot=(Microsoft.AspNetCore.Mvc.FileContentResult)await controller.ExportarAdHocPdf(rq);Check(pdfSnapshot.FileContents.Length>1000&&llamadas==consultasAntes,"PDF/Excel no reconsultan DA");fila["Total"]=107350m;
http.User=new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity([new(System.Security.Claims.ClaimTypes.NameIdentifier,"18"),new(System.Security.Claims.ClaimTypes.Role,"Contador")],"Prueba"));Check(await controller.ExportarAdHoc(rq) is Microsoft.AspNetCore.Mvc.BadRequestObjectResult,"controlador rechaza instantánea de otro usuario");
Console.WriteLine("TOTAL="+total);
public class Proxy:DispatchProxy {public Func<MethodInfo,object?[]?,object?> Accion=null!;protected override object? Invoke(MethodInfo? m,object?[]? a)=>Accion(m!,a);}

public sealed class Reloj:TimeProvider{public DateTimeOffset Ahora=new(2026,12,15,0,0,0,TimeSpan.Zero);public override DateTimeOffset GetUtcNow()=>Ahora;}
