using Abstracciones.Interfaces.DA;
using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using API.Controllers;
using Flujo;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Security.Claims;
internal static class PruebasPanelPrincipal{
 public static async Task<int> Ejecutar(){int n=0;void Caso(bool ok,string nombre){if(!ok)throw new Exception(nombre);n++;Console.WriteLine("OK Panel API: "+nombre);}
 var da=new PanelSimulado();var b=WebApplication.CreateBuilder(new WebApplicationOptions{EnvironmentName="Testing"});b.Configuration.Sources.Clear();b.Configuration.AddInMemoryCollection();b.WebHost.UseUrls("http://127.0.0.1:0");b.Logging.ClearProviders();b.Services.AddSingleton<IPanelPrincipalDA>(da);b.Services.AddScoped<IPanelPrincipalFlujo,PanelPrincipalFlujo>();b.Services.AddSingleton(DispatchProxy.Create<IUsuarioFlujo,Usuarios>());b.Services.AddAuthentication("Prueba").AddScheme<AuthenticationSchemeOptions,Autenticacion>("Prueba",_=>{});b.Services.AddAuthorization();b.Services.AddControllers(o=>o.Filters.Add<ASEISA.Errores.Api.FiltroErroresApi>()).AddApplicationPart(typeof(PanelPrincipalController).Assembly);
 await using var app=b.Build();app.UseMiddleware<API.Seguridad.ErroresUsuariosMiddleware>();app.UseAuthentication();app.UseAuthorization();app.MapControllers();await app.StartAsync();using var c=new HttpClient{BaseAddress=new Uri(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single())};const string ruta="/api/PanelPrincipal";
 Caso((await c.GetAsync(ruta)).StatusCode==HttpStatusCode.Unauthorized&&da.Consultas==0,"anónimo no ejecuta DA");
 foreach(var rol in new[]{"Administrador","Contador","Auxiliar","Comprador","Vendedor","Cliente"}){
  c.DefaultRequestHeaders.Remove("X-Rol");c.DefaultRequestHeaders.Add("X-Rol",rol);using var r=await c.GetAsync(ruta+"?id_empresa=999&finanzas=true&inventario=true");var d=(await r.Content.ReadFromJsonAsync<PanelPrincipalResponse>())!;var fin=rol is "Administrador" or "Contador";var inventario=rol is "Administrador" or "Comprador";
  Caso(r.IsSuccessStatusCode&&da.Empresa==23,"empresa autenticada e ignora parámetros del navegador: "+rol);
  Caso(d.Permisos.Finanzas==fin&&da.Permisos!.Finanzas==fin,"permisos financieros calculados desde identidad: "+rol);
  Caso(fin?d.VentasMes.Count==2&&d.ComprasMes.Count==1&&d.FacturasPendientes==3:d.VentasMes.Count==0&&d.ComprasMes.Count==0&&d.FacturasPendientes==null&&d.VentasSemestre.Count==0,"filtra indicadores sin ampliar autorización: "+rol);
  Caso(d.ProductosActivos==(rol=="Cliente"?null:7),"productos no autorizados permanecen nulos: "+rol);
  Caso(d.Actividad.Any(a=>a.Modulo=="Inventario")==inventario&&d.Actividad.Any(a=>a.Modulo=="Bancos")==fin,"filtra también actividad de módulos no autorizados: "+rol);
  Caso((d.EstadoInventario is not null)==(rol is "Administrador" or "Contador" or "Auxiliar"),"dona inventario sólo roles REP005: "+rol);Caso(d.Actividad.Count<=5,"máximo cinco eventos: "+rol);Caso(d.Permisos.Bitacora==fin,"acceso bitácora inicial: "+rol);
  if(fin){Caso(d.VentasSemestre.Count==12&&d.VentasSemestre.GroupBy(m=>m.Moneda).All(g=>g.Count()==6),"seis meses por moneda en contrato");Caso(d.VentasMes.Single(x=>x.Moneda=="CRC").Total==33900m&&d.VentasMes.Single(x=>x.Moneda=="USD").Total==100m,"no mezcla CRC y USD");Caso(d.FacturacionMes?.Pagadas==1&&d.FacturacionMes.Pendientes==2&&d.ComprasSemestre.Count==6,"donas y segunda serie financiera");Caso(d.ComprasMes[0].Moneda=="SIN DOCUMENTAR"&&d.ComprasMes[0].Total==null,"sin moneda no consolida importe");}
 }
 int antes=da.Consultas;c.DefaultRequestHeaders.Remove("X-Rol");c.DefaultRequestHeaders.Add("X-Rol","Superadministrador");Caso((await c.GetAsync(ruta)).StatusCode==HttpStatusCode.Forbidden&&da.Consultas==antes,"plataforma independiente sin consulta empresarial");
 c.DefaultRequestHeaders.Remove("X-Rol");c.DefaultRequestHeaders.Add("X-Rol","Administrador");c.DefaultRequestHeaders.Add("X-Usuario","999");Caso((await c.GetAsync(ruta)).StatusCode==HttpStatusCode.Unauthorized&&da.Consultas==antes,"actor sin empresa no ejecuta DA");c.DefaultRequestHeaders.Remove("X-Usuario");
 da.Fallar=true;using(var error=await c.GetAsync(ruta)){var texto=await error.Content.ReadAsStringAsync();Caso(error.StatusCode==HttpStatusCode.ServiceUnavailable,"fallo técnico mantiene 503 centralizado");Caso(!texto.Contains("dato-privado"),"sin detalles internos en errores");}da.Fallar=false;
 da.Vacio=true;var vacio=(await c.GetFromJsonAsync<PanelPrincipalResponse>(ruta))!;Caso(vacio.VentasMes.Count==0&&vacio.VentasSemestre.Count==0&&vacio.Actividad.Count==0&&vacio.ProductosActivos==0&&vacio.FacturasPendientes==0,"empresa sin movimientos distingue cero y colección vacía");
 var multirrol=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.Role,"Auxiliar"),new Claim(ClaimTypes.Role,"Contador")},"Prueba"));var permisos=PermisosPanel.Desde(multirrol);Caso(permisos.Finanzas&&permisos.Productos&&permisos.ActividadInventario,"acumulación multirrol");
 Caso(!PermisosPanel.Desde(new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.Role,"Administrador")}))).Finanzas,"claims sin autenticación no conceden permisos");
 Caso(typeof(ActividadPanel).GetProperties().Select(p=>p.Name).SequenceEqual(new[]{"Modulo","Accion","Referencia","Fecha"}),"contrato de actividad excluye valores y datos personales");
 await app.StopAsync();return n;
 }
 private sealed class PanelSimulado:IPanelPrincipalDA{
  public int Empresa,Consultas;public PermisosPanel? Permisos;public bool Fallar,Vacio;
  public Task<PanelPrincipalResponse> Consultar(int empresa,PermisosPanel permisos,CancellationToken ct){Empresa=empresa;Permisos=permisos;Consultas++;if(Fallar)throw new HttpRequestException("dato-privado",null,HttpStatusCode.ServiceUnavailable);
   var d=new PanelPrincipalResponse{Empresa="Empresa sintética",MesActual=new(2026,12,1),ProductosActivos=Vacio?0:7,FacturasPendientes=Vacio?0:3};d.FacturacionMes=new(){Pagadas=1,Pendientes=2};d.EstadoInventario=new(){ConExistencias=3,SinExistencias=2,NoInventariables=1};d.ComprasSemestre=Enumerable.Range(7,6).Select(m=>new MesVentaPanel{Moneda="CRC",Mes=new(2026,m,1),Total=m==12?113000:0}).ToList();if(!Vacio){d.VentasMes=[new(){Moneda="CRC",Total=33900,Documentos=1},new(){Moneda="USD",Total=100,Documentos=1}];d.ComprasMes=[new(){Moneda="SIN DOCUMENTAR",Total=null,Documentos=1}];d.VentasSemestre=(from moneda in new[]{"CRC","USD"} from mes in Enumerable.Range(7,6) select new MesVentaPanel{Moneda=moneda,Mes=new(2026,mes,1),Total=mes==12?100:0,Documentos=mes==12?1:0}).ToList();d.Actividad=Enumerable.Range(0,8).Select(i=>new ActividadPanel{Modulo=i%2==0?"Bancos":"Inventario",Accion="Operación registrada"}).ToList();}else{d.ComprasSemestre=[];d.FacturacionMes=new();d.EstadoInventario=new();}return Task.FromResult(d);
  }
 }
}
