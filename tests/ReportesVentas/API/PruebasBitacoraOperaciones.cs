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
using System.ComponentModel.DataAnnotations;
internal static class PruebasBitacoraOperaciones{
 public static async Task<int> Ejecutar(){int n=0;void Caso(bool ok,string nombre){if(!ok)throw new Exception(nombre);n++;Console.WriteLine("OK Bitácora API: "+nombre);}
 var da=new BitacoraSimulada();var b=WebApplication.CreateBuilder(new WebApplicationOptions{EnvironmentName="Testing"});b.Configuration.Sources.Clear();b.Configuration.AddInMemoryCollection();b.WebHost.UseUrls("http://127.0.0.1:0");b.Logging.ClearProviders();b.Services.AddSingleton<IBitacoraOperacionesDA>(da);b.Services.AddScoped<IBitacoraOperacionesFlujo,BitacoraOperacionesFlujo>();b.Services.AddSingleton(DispatchProxy.Create<IUsuarioFlujo,Usuarios>());b.Services.AddAuthentication("Prueba").AddScheme<AuthenticationSchemeOptions,Autenticacion>("Prueba",_=>{});b.Services.AddAuthorization();b.Services.AddControllers(o=>o.Filters.Add<ASEISA.Errores.Api.FiltroErroresApi>()).AddApplicationPart(typeof(BitacoraOperacionesController).Assembly);
 await using var app=b.Build();app.UseMiddleware<API.Seguridad.ErroresUsuariosMiddleware>();app.UseAuthentication();app.UseAuthorization();app.MapControllers();await app.StartAsync();using var c=new HttpClient{BaseAddress=new Uri(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single())};const string ruta="/api/BitacoraOperaciones";
 Caso((await c.GetAsync(ruta)).StatusCode==HttpStatusCode.Unauthorized&&da.Consultas==0,"anónimo sin acceso");
 foreach(var rol in new[]{"Vendedor","Auxiliar","Comprador","Cliente","Superadministrador"}){c.DefaultRequestHeaders.Remove("X-Rol");c.DefaultRequestHeaders.Add("X-Rol",rol);Caso((await c.GetAsync(ruta)).StatusCode==HttpStatusCode.Forbidden&&da.Consultas==0,"rol rechazado antes de consultar: "+rol);}
 foreach(var rol in new[]{"Administrador","Contador"}){c.DefaultRequestHeaders.Remove("X-Rol");c.DefaultRequestHeaders.Add("X-Rol",rol);using var r=await c.GetAsync(ruta+"?Desde=2026-12-01&Hasta=2026-12-07&IdUsuario=17&Modulo=Contabilidad&Operacion=Registro&Busqueda=COM&Orden=usuario&Descendente=false&Pagina=2&TamanoPagina=1&id_empresa=999&solo_finanzas=false");var d=(await r.Content.ReadFromJsonAsync<BitacoraResponse>())!;
 Caso(r.IsSuccessStatusCode&&da.Empresa==23&&da.SoloFinanzas==(rol=="Contador"),"empresa y alcance derivados de identidad: "+rol);Caso(da.Filtro!.IdUsuario==17&&da.Filtro.Modulo=="Contabilidad"&&da.Filtro.Operacion=="Registro"&&da.Filtro.Busqueda=="COM"&&da.Filtro.Desde==new DateTime(2026,12,1),"filtros combinados conservados: "+rol);Caso(d.Filas.Count==1&&d.TotalRegistros==2&&d.Filas[0].Referencia=="COM-2","ordenamiento y paginación estable: "+rol);}
 foreach(var query in new[]{"?Desde=2026-12-10&Hasta=2026-12-01","?Desde=abc","?IdUsuario=0","?Pagina=0","?TamanoPagina=101","?Orden=sql","?Busqueda="+new string('a',151)}){var antes=da.Consultas;Caso((await c.GetAsync(ruta+query)).StatusCode==HttpStatusCode.BadRequest&&antes==da.Consultas,"entrada inválida no consulta: "+query[..Math.Min(45,query.Length)]);}
 c.DefaultRequestHeaders.Add("X-Usuario","999");var llamadas=da.Consultas;Caso((await c.GetAsync(ruta)).StatusCode==HttpStatusCode.Unauthorized&&da.Consultas==llamadas,"actor sin empresa denegado");c.DefaultRequestHeaders.Remove("X-Usuario");
 using(var r=await c.GetAsync(ruta)){var json=await r.Content.ReadAsStringAsync();Caso(!json.Contains("valorAnterior")&&!json.Contains("idBitacora")&&!json.Contains("contrasena"),"proyección pública sin datos internos");}
 foreach(var metodo in new[]{HttpMethod.Post,HttpMethod.Put,HttpMethod.Delete})Caso((await c.SendAsync(new HttpRequestMessage(metodo,ruta))).StatusCode==HttpStatusCode.MethodNotAllowed,"sólo lectura: "+metodo);
 da.Fallar=true;using(var r=await c.GetAsync(ruta)){Caso(r.StatusCode==HttpStatusCode.ServiceUnavailable&&!(await r.Content.ReadAsStringAsync()).Contains("secreto-sql"),"fallo técnico centralizado sin detalles");}da.Fallar=false;da.Vacio=true;var vacio=(await c.GetFromJsonAsync<BitacoraResponse>(ruta))!;Caso(vacio.TotalRegistros==0&&vacio.Filas.Count==0,"sin resultados sin fabricar eventos");
 Caso(typeof(OperacionBitacora).GetProperties().Select(x=>x.Name).SequenceEqual(new[]{"Fecha","Usuario","Modulo","Operacion","Descripcion","Referencia"}),"contrato admite únicamente metadatos públicos");await app.StopAsync();return n;
 }
 private sealed class BitacoraSimulada:IBitacoraOperacionesDA{
  public int Consultas,Empresa;public bool SoloFinanzas,Fallar,Vacio;public BitacoraFiltro? Filtro;
  public Task<BitacoraResponse> Consultar(int empresa,bool soloFinanzas,BitacoraFiltro filtro,CancellationToken ct){Consultas++;Empresa=empresa;SoloFinanzas=soloFinanzas;Filtro=filtro;if(Fallar)throw new HttpRequestException("secreto-sql",null,HttpStatusCode.ServiceUnavailable);var d=new BitacoraResponse{Empresa="Empresa sintética",Usuarios=[new(){IdUsuario=17,Nombre="Usuario sintético"}],Modulos=["Contabilidad"],Operaciones=["Registro"]};if(!Vacio){d.TotalRegistros=2;d.Filas=[new(){Fecha=new(2026,12,7),Usuario="Usuario sintético",Modulo="Contabilidad",Operacion="Registro",Descripcion="Registro en Contabilidad",Referencia="COM-2"}];}return Task.FromResult(d);}
 }
}
