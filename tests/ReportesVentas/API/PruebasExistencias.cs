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
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Dapper;
using System.Data;
internal static class PruebasExistencias{
 public static async Task<int> Ejecutar(){int n=0;void Caso(bool ok,string nombre){if(!ok)throw new Exception(nombre);n++;Console.WriteLine("OK REP005: "+nombre);}
  var da=new InventarioSimulado();var b=WebApplication.CreateBuilder(new WebApplicationOptions{EnvironmentName="Testing"});b.Configuration.Sources.Clear();b.Configuration.AddInMemoryCollection();b.WebHost.UseUrls("http://127.0.0.1:0");b.Logging.ClearProviders();b.Services.AddSingleton<IExistenciasDA>(da);b.Services.AddScoped<IExistenciasFlujo,ExistenciasFlujo>();b.Services.AddSingleton(DispatchProxy.Create<IUsuarioFlujo,Usuarios>());
  b.Services.AddAuthentication("Prueba").AddScheme<AuthenticationSchemeOptions,Autenticacion>("Prueba",_=>{});b.Services.AddAuthorization();b.Services.AddControllers().AddApplicationPart(typeof(ExistenciasController).Assembly);
  await using var app=b.Build();app.UseAuthentication();app.UseAuthorization();app.MapControllers();await app.StartAsync();using var cliente=new HttpClient{BaseAddress=new Uri(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single())};const string ruta="/api/Reportes/Existencias";
  foreach(var s in new[]{"","/Catalogos","/Excel","/Pdf"})Caso((await cliente.GetAsync(ruta+s)).StatusCode==HttpStatusCode.Unauthorized,"sin sesión "+s);
  foreach(var rol in new[]{"Vendedor","Cliente","Superadministrador"}){cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol",rol);foreach(var s in new[]{"","/Catalogos","/Excel","/Pdf"})Caso((await cliente.GetAsync(ruta+s)).StatusCode==HttpStatusCode.Forbidden,rol+" no accede a "+s);}
  foreach(var rol in new[]{"Administrador","Contador","Auxiliar"}){
   cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol",rol);var datos=(await cliente.GetFromJsonAsync<ExistenciasResponse>(ruta+"?empresa=999"))!;
   Caso(da.Empresa==23,"empresa autenticada para "+rol);Caso(datos.Resumen.TotalProductos==7&&datos.Resumen.TotalFilas==8,"E1 productos distintos y filas por bodega");
   Caso(datos.Resumen.ConExistencias==2&&datos.Resumen.SinExistencias==3&&datos.Resumen.NoAplica==2,"indicadores sin sumar productos ni unidades incompatibles");
   Caso(datos.Filas.First(x=>x.IdProducto==1).Disponible==10&&datos.Filas.First(x=>x.IdProducto==1).Reservada==3,"disponible registrado no descuenta reservas otra vez");
   Caso(datos.Filas.Where(x=>x.IdProducto==1).Select(x=>x.Costo).SequenceEqual(new decimal?[]{2.5m,7.5m}),"costos independientes por bodega sin promedio");
   var producto=(await cliente.GetFromJsonAsync<ExistenciasResponse>(ruta+"?IdProducto=1"))!;Caso(producto.Filas.Count==2&&producto.Filas.All(x=>x.IdProducto==1),"E2 filtro producto conserva sus bodegas");
   var ceros=(await cliente.GetFromJsonAsync<ExistenciasResponse>(ruta+"?SinExistencias=true"))!;Caso(ceros.Filas.Select(x=>x.IdProducto).SequenceEqual(new[]{2,6,7})&&ceros.Filas.All(x=>x.Estado=="Sin existencias"),"E3 sin registro, cero y negativo; excluye producto con saldo positivo en otra bodega");
   foreach(var tipo in new[]{"bienes","servicios","combo"}){var tipos=(await cliente.GetFromJsonAsync<ExistenciasResponse>(ruta+"?Tipo="+tipo))!;Caso(tipos.Filas.Count>0&&tipos.Filas.All(x=>x.Tipo==tipo),"E4 filtro "+tipo);}
  }
  var inicial=(await cliente.GetFromJsonAsync<ExistenciasResponse>(ruta))!;Caso(inicial.Filas.Single(x=>x.IdProducto==2).Disponible==0&&!inicial.Filas.Single(x=>x.IdProducto==2).TieneRegistro,"incluye producto sin registro real");
  Caso(inicial.Filas.Where(x=>!x.Inventariable).All(x=>x.Disponible==null&&x.Reservada==null&&x.Estado=="No aplica"),"servicios y combos no inventariables no presentan stock ficticio");
  Caso(inicial.Filas.Single(x=>x.IdProducto==5).Disponible==2,"combo inventariable usa exclusivamente su registro directo");
  Caso(inicial.Filas.Single(x=>x.IdProducto==6).Costo==null&&inicial.Filas.Single(x=>x.IdProducto==7).Costo==0,"costo desconocido se distingue de costo cero registrado");
  foreach(var saldo in new[]{15m,4m,0m}){da.Saldo=saldo;var actualizado=(await cliente.GetFromJsonAsync<ExistenciasResponse>(ruta+"?IdProducto=1"))!;Caso(actualizado.Filas.First().Disponible==saldo,"E5 lectura nueva tras cambio simulado de inventario: "+saldo);}da.Saldo=10;
  var combinado=(await cliente.GetFromJsonAsync<ExistenciasResponse>(ruta+"?IdProducto=1&IdBodega=2&Tipo=bienes&SinExistencias=true&Busqueda=A&Orden=nombre&Descendente=true"))!;
  Caso(combinado.Filas.Count==1&&combinado.Filas[0].IdBodega==2&&da.Filtro!.SinExistencias&&da.Filtro.Descendente,"filtros combinados y sin existencias en una bodega concreta");
  var sinBodega=(await cliente.GetFromJsonAsync<ExistenciasResponse>(ruta+"?IdProducto=1&IdBodega=3"))!;Caso(sinBodega.Filas.Single().Disponible==0&&!sinBodega.Filas.Single().TieneRegistro,"bodega sin registro del producto se muestra sin existencias");
  var cat=(await cliente.GetFromJsonAsync<CatalogosExistencias>(ruta+"/Catalogos"))!;Caso(cat.Productos.Count==7&&cat.Bodegas.Count==3&&cat.Tipos.SequenceEqual(new[]{"bienes","servicios","combo"}),"catálogos incluyen tipos y bodega sin registros");
  foreach(var formato in new[]{"Excel","Pdf"})Caso((await cliente.GetAsync(ruta+"/"+formato)).StatusCode==HttpStatusCode.Forbidden,"Auxiliar no exporta "+formato);
  cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Contador");
  foreach(var q in new[]{"?IdProducto=-1","?IdBodega=0","?Tipo=no-permitido","?Orden=costo","?Pagina=0","?TamanoPagina=101"}){var antes=da.Consultas;Caso((await cliente.GetAsync(ruta+q)).StatusCode==HttpStatusCode.BadRequest&&da.Consultas==antes,"filtro inválido no consulta "+q);}
  foreach(var q in new[]{"?IdProducto=999","?IdBodega=999"})foreach(var s in new[]{"","/Excel","/Pdf"})Caso((await cliente.GetAsync(ruta+s+q)).StatusCode==HttpStatusCode.BadRequest,"selección ajena rechazada en consulta/exportación: "+s+q);
  var pagina=(await cliente.GetFromJsonAsync<ExistenciasResponse>(ruta+"?Pagina=2&TamanoPagina=1&Orden=codigo"))!;Caso(pagina.Filas.Single().IdProducto==1&&pagina.Filas.Single().IdBodega==2&&pagina.Resumen.TotalFilas==8,"orden antes de paginar con conteo completo");
  var dir=Path.Combine(Path.GetTempPath(),"ASEISA-REP005");Directory.CreateDirectory(dir);
  foreach(var formato in new[]{"Excel","Pdf"}){using var archivo=await cliente.GetAsync(ruta+"/"+formato+"?Pagina=2&TamanoPagina=1&Orden=codigo");Caso(archivo.IsSuccessStatusCode&&da.Exportar,"exportación completa "+formato);var bytes=await archivo.Content.ReadAsByteArrayAsync();File.WriteAllBytes(Path.Combine(dir,"Existencias."+(formato=="Pdf"?"pdf":"xlsx")),bytes);Caso(archivo.Content.Headers.ContentDisposition!.FileNameStar!.StartsWith("Existencias_EmpresaPrueba_"),"nombre de archivo "+formato);
   if(formato=="Excel"){using var libro=new XLWorkbook(new MemoryStream(bytes));var hoja=libro.Worksheet("Reporte");Caso(libro.Worksheets.Count==3&&hoja.LastRowUsed()!.RowNumber()==12,"Excel con todos los resultados y tres hojas");Caso(hoja.Cell(5,6).GetValue<decimal>()==10&&hoja.Cell(5,7).GetValue<decimal>()==3&&hoja.Cell(5,8).GetValue<decimal>()==2.5m,"Excel conserva disponibles, reservas y costos");Caso(hoja.Cell(7,8).GetString()=="Sin costo registrado"&&hoja.Cell(8,6).GetString()=="No aplica","Excel preserva nulos y no inventariables");Caso(!hoja.Cell(5,8).Style.NumberFormat.Format.Contains("$")&&!hoja.Cell(5,8).Style.NumberFormat.Format.Contains("₡"),"costo numérico sin moneda inventada");Caso(libro.Worksheet("Resumen").Cell(5,2).GetValue<int>()==7,"resumen cuenta productos distintos");var reglas=libro.Worksheet("Filtros").RowsUsed().Single(r=>r.Cell(1).GetString()=="Reglas");Caso(reglas.Cell(2).Style.Alignment.WrapText&&reglas.Height>66,"reglas completas con ajuste de altura");}
   else Caso(System.Text.Encoding.ASCII.GetString(bytes,0,4)=="%PDF","PDF real generado");
  }
  foreach(var s in new[]{"","/Excel","/Pdf"}){var respuesta=await cliente.GetAsync(ruta+s+"?Busqueda=sin-resultados");Caso(respuesta.StatusCode==(s==""?HttpStatusCode.OK:HttpStatusCode.BadRequest),"sin resultados "+s);}
  var antesExportar=JsonSerializer.Serialize(inicial);Servicio.ExportadorExistencias.Excel(inicial,new());Servicio.ExportadorExistencias.Pdf(inicial,new());Caso(antesExportar==JsonSerializer.Serialize(inicial),"exportaciones no modifican datos ni resumen");
  var tabla=new DataTable();tabla.Columns.Add("Costo",typeof(decimal));tabla.Columns.Add("Disponible",typeof(decimal));tabla.Columns.Add("Inventariable",typeof(bool));tabla.Rows.Add(DBNull.Value,DBNull.Value,false);using(var lector=tabla.CreateDataReader()){var mapear=lector.GetRowParser<FilaExistencias>();lector.Read();Caso(mapear(lector).Costo==null&&mapear(lector).Disponible==null&&mapear(lector).Estado=="No aplica","Dapper conserva nulos sin conexión SQL");}
  inicial.Filas=Enumerable.Range(1,45).Select(i=>new FilaExistencias{IdProducto=i,Codigo="PROD-000000000"+i,Nombre="Producto ficticio de nombre extenso para comprobar los saltos de página, el ajuste de columnas y la conservación de todos los resultados "+i,Tipo="bienes",Inventariable=true,Bodega="Bodega principal",Disponible=i,Reservada=0,Costo=i==1?null:2.1234m,OrigenCosto="Bodega"}).ToList();var extenso=Servicio.ExportadorExistencias.Pdf(inicial,new());File.WriteAllBytes(Path.Combine(dir,"Existencias-extenso.pdf"),extenso);Caso(System.Text.RegularExpressions.Regex.Matches(System.Text.Encoding.Latin1.GetString(extenso),@"/Type\s*/Page\b").Count>1,"PDF extenso pagina sin errores");
  cliente.DefaultRequestHeaders.Add("X-Usuario","999");var consultas=da.Consultas;Caso((await cliente.GetAsync(ruta)).StatusCode==HttpStatusCode.Unauthorized&&consultas==da.Consultas,"usuario sin empresa vigente no consulta");
  await app.StopAsync();return n;
 }
 public sealed class InventarioSimulado:IExistenciasDA{
  public int Consultas,Empresa;public bool Exportar;public decimal Saldo=10;public ExistenciasFiltro? Filtro;
  private List<FilaExistencias> Base()=>[
   new(){IdProducto=1,Codigo="A-0001",Nombre="Bien A",Tipo="bienes",UnidadMedida="unidad",Inventariable=true,IdBodega=1,Bodega="Principal",Disponible=Saldo,Reservada=3,Costo=2.5m,OrigenCosto="Bodega",TieneRegistro=true},
   new(){IdProducto=1,Codigo="A-0001",Nombre="Bien A",Tipo="bienes",UnidadMedida="unidad",Inventariable=true,IdBodega=2,Bodega="Secundaria",Disponible=0,Reservada=0,Costo=7.5m,OrigenCosto="Bodega",TieneRegistro=true},
   new(){IdProducto=2,Codigo="B-0002",Nombre="Bien sin registro",Tipo="bienes",Inventariable=true,Bodega="Sin registro de bodega",Disponible=0,Reservada=0,OrigenCosto="Catálogo"},
   new(){IdProducto=3,Codigo="C-0003",Nombre="Servicio",Tipo="servicios",Bodega="No aplica",Costo=12,OrigenCosto="Catálogo"},
   new(){IdProducto=4,Codigo="D-0004",Nombre="Combo no inventariable",Tipo="combo",Bodega="No aplica",OrigenCosto="Catálogo"},
   new(){IdProducto=5,Codigo="E-0005",Nombre="Combo registrado",Tipo="combo",Inventariable=true,IdBodega=2,Bodega="Secundaria",Disponible=2,Reservada=0,Costo=8,OrigenCosto="Bodega",TieneRegistro=true},
   new(){IdProducto=6,Codigo="F-0006",Nombre="Bien cero",Tipo="bienes",Inventariable=true,IdBodega=1,Bodega="Principal",Disponible=0,Reservada=0,OrigenCosto="Bodega",TieneRegistro=true},
   new(){IdProducto=7,Codigo="G-0007",Nombre="Bien negativo",Tipo="bienes",Inventariable=true,IdBodega=1,Bodega="Principal",Disponible=-2,Reservada=0,Costo=0,OrigenCosto="Bodega",TieneRegistro=true}];
  public Task<ExistenciasResponse> Consultar(int empresa,ExistenciasFiltro f,bool exportar,bool soloCatalogos,CancellationToken ct){
   Consultas++;Empresa=empresa;Exportar=exportar;Filtro=f;var filas=Base();var r=new ExistenciasResponse{Empresa="Empresa Prueba",Catalogos=new(){Productos=filas.DistinctBy(x=>x.IdProducto).Select(x=>new ProductoExistenciasItem{IdProducto=x.IdProducto,Codigo=x.Codigo,Nombre=x.Nombre}).ToList(),Bodegas=[new(){IdBodega=1,Nombre="Principal"},new(){IdBodega=2,Nombre="Secundaria"},new(){IdBodega=3,Nombre="Vacía"}],Tipos=["bienes","servicios","combo"]}};
   if(soloCatalogos)return Task.FromResult(r);
   if((f.IdProducto.HasValue&&!r.Catalogos.Productos.Any(x=>x.IdProducto==f.IdProducto))||(f.IdBodega.HasValue&&!r.Catalogos.Bodegas.Any(x=>x.IdBodega==f.IdBodega)))throw new ValidationException("Seleccione productos y bodegas de su empresa.");
   if(f.IdBodega.HasValue)filas=filas.Where(x=>x.Inventariable).GroupBy(x=>x.IdProducto).Select(g=>g.FirstOrDefault(x=>x.IdBodega==f.IdBodega)??new(){IdProducto=g.Key,Codigo=g.First().Codigo,Nombre=g.First().Nombre,Tipo=g.First().Tipo,Inventariable=true,IdBodega=f.IdBodega,Bodega=r.Catalogos.Bodegas.Single(x=>x.IdBodega==f.IdBodega).Nombre,Disponible=0,Reservada=0,OrigenCosto="Catálogo"}).ToList();
   filas=filas.Where(x=>(!f.IdProducto.HasValue||x.IdProducto==f.IdProducto)&&(string.IsNullOrEmpty(f.Tipo)||x.Tipo==f.Tipo)&&(string.IsNullOrEmpty(f.Busqueda)||x.Codigo.Contains(f.Busqueda)||x.Nombre.Contains(f.Busqueda))).ToList();
   if(f.SinExistencias){var positivos=filas.Where(x=>x.Disponible>0).Select(x=>x.IdProducto).ToHashSet();filas=filas.Where(x=>x.Inventariable&&!positivos.Contains(x.IdProducto)).ToList();}
   var grupos=filas.GroupBy(x=>x.IdProducto).ToList();r.Resumen=new(){TotalFilas=filas.Count,TotalProductos=grupos.Count,ConExistencias=grupos.Count(g=>g.First().Inventariable&&g.Any(x=>x.Disponible>0)),SinExistencias=grupos.Count(g=>g.First().Inventariable&&!g.Any(x=>x.Disponible>0)),NoAplica=grupos.Count(g=>!g.First().Inventariable)};
   Func<FilaExistencias,object?> llave=f.Orden switch{"nombre"=>x=>x.Nombre,"tipo"=>x=>x.Tipo,"bodega"=>x=>x.Bodega,"disponible"=>x=>x.Disponible,_=>x=>x.Codigo};var orden=(f.Descendente?filas.OrderByDescending(llave):filas.OrderBy(llave)).ThenBy(x=>x.IdProducto).ThenBy(x=>x.IdBodega);r.Filas=(exportar?orden:orden.Skip((f.Pagina-1)*f.TamanoPagina).Take(f.TamanoPagina)).ToList();return Task.FromResult(r);
  }
 }
}
