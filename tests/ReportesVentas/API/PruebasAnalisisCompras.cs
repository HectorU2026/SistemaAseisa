using Abstracciones.Interfaces.DA;
using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using API.Controllers;
using ClosedXML.Excel;
using Flujo;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using System.Net;
using System.Net.Http.Json;
using System.Reflection;
internal static class PruebasAnalisisCompras
{
 public static async Task<int> Ejecutar(){
  int n=0;void Caso(bool ok,string nombre){if(!ok)throw new Exception(nombre);n++;Console.WriteLine("OK REP004: "+nombre);}
  var da=new ComprasSimuladas();var b=WebApplication.CreateBuilder(new WebApplicationOptions{EnvironmentName="Testing"});b.Configuration.Sources.Clear();b.Configuration.AddInMemoryCollection();b.WebHost.UseUrls("http://127.0.0.1:0");b.Logging.ClearProviders();
  b.Services.AddSingleton<IAnalisisComprasDA>(da);b.Services.AddScoped<IAnalisisComprasFlujo,AnalisisComprasFlujo>();b.Services.AddSingleton(DispatchProxy.Create<IUsuarioFlujo,Usuarios>());
  b.Services.AddAuthentication("Prueba").AddScheme<AuthenticationSchemeOptions,Autenticacion>("Prueba",_=>{});b.Services.AddAuthorization();b.Services.AddControllers().AddApplicationPart(typeof(AnalisisComprasController).Assembly);
  await using var app=b.Build();app.UseAuthentication();app.UseAuthorization();app.MapControllers();await app.StartAsync();
  using var cliente=new HttpClient{BaseAddress=new Uri(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single())};
  const string ruta="/api/Reportes/AnalisisCompras",q="?Desde=2026-01-01&Hasta=2026-12-31";
  foreach(var s in new[]{"","/Catalogos","/Excel","/Pdf"})Caso((await cliente.GetAsync(ruta+s)).StatusCode==HttpStatusCode.Unauthorized,"sin sesión "+s);
  foreach(var rol in new[]{"Cliente","Vendedor","Auxiliar","Superadministrador"}){cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol",rol);foreach(var s in new[]{"","/Catalogos","/Excel","/Pdf"})Caso((await cliente.GetAsync(ruta+s)).StatusCode==HttpStatusCode.Forbidden,rol+" sin acceso a "+s);}
  foreach(var rol in new[]{"Administrador","Contador"}){
   cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol",rol);
   var datos=(await cliente.GetFromJsonAsync<AnalisisComprasResponse>(ruta+q+"&id_empresa=999"))!;
   Caso(da.Empresa==23,"empresa obtenida del contexto para "+rol);
   Caso(datos.TotalRegistros==6&&datos.TotalOrdenes==4&&datos.Operaciones.Any(x=>x.Proveedor=="Proveedor A"),"escenario 1: órdenes, documentos y proveedor");
   Caso(datos.Resumen.Single(x=>x.Moneda=="CRC").TotalComprado==113000&&datos.Resumen.Single(x=>x.Moneda=="USD").TotalComprado==100,"monto facturado separado por moneda sin sumar solicitudes/cancelaciones");
   Caso(datos.SinMoneda==4&&datos.Resumen.Single(x=>x.Moneda=="SIN DOCUMENTAR").TotalComprado==null,"no atribuye moneda actual ni suma históricos desconocidos");
   var proveedor=(await cliente.GetFromJsonAsync<AnalisisComprasResponse>(ruta+q+"&IdProveedor=1"))!;Caso(proveedor.TotalRegistros==5&&proveedor.Operaciones.All(x=>x.IdProveedor==1),"escenario 2: proveedor específico");
   var estados=(await cliente.GetFromJsonAsync<AnalisisComprasResponse>(ruta+q+"&Estados=74&Estados=76"))!;Caso(estados.TotalRegistros==4&&estados.Operaciones.All(x=>x.IdEstado is 74 or 76),"escenario 3: múltiples estados");
   var vacio=(await cliente.GetFromJsonAsync<AnalisisComprasResponse>(ruta+"?Desde=2025-01-01&Hasta=2025-12-31"))!;Caso(vacio.TotalRegistros==0,"escenario 4: período sin órdenes");
  }
  var cat=(await cliente.GetFromJsonAsync<CatalogosComprasReporte>(ruta+"/Catalogos"))!;
  Caso(cat.Estados.Any(x=>x.IdEstado==73)&&cat.Proveedores.Any(x=>x.IdProveedor==3),"catálogos incluyen estado y proveedor sin operaciones");
  foreach(var filtro in new[]{"?Desde=2026-12-31&Hasta=2026-01-01","?IdProveedor=-1","?Estados=-1","?Pagina=0","?TamanoPagina=101","?Orden=no-permitido"}){var antes=da.Consultas;Caso((await cliente.GetAsync(ruta+filtro)).StatusCode==HttpStatusCode.BadRequest&&da.Consultas==antes,"escenario 5 y validaciones antes de consultar: "+filtro);}
  var combinados=(await cliente.GetFromJsonAsync<AnalisisComprasResponse>(ruta+q+"&IdProveedor=1&Estados=76&Busqueda=FP-CRC&Orden=total&Descendente=false"))!;
  Caso(combinados.TotalRegistros==1&&combinados.Operaciones[0].Total==113000&&da.Filtro!.Orden=="total"&&!da.Filtro.Descendente,"filtros combinados preservan la factura histórica");
  var pagina=(await cliente.GetFromJsonAsync<AnalisisComprasResponse>(ruta+q+"&TamanoPagina=1&Pagina=2&Orden=numero&Descendente=false"))!;
  Caso(pagina.Operaciones.Count==1&&pagina.Operaciones[0].Numero=="OC-2"&&pagina.TotalRegistros==6,"paginación estable con totales globales");
  foreach(var formato in new[]{"Excel","Pdf"}){
   using var resp=await cliente.GetAsync(ruta+"/"+formato+q+"&Orden=numero&Descendente=false&Pagina=2&TamanoPagina=1");Caso(resp.IsSuccessStatusCode&&da.Exportar,"exporta todas las páginas en "+formato);
   var bytes=await resp.Content.ReadAsByteArrayAsync();var salida=Path.Combine(Path.GetTempPath(),"ASEISA-REP004");Directory.CreateDirectory(salida);File.WriteAllBytes(Path.Combine(salida,"AnalisisCompras."+(formato=="Pdf"?"pdf":"xlsx")),bytes);
   Caso(resp.Content.Headers.ContentDisposition!.FileNameStar!.StartsWith("AnalisisCompras_EmpresaPrueba_"),"nombre empresa/reporte/fecha "+formato);
   if(formato=="Excel"){
    using var libro=new XLWorkbook(new MemoryStream(bytes));var hoja=libro.Worksheet("Reporte");Caso(libro.Worksheets.Count==3&&hoja.LastRowUsed()!.RowNumber()==10,"Excel Reporte, Resumen y Filtros completos");
    Caso(hoja.Cell(5,1).GetString()=="OC-1"&&hoja.Cell(10,1).GetString()=="OC-6","Excel conserva el orden seleccionado");
    Caso(hoja.Cell(8,10).GetValue<decimal>()==113000&&hoja.Cell(8,10).Style.NumberFormat.Format.Contains("₡"),"importe numérico histórico y símbolo CRC");
    Caso(hoja.Cell(9,10).Style.NumberFormat.Format.Contains("$")&&!hoja.Cell(5,10).Style.NumberFormat.Format.Contains("₡"),"USD separado e importe sin moneda sin símbolo inventado");
    Caso(libro.Worksheet("Resumen").Cell(5,4).GetValue<decimal>()==113000,"resumen coincide con compra facturada");
    var reglas=libro.Worksheet("Filtros").RowsUsed().Single(x=>x.Cell(1).GetString()=="Reglas");Caso(reglas.Cell(2).Style.Alignment.WrapText&&reglas.Height>66,"Filtros ajusta texto y altura");
   }else Caso(System.Text.Encoding.ASCII.GetString(bytes,0,4)=="%PDF","PDF real con plantilla ASEISA");
  }
  foreach(var f in new[]{"Excel","Pdf"})Caso((await cliente.GetAsync(ruta+"/"+f+"?Desde=2025-01-01&Hasta=2025-12-31")).StatusCode==HttpStatusCode.BadRequest,"no exporta datos inexistentes: "+f);
  cliente.DefaultRequestHeaders.Add("X-Usuario","999");var llamadas=da.Consultas;Caso((await cliente.GetAsync(ruta+q)).StatusCode==HttpStatusCode.Unauthorized&&da.Consultas==llamadas,"usuario sin empresa activa no accede");
  Caso(PresentacionComprasReporte.Importe(100,"SIN DOCUMENTAR")==100m.ToString("N2",System.Globalization.CultureInfo.GetCultureInfo("es-CR")),"presentación individual de moneda desconocida");
  Caso(!PresentacionComprasReporte.MostrarTarjeta(new(){Moneda="SIN DOCUMENTAR",Facturas=0})&&PresentacionComprasReporte.MostrarTarjeta(new(){Moneda="SIN DOCUMENTAR",Facturas=1}),"tarjeta sin moneda sólo se omite con cero facturas");
  Caso(PresentacionComprasReporte.MostrarTarjeta(new(){Moneda="CRC",Facturas=0}),"tarjeta de moneda documentada se conserva");
  Caso(PresentacionComprasReporte.Moneda("SIN DOCUMENTAR")=="Sin documentar","etiqueta de moneda breve en Web y PDF");
  var clases=new[]{"Facturada","Cancelada","Orden de compra","Solicitud enviada","Solicitud de cotización"}.Select(PresentacionComprasReporte.ClaseEstado).ToArray();
  Caso(clases.SequenceEqual(new[]{"rep-estado-exito","rep-estado-peligro","rep-estado-info","rep-estado-advertencia","rep-estado-neutro"}),"cinco estados con colores diferenciados");
  var muestra=await da.Consultar(23,new(){Desde=new(2026,1,1),Hasta=new(2026,12,31)},true,false,default);
  var tarjetas=Servicio.ExportadorAnalisisCompras.Indicadores(muestra);
  Caso(tarjetas.Count==3&&!tarjetas.Any(x=>x.Titulo.Contains("SIN DOCUMENTAR")),"PDF recibe sólo órdenes y monedas con tarjeta visible, sin tarjeta desconocida con cero facturas");
  Caso(tarjetas[0].Detalle.Contains("4 sin moneda histórica"),"PDF conserva indicador de documentos sin moneda");
  muestra.Resumen.Single(x=>x.Moneda=="SIN DOCUMENTAR").Facturas=1;
  Caso(Servicio.ExportadorAnalisisCompras.Indicadores(muestra).Any(x=>x.Titulo.Contains("SIN DOCUMENTAR")),"PDF conserva la tarjeta cuando existe una factura sin moneda");
  muestra=await da.Consultar(23,new(){Desde=new(2026,1,1),Hasta=new(2026,12,31),IdProveedor=1},true,false,default);
  var directorio=Path.Combine(Path.GetTempPath(),"ASEISA-REP004");
  File.WriteAllBytes(Path.Combine(directorio,"AnalisisCompras-dos-tarjetas.pdf"),Servicio.ExportadorAnalisisCompras.Pdf(muestra,new(){Desde=new(2026,1,1),Hasta=new(2026,12,31)}));
  Caso(Servicio.ExportadorAnalisisCompras.Indicadores(muestra).Count==2,"PDF con dos tarjetas para comprobar distribución a todo el ancho");
  await app.StopAsync();return n;
 }
 public sealed class ComprasSimuladas:IAnalisisComprasDA{
  public int Consultas,Empresa;public bool Exportar;public AnalisisComprasFiltro? Filtro;
  public Task<AnalisisComprasResponse> Consultar(int empresa,AnalisisComprasFiltro filtro,bool exportar,bool soloCatalogos,CancellationToken ct){
   Consultas++;Empresa=empresa;Exportar=exportar;Filtro=filtro;
   var r=new AnalisisComprasResponse{Empresa="Empresa Prueba",Estados=[new(){IdEstado=72,Nombre="Solicitud de cotización"},new(){IdEstado=73,Nombre="Solicitud enviada"},new(){IdEstado=74,Nombre="Orden de compra"},new(){IdEstado=75,Nombre="Cancelada"},new(){IdEstado=76,Nombre="Facturada"}],Proveedores=[new(){IdProveedor=1,Nombre="Proveedor A"},new(){IdProveedor=2,Nombre="Proveedor B"},new(){IdProveedor=3,Nombre="Proveedor sin operaciones"}]};
   if(soloCatalogos)return Task.FromResult(r);
   var filas=Enumerable.Range(1,6).Select(i=>new OperacionReporteCompras{IdOrden=i,Numero="OC-"+i,IdProveedor=i==5?2:1,Proveedor=i==5?"Proveedor B":"Proveedor A",Fecha=new(2026,1,i),IdEstado=i==1?72:i==2?74:i==3?75:76,Estado=i==1?"Solicitud de cotización":i==2?"Orden de compra":i==3?"Cancelada":"Facturada",Factura=i==4?"FP-CRC":i==5?"FP-USD":null,Moneda=i==4?"CRC":i==5?"USD":"SIN DOCUMENTAR",Subtotal=i==4?100000:i==5?100:1000,Descuento=0,Impuesto=i==4?13000:0,Total=i==4?113000:i==5?100:1000,EsOrden=i==2||i>=4,EsFacturada=i is 4 or 5})
    .Where(x=>x.Fecha>=filtro.Desde.Date&&x.Fecha<filtro.Hasta.Date.AddDays(1)&&(!filtro.IdProveedor.HasValue||x.IdProveedor==filtro.IdProveedor)&&(filtro.Estados.Length==0||filtro.Estados.Contains(x.IdEstado))&&(string.IsNullOrEmpty(filtro.Busqueda)||x.Proveedor.Contains(filtro.Busqueda)||x.Numero.Contains(filtro.Busqueda)||(x.Factura??"").Contains(filtro.Busqueda))).ToList();
   r.TotalRegistros=filas.Count;r.TotalOrdenes=filas.Count(x=>x.EsOrden);r.SinMoneda=filas.Count(x=>x.Moneda=="SIN DOCUMENTAR");
   r.Resumen=filas.GroupBy(x=>x.Moneda).OrderBy(x=>x.Key).Select(g=>new ResumenComprasMoneda{Moneda=g.Key,Ordenes=g.Count(x=>x.EsOrden),Facturas=g.Count(x=>x.EsFacturada),TotalComprado=g.Key=="SIN DOCUMENTAR"?null:g.Where(x=>x.EsFacturada).Sum(x=>x.Total),ImpuestoComprado=g.Key=="SIN DOCUMENTAR"?null:g.Where(x=>x.EsFacturada).Sum(x=>x.Impuesto)}).ToList();
   Func<OperacionReporteCompras,object> llave=filtro.Orden switch{"fecha"=>x=>x.Fecha,"numero"=>x=>x.Numero,"proveedor"=>x=>x.Proveedor,"estado"=>x=>x.Estado,"moneda"=>x=>x.Moneda,_=>x=>x.Total};
   var orden=filtro.Descendente?filas.OrderByDescending(llave):filas.OrderBy(llave);r.Operaciones=(exportar?orden:orden.Skip((filtro.Pagina-1)*filtro.TamanoPagina).Take(filtro.TamanoPagina)).ToList();return Task.FromResult(r);
  }
 }
}
