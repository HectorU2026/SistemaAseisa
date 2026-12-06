using Abstracciones.Interfaces.DA;
using Abstracciones.Interfaces.Reglas;
using Abstracciones.Modelos;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.DependencyInjection;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Net;
using System.Net.Http.Json;
using Web.Pages.CuentasPorCobrar;
int total=0;void Caso(bool ok,string nombre){if(!ok)throw new Exception(nombre);Console.WriteLine("OK CxP: "+nombre);total++;}
var da=new Datos();var flujo=new Flujo.CuentasPorPagarFlujo(da);
Caso((await flujo.ObtenerEstados()).Single(e=>e.NombreEstado=="Pendiente").IdEstado==13,"catálogo conserva Pendiente 13");
foreach(var x in new (string? B,int? S,DateTime? F)[]{(null,null,null),("Proveedor",null,null),("FP-005",null,null),(null,13,null),(null,null,new(2026,12,6)),("FP-005",13,new(2026,12,6))}){await flujo.ObtenerCuentasPorPagar(8,x.B,x.S,x.F);Caso(da.Empresa==8&&da.Busqueda==x.B&&da.Estado==x.S&&da.Fecha==x.F,"flujo conserva filtro individual/combinado "+x);}
int antes=da.Listados;bool rechazo=false;try{await flujo.ObtenerCuentasPorPagar(8,null,1,null);}catch(ValidationException){rechazo=true;}Caso(rechazo&&da.Listados==antes,"Activo 1 no se admite como estado de CxP");
await flujo.ObtenerCuentasPorPagar(8," FP-005 ",null,new DateTime(2026,12,6,12,0,0));Caso(da.Busqueda=="FP-005"&&da.Fecha==new DateTime(2026,12,6),"normalización de búsqueda y fecha");
var api=new ApiFalsa();var servicios=new ServiceCollection();servicios.AddHttpClient().ConfigureHttpClientDefaults(c=>c.ConfigurePrimaryHttpMessageHandler(()=>api));using var proveedor=servicios.BuildServiceProvider();
foreach(var x in new (string? B,int? S,DateTime? F)[]{(null,null,null),("Proveedor",null,null),("FP-005",null,null),(null,13,null),(null,null,new(2026,12,6)),("FP-005",13,new(2026,12,6))}){
 var contexto=new DefaultHttpContext{RequestServices=proveedor};contexto.User=new(new ClaimsIdentity([new("Empresa","8"),new("Token","ficticio"),new(ClaimTypes.Role,"Administrador")],"Prueba"));
 var pagina=new CuentasPorPagarModel(new Config()){PageContext=new PageContext{HttpContext=contexto}};
 await pagina.OnGetAsync(x.B,x.S,x.F);var q=Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(api.Ultima!.Query);
 Caso(pagina.Estados.Single(e=>e.NombreEstado=="Pendiente").IdEstado==13&&pagina.Cuentas.Count==1&&(!x.S.HasValue?!q.ContainsKey("idEstado"):q["idEstado"]=="13")&&(x.B==null||q["busqueda"]==x.B)&&(x.F==null||q["fechaVencimiento"]=="2026-12-06"),"PageModel/HTTP conserva catálogo, Todos y filtros "+x);
}
Caso(!api.SinBearer,"catálogo y listado envían el token");
Console.WriteLine("TOTAL="+total+"; PageModel y flujo reales, HTTP/DA simulados; sin SQL ni red externa.");
sealed class Datos:ICuentasPorPagarDA{public int Empresa,Listados;public string? Busqueda;public int? Estado;public DateTime? Fecha;public Task<IEnumerable<EstadoCuentaPorPagar>> ObtenerEstados()=>Task.FromResult<IEnumerable<EstadoCuentaPorPagar>>([new(){IdEstado=13,NombreEstado="Pendiente"},new(){IdEstado=37,NombreEstado="Pagada"}]);public Task<IEnumerable<CuentaPorPagar>> ObtenerCuentasPorPagar(int e,string? b,int? s,DateTime? d){Empresa=e;Busqueda=b;Estado=s;Fecha=d;Listados++;return Task.FromResult<IEnumerable<CuentaPorPagar>>([]);}}
sealed class Config:IConfiguracion{public string ObtenerValor(string k)=>"https://api.example.invalid/api";public string ObtenerMetodo(string s,string n)=>"https://api.example.invalid/api/CuentasPorPagar/ObtenerCuentasPorPagar";}
sealed class ApiFalsa:HttpMessageHandler{public Uri? Ultima;public bool SinBearer;protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken ct){SinBearer|=req.Headers.Authorization?.Parameter!="ficticio";object datos;if(req.RequestUri!.AbsolutePath.EndsWith("/estados"))datos=new[]{new{IdEstado=13,NombreEstado="Pendiente"},new{IdEstado=37,NombreEstado="Pagada"}};else{Ultima=req.RequestUri;datos=new[]{new{IdCuentaPagar=1,ConsecutivoFactura="FP-005",Proveedor="Ficticio",Estado="Pendiente"}};}return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(datos)});}}
