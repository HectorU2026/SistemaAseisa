using Abstracciones.Interfaces.DA;
using Abstracciones.Interfaces.Flujo;
using Abstracciones.Interfaces.Servicio;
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
using System.Data;
using Dapper;
internal static class PruebasVentasVendedor
{
 public static async Task<int> Ejecutar()
 {
  int n=0;void Caso(bool ok,string nombre){if(!ok)throw new Exception(nombre);n++;Console.WriteLine("OK REP002: "+nombre);}
  var da=new VentasSimuladas();var b=WebApplication.CreateBuilder(new WebApplicationOptions{EnvironmentName="Testing"});b.Configuration.Sources.Clear();b.Configuration.AddInMemoryCollection();b.WebHost.UseUrls("http://127.0.0.1:0");b.Logging.ClearProviders();
  b.Services.AddSingleton<IVentasVendedorDA>(da);b.Services.AddScoped<IVentasVendedorFlujo,VentasVendedorFlujo>();b.Services.AddSingleton(DispatchProxy.Create<IUsuarioFlujo,Usuarios>());
  var capturaHttp=DispatchProxy.Create<ICotizacionDA,CapturaCotizacion>();b.Services.AddSingleton(capturaHttp);
  b.Services.AddSingleton(DispatchProxy.Create<IUsuarioDA,CapturaCotizacion>());b.Services.AddSingleton(DispatchProxy.Create<IEnviarCotizacion,CapturaCotizacion>());b.Services.AddScoped<ICotizacionFlujo,CotizacionFlujo>();
  b.Services.AddAuthentication("Prueba").AddScheme<AuthenticationSchemeOptions,Autenticacion>("Prueba",_=>{});b.Services.AddAuthorization();b.Services.AddControllers().AddApplicationPart(typeof(VentasVendedorController).Assembly);
  await using var app=b.Build();app.UseAuthentication();app.UseAuthorization();app.MapControllers();await app.StartAsync();
  using var cliente=new HttpClient{BaseAddress=new Uri(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single())};
  const string ruta="/api/Reportes/VentasVendedor";
  Caso((await cliente.GetAsync(ruta)).StatusCode==HttpStatusCode.Unauthorized,"sin sesión 401");
  foreach(var rol in new[]{"Vendedor","Auxiliar","Cliente","Superadministrador"}){
   cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol",rol);
   foreach(var sufijo in new[]{"","/Catalogos","/Excel","/Pdf"})Caso((await cliente.GetAsync(ruta+sufijo)).StatusCode==HttpStatusCode.Forbidden,rol+" denegado "+sufijo);
  }
  Caso(da.Consultas==0,"una denegación no ejecuta DA");
  foreach(var rol in new[]{"Administrador","Contador"}){
   cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol",rol);
   using var respuesta=await cliente.GetAsync(ruta+"?Desde=2026-01-01&Hasta=2026-12-31&IncluirInactivos=true&IdVendedor=6&Busqueda=Vendedor&Orden=operaciones&Descendente=false&Pagina=2&empresa=999");
   Caso(respuesta.IsSuccessStatusCode,rol+" consulta REP002");var datos=await respuesta.Content.ReadFromJsonAsync<VentasVendedorResponse>();
   Caso(da.Empresa==23,"empresa impuesta por identidad, no por la solicitud");
   Caso(da.Filtro!.IdVendedor==6&&da.Filtro.IncluirInactivos&&da.Filtro.Busqueda=="Vendedor"&&da.Filtro.Orden=="operaciones"&&!da.Filtro.Descendente,"filtros combinados y desempeño llegan tipados");
   Caso(datos!.Grupos.Count==5&&datos.TotalGrupos==25,"página intermedia del consolidado");
  }
  int antes=da.Consultas;
  foreach(var q in new[]{"?Desde=2026-12-31&Hasta=2026-01-01","?IdVendedor=-1","?IdVendedor=6&SinVendedor=true","?Orden=sql","?TamanoPagina=101","?Pagina=0"})Caso((await cliente.GetAsync(ruta+q)).StatusCode==HttpStatusCode.BadRequest,"filtro inválido: "+q);
  Caso(da.Consultas==antes,"validaciones previas a consulta");
  using(var cat=await cliente.GetAsync(ruta+"/Catalogos?incluirInactivos=true")){Caso(cat.IsSuccessStatusCode,"catálogo de históricos accesible a Contador");Caso(da.Filtro!.IncluirInactivos,"inactivos conservados en catálogo");}
  foreach(var formato in new[]{"Excel","Pdf"}){
   using var archivo=await cliente.GetAsync(ruta+"/"+formato+"?Pagina=2&Orden=monto&Descendente=true&IncluirInactivos=true");Caso(archivo.IsSuccessStatusCode,"exportación "+formato);Caso(da.Exportar,"exportación sin recorte de página");
   var bytes=await archivo.Content.ReadAsByteArrayAsync();var directorio=Path.Combine(Path.GetTempPath(),"ASEISA-REP002");Directory.CreateDirectory(directorio);File.WriteAllBytes(Path.Combine(directorio,"VentasVendedor."+(formato=="Pdf"?"pdf":"xlsx")),bytes);
   Caso(archivo.Content.Headers.ContentDisposition!.FileNameStar!.Contains("VentasVendedor_EmpresaPrueba_"),"nombre incluye reporte, empresa y fecha");
   if(formato=="Excel"){
    using var libro=new XLWorkbook(new MemoryStream(bytes));Caso(libro.Worksheets.Count==3&&libro.Worksheet("Reporte").LastRowUsed()!.RowNumber()==29,"Excel con todos los grupos y tres hojas");
    Caso(libro.Worksheet("Reporte").Cell(5,8).DataType==XLDataType.Number&&libro.Worksheet("Reporte").Cell(5,8).Style.NumberFormat.Format.Contains("₡"),"importes numéricos y símbolo CRC");
    Caso(libro.Worksheet("Reporte").Cell(28,8).Style.NumberFormat.Format.Contains("$"),"símbolo USD sin mezclar monedas");
    Caso(Enumerable.Range(5,23).Sum(f=>libro.Worksheet("Reporte").Cell(f,8).GetValue<decimal>())==libro.Worksheet("Resumen").Cell(5,4).GetValue<decimal>(),"detalle y resumen de CRC concilian");
   }else Caso(System.Text.Encoding.ASCII.GetString(bytes,0,4)=="%PDF","PDF real con plantilla compartida");
  }
  da.Vacio=true;var vacio=await cliente.GetFromJsonAsync<VentasVendedorResponse>(ruta+"?IdVendedor=11");Caso(vacio!.TotalGrupos==0,"escenario 3: vendedor sin ventas");
  foreach(var tipo in new[]{"Excel","Pdf"})Caso((await cliente.GetAsync(ruta+"/"+tipo)).StatusCode==HttpStatusCode.BadRequest,"sin datos no produce "+tipo);
  cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Vendedor");Caso((await cliente.GetAsync("/api/Cotizacion/Responsables")).IsSuccessStatusCode,"vendedor accede al catálogo operativo");Caso(da.Actor==17,"actor de asignación procede de la identidad");
  cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Contador");Caso((await cliente.GetAsync("/api/Cotizacion/Responsables")).StatusCode==HttpStatusCode.Forbidden,"Contador no obtiene permiso operativo por acceder al reporte");
  var captura=DispatchProxy.Create<ICotizacionDA,CapturaCotizacion>();var proxy=(CapturaCotizacion)(object)captura;
  var flujo=new CotizacionFlujo(captura,DispatchProxy.Create<IEnviarCotizacion,CapturaCotizacion>(),DispatchProxy.Create<IUsuarioDA,CapturaCotizacion>());
  CotizacionRequest Nueva()=>new(){IdCotizacion=7,IdCliente=3,NumeroCotizacion="COT-PRUEBA",FechaEmision=new(2026,1,1),IdEstado=73,IdVendedorResponsable=6,CambiarVendedor=true,Detalles=[new(){IdProducto=1,Cantidad=2,PrecioUnitario=15000,PorcentajeImpuesto=13}]};
  await flujo.RegistrarCotizacionFlujo(23,17,Nueva());Caso(proxy.Cotizacion!.IdVendedorResponsable==6,"normalización de creación conserva al responsable seleccionado");
  Caso(proxy.Cotizacion.Total==33900&&proxy.Cotizacion.Impuesto==3900,"atribución no altera cálculos de Ventas");
  await flujo.EditarCotizacionFlujo(23,17,Nueva());Caso(proxy.Cotizacion!.IdVendedorResponsable==6&&proxy.Cotizacion.CambiarVendedor,"edición conserva intención explícita de reasignación");
  cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Vendedor");
  var ajena=Nueva();ajena.IdVendedorResponsable=6;
  Caso((await cliente.PostAsJsonAsync("/api/Cotizacion/RegistrarCotizacionFlujo",ajena)).StatusCode==HttpStatusCode.Forbidden,"API rechaza creación manipulada a otro responsable");
  ajena.IdVendedorResponsable=null;Caso((await cliente.PostAsJsonAsync("/api/Cotizacion/RegistrarCotizacionFlujo",ajena)).IsSuccessStatusCode,"vendedor nuevo queda asignado a sí mismo");
  Caso(((CapturaCotizacion)(object)capturaHttp).Cotizacion!.IdVendedorResponsable==17,"identificador de responsable impuesto por servidor");
  ajena.IdVendedorResponsable=88;Caso((await cliente.PutAsJsonAsync("/api/Cotizacion/EditarCotizacionFlujo",ajena)).StatusCode==HttpStatusCode.Forbidden,"API rechaza reasignación manipulada al editar");
  cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Administrador");ajena.IdVendedorResponsable=17;
  Caso((await cliente.PostAsJsonAsync("/api/Cotizacion/RegistrarCotizacionFlujo",ajena)).IsSuccessStatusCode,"Administrador puede declarar su propia gestión comercial");
  Caso(((CapturaCotizacion)(object)capturaHttp).Cotizacion!.IdVendedorResponsable==17,"gestión propia no usa al facturador por inferencia");
  ajena.IdVendedorResponsable=null;Caso((await cliente.PostAsJsonAsync("/api/Cotizacion/RegistrarCotizacionFlujo",ajena)).StatusCode==HttpStatusCode.BadRequest,"Administrador debe elegir explícitamente responsable");
  ajena.IdVendedorResponsable=-1;Caso((await cliente.PostAsJsonAsync("/api/Cotizacion/RegistrarCotizacionFlujo",ajena)).StatusCode==HttpStatusCode.BadRequest,"identificadores inválidos se rechazan antes de persistir");
  var transicion=(CapturaCotizacion)(object)capturaHttp;
  const string aceptar="/api/Cotizacion/AvanzarCotizacionAOrdenDeVenta?idCotizacion=7";
  foreach(var rol in new[]{"Administrador","Vendedor"}){
   cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol",rol);
   transicion.SinExistencias=true;var aceptacionesAntes=transicion.Aceptaciones;
   var denegada=await cliente.PutAsync(aceptar,null);
   Caso(denegada.StatusCode==HttpStatusCode.BadRequest&&(await denegada.Content.ReadAsStringAsync()).Contains("existencias suficientes"),"falta de inventario informa el motivo para "+rol);
   Caso(transicion.Aceptaciones==aceptacionesAntes,"sin existencias no ejecuta la aceptación ni cambia responsable");
   transicion.SinExistencias=false;
   Caso((await cliente.PutAsync(aceptar,null)).IsSuccessStatusCode&&transicion.Aceptaciones==aceptacionesAntes+1,"actor "+rol+" acepta operación de otro responsable (6 frente a actor 17)");
   transicion.Empresa=99;aceptacionesAntes=transicion.Aceptaciones;
   Caso((await cliente.PutAsync(aceptar,null)).StatusCode==HttpStatusCode.Forbidden&&transicion.Aceptaciones==aceptacionesAntes,"aceptación mantiene aislamiento para "+rol);transicion.Empresa=23;
  }
  cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Cliente");
  Caso((await cliente.PutAsync(aceptar,null)).StatusCode==HttpStatusCode.Forbidden,"Cliente no puede aceptar cotizaciones");
  foreach(var rol in new[]{"Administrador","Vendedor","Contador"}){
   cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol",rol);transicion.Estado="Orden de Venta";
   var facturada=await cliente.PostAsJsonAsync("/api/Cotizacion/FacturarOrdenDeVenta/7",new Abstracciones.Modelos.Facturacion.FacturarRequest{TipoFactura="Factura",CondicionVenta="Contado",FechaFactura=new(2026,12,6)});
   Caso(facturada.IsSuccessStatusCode&&transicion.Factura!.IdUsuario==17&&transicion.Factura.IdEmpresa==23,"factura autorizada por "+rol+" distinto del vendedor responsable 6");
   var llamadas=transicion.Facturaciones;transicion.Empresa=99;
   Caso((await cliente.PostAsJsonAsync("/api/Cotizacion/FacturarOrdenDeVenta/7",new Abstracciones.Modelos.Facturacion.FacturarRequest{TipoFactura="Factura",CondicionVenta="Contado",FechaFactura=new(2026,12,6)})).StatusCode==HttpStatusCode.Forbidden&&transicion.Facturaciones==llamadas,"facturación impide otra empresa para "+rol);transicion.Empresa=23;
  }
  var tabla=new DataTable();tabla.Columns.Add("IdVendedor",typeof(int));tabla.Columns.Add("Vendedor",typeof(string));tabla.Columns.Add("Moneda",typeof(string));tabla.Columns.Add("TotalVendido",typeof(decimal));tabla.Rows.Add(DBNull.Value,"Sin vendedor identificado","CRC",100m);
  using(var lector=tabla.CreateDataReader()){var mapa=lector.GetRowParser<GrupoVentasVendedor>();lector.Read();var grupo=mapa(lector);Caso(grupo.IdVendedor==null&&grupo.Estado=="Sin atribución"&&grupo.TotalVendido==100,"Dapper conserva históricos sin responsable");}
  await app.StopAsync();return n;
 }
 public class CapturaCotizacion:DispatchProxy
 {
  public CotizacionRequest? Cotizacion;public bool SinExistencias;public int Aceptaciones,Empresa=23,Facturaciones;public string Estado="Cotización";public Abstracciones.Modelos.Facturacion.FacturarCotizacion? Factura;
  protected override object? Invoke(MethodInfo? metodo,object?[]? argumentos){if(metodo!.Name=="ObtenerEmpresaUsuarioActivo")return Task.FromResult<int?>(23);if(metodo.Name=="FacturarOrdenDeVenta"){Factura=(Abstracciones.Modelos.Facturacion.FacturarCotizacion)argumentos![0]!;Facturaciones++;return Task.FromResult<Abstracciones.Modelos.Facturacion.FacturacionResponse?>(new(){IdFactura=1,Mensaje="Factura creada"});}if(metodo.Name=="ValidarInventarioCotizacion")return Task.FromResult<IEnumerable<Abstracciones.Modelos.Servicios.FaltanteInventarioResponse>>(SinExistencias?[new(){Producto="Producto de prueba B",CantidadRequerida=2,CantidadDisponible=0}]:[]);if(metodo.Name=="AvanzarCotizacionAOrdenDeVenta"){Aceptaciones++;return Task.FromResult(1);}if(metodo.Name=="ObtenerCotizacionPorId")return Task.FromResult<CotizacionResponseDetallada?>(new(){IdCotizacion=7,IdEmpresa=Empresa,IdVendedorResponsable=6,NombreEstado=Estado});if(metodo.Name is "RegistrarCotizacion" or "EditarCotizacion"){Cotizacion=(CotizacionRequest)argumentos![2]!;return Task.FromResult(7);}throw new NotSupportedException(metodo.Name);}
 }
 public sealed class VentasSimuladas:IVentasVendedorDA
 {
  public int Consultas,Empresa,Actor;public bool Exportar,Vacio;public VentasVendedorFiltro? Filtro;
  public Task<List<ResponsableVentaItem>> Asignables(int empresa,int actor,CancellationToken ct){Empresa=empresa;Actor=actor;return Task.FromResult(new List<ResponsableVentaItem>{new(){IdUsuario=17,Nombre="Actor",Activo=true}});}
  public Task<VentasVendedorResponse> Consultar(int empresa,VentasVendedorFiltro filtro,bool exportar,bool soloCatalogo,CancellationToken ct){
   Consultas++;Empresa=empresa;Filtro=filtro;Exportar=exportar;
   var datos=new VentasVendedorResponse{Empresa="Empresa Prueba",Vendedores=[new(){IdUsuario=6,Nombre="Vendedor",Activo=true},new(){IdUsuario=11,Nombre="Inactivo",Activo=false}]};
   if(!Vacio&&!soloCatalogo){datos.TotalGrupos=25;datos.TotalVendedores=24;datos.TotalOperaciones=25;datos.SinVendedor=1;
    var grupos=Enumerable.Range(1,25).Select(i=>new GrupoVentasVendedor{IdVendedor=i==25?null:i,Vendedor=i==25?"Sin vendedor identificado":"Vendedor "+i,Activo=i!=11&&i!=25,Moneda=i<=23?"CRC":"USD",Operaciones=1,Subtotal=100,Descuento=0,Impuesto=0,TotalVendido=100});
    datos.Grupos=(exportar?grupos:grupos.Skip((filtro.Pagina-1)*filtro.TamanoPagina).Take(filtro.TamanoPagina)).ToList();
    datos.Resumen=[new(){Moneda="CRC",Vendedores=23,Operaciones=23,TotalVendido=2300,Impuesto=0},new(){Moneda="USD",Vendedores=1,Operaciones=2,TotalVendido=200,Impuesto=0}];
   }return Task.FromResult(datos);
  }
 }
}
