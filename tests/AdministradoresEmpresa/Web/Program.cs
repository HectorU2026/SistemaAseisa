using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ASEISA.Plataforma;
using Web.Pages.Plataforma;
using Web.Servicios;
using Web.Errores;
using Abstracciones.Interfaces.Reglas;
int total=0;void Caso(bool ok,string nombre){if(!ok)throw new Exception(nombre);total++;}
foreach(var ambiente in new[]{"Development","Production"}){
 var transporte=new Transporte();var captura=new Captura();var logs=new Logs();
 var b=WebApplication.CreateBuilder(new WebApplicationOptions{ApplicationName=typeof(AdministradorModel).Assembly.GetName().Name,EnvironmentName=ambiente});
 b.Configuration.Sources.Clear();b.Configuration.AddInMemoryCollection();b.Logging.ClearProviders();b.Logging.AddProvider(logs);
 b.Services.AddDataProtection().UseEphemeralDataProtectionProvider();b.Services.AddHttpContextAccessor();b.Services.AddSingleton<IConfiguracion,Config>();
 b.Services.AddTransient<ErroresHttpHandler>();b.Services.AddHttpClient<PlataformaApiService>().ConfigurePrimaryHttpMessageHandler(()=>transporte).AddHttpMessageHandler<ErroresHttpHandler>();
 b.Services.AddAuthentication("Prueba").AddScheme<AuthenticationSchemeOptions,Identidad>("Prueba",_=>{}).AddCookie();
 b.Services.AddSingleton<IAuthorizationHandler,Web.Seguridad.ManejadorPermisoPagina>();
 b.Services.AddAuthorization(o=>o.AddPolicy("SES008",p=>p.RequireAuthenticatedUser().AddRequirements(new Web.Seguridad.RequisitoPermisoPagina())));
 b.Services.AddRazorPages(o=>o.Conventions.AuthorizeFolder("/","SES008")).AddApplicationPart(typeof(AdministradorModel).Assembly).AddMvcOptions(o=>{o.Filters.Add(captura);o.Filters.Add<FiltroErroresPagina>();o.Filters.Add<FiltroPermisosPagina>();});
 await using var app=b.Build();app.UseRouting();app.UseAuthentication();app.UseAuthorization();
#pragma warning disable ASP0014
 app.UseEndpoints(e=>e.MapRazorPages());
#pragma warning restore ASP0014
 var pipeline=((IApplicationBuilder)app).Build();var cookies=new Dictionary<string,string>();var rol="Superadministrador";int numero=0;
 async Task<Respuesta> Enviar(string ruta,string metodo="GET",Dictionary<string,string>? form=null){
  using var scope=app.Services.CreateScope();var c=new DefaultHttpContext{RequestServices=scope.ServiceProvider,TraceIdentifier="diag-"+ambiente+"-"+(++numero)};
  var uri=new Uri("https://localhost:7148"+ruta);c.Request.Scheme=uri.Scheme;c.Request.Host=new HostString(uri.Host,uri.Port);c.Request.Method=metodo;c.Request.Path=uri.AbsolutePath;c.Request.QueryString=new(uri.Query);c.Request.Headers["X-Rol"]=rol;c.Response.Body=new MemoryStream();
  if(cookies.Count>0)c.Request.Headers.Cookie=string.Join("; ",cookies.Select(x=>x.Key+"="+x.Value));
  if(form!=null){using var fc=new FormUrlEncodedContent(form);var bytes=await fc.ReadAsByteArrayAsync();c.Request.ContentType="application/x-www-form-urlencoded";c.Request.ContentLength=bytes.Length;c.Request.Body=new MemoryStream(bytes);}
  var acc=scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();acc.HttpContext=c;try{await pipeline(c);}finally{acc.HttpContext=null;}
  foreach(var v in c.Response.Headers.SetCookie){if(v==null)continue;var par=v.Split(';')[0].Split('=',2);cookies[par[0]]=par[1];}
  return new(c.Response.StatusCode,Encoding.UTF8.GetString(((MemoryStream)c.Response.Body).ToArray()),c.Response.Headers.Location.ToString());
 }
 async Task<Dictionary<string,string>> Formulario(string ruta,bool editar=false){var get=await Enviar(ruta);Caso(get.Estado==200,"GET real "+ambiente);var token=Regex.Match(get.Html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");Caso(token.Success,"antiforgery emitido");var p=editar?"Edicion":"Alta";var f=new Dictionary<string,string>{{"__RequestVerificationToken",WebUtility.HtmlDecode(token.Groups[1].Value)},{p+".Nombre","María José"},{p+".PrimerApellido","Núñez"},{p+".SegundoApellido","Prueba"},{p+".Correo","sintetico@example.invalid"}};if(!editar){f[p+".TipoCliente"]="Persona física";f[p+".Identificacion"]="1-2345-6789";f[p+".Telefono"]="1234-5678";f[p+".Direccion"]="Dirección sintética";}return f;}
 const string alta="/Plataforma/Administrador/1",edita="/Plataforma/Administrador/1/10";
 var f=await Formulario(alta);var r=await Enviar(alta+"?handler=Guardar","POST",f);
 Caso(r.Estado==302&&transporte.Cambios==1,"alta sin campos inactivos");Caso(captura.Errores.Count==0,"sin errores Edicion en alta");
 Caso(transporte.UltimaRuta=="/api/Plataforma/empresas/1/administradores","empresa de ruta");Caso(transporte.Datos!.RootElement.GetProperty("nombre").GetString()=="María José","nombres compuestos y tildes");
 f=await Formulario(alta);f["IdEmpresaSeleccionada"]="3";f["Alta.IdEmpresa"]="3";f["Alta.IdRol"]="999";f["Alta.IdsRoles"]="999";f["Edicion.Correo"]="invalido";
 r=await Enviar(alta+"?handler=Guardar","POST",f);Caso(r.Estado==302&&transporte.UltimaRuta.Contains("/empresas/1/"),"empresa fija no manipulable");Caso(!transporte.Datos!.RootElement.TryGetProperty("idRol",out _)&&!transporte.Datos.RootElement.TryGetProperty("idEmpresa",out _),"sin roles/empresa del formulario en DTO");
 foreach(var prueba in new[]{("Alta.Nombre","","Ingrese el nombre"),("Alta.PrimerApellido","","Ingrese el primer apellido"),("Alta.Correo","correo-invalido","correo electrónico válido"),("Alta.Correo","","correo electrónico válido"),("Alta.Identificacion","1--2345-6789","cédula física"),("Alta.Telefono","1234","teléfono completo"),("Alta.TipoCliente","Persona jurídica","persona física"),("Alta.Direccion",new string('x',251),"250 caracteres")}){
  f=await Formulario(alta);f[prueba.Item1]=prueba.Item2;var prev=transporte.Cambios;r=await Enviar(alta+"?handler=Guardar","POST",f);
  Caso(r.Estado==200&&transporte.Cambios==prev,"alta inválida no escribe "+prueba.Item1);Caso(captura.Errores.ContainsKey(prueba.Item1)&&captura.Errores[prueba.Item1].Length==1,"error asociado y deduplicado "+prueba.Item1);Caso(WebUtility.HtmlDecode(r.Html).Contains(prueba.Item3),"mensaje español específico "+prueba.Item1);Caso(!r.Html.Contains("Revise los datos e intente nuevamente")&&!r.Html.Contains("The "),"sin genérico ni inglés");Caso(Valor(r.Html,"Alta.Correo")==f["Alta.Correo"],"conserva correo ingresado");
 }
 f=await Formulario(alta);f.Remove("__RequestVerificationToken");var antes=transporte.Cambios;r=await Enviar(alta+"?handler=Guardar","POST",f);Caso(r.Estado==400&&transporte.Cambios==antes,"antiforgery obligatorio");
 f=await Formulario(edita,true);r=await Enviar(edita+"?handler=Guardar","POST",f);Caso(r.Estado==302&&transporte.UltimoMetodo=="PUT","edición sin campos Alta");Caso(captura.Errores.Count==0,"sin validación modelo Alta inactivo");
 f=await Formulario(edita,true);f["Edicion.Correo"]="correo-invalido";antes=transporte.Cambios;r=await Enviar(edita+"?handler=Guardar","POST",f);Caso(r.Estado==200&&transporte.Cambios==antes&&captura.Errores.ContainsKey("Edicion.Correo"),"edición inválida localizada");Caso(Valor(r.Html,"Edicion.Nombre")=="María José"&&Valor(r.Html,"Edicion.Correo")=="correo-invalido","conserva edición");
 f=await Formulario(alta);transporte.Codigo="CORREO_DUPLICADO";r=await Enviar(alta+"?handler=Guardar","POST",f);Caso(r.Estado==409&&captura.Errores.ContainsKey("Alta.Correo"),"duplicidad backend bajo correo");Caso(WebUtility.HtmlDecode(r.Html).Contains("El correo electrónico ya está registrado."),"mensaje duplicidad específico");Caso(Valor(r.Html,"Alta.Nombre")=="María José","duplicado conserva valores");transporte.Codigo=null;
 f=await Formulario(edita,true);transporte.Codigo="CORREO_DUPLICADO";r=await Enviar(edita+"?handler=Guardar","POST",f);Caso(r.Estado==409&&captura.Errores.ContainsKey("Edicion.Correo"),"duplicado edición");transporte.Codigo=null;
 f=await Formulario(alta);transporte.Codigo="USUARIO_DUPLICADO";r=await Enviar(alta+"?handler=Guardar","POST",f);Caso(r.Estado==409&&WebUtility.HtmlDecode(r.Html).Contains("El nombre de usuario generado ya está registrado"),"duplicidad usuario controlada");transporte.Codigo=null;
 f=await Formulario(alta);transporte.Tecnico=true;r=await Enviar(alta+"?handler=Guardar","POST",f);Caso(r.Estado==503&&!r.Html.Contains("secreto-sintetico")&&!r.Html.Contains("SqlClient"),"error técnico saneado");transporte.Tecnico=false;
 foreach(var idEmpresa in new[]{"2","999","no-entero",""}){f=await Formulario("/Plataforma/Administrador");f["IdEmpresaSeleccionada"]=idEmpresa;antes=transporte.Cambios;r=await Enviar("/Plataforma/Administrador?handler=Guardar","POST",f);Caso(r.Estado==200&&transporte.Cambios==antes&&captura.Errores.ContainsKey("IdEmpresaSeleccionada"),"empresa inválida rechazada "+idEmpresa);}
 f=await Formulario("/Plataforma/Administrador");f["IdEmpresaSeleccionada"]="1";r=await Enviar("/Plataforma/Administrador?handler=Guardar","POST",f);Caso(r.Estado==302,"alta general válida");
 f=await Formulario(edita,true);antes=transporte.Cambios;r=await Enviar("/Plataforma/Administrador/1/30?handler=Guardar","POST",f);Caso(r.Estado==404&&transporte.Cambios==antes,"usuario de otra empresa no editable");
 foreach(var noAutorizado in new[]{"Administrador","Cliente",""}){f=await Formulario(alta);rol=noAutorizado;antes=transporte.Cambios;r=await Enviar(alta+"?handler=Guardar","POST",f);Caso(r.Estado==(rol==""?401:403)&&transporte.Cambios==antes,"acceso directo denegado "+rol);rol="Superadministrador";}
 f=await Formulario(edita,true);var accion=new Dictionary<string,string>{{"__RequestVerificationToken",f["__RequestVerificationToken"]},{"accion","enlace"}};r=await Enviar(edita+"?handler=Accion","POST",accion);Caso(r.Estado==302,"acción sin validaciones de formularios inactivos");
 f=await Formulario(edita,true);accion=new(){{"__RequestVerificationToken",f["__RequestVerificationToken"]},{"accion","estado"},{"activo","no-bool"}};antes=transporte.Cambios;r=await Enviar(edita+"?handler=Accion","POST",accion);Caso(r.Estado==200&&transporte.Cambios==antes&&captura.Errores.ContainsKey("activo"),"acción conserva errores de binding, no limpia ModelState");
 f=await Formulario(alta);f["Alta.Nombre"]="DatoPrivadoSintetico";f["Alta.Correo"]="secreto-sintetico";f["Alta.Password"]="password-no-registrar";await Enviar(alta+"?handler=Guardar","POST",f);
 Caso(logs.Registros.Count>0,"logs de validación presentes");foreach(var log in logs.Registros){Caso(log.Keys.OrderBy(x=>x).SequenceEqual(new[]{"Cantidad","Claves","Handler","Referencia"}.OrderBy(x=>x)),"sólo cuatro campos estructurados");var texto=string.Join("|",log.Values);Caso(!texto.Contains("DatoPrivadoSintetico")&&!texto.Contains("secreto-sintetico")&&!texto.Contains("password-no-registrar")&&!texto.Contains("sintetico@example.invalid")&&!texto.Contains("sintetico-bearer"),"log sin valores sensibles");}
 Console.WriteLine("AMBIENTE="+ambiente+"; peticiones Razor="+numero);
}
Console.WriteLine("TOTAL="+total);
static string Valor(string html,string nombre){var input=Regex.Matches(html,"<input\\b[^>]*>").Select(x=>x.Value).FirstOrDefault(x=>x.Contains("name=\""+nombre+"\""));return input==null?"":WebUtility.HtmlDecode(Regex.Match(input,"value=\"([^\"]*)\"").Groups[1].Value);}
record Respuesta(int Estado,string Html,string Destino);
public sealed class Config:IConfiguracion{public string ObtenerMetodo(string s,string n)=>throw new NotSupportedException();public string ObtenerValor(string k)=>"https://api-sintetica.invalid/api";}
public sealed class Transporte:HttpMessageHandler{
 public int Cambios;public string? Codigo;public bool Tecnico;public string UltimaRuta="",UltimoMetodo="";public JsonDocument? Datos;
 protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r,CancellationToken ct){
  if(r.RequestUri!.Host!="api-sintetica.invalid")throw new Exception("Destino externo prohibido");
  if(r.Method==HttpMethod.Get){var empresas=new List<EmpresaPlataforma>{new(){IdEmpresa=1,RazonSocial="Empresa sintética",Estado="Activo"},new(){IdEmpresa=2,RazonSocial="Inactiva",Estado="Inactivo"},new(){IdEmpresa=3,RazonSocial="Otra",Estado="Activo"}};var admins=new List<AdministradorPlataforma>{new(){IdUsuario=10,IdEmpresa=1,Nombre="Persona",PrimerApellido="Prueba",Correo="persona@example.invalid",Estado="Activo"},new(){IdUsuario=30,IdEmpresa=3,Nombre="Otra",PrimerApellido="Empresa",Correo="otra@example.invalid",Estado="Activo"}};if(r.RequestUri.Query.Contains("empresa=")){var id=int.Parse(r.RequestUri.Query.Split('=')[1]);empresas=empresas.Where(e=>e.IdEmpresa==id).ToList();admins=admins.Where(e=>e.IdEmpresa==id).ToList();}return new(HttpStatusCode.OK){Content=JsonContent.Create(new VistaPlataforma{Empresas=empresas,Administradores=admins})};}
  Cambios++;UltimaRuta=r.RequestUri.AbsolutePath;UltimoMetodo=r.Method.Method;Datos=r.Content==null?null:JsonDocument.Parse(await r.Content.ReadAsStringAsync(ct));
  if(Tecnico)return new(HttpStatusCode.ServiceUnavailable){Content=JsonContent.Create(new{detail="System.Data.SqlClient secreto-sintetico"})};
  if(Codigo!=null)return new(HttpStatusCode.Conflict){Content=JsonContent.Create(new{codigo=Codigo})};return new(HttpStatusCode.OK){Content=JsonContent.Create(new{IdUsuario=10})};
 }
}
public sealed class Captura:IAsyncPageFilter,IOrderedFilter{public int Order=>int.MinValue;public Dictionary<string,string[]> Errores=new();public Task OnPageHandlerSelectionAsync(PageHandlerSelectedContext c)=>Task.CompletedTask;public async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext c,PageHandlerExecutionDelegate next){await next();if(c.HttpContext.Request.Method=="POST")Errores=c.ModelState.Where(x=>x.Value!.Errors.Count>0).ToDictionary(x=>x.Key,x=>x.Value!.Errors.Select(e=>e.ErrorMessage).ToArray());}}
public sealed class Logs:ILoggerProvider{public List<Dictionary<string,string>> Registros=new();public ILogger CreateLogger(string categoria)=>new Registro(this,categoria);public void Dispose(){}private sealed class Registro(Logs p,string categoria):ILogger{public IDisposable? BeginScope<TState>(TState state)where TState:notnull=>null;public bool IsEnabled(LogLevel l)=>true;public void Log<TState>(LogLevel l,EventId id,TState state,Exception? ex,Func<TState,Exception?,string> f){if(categoria==typeof(AdministradorModel).FullName&&id.Id==1201){if(ex!=null)throw new Exception("No registrar excepción");p.Registros.Add(((IEnumerable<KeyValuePair<string,object?>>)state!).Where(x=>x.Key!="{OriginalFormat}").ToDictionary(x=>x.Key,x=>x.Value?.ToString()??""));}}}}
public sealed class Identidad(IOptionsMonitor<AuthenticationSchemeOptions> o,ILoggerFactory l,UrlEncoder e):AuthenticationHandler<AuthenticationSchemeOptions>(o,l,e){protected override Task<AuthenticateResult> HandleAuthenticateAsync(){var rol=Request.Headers["X-Rol"].ToString();return Task.FromResult(rol==""?AuthenticateResult.NoResult():AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,"1"),new Claim(ClaimTypes.Role,rol),new Claim("Ambito","Plataforma"),new Claim("Token","sintetico-bearer")},"Prueba")),Scheme.Name)));}}
