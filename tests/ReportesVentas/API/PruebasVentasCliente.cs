using Abstracciones.Interfaces.DA;
using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using API.Controllers;
using ClosedXML.Excel;
using Flujo;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using Servicio;
internal static class PruebasVentasCliente
{
 public static async Task<int> Ejecutar(){
  int n=0;void Caso(bool ok,string nombre){if(!ok)throw new Exception(nombre);n++;Console.WriteLine("OK REP003: "+nombre);}
  var da=new ClientesSimulados();var b=WebApplication.CreateBuilder(new WebApplicationOptions{EnvironmentName="Testing"});b.Configuration.Sources.Clear();b.Configuration.AddInMemoryCollection();b.WebHost.UseUrls("http://127.0.0.1:0");b.Logging.ClearProviders();
  b.Services.AddSingleton<IVentasClienteDA>(da);b.Services.AddScoped<IVentasClienteFlujo,VentasClienteFlujo>();b.Services.AddSingleton(DispatchProxy.Create<IUsuarioFlujo,Usuarios>());
  b.Services.AddAuthentication("Prueba").AddScheme<AuthenticationSchemeOptions,Autenticacion>("Prueba",_=>{});b.Services.AddAuthorization();b.Services.AddControllers().AddApplicationPart(typeof(VentasClienteController).Assembly);
  await using var app=b.Build();app.UseAuthentication();app.UseAuthorization();app.MapControllers();await app.StartAsync();
  using var cliente=new HttpClient{BaseAddress=new Uri(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single())};
  const string ruta="/api/Reportes/VentasCliente";
  foreach(var sufijo in new[]{"","/Catalogos","/Excel","/Pdf"})Caso((await cliente.GetAsync(ruta+sufijo)).StatusCode==HttpStatusCode.Unauthorized,"sin sesión: "+sufijo);
  foreach(var rol in new[]{"Cliente","Vendedor","Auxiliar","Superadministrador"}){
   cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol",rol);
   foreach(var sufijo in new[]{"","/Catalogos","/Excel","/Pdf"})Caso((await cliente.GetAsync(ruta+sufijo)).StatusCode==HttpStatusCode.Forbidden,rol+" no puede consultar "+sufijo);
  }
  const string filtros="?Desde=2026-01-01&Hasta=2026-12-31&Orden=monto&Descendente=true";
  foreach(var rol in new[]{"Administrador","Contador"}){
   cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol",rol);
   var datos=(await cliente.GetFromJsonAsync<VentasClienteResponse>(ruta+filtros+"&empresa=999"))!;
   Caso(da.Empresa==23,rol+": empresa procede del usuario activo, ignora parámetro manipulable");
   Caso(datos.TotalOperaciones==4&&datos.TotalClientes==2&&datos.TotalGrupos==3,"escenario 1: agrupa facturas por cliente y moneda sin duplicar etapas");
   Caso(datos.Resumen.Single(x=>x.Moneda=="CRC").TotalVendido==56500&&datos.Resumen.Single(x=>x.Moneda=="USD").TotalVendido==100,"CRC y USD se consolidan por separado");
   Caso(datos.Grupos[0].IdCliente==1&&datos.Grupos[1].IdCliente==2,"escenario 4: mayor monto primero dentro de moneda");
   Caso(datos.Grupos.Single(x=>x.IdCliente==1&&x.Moneda=="CRC").Operaciones==2,"dos facturas del mismo cliente cuentan dos compras");
   datos=(await cliente.GetFromJsonAsync<VentasClienteResponse>(ruta+filtros+"&IdCliente=2"))!;
   Caso(datos.Grupos.All(x=>x.IdCliente==2)&&datos.Grupos.Count==1,"escenario 2: cliente específico");
   Caso(!datos.Grupos[0].Activo&&datos.Grupos[0].Estado=="Inactivo","escenario 5: historial de cliente inactivo se incluye de forma predeterminada");
  }
  var catalogo=(await cliente.GetFromJsonAsync<List<ClienteReporteItem>>(ruta+"/Catalogos?incluirInactivos=true"))!;
  Caso(catalogo.Count==3&&catalogo.Any(x=>x.IdCliente==3),"catálogo incluye cliente sin compras y no depende de facturas");
  var vacio=(await cliente.GetFromJsonAsync<VentasClienteResponse>(ruta+filtros+"&IdCliente=3"))!;Caso(vacio.TotalGrupos==0&&vacio.Grupos.Count==0,"escenario 3: cliente sin ventas devuelve vacío");
  foreach(var f in new[]{"Excel","Pdf"})Caso((await cliente.GetAsync(ruta+"/"+f+filtros+"&IdCliente=3")).StatusCode==HttpStatusCode.BadRequest,"sin compras no genera archivo "+f);
  foreach(var q in new[]{"?Desde=2026-12-31&Hasta=2026-01-01","?IdCliente=-1","?Orden=no-permitido","?Pagina=0","?TamanoPagina=101"}){
   var antes=da.Consultas;Caso((await cliente.GetAsync(ruta+q)).StatusCode==HttpStatusCode.BadRequest&&antes==da.Consultas,"filtro inválido no consulta: "+q);
  }
  var pagina=(await cliente.GetFromJsonAsync<VentasClienteResponse>(ruta+filtros+"&Pagina=2&TamanoPagina=1"))!;
  Caso(pagina.Grupos.Count==1&&pagina.TotalGrupos==3,"paginación no altera conteo ni resumen global");
  var combinado=(await cliente.GetFromJsonAsync<VentasClienteResponse>(ruta+"?Desde=2026-01-01&Hasta=2026-12-31&IdCliente=1&Busqueda=Cliente&IncluirInactivos=false&Orden=nombre&Descendente=false"))!;
  Caso(combinado.TotalClientes==1&&da.Filtro!.IdCliente==1&&da.Filtro.Busqueda=="Cliente"&&!da.Filtro.IncluirInactivos&&!da.Filtro.Descendente,"filtros combinados llegan completos");
  var rutaArtefactos=Path.Combine(Path.GetTempPath(),"ASEISA-REP003");Directory.CreateDirectory(rutaArtefactos);
  foreach(var f in new[]{"Excel","Pdf"}){
   using var respuesta=await cliente.GetAsync(ruta+"/"+f+filtros+"&Pagina=2&TamanoPagina=1");Caso(respuesta.IsSuccessStatusCode&&da.Exportar,"exporta todos los grupos independientemente de página: "+f);
   var bytes=await respuesta.Content.ReadAsByteArrayAsync();File.WriteAllBytes(Path.Combine(rutaArtefactos,"VentasCliente."+(f=="Pdf"?"pdf":"xlsx")),bytes);
   Caso(respuesta.Content.Headers.ContentDisposition!.FileNameStar!.StartsWith("VentasCliente_EmpresaPrueba_"),"nombre de archivo reporte/empresa/fecha: "+f);
   if(f=="Excel"){
    using var libro=new XLWorkbook(new MemoryStream(bytes));Caso(libro.Worksheets.Select(x=>x.Name).SequenceEqual(new[]{"Reporte","Resumen","Filtros"}),"tres hojas coherentes");
    var hoja=libro.Worksheet("Reporte");Caso(hoja.LastRowUsed()!.RowNumber()==7&&hoja.Cell(5,1).GetString()=="Cliente A", "Excel conserva todos los resultados y orden");
    Caso(hoja.Cell(5,8).GetValue<decimal>()+hoja.Cell(6,8).GetValue<decimal>()==libro.Worksheet("Resumen").Cell(5,4).GetValue<decimal>(),"detalle y resumen Excel concilian CRC");
    Caso(hoja.Cell(5,8).Style.NumberFormat.Format.Contains("₡")&&hoja.Cell(7,8).Style.NumberFormat.Format.Contains("$"),"símbolos por moneda en Excel");
    var reglas=libro.Worksheet("Filtros").RowsUsed().Single(r=>r.Cell(1).GetString()=="Reglas");Caso(reglas.Cell(2).Style.Alignment.WrapText&&reglas.Height>=66,"reglas extensas ajustan texto y altura");
   }else Caso(System.Text.Encoding.ASCII.GetString(bytes,0,4)=="%PDF","PDF real generado con plantilla institucional");
  }
  cliente.DefaultRequestHeaders.Add("X-Usuario","999");var previo=da.Consultas;Caso((await cliente.GetAsync(ruta)).StatusCode==HttpStatusCode.Unauthorized&&da.Consultas==previo,"usuario sin empresa vigente no consulta");
  Caso(CantidadReporte.Mostrar(1,"responsable","responsables")=="1 responsable"&&CantidadReporte.Mostrar(2,"responsable","responsables")=="2 responsables","concordancia compartida singular/plural");
  foreach(var reporte in new[]{"REP001","REP002"}){
   var archivo=reporte=="REP001"?ExportadorAnalisisVentas.Excel(new(){Empresa="Empresa Prueba",Operaciones=[new(){Moneda="CRC"}],Resumen=[new(){Moneda="CRC"}]},new()):ExportadorVentasVendedor.Excel(new(){Empresa="Empresa Prueba",Grupos=[new(){Vendedor="Responsable",Moneda="CRC"}],Resumen=[new(){Moneda="CRC",Vendedores=1,Operaciones=1}]},new());
   File.WriteAllBytes(Path.Combine(rutaArtefactos,reporte+"-Filtros.xlsx"),archivo);using var libro=new XLWorkbook(new MemoryStream(archivo));var reglas=libro.Worksheet("Filtros").RowsUsed().Single(r=>r.Cell(1).GetString()=="Reglas");Caso(reglas.Cell(2).Style.Alignment.WrapText&&reglas.Height>=66,reporte+": ajuste compartido de reglas");
  }
  var singular=new VentasVendedorResponse{Empresa="Empresa Prueba",TotalVendedores=1,TotalOperaciones=1,Grupos=[new(){IdVendedor=6,Vendedor="Responsable de prueba",Activo=true,Moneda="CRC",Operaciones=1,Subtotal=100,Descuento=0,Impuesto=13,TotalVendido=113}],Resumen=[new(){Moneda="CRC",Vendedores=1,Operaciones=1,TotalVendido=113,Impuesto=13}]};
  File.WriteAllBytes(Path.Combine(rutaArtefactos,"REP002-Singular.pdf"),ExportadorVentasVendedor.Pdf(singular,new()));
  var extenso=await da.Consultar(23,new(),true,false,default);var serializado=System.Text.Json.JsonSerializer.Serialize(extenso);
  ExportadorVentasCliente.Excel(extenso,new());ExportadorVentasCliente.Pdf(extenso,new());
  Caso(System.Text.Json.JsonSerializer.Serialize(extenso)==serializado,"exportación no modifica datos ni resúmenes");
  extenso.Grupos=Enumerable.Range(1,45).Select(i=>new GrupoVentasCliente{IdCliente=i,Cliente="Cliente ficticio con razón social extensa para verificar la distribución, el ajuste de texto y la paginación de los resultados número "+i,Activo=true,Moneda="CRC",Operaciones=1,Subtotal=100,Descuento=0,Impuesto=13,TotalVendido=113}).ToList();
  var largo=ExportadorVentasCliente.Pdf(extenso,new());File.WriteAllBytes(Path.Combine(rutaArtefactos,"VentasCliente-extenso.pdf"),largo);
  Caso(System.Text.RegularExpressions.Regex.Matches(System.Text.Encoding.Latin1.GetString(largo),@"/Type\s*/Page\b").Count>1,"PDF extenso pagina sin perder filas");
  await app.StopAsync();return n;
 }
 // Doble de datos, nunca ejecuta SQL. Las reglas del procedimiento se verifican aparte por SSDT/contratos.
 public sealed class ClientesSimulados:IVentasClienteDA{
  public int Empresa,Consultas;public bool Exportar;public VentasClienteFiltro? Filtro;
  private static List<ClienteReporteItem> Catalogo()=>[new(){IdCliente=1,Nombre="Cliente A",Activo=true},new(){IdCliente=2,Nombre="Cliente B",Activo=false},new(){IdCliente=3,Nombre="Cliente sin compras",Activo=true}];
  public Task<VentasClienteResponse> Consultar(int empresa,VentasClienteFiltro filtro,bool exportar,bool soloCatalogo,CancellationToken ct){
   Empresa=empresa;Consultas++;Filtro=filtro;Exportar=exportar;var resultado=new VentasClienteResponse{Empresa="Empresa Prueba",Clientes=Catalogo().Where(c=>filtro.IncluirInactivos||c.Activo).ToList()};if(soloCatalogo)return Task.FromResult(resultado);
   var grupos=new List<GrupoVentasCliente>{new(){IdCliente=1,Cliente="Cliente A",Activo=true,Moneda="CRC",Operaciones=2,Descuento=0,Subtotal=40000,Impuesto=5200,TotalVendido=45200},new(){IdCliente=2,Cliente="Cliente B",Activo=false,Moneda="CRC",Operaciones=1,Descuento=0,Subtotal=10000,Impuesto=1300,TotalVendido=11300},new(){IdCliente=1,Cliente="Cliente A",Activo=true,Moneda="USD",Operaciones=1,Descuento=0,Subtotal=100,Impuesto=0,TotalVendido=100}}.Where(g=>(!filtro.IdCliente.HasValue||g.IdCliente==filtro.IdCliente)&&(filtro.IncluirInactivos||g.Activo)&&(string.IsNullOrEmpty(filtro.Busqueda)||g.Cliente.Contains(filtro.Busqueda,StringComparison.OrdinalIgnoreCase))).ToList();
   resultado.TotalGrupos=grupos.Count;resultado.TotalClientes=grupos.Select(g=>g.IdCliente).Distinct().Count();resultado.TotalOperaciones=grupos.Sum(g=>g.Operaciones);
   resultado.Resumen=grupos.GroupBy(g=>g.Moneda).Select(g=>new ResumenVentasCliente{Moneda=g.Key,Clientes=g.Count(),Operaciones=g.Sum(x=>x.Operaciones),TotalVendido=g.Sum(x=>x.TotalVendido),Impuesto=g.Sum(x=>x.Impuesto)}).ToList();
   var orden=grupos.OrderBy(g=>g.Moneda);var ordenadas=filtro.Orden=="nombre"?(filtro.Descendente?orden.ThenByDescending(g=>g.Cliente):orden.ThenBy(g=>g.Cliente)):filtro.Orden=="operaciones"?(filtro.Descendente?orden.ThenByDescending(g=>g.Operaciones):orden.ThenBy(g=>g.Operaciones)):(filtro.Descendente?orden.ThenByDescending(g=>g.TotalVendido):orden.ThenBy(g=>g.TotalVendido));
   resultado.Grupos=(exportar?ordenadas:ordenadas.Skip((filtro.Pagina-1)*filtro.TamanoPagina).Take(filtro.TamanoPagina)).ToList();return Task.FromResult(resultado);
  }
 }
}
