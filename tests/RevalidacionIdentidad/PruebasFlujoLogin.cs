using Abstracciones.Interfaces.Reglas;
using ASEISA.Plataforma;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Web.Errores;
using Web.Servicios;

// Integra Razor real, filtros, antiforgery, cookie y middleware en memoria.
// Únicamente las API remotas son dobles; no abre puertos ni carga Web.dll o SQL.
internal static class PruebasFlujoLogin
{
    public static async Task<int> Ejecutar()
    {
        int total=0;
        void Caso(bool ok,string nombre){if(!ok)throw new Exception(nombre);Console.WriteLine("OK Flujo Razor: "+nombre);total++;}
        var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ApplicationName=typeof(PruebasFlujoLogin).Assembly.GetName().Name,EnvironmentName="Development"});
        builder.Logging.ClearProviders();
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Services.AddHttpContextAccessor();builder.Services.AddSingleton<IConfiguracion,Config>();
        var transporte=new ApiFalsa();builder.Services.AddSingleton(transporte);
        builder.Services.AddTransient<ErroresHttpHandler>();
        builder.Services.ConfigureHttpClientDefaults(c=>c.AddHttpMessageHandler<ErroresHttpHandler>().ConfigurePrimaryHttpMessageHandler(()=>transporte));
        builder.Configuration["ApiEndPoints:UrlBase"]="https://api.example.invalid/api";builder.Services.AddHttpClient<ContabilidadApiService>();builder.Services.AddHttpClient<CuentaContableApiService>();builder.Services.AddHttpClient();builder.Services.AddHttpClient("SesionSeguridad");builder.Services.AddHttpClient<PlataformaApiService>();builder.Services.AddHttpClient<ComprasApiService>();builder.Services.AddHttpClient<ProductoApiService>();builder.Services.AddHttpClient<FacturaApiService>();builder.Services.AddHttpClient<TerminoPagoApiService>();
        builder.Services.AddScoped<SesionCookieEvents>();builder.Services.AddScoped<EventosCookieErrores>();builder.Services.AddScoped<RenderizadorErrores>();
        builder.Services.AddAuthentication("Cookies").AddCookie(o=>{o.LoginPath="/Seguridad/Login";o.EventsType=typeof(EventosCookieErrores);});
        builder.Services.AddRazorPages(o=>{o.Conventions.AuthorizeFolder("/");foreach(var p in new[]{"/Seguridad/Login","/Seguridad/Logout","/Error"})o.Conventions.AllowAnonymousToPage(p);}).AddMvcOptions(o=>o.Filters.Add<FiltroErroresPagina>());
        await using var app=builder.Build();
        app.UseMiddleware<ErroresWebMiddleware>();
        app.UseStatusCodePages(c=>c.HttpContext.RequestServices.GetRequiredService<RenderizadorErrores>().Escribir(c.HttpContext,c.HttpContext.Response.StatusCode));
        app.UseRouting();
        app.Use(async(c,next)=>{if(c.GetEndpoint()==null){await c.RequestServices.GetRequiredService<RenderizadorErrores>().Escribir(c,404);return;}await next(c);});
        app.UseAuthentication();
        app.Use(async(c,next)=>{if(c.Items.ContainsKey(SesionCookieEvents.NoDisponible)){await c.RequestServices.GetRequiredService<RenderizadorErrores>().Escribir(c,503,true,RutasError.Retorno(c.Request));return;}await next(c);});
        app.Use(async(c,next)=>{if(c.User.IsInRole("Superadministrador")&&c.Request.Path!="/Seguridad/Reintentar"&&!c.Request.Path.StartsWithSegments("/Plataforma")&&c.GetEndpoint()?.Metadata.GetMetadata<Microsoft.AspNetCore.Authorization.IAllowAnonymous>()==null){c.Response.Redirect("/Plataforma");return;}await next(c);});
        app.UseAuthorization();
#pragma warning disable ASP0014
        app.UseEndpoints(e=>{e.MapRazorPages();e.MapGet("/PruebaErrorLocal",(HttpContext c)=>{c.Items[ErroresHttpHandler.Fallo]=403;return FalloLocal();}).RequireAuthorization();e.MapGet("/PruebaTerminos",async(TerminoPagoApiService servicio,HttpContext c)=>await servicio.ObtenerTerminosPagoAsync(c.User.FindFirst("Token")!.Value)).RequireAuthorization();e.MapGet("/PruebaProtegida",()=>"Destino autorizado").RequireAuthorization();e.MapGet("/SoloContador",()=>"Contador").RequireAuthorization(p=>p.RequireRole("Contador"));});
#pragma warning restore ASP0014
        var pipeline=((IApplicationBuilder)app).Build();
        var cookies=new Dictionary<string,string>();
        async Task<Respuesta> Enviar(string ruta,string metodo="GET",Dictionary<string,string>? datos=null){
            using var scope=app.Services.CreateScope();var c=new DefaultHttpContext{RequestServices=scope.ServiceProvider};
            var url=new Uri("https://localhost:7148"+ruta);c.Request.Scheme=url.Scheme;c.Request.Host=new HostString(url.Host,url.Port);c.Request.Path=url.AbsolutePath;c.Request.QueryString=new QueryString(url.Query);c.Request.Method=metodo;c.Response.Body=new MemoryStream();
            if(cookies.Count>0)c.Request.Headers.Cookie=string.Join("; ",cookies.Select(p=>p.Key+"="+p.Value));
            if(datos!=null){using var contenido=new FormUrlEncodedContent(datos);var bytes=await contenido.ReadAsByteArrayAsync();c.Request.ContentType="application/x-www-form-urlencoded";c.Request.ContentLength=bytes.Length;c.Request.Body=new MemoryStream(bytes);}
            var accessor=scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();accessor.HttpContext=c;
            try{await pipeline(c);}finally{accessor.HttpContext=null;}
            foreach(var cabecera in c.Response.Headers.SetCookie){if(cabecera==null)continue;var par=cabecera.Split(';')[0].Split('=',2);if(par.Length==2){if(par[1].Length==0)cookies.Remove(par[0]);else cookies[par[0]]=par[1];}}
            return new(c.Response.StatusCode,c.Response.Headers.Location.ToString(),WebUtility.HtmlDecode(Encoding.UTF8.GetString(((MemoryStream)c.Response.Body).ToArray())));
        }
        async Task<Respuesta> Login(string retorno="",string clave="Ficticia-solo-pruebas"){
            var ruta="/Seguridad/Login"+retorno;var get=await Enviar(ruta);
            Caso(get.Estado==200&&get.Html.Contains("<form method=\"post\"")&&get.Html.Contains("loginInfo.Correo"),"GET renderiza formulario real");
            var token=Regex.Match(get.Html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
            Caso(token.Length>0,"formulario emite antiforgery real");
            var formulario=Regex.Match(get.Html,"<form\\b([^>]*)>");
            var accion=Regex.Match(formulario.Groups[1].Value,"action=\"([^\"]*)\"").Groups[1].Value;
            return await Enviar(string.IsNullOrEmpty(accion)?ruta:WebUtility.HtmlDecode(accion),"POST",new(){{"__RequestVerificationToken",WebUtility.HtmlDecode(token)},{"loginInfo.Correo","persona@example.invalid"},{"loginInfo.ContrasenaHash",clave}});
        }
        cookies.Clear();var anonimo=await Enviar("/");Caso(anonimo.Estado==302&&anonimo.Destino.StartsWith("/Seguridad/Login"),"raíz anónima redirige al login");
        var login=await Login();
        Caso(login.Estado==302&&login.Destino=="/","POST empresarial conserva PRG pese a endpoint auxiliar inexistente (obtenido "+login.Estado+")");
        var inicio=await Enviar(login.Destino);Caso(inicio.Estado==200&&inicio.Html.Contains("dashboard-home"),"GET de Index real tras cookie y revalidación");
        Caso(transporte.Auxiliares==0,"no llama a ActualizarUltimoAcceso obsoleto");
        cookies.Clear();transporte.Super=true;login=await Login();Caso(login.Estado==302&&login.Destino=="/Plataforma","superadministrador va a su panel");
        inicio=await Enviar(login.Destino);Caso(inicio.Estado==200&&inicio.Html.Contains("Superadministración"),"GET de panel real de plataforma");
        transporte.Super=false;cookies.Clear();login=await Login(clave:"incorrecta");Caso(login.Estado==200&&login.Destino==""&&login.Html.Contains("Verifique sus credenciales")&&!cookies.Keys.Any(k=>k.Contains("Cookies")),"credenciales incorrectas conservan formulario sin sesión");
        foreach(var retorno in new[]{"?ReturnUrl=/PruebaProtegida","?aviso=sesion-finalizada&ReturnUrl=/PruebaProtegida"}){
            cookies.Clear();login=await Login(retorno);Caso(login.Estado==302&&login.Destino=="/PruebaProtegida","retorno protegido tras login/expiración");inicio=await Enviar(login.Destino);Caso(inicio.Estado==200,"destino autorizado responde tras PRG");
        }
        foreach(var retorno in new[]{"https://externo.invalid","//externo.invalid","/Seguridad/Login","/Seguridad/Logout","/Error/404","/Seguridad/Reintentar","/Seguridad/AccesoDenegado"}){
            cookies.Clear();login=await Login("?ReturnUrl="+Uri.EscapeDataString(retorno));Caso(login.Estado==302&&login.Destino=="/","retorno inválido usa inicio: "+retorno);
        }
        var inexistente=await Enviar("/no-existe-aseisa");Caso(inexistente.Estado==404&&inexistente.Destino==""&&inexistente.Html.Contains("Página no encontrada"),"URL inexistente mantiene pantalla 404 real");
        var sinPermiso=await Enviar("/SoloContador");Caso(sinPermiso.Estado==403&&sinPermiso.Html.Contains("Acceso denegado"),"roles insuficientes conservan 403 real");
        transporte.NoDisponible=true;var fallo=await Enviar("/");Caso(fallo.Estado==503&&fallo.Html.Contains("No pudimos verificar su sesión")&&fallo.Html.Contains("Reintentar")&&fallo.Html.Contains("Cerrar sesión"),"API de sesión caída mantiene 503");
        transporte.NoDisponible=false;var reintento=await Enviar("/Seguridad/Reintentar?returnUrl=%2F");Caso(reintento.Estado==302&&reintento.Destino=="/"&&(await Enviar("/")).Estado==200,"recuperación 503 revalida cookie y vuelve a Index");
        var salir=await Enviar("/Seguridad/Logout");var csrf=Regex.Match(salir.Html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        var salida=await Enviar("/Seguridad/Logout","POST",new(){{"__RequestVerificationToken",WebUtility.HtmlDecode(csrf)}});Caso(salida.Estado==302&&salida.Destino=="/Seguridad/Login","salida real ejecuta PRG local");
        login=await Login();Caso(login.Estado==302&&(await Enviar(login.Destino)).Estado==200,"nuevo login después de cerrar sesión");
        cookies.Clear();transporte.EstadoLogin=HttpStatusCode.Unauthorized;login=await Login();
        Caso(login.Estado==401&&login.Destino==""&&login.Html.Contains("Verifique sus credenciales")&&!cookies.Keys.Any(k=>k.Contains("Cookies")),"401 de credenciales conserva formulario sin ciclo al login");
        transporte.EstadoLogin=HttpStatusCode.ServiceUnavailable;cookies.Clear();login=await Login();
        Caso(login.Estado==503&&login.Destino==""&&!login.Html.Contains("Verifique sus credenciales")&&!cookies.Keys.Any(k=>k.Contains("Cookies")),"fallo técnico de login conserva 503 sin simular credenciales incorrectas");
        transporte.EstadoLogin=HttpStatusCode.NotFound;cookies.Clear();login=await Login();
        Caso(login.Estado==404&&login.Html.Contains("Página no encontrada"),"404 real del endpoint de login no se oculta");
        transporte.EstadoLogin=HttpStatusCode.OK;cookies.Clear();login=await Login();
        Caso(login.Estado==302&&(await Enviar(login.Destino)).Estado==200,"login después de recuperación técnica conserva PRG");
        var opcionesCookie=app.Services.GetRequiredService<Microsoft.Extensions.Options.IOptionsMonitor<CookieAuthenticationOptions>>().Get("Cookies");
        var nombreCookie=opcionesCookie.Cookie.Name!;
        var ticket=opcionesCookie.TicketDataFormat.Unprotect(cookies[nombreCookie])!;
        ticket.Properties.ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(-1);
        cookies[nombreCookie]=opcionesCookie.TicketDataFormat.Protect(ticket);
        var expirada=await Enviar("/PruebaProtegida");
        Caso(expirada.Estado==302&&expirada.Destino.Contains("aviso=sesion-finalizada")&&!cookies.ContainsKey(nombreCookie),"expiración real limpia cookie y lleva al login con aviso");
        login=await Login(new Uri("https://localhost"+expirada.Destino).Query);
        Caso(login.Estado==302&&login.Destino=="/PruebaProtegida"&&(await Enviar(login.Destino)).Estado==200,"PRG completo después de cookie expirada");
        transporte.Revocada=true;var revocada=await Enviar("/PruebaProtegida");
        Caso(revocada.Estado==302&&revocada.Destino.Contains("aviso=sesion-finalizada")&&!cookies.ContainsKey(nombreCookie),"API revoca sesión y elimina cookie antes del login");
        transporte.Revocada=false;login=await Login(new Uri("https://localhost"+revocada.Destino).Query);
        Caso(login.Estado==302&&(await Enviar(login.Destino)).Estado==200,"PRG completo después de revocación");
        var contadorAntes=transporte.Logins;var sinCsrf=await Enviar("/Seguridad/Login","POST",new(){{"loginInfo.Correo","persona@example.invalid"},{"loginInfo.ContrasenaHash","ficticia"}});
        Caso(sinCsrf.Estado==400&&transporte.Logins==contadorAntes,"POST sin antiforgery no alcanza la API");
        var ventas=await Enviar("/Ventas/Ventas");Caso(ventas.Estado==200&&ventas.Html.Contains("COT-PRUEBA"),"Ventas con respuesta exitosa conserva contrato y Razor");
        var cuentas=await Enviar("/CuentasPorCobrar/Listado");Caso(cuentas.Estado==200&&cuentas.Html.Contains("FAC-PRUEBA"),"Cuentas por cobrar con respuesta exitosa conserva contrato y Razor");
        var antesFacturas=transporte.FacturasConsultadas;var facturas=await Enviar("/Facturacion/Listado");
        Caso(facturas.Estado==403&&transporte.FacturasConsultadas==antesFacturas,"Administrador sin Contador/Vendedor recibe 403 antes de llamar API");
        cookies.Clear();transporte.Multirrol=true;login=await Login();facturas=await Enviar("/Facturacion/Listado");
        Caso(login.Estado==302&&facturas.Estado==200&&transporte.FacturasConsultadas>antesFacturas,"Administrador+Contador accede según autorización existente");
        Caso(!transporte.JwtIncorrecto,"JWT propagado en las consultas de módulos");
        transporte.EstadoCuentas=HttpStatusCode.InternalServerError;cuentas=await Enviar("/CuentasPorCobrar/Listado");
        Caso(cuentas.Estado==500&&cuentas.Html.Contains("Ocurrió un error inesperado"),"500 real de Cuentas por cobrar no se convierte en listado exitoso");
        transporte.EstadoCuentas=HttpStatusCode.OK;
        transporte.EstadoTerminos=HttpStatusCode.Forbidden;var terminos=await Enviar("/PruebaTerminos");
        Caso(terminos.Estado==403,"403 de servicio HTTP no se convierte en falso 500 (obtenido "+terminos.Estado+")");
        transporte.EstadoTerminos=HttpStatusCode.OK;
        var errorLocal=await Enviar("/PruebaErrorLocal");Caso(errorLocal.Estado==500&&!errorLocal.Html.Contains("detalle-ficticio"),"Fallo local independiente no se oculta detrás de un 403 registrado");
        transporte.ClientesVacios=true;ventas=await Enviar("/Ventas/Ventas");
        Caso(ventas.Estado==200,"Ventas tolera nombre de cliente ausente sin excepción Razor");transporte.ClientesVacios=false;
        var historico=await Enviar("/Contabilidad/Detalle_Asiento/1");
        var selectorHistorico=Regex.Match(historico.Html,"<select[^>]*name=\"Datos.Diario\"[^>]*>([\\s\\S]*?)</select>").Groups[1].Value;
        Caso(historico.Estado==200&&historico.Html.Contains("Diario histórico no documentado")&&historico.Html.Contains("Referencia histórica no documentada")&&historico.Html.Contains("Contacto histórico no documentado")&&selectorHistorico.Contains("value=\"\"")&&!Regex.IsMatch(selectorHistorico,"<option(?=[^>]*selected)(?=[^>]*value=\"[1-9])"),"Factura histórica sin metadatos no aparenta un diario asignado");
        var detalleContable=await Enviar("/Contabilidad/Detalle_Asiento/7");
        Caso(detalleContable.Estado==200&&detalleContable.Html.Contains("Corregir asiento contabilizado")&&!detalleContable.Html.Contains(">Revertir asiento</button>"),"Compra contabilizada ofrece corrección, no reversión aislada");
        transporte.AsientoRevertido=true;detalleContable=await Enviar("/Contabilidad/Detalle_Asiento/7");
        Caso(detalleContable.Estado==200&&detalleContable.Html.Contains("ya fue revertido")&&!detalleContable.Html.Contains("Corregir asiento contabilizado"),"Asiento revertido muestra vínculo y oculta acciones");
        var correccionDenegada=await Enviar("/Contabilidad/Detalle_Asiento/7?corregir=true");
        Caso(correccionDenegada.Estado==409,"URL de corrección de asiento revertido no habilita formulario");
        transporte.AsientoRevertido=false;
        var revisarCorreccion=await Enviar("/Contabilidad/Detalle_Asiento/7?corregir=true");
        Caso(revisarCorreccion.Estado==200&&revisarCorreccion.Html.Contains("Confirmar corrección contable")&&revisarCorreccion.Html.Contains("Datos.Lineas[0].Cuenta")&&revisarCorreccion.Html.Contains("name=\"ClaveOperacion\""),"Corrección muestra líneas editables y clave estable antes de confirmar");
        var csrfCorreccion=WebUtility.HtmlDecode(Regex.Match(revisarCorreccion.Html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);
        var claveCorreccion=Regex.Match(revisarCorreccion.Html,"name=\"ClaveOperacion\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        var camposCorreccion=new Dictionary<string,string>{{"__RequestVerificationToken",csrfCorreccion},{"ClaveOperacion",claveCorreccion},{"Datos.Version",Convert.ToBase64String(new byte[8])},{"Datos.Fecha","2026-12-05"},{"Datos.Diario","1"},{"Datos.Lineas[0].Cuenta","1"},{"Datos.Lineas[0].Debe","100000"},{"Datos.Lineas[0].Haber","0"},{"Datos.Lineas[1].Cuenta","2"},{"Datos.Lineas[1].Debe","13000"},{"Datos.Lineas[1].Haber","0"},{"Datos.Lineas[2].Cuenta","3"},{"Datos.Lineas[2].Debe","0"},{"Datos.Lineas[2].Haber","113000"}};
        var correccionPost=await Enviar("/Contabilidad/Detalle_Asiento/7?handler=Correccion&corregir=true","POST",camposCorreccion);
        Caso(correccionPost.Estado==302&&correccionPost.Destino.Contains("/9")&&transporte.CorreccionesContables==1,"Confirmación correctiva atraviesa Razor, antiforgery, contrato HTTP y PRG");
        var borrador=await Enviar("/Contabilidad/Detalle_Asiento/15");
        Dictionary<string,string> EstadoCampos(Respuesta r,string accion="cancelar")=>new(){{"__RequestVerificationToken",WebUtility.HtmlDecode(Regex.Match(r.Html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value)},{"ClaveOperacion",Regex.Match(r.Html,"name=\"ClaveOperacion\"[^>]*value=\"([^\"]+)\"").Groups[1].Value},{"version",Convert.ToBase64String(new byte[8])},{"accion",accion}};
        var cambioCampos=EstadoCampos(borrador);var cambiar=await Enviar("/Contabilidad/Detalle_Asiento/15?handler=Estado","POST",cambioCampos);
        Caso(cambiar.Estado==302&&cambiar.Destino.Contains("/16")&&transporte.EstadosContables==1,"CON-009 envía solo acción, versión y clave; recibe sustituto por PRG; HTTP="+cambiar.Estado+"; errores="+string.Join(" | ",Regex.Matches(cambiar.Html,@"<li>([^<]*)</li>").Select(m=>m.Groups[1].Value)));
        transporte.FalloEstadoContable=HttpStatusCode.Conflict;borrador=await Enviar("/Contabilidad/Detalle_Asiento/15");
        cambiar=await Enviar("/Contabilidad/Detalle_Asiento/15?handler=Estado","POST",EstadoCampos(borrador));
        Caso(cambiar.Estado==409&&cambiar.Html.Contains("Vuelva a consultarlo")&&!Regex.Matches(cambiar.Html,@"<li>([^<]*)</li>").Any(m=>m.Groups[1].Value.Contains("Seleccione el diario contable"))&&!cambiar.Html.Contains("Datos.Diario input-validation-error"),"Estado con conflicto no presenta validaciones ajenas del editor; HTTP="+cambiar.Estado+"; errores="+string.Join(" | ",Regex.Matches(cambiar.Html,@"<li>([^<]*)</li>").Select(m=>m.Groups[1].Value)));
        transporte.FalloEstadoContable=HttpStatusCode.OK;
        foreach(var tipo in new[]{"contabilizar","revertir"}){borrador=await Enviar("/Contabilidad/Detalle_Asiento/15");var datosEstado=EstadoCampos(borrador,tipo);if(tipo=="revertir")datosEstado["fecha"]="2026-12-05";cambiar=await Enviar("/Contabilidad/Detalle_Asiento/15?handler=Estado","POST",datosEstado);Caso(cambiar.Estado==302,"Acción "+tipo+" no valida campos ausentes del editor");}
        borrador=await Enviar("/Contabilidad/Detalle_Asiento/15");var antesEstados=transporte.EstadosContables;
        var sinVersion=EstadoCampos(borrador);sinVersion.Remove("version");cambiar=await Enviar("/Contabilidad/Detalle_Asiento/15?handler=Estado","POST",sinVersion);
        Caso(cambiar.Estado==400&&transporte.EstadosContables==antesEstados&&cambiar.Html.Contains("versión vigente"),"Estado sin versión no alcanza la API");
        var claveInvalida=EstadoCampos(borrador);claveInvalida["ClaveOperacion"]="no-es-guid";cambiar=await Enviar("/Contabilidad/Detalle_Asiento/15?handler=Estado","POST",claveInvalida);
        Caso(cambiar.Estado==400&&transporte.EstadosContables==antesEstados,"Estado con clave malformada no alcanza la API");
        var sinFecha=EstadoCampos(borrador,"revertir");cambiar=await Enviar("/Contabilidad/Detalle_Asiento/15?handler=Estado","POST",sinFecha);
        Caso(cambiar.Estado==400&&transporte.EstadosContables==antesEstados,"Reversión sin fecha no alcanza la API");
        transporte.FalloEstadoContable=HttpStatusCode.ServiceUnavailable;cambiar=await Enviar("/Contabilidad/Detalle_Asiento/15?handler=Estado","POST",EstadoCampos(borrador));
        Caso(cambiar.Estado==503&&!Regex.Matches(cambiar.Html,@"<li>([^<]*)</li>").Any(m=>m.Groups[1].Value.Contains("Seleccione el diario contable")),"Falla técnica de estado conserva 503 sin errores del editor");
        transporte.FalloEstadoContable=HttpStatusCode.OK;
        var editarAsiento=await Enviar("/Contabilidad/Detalle_Asiento/15?editar=true");
        var edicionSinDiario=new Dictionary<string,string>{{"__RequestVerificationToken",WebUtility.HtmlDecode(Regex.Match(editarAsiento.Html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value)},{"Datos.Version",Convert.ToBase64String(new byte[8])},{"Datos.Fecha","2026-12-05"},{"Datos.Lineas[0].Cuenta","1"},{"Datos.Lineas[0].Debe","5000"},{"Datos.Lineas[0].Haber","0"},{"Datos.Lineas[1].Cuenta","3"},{"Datos.Lineas[1].Debe","0"},{"Datos.Lineas[1].Haber","5000"}};
        var edicionContable=await Enviar("/Contabilidad/Detalle_Asiento/15?editar=true","POST",edicionSinDiario);
        Caso(transporte.AsientosEditados==0&&Regex.Matches(edicionContable.Html,@"<li>([^<]*)</li>").Any(m=>m.Groups[1].Value.Contains("Seleccione el diario contable")),"El editor real sigue exigiendo diario y no escribe si falta");
        var resumenBanco=await Enviar("/Banco/Bancos");
        Caso(resumenBanco.Estado==200&&resumenBanco.Html.Contains("04/12/2026")&&resumenBanco.Html.Contains("CUENTA-FICTICIA")&&!resumenBanco.Html.Contains("01/01/0001"),"Bancos presenta fecha y cuenta desde el contrato HTTP");
        Caso(Regex.IsMatch(resumenBanco.Html,@"class=""text-end monto-in"">\+ ₡")&&resumenBanco.Html.Contains("Ingreso"),"Bancos presenta cobro como ingreso positivo");
        var historialBanco=await Enviar("/Banco/Movimientos");
        Caso(historialBanco.Estado==200&&historialBanco.Html.Contains("04/12/2026")&&historialBanco.Html.Contains("#7")&&Regex.IsMatch(historialBanco.Html,@"class=""text-end monto-in"">\+ ₡"),"Listado completo mantiene fecha, ID y signo del ingreso");
        Caso(historialBanco.Html.Contains("monto-out")&&historialBanco.Html.Contains("Egreso")&&Regex.IsMatch(historialBanco.Html,@"class=""text-end monto-out"">- \$"),"Listado distingue egreso USD de ingreso CRC");
        var altaBanco=await Enviar("/Banco/AgregarCuentaBancaria");
        Caso(altaBanco.Estado==200&&altaBanco.Html.Contains("data-simbolo-moneda>₡")&&!altaBanco.Html.Contains("bi-currency-dollar"),"Alta bancaria inicia con símbolo CRC sin icono dólar fijo");
        Caso(Web.Pages.Banco.MonedaBanco.Simbolo("USD")=="$"&&Web.Pages.Banco.MonedaBanco.Simbolo(" crc ")=="₡"&&Web.Pages.Banco.MonedaBanco.Simbolo(null)=="","Presentación monetaria conserva código sin inventar moneda");
        var formularioPago=await Enviar("/Banco/RegistrarPago");
        Caso(formularioPago.Estado==200&&formularioPago.Html.Contains("FAC-PRUEBA")&&formularioPago.Html.Contains("CUENTA-FICTICIA"),"Registrar Pago carga ambos catálogos y renderiza formulario real");
        string TokenPago(Respuesta r)=>WebUtility.HtmlDecode(Regex.Match(r.Html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);
        var camposPago=new Dictionary<string,string>{{"__RequestVerificationToken",TokenPago(formularioPago)},{"Pago.ClaveOperacion",Regex.Match(formularioPago.Html,"name=\"Pago.ClaveOperacion\"[^>]*value=\"([^\"]+)\"").Groups[1].Value},{"Pago.IdCuentaCobrar","1"},{"Pago.IdCuentaBancaria","1"},{"Pago.FechaPago","2026-11-29T12:00"},{"Pago.Monto","10"},{"Pago.MetodoPago","Transferencia"}};
        var pago=await Enviar("/Banco/RegistrarPago","POST",camposPago);
        Caso(pago.Estado==302&&pago.Destino=="/Banco/Bancos"&&transporte.Pagos==1,"Pago válido ejecuta una llamada simulada y PRG");
        var banco=await Enviar(pago.Destino);Caso(banco.Estado==200&&banco.Html.Contains("CUENTA-FICTICIA"),"PRG de pago regresa al listado bancario");
        formularioPago=await Enviar("/Banco/RegistrarPago");camposPago["__RequestVerificationToken"]=TokenPago(formularioPago);camposPago["Pago.Monto"]="-1";
        pago=await Enviar("/Banco/RegistrarPago","POST",camposPago);
        Caso(pago.Estado==200&&pago.Html.Contains("campos obligatorios")&&transporte.Pagos==1,"Pago inválido conserva formulario y no alcanza API");
        camposPago["__RequestVerificationToken"]=TokenPago(pago);camposPago["Pago.Monto"]="1000";transporte.PagoRechazado=true;
        pago=await Enviar("/Banco/RegistrarPago","POST",camposPago);
        Caso(pago.Estado==400&&pago.Html.Contains("saldo pendiente")&&transporte.Pagos==2,"Rechazo por saldo conserva 400, mensaje y formulario");
        transporte.PagoRechazado=false;
        formularioPago=await Enviar("/Banco/RegistrarPago");camposPago["__RequestVerificationToken"]=TokenPago(formularioPago);camposPago["Pago.Monto"]="1000";var solicitudesAntes=transporte.SolicitudesCobro;transporte.CodigoCobro="DIARIO_COBROS_INCOMPATIBLE";
        pago=await Enviar("/Banco/RegistrarPago","POST",camposPago);
        Caso(pago.Estado==409&&pago.Html.Contains("CIRCUITO_COBROS")&&pago.Html.Contains("Contabilidad")&&!pago.Html.Contains("No fue posible comunicarse"),"Cobro funcional muestra la configuración que debe corregirse");
        Caso(pago.Html.Contains(camposPago["Pago.ClaveOperacion"])&&pago.Html.Contains("value=\"1000\"")&&transporte.SolicitudesCobro==solicitudesAntes+1,"Conflicto conserva monto/clave y no reintenta escritura");
        transporte.CodigoCobro=null;transporte.FalloCobroTecnico=true;camposPago["__RequestVerificationToken"]=TokenPago(pago);solicitudesAntes=transporte.SolicitudesCobro;pago=await Enviar("/Banco/RegistrarPago","POST",camposPago);
        Caso(pago.Estado==503&&pago.Html.Contains(camposPago["Pago.ClaveOperacion"])&&transporte.SolicitudesCobro==solicitudesAntes+1,"Indisponibilidad real conserva formulario sin repetir POST");transporte.FalloCobroTecnico=false;
        var compras=await Enviar("/Compras/Listado");Caso(compras.Estado==200&&compras.Html.Contains("OC-0000000001")&&compras.Html.Contains("Proveedor ficticio"),"Compras lista datos reales del contrato paginado");
        var crearCompra=await Enviar("/Compras/Crear");Caso(crearCompra.Estado==200&&crearCompra.Html.Contains("data-formulario-compra")&&crearCompra.Html.Contains("Proveedor ficticio"),"Compras carga formulario y catálogos reales");
        string Antiforgery(Respuesta p)=>WebUtility.HtmlDecode(Regex.Match(p.Html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);
        var camposCompra=new Dictionary<string,string>{{"__RequestVerificationToken",Antiforgery(crearCompra)},{"Formulario.IdProveedor","1"},{"Formulario.IdTerminoPago","1"},{"Formulario.IdEstado","10"},{"Formulario.PorcentajeDescuento","0"},{"Formulario.Productos[0].IdProducto","1"},{"Formulario.Productos[0].Cantidad","2"},{"Formulario.Productos[0].PrecioUnitario","10000.00"},{"Formulario.Productos[1].IdProducto","2"},{"Formulario.Productos[1].Cantidad","1"},{"Formulario.Productos[1].PrecioUnitario","5000.00"},{"Formulario.IdEmpresa","999"},{"Formulario.Total","0.01"}};
        var creada=await Enviar("/Compras/Crear","POST",camposCompra);Caso(creada.Estado==302&&creada.Destino=="/Compras/Listado"&&transporte.ComprasGuardadas==1&&!transporte.CompraConTotalesManipulados,"Compras guarda una vez sin confiar empresa ni totales del navegador");
        compras=await Enviar(creada.Destino);Caso(compras.Estado==200&&compras.Html.Contains("Compra registrada exitosamente")&&compras.Html.Contains("data-compra-registrada"),"Compras PRG confirma éxito y ordena limpiar borrador");
        crearCompra=await Enviar("/Compras/Crear");camposCompra["__RequestVerificationToken"]=Antiforgery(crearCompra);camposCompra["Formulario.Productos[0].Cantidad"]="-1";creada=await Enviar("/Compras/Crear","POST",camposCompra);Caso(creada.Estado==400&&transporte.ComprasGuardadas==1&&creada.Html.Contains("data-formulario-compra"),"Compras rechaza cantidad negativa conservando formulario");
        var detalleCompra=await Enviar("/Compras/Detalle/1");Caso(detalleCompra.Estado==200&&detalleCompra.Html.Contains("Historial")&&detalleCompra.Html.Contains("Confirmar orden"),"Compras detalle muestra acciones e historial sin emitir factura paralela");
        var edicionCompra=await Enviar("/Compras/Editar/1");Caso(edicionCompra.Estado==200&&edicionCompra.Html.Contains("20000")==false&&edicionCompra.Html.Contains("value=\"10000.00\""),"Compras edición carga líneas históricas con precio unitario");
        camposCompra["__RequestVerificationToken"]=Antiforgery(edicionCompra);camposCompra["Formulario.Productos[0].Cantidad"]="2";camposCompra["Formulario.VersionEsperada"]="2026-12-01T00:00:00";var editada=await Enviar("/Compras/Editar/1","POST",camposCompra);Caso(editada.Estado==302&&transporte.ComprasEditadas==1,"Compras edición hace PRG con versión de concurrencia");
        edicionCompra=await Enviar("/Compras/Editar/1");camposCompra["__RequestVerificationToken"]=Antiforgery(edicionCompra);transporte.ConflictoCompra=true;camposCompra["Formulario.Productos[0].Cantidad"]="3";editada=await Enviar("/Compras/Editar/1","POST",camposCompra);Caso(editada.Estado==409&&editada.Html.Contains("fue modificada")&&editada.Html.Contains("name=\"Formulario.Productos[0].Cantidad\" value=\"3\"")&&editada.Html.Contains("data-formulario-compra")&&transporte.ComprasEditadas==1,"Compras conserva datos ante conflicto concurrente");transporte.ConflictoCompra=false;
        compras=await Enviar("/Compras/Listado");var anulada=await Enviar("/Compras/Listado?handler=Anular","POST",new(){{"__RequestVerificationToken",Antiforgery(compras)},{"id","1"}});Caso(anulada.Estado==302&&transporte.CompraCancelada,"Compras anulación POST conserva PRG");detalleCompra=await Enviar("/Compras/Detalle/1");Caso(detalleCompra.Estado==200&&detalleCompra.Html.Contains("La compra está cancelada")&&!detalleCompra.Html.Contains("Confirmar orden"),"Compra cancelada sólo ofrece consulta");
        transporte.FalloCatalogo=true;crearCompra=await Enviar("/Compras/Crear");Caso(crearCompra.Estado==503&&!crearCompra.Html.Contains("Compra registrada exitosamente"),"Compras catálogo caído no muestra listado vacío ni éxito");transporte.FalloCatalogo=false;
        cookies.Clear();transporte.Cliente=true;await Login();var consultasAntes=transporte.ComprasConsultadas;compras=await Enviar("/Compras/Listado");Caso(compras.Estado==403&&transporte.ComprasConsultadas==consultasAntes,"Cliente sin rol empresarial no accede ni por URL directa");transporte.Cliente=false;
        cookies.Clear();await Login();
        transporte.CompraCancelada=false;transporte.CompraParcial=true;var compraRecepcion=await Enviar("/Compras/Detalle/1");
        Caso(compraRecepcion.Estado==200&&compraRecepcion.Html.Contains("Recibir producto")&&compraRecepcion.Html.Contains("idOrdenCompra=1")&&!compraRecepcion.Html.Contains("handler=Facturar"),"Recepción parcial ofrece Inventario sin facturar ni editar: "+compraRecepcion.Estado+" link="+compraRecepcion.Html.Contains("Recibir producto")+" orden="+compraRecepcion.Html.Contains("idOrdenCompra=1")+" form="+compraRecepcion.Html.Contains("handler=Facturar"));
        var ingresoReal=await Enviar("/Inventario/IngresoProducto?idOrdenCompra=1&idProducto=1");
        Caso(ingresoReal.Estado==200&&ingresoReal.Html.Contains("name=\"IdOrdenCompra\" value=\"1\"")&&ingresoReal.Html.Contains("ClaveOperacion"),"Navegación carga la página real de recepción con vínculo y clave");
        var claveRecepcion=WebUtility.HtmlDecode(Regex.Match(ingresoReal.Html,"name=\"ClaveOperacion\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);
        var recepcionCampos=new Dictionary<string,string>{{"__RequestVerificationToken",Antiforgery(ingresoReal)},{"IdOrdenCompra","1"},{"ClaveOperacion",claveRecepcion},{"IdProducto","1"},{"IdBodega","1"},{"IdContacto","1"},{"FechaEntrega","2026-12-01"},{"TipoOperacion","recepcion"},{"CantidadTexto","4"},{"Estado","Listo"}};
        transporte.RutaExistenciaNoEncontrada = true;
        var rutaIncorrecta = await Enviar("/Inventario/IngresoProducto", "POST", recepcionCampos);
        Caso(rutaIncorrecta.Estado == 404 && transporte.RecepcionesEnviadas == 0,
            "Un 404 real de la consulta detiene la recepción");
        transporte.RutaExistenciaNoEncontrada = false;
        var recepcionRevisada=await Enviar("/Inventario/IngresoProducto","POST",recepcionCampos);
        Caso(recepcionRevisada.Estado == 200 && transporte.RecepcionesEnviadas == 0
            && recepcionRevisada.Html.Contains("Confirmo registrar esta operación en Listo")
            && recepcionRevisada.Html.Contains(claveRecepcion),
            "Sin existencia, la revisión conserva la clave y permite confirmar sin escribir");
        recepcionCampos["__RequestVerificationToken"]=Antiforgery(recepcionRevisada);recepcionCampos["Confirmar"]="true";recepcionCampos["RevisionLista"]="true";recepcionCampos["RevisionProducto"]="1";recepcionCampos["RevisionBodega"]="1";recepcionCampos["RevisionTipo"]="recepcion";recepcionCampos["RevisionCantidad"]="4";recepcionCampos["RevisionEstado"]="Listo";
        var recepcionGuardada=await Enviar("/Inventario/IngresoProducto","POST",recepcionCampos);
        Caso(recepcionGuardada.Estado==302&&recepcionGuardada.Destino=="/Compras/Detalle/1"&&transporte.RecepcionesEnviadas==1,"Recepción real conserva clave/contexto en HTTP y regresa a la compra");
        transporte.CompraParcial=false;transporte.CompraListaFacturar=true;compraRecepcion=await Enviar("/Compras/Detalle/1");
        Caso(compraRecepcion.Estado==200&&compraRecepcion.Html.Contains("handler=Facturar")&&compraRecepcion.Html.Contains("Recibido (Listo)"),"Recepción completa habilita formulario según servidor");
        var facturaCampos=new Dictionary<string,string>{{"__RequestVerificationToken",Antiforgery(compraRecepcion)},{"Factura.Numero",""},{"Factura.Fecha","2026-12-01"},{"IdEmpresa","999"},{"Total","0.01"}};
        var compraFacturada=await Enviar("/Compras/Detalle/1?handler=Facturar","POST",facturaCampos);
        Caso(compraFacturada.Estado==400&&compraFacturada.Html.Contains("Ingrese el número")&&transporte.FacturasCompraGuardadas==0,"Factura incompleta conserva fecha y no invoca API");
        facturaCampos["__RequestVerificationToken"]=Antiforgery(compraFacturada);facturaCampos["Factura.Numero"]="PROV-TEST";transporte.FacturaFallo=true;
        compraFacturada=await Enviar("/Compras/Detalle/1?handler=Facturar","POST",facturaCampos);
        Caso(compraFacturada.Estado==409&&compraFacturada.Html.Contains("período")&&compraFacturada.Html.Contains("value=\"PROV-TEST\"")&&transporte.FacturasCompraGuardadas==0,"Período rechazado conserva formulario y número");
        transporte.FacturaFallo=false;facturaCampos["__RequestVerificationToken"]=Antiforgery(compraFacturada);
        compraFacturada=await Enviar("/Compras/Detalle/1?handler=Facturar","POST",facturaCampos);
        Caso(compraFacturada.Estado==302&&transporte.FacturasCompraGuardadas==1,"Factura a crédito hace PRG sin enviar empresa ni importes del navegador");
        compraRecepcion=await Enviar(compraFacturada.Destino);Caso(compraRecepcion.Estado==200&&compraRecepcion.Html.Contains("PROV-TEST")&&compraRecepcion.Html.Contains("Obligación en Cuentas por Pagar #20")&&compraRecepcion.Html.Contains("Asiento automático #30"),"Consulta distingue documento, obligación y asiento");
        transporte.FacturaRegistrada=false;transporte.CompraListaFacturar=false;transporte.CompraContado=true;compraRecepcion=await Enviar("/Compras/Detalle/1");
        Caso(compraRecepcion.Estado==200&&compraRecepcion.Html.Contains("contado está bloqueada")&&!compraRecepcion.Html.Contains("handler=Facturar"),"Contado no ofrece facturación en la interfaz");
        facturaCampos["__RequestVerificationToken"]=Antiforgery(compraRecepcion);compraFacturada=await Enviar("/Compras/Detalle/1?handler=Facturar","POST",facturaCampos);
        Caso(compraFacturada.Estado==409&&transporte.FacturasCompraGuardadas==1,"POST directo de contado conserva rechazo del servidor");transporte.CompraContado=false;
        transporte.Multirrol=false;transporte.Comprador=true;cookies.Clear();await Login();transporte.CompraListaFacturar=true;
        var contabilidadComprador=await Enviar("/Contabilidad/Catalogos/diarios");Caso(contabilidadComprador.Estado==403,"Comprador no recibe acceso general a Contabilidad");
        compraRecepcion=await Enviar("/Compras/Detalle/1");facturaCampos["__RequestVerificationToken"]=Antiforgery(compraRecepcion);compraFacturada=await Enviar("/Compras/Detalle/1?handler=Facturar","POST",facturaCampos);
        Caso(compraFacturada.Estado==302&&transporte.FacturasCompraGuardadas==2,"Comprador factura por el flujo comercial sin administrar asientos");
        compraRecepcion=await Enviar(compraFacturada.Destino);Caso(!compraRecepcion.Html.Contains("Consultar asiento contable")&&!compraRecepcion.Html.Contains("Abrir Cuentas por Pagar")&&compraRecepcion.Html.Contains("Obligación en Cuentas por Pagar"),"Comprador consulta vínculos sin obtener permisos financieros generales");
        transporte.Comprador=false;transporte.CompraListaFacturar=false;transporte.FacturaRegistrada=false;cookies.Clear();await Login();
        var listadoAceptar=await Enviar("/Ventas/Ventas");
        var aceptacionSinStock=await Enviar("/Ventas/Ventas?handler=Aceptar","POST",new Dictionary<string,string>{{"__RequestVerificationToken",Antiforgery(listadoAceptar)},{"idCotizacion","7"}});
        Caso(aceptacionSinStock.Estado==302,"Aceptación sin stock conserva POST-Redirect-GET");
        var motivoAceptacion=await Enviar("/Ventas/Ventas");
        Caso(WebUtility.HtmlDecode(motivoAceptacion.Html).Contains("No hay existencias suficientes")&&!motivoAceptacion.Html.Contains("Error al aceptar la cotización"),"Razor real muestra el motivo centralizado de inventario después del POST");
        var cotizar=await Enviar("/Ventas/Crear");Caso(cotizar.Estado==200&&cotizar.Html.Contains("Guardar Cotización"),"Formulario real de nueva cotización disponible");
        var cotizacionCampos=new Dictionary<string,string>{{"Cotizacion.IdVendedorResponsable","1"},{"__RequestVerificationToken",Antiforgery(cotizar)},{"Cotizacion.IdCliente","1"},{"Cotizacion.IdEmpresa","999"},{"Cotizacion.IdEstado","99"},{"Cotizacion.Total","0.01"},{"Cotizacion.NumeroCotizacion","COT-20261201-2031"},{"Cotizacion.FechaEmision","2026-12-01"},{"Cotizacion.FechaVencimiento","2026-12-16"},{"Cotizacion.Moneda","CRC"},{"Cotizacion.TipoCambio","1"},{"Cotizacion.Detalles[0].IdProducto","1"},{"Cotizacion.Detalles[0].Cantidad","1"},{"Cotizacion.Detalles[0].PrecioUnitario","30000"},{"Cotizacion.Detalles[0].PorcentajeImpuesto","13"}};
        transporte.CatalogoCotizacionAusente=true;var cotizada=await Enviar("/Ventas/Crear","POST",cotizacionCampos);
        Caso(cotizada.Estado==503&&cotizada.Html.Contains("estado inicial de cotización no está configurado")&&cotizada.Html.Contains("value=\"COT-20261201-2031\"")&&transporte.CotizacionesGuardadas==0,"Catálogo ausente: HTTP "+cotizada.Estado+" causa="+cotizada.Html.Contains("estado inicial de cotización no está configurado")+" numero="+cotizada.Html.Contains("COT-20261201-2031"));
        using(var lineasConservadas=JsonDocument.Parse(Regex.Match(cotizada.Html,"<script type=\"application/json\" id=\"cotizacion-detalles\">([\\s\\S]*?)</script>").Groups[1].Value)){
            var linea=lineasConservadas.RootElement[0];Caso(linea.GetProperty("idProducto").GetInt32()==1&&linea.GetProperty("precioUnitario").GetDecimal()==30000&&linea.GetProperty("porcentajeImpuesto").GetDecimal()==13,"Fallo de cotización conserva las líneas y sus precios/tarifas para reconstruir el formulario");}
        cotizacionCampos["__RequestVerificationToken"]=Antiforgery(cotizada);transporte.CatalogoCotizacionAusente=false;transporte.FalloCotizacion=true;cotizada=await Enviar("/Ventas/Crear","POST",cotizacionCampos);
        Caso(cotizada.Estado==500&&!cotizada.Html.Contains("detalle técnico ficticio")&&cotizada.Html.Contains("COT-20261201-2031")&&transporte.CotizacionesGuardadas==0,"Error técnico API conserva 500 y datos sin confundirlo con conectividad");
        cotizacionCampos["__RequestVerificationToken"]=Antiforgery(cotizada);transporte.FalloCotizacion=false;cotizada=await Enviar("/Ventas/Crear","POST",cotizacionCampos);
        Caso(cotizada.Estado==302&&cotizada.Destino=="/Ventas/Ventas"&&transporte.CotizacionesGuardadas==1,"Cotización de 33900 conserva contrato, estado de servidor y PRG");
        var culturaAntes=System.Globalization.CultureInfo.CurrentCulture;var uiAntes=System.Globalization.CultureInfo.CurrentUICulture;
        try{
            System.Globalization.CultureInfo.CurrentCulture=new("es-CR");System.Globalization.CultureInfo.CurrentUICulture=new("es-CR");
            cotizar=await Enviar("/Ventas/Crear");cotizacionCampos["__RequestVerificationToken"]=Antiforgery(cotizar);cotizacionCampos["Cotizacion.Detalles[0].Cantidad"]="2";cotizacionCampos["Cotizacion.Detalles[0].PrecioUnitario"]="15000.00";cotizacionCampos["Cotizacion.Detalles[0].PorcentajeImpuesto"]="13.00";cotizacionCampos["Cotizacion.TipoCambio"]="1.00";
            cotizada=await Enviar("/Ventas/Crear","POST",cotizacionCampos);
            Caso(cotizada.Estado==302&&transporte.CotizacionRecibida?.Detalles[0].PrecioUnitario==15000m&&transporte.CotizacionRecibida.Detalles[0].PorcentajeImpuesto==13m&&transporte.CotizacionRecibida.Total==33900m,"Cultura es-CR conserva 15000.00 e IVA 13.00 y calcula 33900");
            var guardadosAntes=transporte.CotizacionesGuardadas;cotizar=await Enviar("/Ventas/Crear");cotizacionCampos["__RequestVerificationToken"]=Antiforgery(cotizar);cotizacionCampos["Cotizacion.Detalles[0].PrecioUnitario"]="precio inválido";cotizada=await Enviar("/Ventas/Crear","POST",cotizacionCampos);
            Caso(cotizada.Estado==400&&transporte.CotizacionesGuardadas==guardadosAntes,"ModelState inválido no guarda precio cero ni llama a API");
            cotizacionCampos["__RequestVerificationToken"]=Antiforgery(cotizada);cotizacionCampos["Cotizacion.Detalles[0].PrecioUnitario"]="15000,00";cotizada=await Enviar("/Ventas/Crear","POST",cotizacionCampos);
            Caso(cotizada.Estado==400&&transporte.CotizacionesGuardadas==guardadosAntes,"Coma decimal fuera del contrato HTML no se interpreta como separador de miles");
            cotizacionCampos["Cotizacion.Detalles[0].PrecioUnitario"]="15000.00";var editarCotizacion=await Enviar("/Ventas/Editar/2");Caso(editarCotizacion.Estado==200,"Edición con estado 73: HTTP="+editarCotizacion.Estado+" destino="+editarCotizacion.Destino);
            cotizacionCampos["__RequestVerificationToken"]=Antiforgery(editarCotizacion);cotizacionCampos["Cotizacion.IdCotizacion"]="2";cotizacionCampos["Cotizacion.IdEstado"]="73";var cotizacionEditada=await Enviar("/Ventas/Editar/2","POST",cotizacionCampos);
            Caso(cotizacionEditada.Estado==302&&transporte.CotizacionesEditadas==1,"Edición es-CR conserva precio, impuesto y total correctos");
        }finally{System.Globalization.CultureInfo.CurrentCulture=culturaAntes;System.Globalization.CultureInfo.CurrentUICulture=uiAntes;}
        var diarioPagina=await Enviar("/Contabilidad/Catalogos/diarios?nuevo=true");
        var diarioCampos=new Dictionary<string,string>{{"__RequestVerificationToken",Antiforgery(diarioPagina)},{"Nuevo","true"},{"Diario.Tipo","Compras"},{"Diario.Nombre","Diario de compras"},{"Diario.Prefijo","COM"},{"Diario.Efectivo","1"},{"Diario.Ganancia","2"},{"Diario.Perdida","3"},{"Diario.Activo","true"},{"Diario.Version",""}};
        var diarioGuardado=await Enviar("/Contabilidad/Catalogos/diarios?nuevo=true","POST",diarioCampos);
                Caso(diarioGuardado.Estado==302&&transporte.DiariosGuardados==1,"Diario válido hace PRG y envía una sola operación");
        diarioPagina=await Enviar("/Contabilidad/Catalogos/diarios?nuevo=true");diarioCampos["__RequestVerificationToken"]=Antiforgery(diarioPagina);diarioCampos["Diario.Efectivo"]="";
        diarioGuardado=await Enviar("/Contabilidad/Catalogos/diarios?nuevo=true","POST",diarioCampos);
        Caso(diarioGuardado.Estado==400&&diarioGuardado.Html.Contains("Seleccione una cuenta de efectivo válida.")&&diarioGuardado.Html.Contains("value=\"COM\"")&&diarioGuardado.Html.Contains("Diario de compras")&&transporte.DiariosGuardados==1,"Diario sin cuenta muestra campo y conserva datos sin enviar a API");
        diarioCampos["__RequestVerificationToken"]=Antiforgery(diarioGuardado);diarioCampos["Diario.Efectivo"]="1";diarioCampos["Diario.Prefijo"]="COM!";
        diarioGuardado=await Enviar("/Contabilidad/Catalogos/diarios?nuevo=true","POST",diarioCampos);
        Caso(diarioGuardado.Estado==400&&diarioGuardado.Html.Contains("únicamente letras, números o guiones")&&transporte.DiariosGuardados==1,"Prefijo inválido muestra validación específica sin enviar a API");
        diarioCampos["__RequestVerificationToken"]=Antiforgery(diarioGuardado);diarioCampos["Diario.Prefijo"]="COM";transporte.DiarioRechazado=true;
        diarioGuardado=await Enviar("/Contabilidad/Catalogos/diarios?nuevo=true","POST",diarioCampos);
        Caso(diarioGuardado.Estado==409&&diarioGuardado.Html.Contains("nombre o prefijo")&&diarioGuardado.Html.Contains("value=\"COM\"")&&transporte.DiariosGuardados==1,"Conflicto API conserva diario y muestra mensaje centralizado");transporte.DiarioRechazado=false;
        var impuestoPagina=await Enviar("/Contabilidad/Catalogos/impuestos?nuevo=true");var impuestoCampos=new Dictionary<string,string>{{"__RequestVerificationToken",Antiforgery(impuestoPagina)},{"Nuevo","true"},{"Impuesto.Nombre","IVA"},{"Impuesto.Porcentaje","13"},{"Impuesto.Activo","true"}};
        var impuestoGuardado=await Enviar("/Contabilidad/Catalogos/impuestos?nuevo=true","POST",impuestoCampos);Caso(impuestoGuardado.Estado==302&&transporte.ImpuestosGuardados==1,"Impuesto válido no valida modelos ajenos");
        impuestoPagina=await Enviar("/Contabilidad/Catalogos/impuestos?nuevo=true");impuestoCampos["__RequestVerificationToken"]=Antiforgery(impuestoPagina);impuestoCampos["Impuesto.Porcentaje"]="101";impuestoGuardado=await Enviar("/Contabilidad/Catalogos/impuestos?nuevo=true","POST",impuestoCampos);
        Caso(impuestoGuardado.Estado==400&&impuestoGuardado.Html.Contains("porcentaje entre 0 y 100")&&impuestoGuardado.Html.Contains("value=\"101\"")&&transporte.ImpuestosGuardados==1,"Impuesto inválido indica porcentaje y conserva valores");
        var configPagina=await Enviar("/Contabilidad/Catalogos/configuracion?nuevo=true");var configCampos=new Dictionary<string,string>{{"__RequestVerificationToken",Antiforgery(configPagina)},{"Nuevo","true"},{"Configuracion.Clave","CUENTA_CXP"},{"Configuracion.Cuenta","1"},{"Configuracion.Diario","1"},{"Configuracion.Distribucion","1"}};
        var configGuardada=await Enviar("/Contabilidad/Catalogos/configuracion?nuevo=true","POST",configCampos);Caso(configGuardada.Estado==302&&transporte.ConfiguracionesGuardadas==1,"Configuración válida no valida modelos ajenos");
        configPagina=await Enviar("/Contabilidad/Catalogos/configuracion?nuevo=true");configCampos["__RequestVerificationToken"]=Antiforgery(configPagina);configCampos["Configuracion.Cuenta"]="0";configGuardada=await Enviar("/Contabilidad/Catalogos/configuracion?nuevo=true","POST",configCampos);
        Caso(configGuardada.Estado==400&&configGuardada.Html.Contains("Seleccione la cuenta contable")&&configGuardada.Html.Contains("CUENTA_CXP")&&transporte.ConfiguracionesGuardadas==1,"Configuración inválida conserva operación y muestra cuenta");
        configPagina=await Enviar("/Contabilidad/Catalogos/configuracion?nuevo=true");configCampos["__RequestVerificationToken"]=Antiforgery(configPagina);configCampos["Configuracion.Clave"]="CIRCUITO_COBROS";configCampos.Remove("Configuracion.Cuenta");configCampos["Configuracion.Diario"]="2";
        configGuardada=await Enviar("/Contabilidad/Catalogos/configuracion?nuevo=true","POST",configCampos);
        Caso(configGuardada.Estado==400&&configGuardada.Html.Contains("diario activo de tipo Bancos")&&transporte.ConfiguracionesGuardadas==1,"Razor rechaza diario de Ventas para cobros sin enviar a API");
        configCampos["__RequestVerificationToken"]=Antiforgery(configGuardada);configCampos["Configuracion.Diario"]="3";configGuardada=await Enviar("/Contabilidad/Catalogos/configuracion?nuevo=true","POST",configCampos);
        Caso(configGuardada.Estado==302&&transporte.ConfiguracionesGuardadas==2,"Circuito válido sin campo Cuenta no valida modelos ajenos");
        configPagina=await Enviar("/Contabilidad/Catalogos/configuracion?nuevo=true");configCampos["__RequestVerificationToken"]=Antiforgery(configPagina);configCampos["Configuracion.Cuenta"]="1";configGuardada=await Enviar("/Contabilidad/Catalogos/configuracion?nuevo=true","POST",configCampos);
        Caso(configGuardada.Estado==400&&transporte.ConfiguracionesGuardadas==2,"Razor rechaza cuenta manipulada del circuito");
        var periodosPagina=await Enviar("/Contabilidad/Catalogos/periodos");var periodoCampos=new Dictionary<string,string>{{"__RequestVerificationToken",Antiforgery(periodosPagina)},{"Anio","2026"}};
        var periodoGuardado=await Enviar("/Contabilidad/Catalogos/periodos?handler=Periodo","POST",periodoCampos);Caso(periodoGuardado.Estado==302&&transporte.PeriodosGenerados==1,"Períodos válidos no validan formularios de catálogos ajenos");
        periodosPagina=await Enviar("/Contabilidad/Catalogos/periodos");periodoCampos["__RequestVerificationToken"]=Antiforgery(periodosPagina);periodoCampos["Anio"]="1899";periodoGuardado=await Enviar("/Contabilidad/Catalogos/periodos?handler=Periodo","POST",periodoCampos);
        Caso(periodoGuardado.Estado==400&&periodoGuardado.Html.Contains("año entre 1900 y 9998")&&periodoGuardado.Html.Contains("value=\"1899\"")&&transporte.PeriodosGenerados==1,"Año inválido conserva formulario y muestra validación específica");

        // Enviar los valores realmente renderizados, no un booleano escrito a mano.
        foreach(var apartado in new[]{"impuestos","diarios"})foreach(var habilitar in new[]{false,true}){
            var paginaActividad=await Enviar("/Contabilidad/Catalogos/"+apartado);
            var actionForm=Regex.Match(paginaActividad.Html,@"<form[^>]*action=""[^""]*handler=Actividad[^""]*""[^>]*>([\s\S]*?)</form>").Groups[1].Value;
            var objetivo=Regex.Match(actionForm,@"name=""habilitar""[^>]*value=""([^""]*)""").Groups[1].Value;
            Caso(objetivo==habilitar.ToString().ToLowerInvariant(),"HTML actividad "+apartado+" serializa booleano explícito "+habilitar);
            var camposEstado=new Dictionary<string,string>{{"__RequestVerificationToken",Antiforgery(paginaActividad)},{"registro","1"},{"habilitar",objetivo},{"version",Convert.ToBase64String(new byte[8])}};
            var cambio=await Enviar("/Contabilidad/Catalogos/"+apartado+"?handler=Actividad","POST",camposEstado);
            Caso(cambio.Estado==302&&(apartado=="impuestos"?transporte.ImpuestoActivo:transporte.DiarioActivo)==habilitar,"POST real "+apartado+" llega a API y cambia sólo actividad "+habilitar);
        }
        foreach(var apartado in new[]{"impuestos","diarios"})foreach(var incorrecto in new[]{"","no-es-bool"}){
            var antes=transporte.Actividades;var paginaActividad=await Enviar("/Contabilidad/Catalogos/"+apartado);
            var rechazo=await Enviar("/Contabilidad/Catalogos/"+apartado+"?handler=Actividad","POST",new(){{"__RequestVerificationToken",Antiforgery(paginaActividad)},{"registro","1"},{"habilitar",incorrecto},{"version",Convert.ToBase64String(new byte[8])}});
            Caso(rechazo.Estado==400&&transporte.Actividades==antes,"actividad inválida no escribe "+apartado);
        }
        var cuentaPagina=await Enviar("/Contabilidad/Listado_CuentaContable");
        foreach(var habilitar in new[]{false,true}){
            var cambio=await Enviar("/Contabilidad/Listado_CuentaContable?handler=CambiarEstado&Busqueda=Caja&Estado=1","POST",new(){{"__RequestVerificationToken",Antiforgery(cuentaPagina)},{"id","1"},{"habilitar",habilitar.ToString().ToLowerInvariant()}});
            Caso(cambio.Estado==302&&transporte.AccionCuenta==(habilitar?"habilitar":"inhabilitar"),"Cuenta envía acción explícita "+habilitar);
        }
        transporte.ErrorCuenta=HttpStatusCode.Conflict;
        var bloqueoCuenta=await Enviar("/Contabilidad/Listado_CuentaContable?handler=CambiarEstado&Busqueda=Caja&Estado=1","POST",new(){{"__RequestVerificationToken",Antiforgery(cuentaPagina)},{"id","1"},{"habilitar","false"}});
        var conservaCuenta=await Enviar("/Contabilidad/Listado_CuentaContable?Busqueda=Caja&Estado=1");
        Caso(bloqueoCuenta.Estado==302&&conservaCuenta.Html.Contains("subcuentas activas"),"restricción de cuenta conserva mensaje funcional");
        transporte.ErrorCuenta=HttpStatusCode.ServiceUnavailable;
        await Enviar("/Contabilidad/Listado_CuentaContable?handler=CambiarEstado","POST",new(){{"__RequestVerificationToken",Antiforgery(cuentaPagina)},{"id","1"},{"habilitar","false"}});
        conservaCuenta=await Enviar("/Contabilidad/Listado_CuentaContable");
        Caso(!conservaCuenta.Html.Contains("cuenta raíz se encuentra inhabilitada"),"fallo técnico no se atribuye falsamente a la principal");
        transporte.ErrorCuenta=null;

        var actividad=await Enviar("/Contabilidad/Catalogos/impuestos");
        var actividadCampos=new Dictionary<string,string>{{"__RequestVerificationToken",Antiforgery(actividad)},{"registro","1"},{"habilitar","false"},{"version",Convert.ToBase64String(new byte[8])}};
        transporte.ConflictoActividad=true;
        var actividadRespuesta=await Enviar("/Contabilidad/Catalogos/impuestos?handler=Actividad","POST",actividadCampos);
        Caso(actividadRespuesta.Estado==409&&!Regex.Matches(actividadRespuesta.Html,@"<li>([^<]*)</li>").Cast<Match>().Any(m=>m.Value.Contains("Seleccione la cuenta")||m.Value.Contains("Ingrese el nombre")),"Actividad de impuesto no arrastra validaciones de editores ajenos ante conflicto");
        transporte.ConflictoActividad=false;
        actividad=await Enviar("/Contabilidad/Catalogos/impuestos");actividadCampos["__RequestVerificationToken"]=Antiforgery(actividad);actividadCampos["version"]="";
        actividadRespuesta=await Enviar("/Contabilidad/Catalogos/impuestos?handler=Actividad","POST",actividadCampos);
        Caso(actividadRespuesta.Estado==400&&actividadRespuesta.Html.Contains("versión vigente"),"Actividad exige versión sin validar el diario");
        return total;
    }
    private static string FalloLocal()=>throw new InvalidOperationException("detalle-ficticio-no-publicar");
    private sealed record Respuesta(int Estado,string Destino,string Html);
    private sealed class Config:IConfiguracion{
        public string ObtenerValor(string k)=>"https://api.example.invalid/api";
        public string ObtenerMetodo(string s,string n)=>"https://api.example.invalid/api/"+(n switch{
            "EditarCotizacionFlujo"=>"Cotizacion/EditarCotizacionFlujo","ObtenerCotizacionPorId"=>"Cotizacion/ObtenerCotizacionPorId","RegistrarCotizacionFlujo"=>"Cotizacion/RegistrarCotizacionFlujo","ObtenerContactos"=>"Contacto/ObtenerContactos",
            "RegistrarIngresoProducto"=>"IngresoProducto/RegistrarIngresoProducto","ObtenerExistencia"=>"InventarioFisico/ObtenerExistencia",
            "ObtenerProductos"=>"Producto/ObtenerProductos","ObtenerBodegas"=>"Bodega/ObtenerBodegas","ObtenerContactosIngreso"=>"IngresoProducto/ObtenerContactos",
            "Login"=>"Autenticacion/Login","ActualizarUltimoAcceso"=>"Usuario/ActualizarUltimoAcceso",
            "AvanzarCotizacionAOrdenDeVenta"=>"Cotizacion/AvanzarCotizacionAOrdenDeVenta","ObtenerCotizacionesFlujo"=>"Cotizacion/ObtenerCotizacionesFlujo","ObtenerTerminosPago"=>"TerminoPago",
            "ObtenerTiposCuenta"=>"Banco/ObtenerTiposCuenta","ObtenerCuentasContables"=>"Banco/ObtenerCuentasContables","ObtenerCuentasBancarias"=>"Banco/ObtenerCuentasBancarias","RegistrarPagoCliente"=>"Banco/RegistrarPagoCliente","ObtenerMovimientos"=>"Banco/ObtenerMovimientos",
            "ObtenerCuentasPorCobrar"=>"CuentasPorCobrar/empresa","ObtenerFacturas"=>"Factura","ObtenerEstadosFactura"=>"Factura/estados",
            _=>throw new NotSupportedException(n)});
    }
    private sealed class ApiFalsa:HttpMessageHandler{
        public bool RutaExistenciaNoEncontrada;
        public Abstracciones.Modelos.CotizacionRequest? CotizacionRecibida;public bool CatalogoCotizacionAusente,FalloCotizacion;public int CotizacionesEditadas;public int CotizacionesGuardadas;public int RecepcionesEnviadas;public bool Comprador;public bool CompraListaFacturar,CompraParcial,CompraContado,FacturaRegistrada,FacturaFallo;public int FacturasCompraGuardadas;public int DiariosGuardados,ImpuestosGuardados,ConfiguracionesGuardadas,PeriodosGenerados;public bool DiarioRechazado;public bool Super,NoDisponible,Revocada,Multirrol,Cliente;public bool CompraCancelada,ConflictoCompra,FalloCatalogo;public int ComprasGuardadas,ComprasEditadas,ComprasConsultadas;public bool CompraConTotalesManipulados;public HttpStatusCode EstadoTerminos=HttpStatusCode.OK,EstadoCuentas=HttpStatusCode.OK;public int FacturasConsultadas,Pagos;public string? CodigoCobro;public bool FalloCobroTecnico;public int SolicitudesCobro;public bool PagoRechazado,ClientesVacios;private string tokenEmitido="";public bool JwtIncorrecto;public int Auxiliares,Logins;public HttpStatusCode EstadoLogin=HttpStatusCode.OK;
        public bool ImpuestoActivo=true,DiarioActivo=true; public int Actividades; public string? AccionCuenta;public HttpStatusCode? ErrorCuenta;
        public bool ConflictoActividad;public bool AsientoRevertido;public int CorreccionesContables;public int EstadosContables;public int AsientosEditados;public HttpStatusCode FalloEstadoContable=HttpStatusCode.OK;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct){
            var rol=Super?"Superadministrador":Cliente?"Cliente":Comprador?"Comprador":"Administrador";var roles=Multirrol&&!Cliente?new[]{"Administrador","Contador"}:new[]{rol};
            if(request.RequestUri!.AbsolutePath.EndsWith("/ActualizarUltimoAcceso")){Auxiliares++;return new(HttpStatusCode.NotFound){Content=new StringContent("{}",Encoding.UTF8,"application/json")};}
            if(request.RequestUri.AbsolutePath.EndsWith("/Login")){
                Logins++;if(EstadoLogin!=HttpStatusCode.OK)return new(EstadoLogin){Content=new StringContent("{}",Encoding.UTF8,"application/json")};
                var texto=await request.Content!.ReadAsStringAsync(ct);
                if(texto.Contains("incorrecta"))return Json(new{ValidacionExitosa=false});
                var claims=new List<Claim>{new(ClaimTypes.Name,"persona"),new(ClaimTypes.NameIdentifier,"7"),new(ClaimTypes.Email,"persona@example.invalid"),new(ClaimTypes.Role,rol)};
                if(Multirrol&&!Cliente)claims.Add(new(ClaimTypes.Role,"Contador"));
                claims.Add(Super?new("Ambito","Plataforma"):new("Empresa","8"));
                var jwt=new JwtSecurityToken(claims:claims,expires:DateTime.UtcNow.AddMinutes(10));
                tokenEmitido=new JwtSecurityTokenHandler().WriteToken(jwt);return Json(new{ValidacionExitosa=true,AccessToken=tokenEmitido});
            }
            if(request.RequestUri.AbsolutePath is "/api/Contabilidad/impuestos/1" or "/api/Contabilidad/diarios/1"){
                if(ConflictoActividad)return new(HttpStatusCode.Conflict){Content=JsonContent.Create(new{codigo="CONTABILIDAD_51503",mensaje="El registro fue modificado. Vuelva a consultarlo antes de guardar."})};
                using var contenido=JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));var activo=contenido.RootElement.GetProperty("activo").GetBoolean();Actividades++;if(request.RequestUri.AbsolutePath.Contains("impuestos"))ImpuestoActivo=activo;else DiarioActivo=activo;return Json(1);
            }
            if(request.RequestUri.AbsolutePath=="/api/CuentaContable")return Json(new[]{new CuentaContableApiService.CuentaFila(1,"1.01","Caja","Activo","Deudora",1,1,"Activo",null,null,false,null,null)});
            if(request.RequestUri.AbsolutePath.StartsWith("/api/CuentaContable/1/")){AccionCuenta=request.RequestUri.Segments.Last();return ErrorCuenta.HasValue?new(ErrorCuenta.Value){Content=JsonContent.Create(new{codigo="CUENTA_SUBCUENTAS_ACTIVAS",mensaje="No puede inhabilitar esta cuenta porque tiene subcuentas activas. Inhabilite primero las subcuentas."})}:new(HttpStatusCode.NoContent);}

            if(request.RequestUri.AbsolutePath=="/api/Contabilidad/catalogos")return Json(new Abstracciones.Modelos.CatalogosContabilidad{Diarios=[new(){Id=1,Tipo="Compras",Nombre="Compras",Prefijo="COM",Efectivo=1,Ganancia=2,Perdida=3,Activo=DiarioActivo,Version=new byte[8]},new(){Id=2,Tipo="Ventas",Nombre="Ventas",Prefijo="VEN",Efectivo=1,Ganancia=2,Perdida=3,Activo=true,Version=new byte[8]},new(){Id=3,Tipo="Bancos",Nombre="Bancos",Prefijo="BAN",Efectivo=1,Ganancia=2,Perdida=3,Activo=true,Version=new byte[8]}],Distribuciones=[new(){Id=1,Nombre="Distribución sintética",Activo=true}],Impuestos=[new(){Id=1,Nombre="IVA",Porcentaje=13,Activo=ImpuestoActivo,Version=new byte[8]}],Cuentas=[new(){Id=1,Nombre="Caja General",Activo=true,Movimientos=true},new(){Id=2,Nombre="Otros ingresos",Activo=true,Movimientos=true},new(){Id=3,Nombre="Otros gastos",Activo=true,Movimientos=true}]});
            if(request.RequestUri.AbsolutePath=="/api/Contabilidad/diarios"){if(DiarioRechazado)return new(HttpStatusCode.Conflict){Content=JsonContent.Create(new{codigo="CONTABILIDAD_51506",mensaje="Ya existe un registro con ese nombre o prefijo."})};var d=await request.Content!.ReadFromJsonAsync<Abstracciones.Modelos.DiarioContable>(cancellationToken:ct);if(d?.Tipo!="Compras"||d.Nombre!="Diario de compras"||d.Prefijo!="COM"||d.Efectivo!=1||d.Ganancia!=2||d.Perdida!=3)throw new Exception("Contrato de diario incorrecto");DiariosGuardados++;return Json(1);}
            if(request.RequestUri.AbsolutePath=="/api/Contabilidad/impuestos"){ImpuestosGuardados++;return Json(1);}
            if(request.RequestUri.AbsolutePath=="/api/Contabilidad/configuracion"){ConfiguracionesGuardadas++;return Json(1);}
            if(request.RequestUri.AbsolutePath=="/api/Contabilidad/periodos/2026"){PeriodosGenerados++;return Json(1);}
            if(request.Headers.Authorization?.Scheme!="Bearer"||request.Headers.Authorization.Parameter!=tokenEmitido)JwtIncorrecto=true;
            if(request.RequestUri.AbsolutePath.EndsWith("/Sesion"))return Revocada?new(HttpStatusCode.Unauthorized){Content=new StringContent("{}",Encoding.UTF8,"application/json")}:NoDisponible?new(HttpStatusCode.ServiceUnavailable){Content=new StringContent("{}",Encoding.UTF8,"application/json")}:Json(new{IdUsuario=7,IdEmpresa=Super?(int?)null:8,NombreUsuario="persona",Correo="persona@example.invalid",Roles=roles,ExpiraUtc=DateTimeOffset.UtcNow.AddMinutes(10)});
            if(request.RequestUri.AbsolutePath=="/api/Contabilidad/catalogos")return Json(new Abstracciones.Modelos.CatalogosContabilidad{Diarios=[new(){Id=1,Tipo="Compras",Nombre="Compras",Prefijo="COM",Efectivo=1,Ganancia=2,Perdida=3,Activo=DiarioActivo,Version=new byte[8]},new(){Id=2,Tipo="Ventas",Nombre="Ventas",Prefijo="VEN",Efectivo=1,Ganancia=2,Perdida=3,Activo=true,Version=new byte[8]},new(){Id=3,Tipo="Bancos",Nombre="Bancos",Prefijo="BAN",Efectivo=1,Ganancia=2,Perdida=3,Activo=true,Version=new byte[8]}],Distribuciones=[new(){Id=1,Nombre="Distribución sintética",Activo=true}],Cuentas=[new(){Id=1,Nombre="Caja General",Activo=true,Movimientos=true},new(){Id=2,Nombre="Otros ingresos",Activo=true,Movimientos=true},new(){Id=3,Nombre="Otros gastos",Activo=true,Movimientos=true}]});
            if(request.RequestUri.AbsolutePath=="/api/Contabilidad/diarios"){if(DiarioRechazado)return new(HttpStatusCode.Conflict){Content=JsonContent.Create(new{codigo="CONTABILIDAD_51506",mensaje="Ya existe un registro con ese nombre o prefijo."})};var d=await request.Content!.ReadFromJsonAsync<Abstracciones.Modelos.DiarioContable>(cancellationToken:ct);if(d?.Tipo!="Compras"||d.Nombre!="Diario de compras"||d.Prefijo!="COM"||d.Efectivo!=1||d.Ganancia!=2||d.Perdida!=3)throw new Exception("Contrato de diario incorrecto");DiariosGuardados++;return Json(1);}
            if(request.RequestUri.AbsolutePath=="/api/Contabilidad/impuestos"){ImpuestosGuardados++;return Json(1);}
            if(request.RequestUri.AbsolutePath=="/api/Contabilidad/configuracion"){ConfiguracionesGuardadas++;return Json(1);}
            if(request.RequestUri.AbsolutePath=="/api/Contabilidad/periodos/2026"){PeriodosGenerados++;return Json(1);}
            if(request.Headers.Authorization?.Scheme!="Bearer"||string.IsNullOrWhiteSpace(request.Headers.Authorization.Parameter))JwtIncorrecto=true;
            var ruta=request.RequestUri.AbsolutePath;
            if (ruta == "/api/InventarioFisico/ObtenerExistencia")
            {
                if (RutaExistenciaNoEncontrada || !request.RequestUri.Query.Contains("permitirSinExistencia=true"))
                    return new(HttpStatusCode.NotFound);
                return new(HttpStatusCode.NoContent);
            }
            if(ruta=="/api/IngresoProducto/RegistrarIngresoProducto"){var d=await request.Content!.ReadFromJsonAsync<Abstracciones.Modelos.IngresoProductoRegistro>(cancellationToken:ct);if(d?.IdOrdenCompra!=1||d.ClaveOperacion is null||d.ClaveOperacion==Guid.Empty||d.IdEmpresa!=8||d.IdUsuario!=7||d.Cantidad!=4||d.TipoOperacion!="recepcion")throw new Exception("Recepción no conserva el vínculo o contexto");RecepcionesEnviadas++;return Json("Ingreso de producto registrado con éxito");}
            if(ruta=="/api/Cotizacion/Responsables")return Json(new[]{new Abstracciones.Modelos.ResponsableVentaItem{IdUsuario=1,Nombre="Responsable ficticio",Activo=true}});
            if(ruta=="/api/Contacto/ObtenerContactos" || ruta=="/api/Contacto/ObtenerContactos/catalogo-ventas")return Json(new[]{new Abstracciones.Modelos.ContactoResponse{IdCliente=1,Nombre="Cliente ficticio",IdEstado=1}});
            if(ruta=="/api/Cotizacion/ObtenerCotizacionPorId/2")return Json(new Abstracciones.Modelos.CotizacionResponseDetallada{IdCotizacion=2,IdEmpresa=8,IdCliente=1,IdEstado=73,NombreEstado="Cotización",NumeroCotizacion="COT-EDICION-TEST",FechaEmision=new(2026,12,1),Moneda="CRC",Detalles=new()});
            if(ruta=="/api/Cotizacion/EditarCotizacionFlujo"){var c=await request.Content!.ReadFromJsonAsync<Abstracciones.Modelos.CotizacionRequest>(cancellationToken:ct);CotizacionRecibida=c;if(c?.Total!=33900||c.IdEmpresa!=8||c.IdEstado!=73||c.Detalles[0].PrecioUnitario!=15000||c.Detalles[0].PorcentajeImpuesto!=13)throw new Exception("Importes de edición incorrectos");CotizacionesEditadas++;return Json(2);}
            if(ruta=="/api/Cotizacion/RegistrarCotizacionFlujo"){
              if(CatalogoCotizacionAusente)return new(HttpStatusCode.ServiceUnavailable){Content=JsonContent.Create(new{codigo="CATALOGO_COTIZACION_NO_CONFIGURADO"})};
              if(FalloCotizacion)return new(HttpStatusCode.InternalServerError){Content=JsonContent.Create(new{detail="detalle técnico ficticio no publicar"})};
              var c=await request.Content!.ReadFromJsonAsync<Abstracciones.Modelos.CotizacionRequest>(cancellationToken:ct);CotizacionRecibida=c;if(c?.IdEstado!=0||c.IdEmpresa!=8||c.Total!=33900||c.Detalles.Count!=1)throw new Exception("Contrato de cotización inválido");CotizacionesGuardadas++;return Json(1);
            }
            if(ruta=="/api/Producto/ObtenerProductos")return Json(new Abstracciones.Modelos.ProductoCatalogoRespuesta{Pagina=1,TamanoPagina=10,Total=1,Items=[new(){IdProducto=1,Nombre="Producto A",Codigo="A",Estado="Activo"}]});
            if(ruta=="/api/Bodega/ObtenerBodegas")return Json(new[]{new Abstracciones.Modelos.BodegaCatalogoItem{IdBodega=1,Nombre="Bodega ficticia",Estado="Activo"}});
            if(ruta=="/api/IngresoProducto/ObtenerContactos")return Json(new[]{new Abstracciones.Modelos.ContactoIngresoItem{IdContacto=1,Nombre="Proveedor ficticio"}});
            if(ruta=="/api/Contabilidad/asientos/1")return Json(new Abstracciones.Modelos.AsientoContable{Id=1,Numero="AST-FAC-1",Origen="Factura",Estado="Emitida",EsVigente=true,Diario=null,Fecha=new DateTime(2026,12,8),TotalDebe=107350,TotalHaber=107350});
            if(ruta=="/api/Contabilidad/asientos/15"&&request.Method==HttpMethod.Put){AsientosEditados++;return Json(15);}
            if(ruta=="/api/Contabilidad/asientos/15")return Json(new Abstracciones.Modelos.AsientoContable{Id=15,Numero="BAN-4-TEST",Origen="CobroVenta",OrigenId=4,Diario=3,Estado="Borrador",EsVigente=true,PuedeEditar=true,PuedeCancelar=true,PuedeContabilizar=true,Moneda="CRC",TipoCambio=1,Fecha=new DateTime(2026,12,5),Version=new byte[8],TotalDebe=5000,TotalHaber=5000,Lineas=[new(){Cuenta=1,Debe=5000},new(){Cuenta=3,Haber=5000}]});
            if(ruta=="/api/Contabilidad/asientos/15/estado"){
            var estado=await request.Content!.ReadFromJsonAsync<Abstracciones.Modelos.AccionContable>(cancellationToken:ct);
            if(estado?.Accion is not("cancelar" or "contabilizar" or "revertir")||estado.Version?.Length!=8||estado.ClaveOperacion is null||estado.Correccion!=null)throw new Exception("Contrato de estado incorrecto");
            EstadosContables++;return FalloEstadoContable==HttpStatusCode.OK?Json(16):new(FalloEstadoContable){Content=new StringContent("{\"codigo\":\"CONTABILIDAD_51503\",\"mensaje\":\"El registro fue modificado. Vuelva a consultarlo antes de guardar.\"}",Encoding.UTF8,"application/problem+json")};}
            if(ruta=="/api/Contabilidad/asientos/7/estado"){
            var correccion=await request.Content!.ReadFromJsonAsync<Abstracciones.Modelos.AccionContable>(cancellationToken:ct);
            if(correccion?.Accion!="corregir"||correccion.ClaveOperacion is null||correccion.Correccion?.Lineas.Count!=3||correccion.Version?.Length!=8)throw new Exception("Contrato correctivo incompleto");
            CorreccionesContables++;return Json(9);}
            if(ruta=="/api/Contabilidad/asientos/7")return Json(new Abstracciones.Modelos.AsientoContable{Id=7,Numero="COM-TEST",Origen="Compra",OrigenId=14,Diario=1,Estado="Contabilizado",EsVigente=!AsientoRevertido,IdReversion=AsientoRevertido?8:null,PuedeCorregir=!AsientoRevertido,Moneda="CRC",TipoCambio=1,Fecha=new DateTime(2026,12,1),Version=new byte[8],TotalDebe=113000,TotalHaber=113000,Lineas=[new(){Cuenta=1,Debe=100000},new(){Cuenta=2,Debe=13000},new(){Cuenta=3,Haber=113000}]});
            if(ruta=="/api/Banco/ObtenerTiposCuenta")return Json(new[]{new{IdTipoCuenta=9,Nombre="Cuenta corriente"}});
            if(ruta=="/api/Banco/ObtenerCuentasContables")return Json(new[]{new{IdCuentaContable=1,NombreCompleto="1102 Bancos"}});
            if(ruta=="/api/Banco/ObtenerCuentasBancarias")return Json(new[]{new{IdCuentaBancaria=1,IdEmpresa=8,IdEstado=1,NumeroCuenta="CUENTA-FICTICIA",TipoCuenta="Corriente",Moneda="CRC"}});
            if(ruta=="/api/Banco/ObtenerMovimientos")return Json(new{Items=new[]{new{IdMovimientoBancario=7,NumeroCuenta="CUENTA-FICTICIA",Moneda="CRC",FechaMovimiento=new DateTime(2026,12,4),TipoMovimiento="Ingreso",Monto=10000m,Estado="Activo",Descripcion="Abono sintético"},new{IdMovimientoBancario=8,NumeroCuenta="CUENTA-USD",Moneda="USD",FechaMovimiento=new DateTime(2026,12,4),TipoMovimiento="Egreso",Monto=50m,Estado="Activo",Descripcion="Salida sintética"}},Total=2});
            if(ruta=="/api/Banco/RegistrarPagoCliente"){SolicitudesCobro++;if(CodigoCobro!=null)return new(HttpStatusCode.Conflict){Content=JsonContent.Create(new{codigo=CodigoCobro,mensaje=ASEISA.Errores.MensajesErrores.Codigo(CodigoCobro,409).Mensaje})};if(FalloCobroTecnico)return new(HttpStatusCode.ServiceUnavailable){Content=JsonContent.Create(new{codigo="SERVICIO_NO_DISPONIBLE",mensaje="Servicio no disponible"})};var datosPago=await request.Content!.ReadFromJsonAsync<PagoClienteRequest>(cancellationToken:ct);if(datosPago?.ClaveOperacion==null||datosPago.ClaveOperacion==Guid.Empty)throw new Exception("El pago debe conservar su clave de operación");Pagos++;return PagoRechazado?new(HttpStatusCode.BadRequest){Content=new StringContent("\"El monto a pagar no puede superar el saldo pendiente de la factura.\"",Encoding.UTF8,"application/json")}:Json("Pago registrado");}
            if(ruta=="/api/Cotizacion/AvanzarCotizacionAOrdenDeVenta")return new(HttpStatusCode.BadRequest){Content=new StringContent("{\"status\":400,\"mensaje\":\"No hay existencias suficientes en la bodega de la empresa para crear la orden de venta.\"}",Encoding.UTF8,"application/problem+json")};
            if(ruta=="/api/Cotizacion/ObtenerCotizacionesFlujo")return Json(new{pagina=1,tamanoPagina=10,total=1,items=new[]{new{IdCotizacion=1,NombreCliente=ClientesVacios?null:"Cliente ficticio",NumeroCotizacion="COT-PRUEBA",Estado="Cotización",FechaEmision=DateTime.UtcNow}}});
            if(ruta=="/api/TerminoPago" || ruta=="/api/TerminoPago/catalogo-facturacion")return EstadoTerminos==HttpStatusCode.OK?Json(Array.Empty<object>()):new(EstadoTerminos){Content=new StringContent("{}",Encoding.UTF8,"application/json")};
            if(ruta=="/api/CuentasPorCobrar/empresa/8/usuario/7" || ruta=="/api/Banco/catalogo-cobros")return EstadoCuentas==HttpStatusCode.OK?Json(new[]{new{IdCuentaCobrar=1,NombreCliente="Cliente ficticio",NumeroFactura="FAC-PRUEBA",Moneda="CRC",FechaEmision=DateTime.UtcNow,FechaVencimiento=DateTime.UtcNow,SaldoPendiente=100,EstadoMorosidad="Al día"}}):new(EstadoCuentas){Content=new StringContent("{}",Encoding.UTF8,"application/json")};
            if(ruta is "/api/Factura" or "/api/Factura/estados"){FacturasConsultadas++;return Json(Array.Empty<object>());}
            if(ruta.StartsWith("/api/Compra")){
                ComprasConsultadas++;
                if(ruta=="/api/Compra/catalogos")return FalloCatalogo?new(HttpStatusCode.ServiceUnavailable){Content=new StringContent("{}",Encoding.UTF8,"application/json")}:Json(new Abstracciones.Modelos.CompraCatalogosResponse{Moneda="CRC",
                    Proveedores=[new(){IdProveedor=1,Nombre="Proveedor ficticio",IdTerminoPagoPredeterminado=1}],Productos=[new(){IdProducto=1,Nombre="Producto A",Codigo="A",CostoReferencia=10000,PorcentajeIVA=13},new(){IdProducto=2,Nombre="Producto B",Codigo="B",CostoReferencia=5000,PorcentajeIVA=4}],TerminosPago=[new(){IdTerminoPago=1,Nombre="Pago inmediato",DiasCredito=0}],Estados=[new(){IdEstado=10,Nombre="Solicitud de cotizacion"},new(){IdEstado=11,Nombre="Solicitud enviada"},new(){IdEstado=12,Nombre="Orden de compra"},new(){IdEstado=13,Nombre="Cancelada"}]});
                var compra=new Abstracciones.Modelos.CompraResponse{Moneda="CRC",IdCompra=1,IdEmpresa=8,IdProveedor=1,Proveedor="Proveedor ficticio",NumeroOrden="OC-0000000001",IdTerminoPago=1,TerminoPago="Pago inmediato",IdEstado=CompraCancelada?13:10,Estado=CompraCancelada?"Cancelada":"Solicitud de cotizacion",FechaRegistro=new DateTime(2026,12,1),FechaCreacion=new DateTime(2026,12,1),Productos=[new(){IdProducto=1,Codigo="A",Producto="Producto A",Cantidad=2,PrecioUnitario=10000,PorcentajeIVA=13}],Subtotal=20000,IVA=2600,Total=22600};
                if(CompraListaFacturar||CompraParcial||CompraContado){compra.Estado="Orden de compra";compra.DiasCredito=CompraContado?0:30;compra.TerminoPago=CompraContado?"Contado":"30 días";compra.TieneRecepciones=true;compra.RecepcionCompleta=!CompraParcial;compra.PuedeFacturar=CompraListaFacturar&&!FacturaRegistrada;compra.MotivoFacturacion=CompraContado?"La facturación de contado está bloqueada.":CompraParcial?"Complete las recepciones de todos los productos.":null;compra.Productos[0].CantidadRecibida=CompraParcial?1:2;compra.Productos[0].CantidadPendiente=CompraParcial?1:0;
                if(FacturaRegistrada){compra.PuedeFacturar=false;compra.IdCuentaPagar=20;compra.Factura=new(){IdFacturaProveedor=10,Numero="PROV-TEST",IdCuentaPagar=20,IdAsiento=30,NumeroAsiento="COM-1",EstadoAsiento="Borrador",EstadoObligacion="Pendiente",Total=22600,SaldoPendiente=22600,DiasCredito=30,Moneda="CRC",Fecha=new(2026,12,1),Vencimiento=new(2026,12,31),Productos=compra.Productos};}}
                if(ruta=="/api/Compra/FacturarOrdenCompra"){
                  if(FacturaFallo)return new(HttpStatusCode.Conflict){Content=JsonContent.Create(new{codigo="CONTABILIDAD_51505",mensaje="El período no está abierto."})};
                  if(CompraContado)return new(HttpStatusCode.Conflict){Content=JsonContent.Create("La facturación de contado permanece bloqueada.")};
                  var d=await request.Content!.ReadFromJsonAsync<Abstracciones.Modelos.ComprasFacturarRequest>(cancellationToken:ct);if(d?.IdOrdenCompra!=1||d.NumeroFacturaProveedor!="PROV-TEST"||d.IdEmpresa!=0||d.IdProveedor!=0||d.IdUsuario!=0)throw new Exception("Contrato de facturación manipulado");
                  FacturasCompraGuardadas++;FacturaRegistrada=true;return Json(new Abstracciones.Modelos.ComprasFacturarResponse{IdFacturaProveedor=10,IdCuentaPagar=20,IdAsiento=30,NumeroAsiento="COM-1"});}
                if(ruta=="/api/Compra/1/anular"){CompraCancelada=true;return Json(1);}
                if(ruta=="/api/Compra/1/estado")return ConflictoCompra?new(HttpStatusCode.Conflict){Content=new StringContent("\"La compra cambió. Vuelva a consultarla.\"",Encoding.UTF8,"application/json")}:Json(1);
                if(request.Method==HttpMethod.Get)return ruta=="/api/Compra"?Json(new Abstracciones.Modelos.CompraPaginaResponse{Compras=[compra],Paginacion=new(){TotalRegistros=1,Pagina=1,TamanoPagina=20,TotalPaginas=1}}):Json(compra);
                if(request.Method==HttpMethod.Post||request.Method==HttpMethod.Put){
                    var cuerpo=await request.Content!.ReadFromJsonAsync<Abstracciones.Modelos.CompraRequest>(cancellationToken:ct);if(cuerpo!.IdProveedor!=1)throw new Exception("Proveedor ficticio inválido");
                    var bruto=await request.Content.ReadAsStringAsync(ct);CompraConTotalesManipulados=bruto.Contains("idEmpresa")||bruto.Contains("total\"");
                    if(ConflictoCompra)return new(HttpStatusCode.Conflict){Content=new StringContent("{\"codigoCompra\":\"VERSION_OBSOLETA\"}",Encoding.UTF8,"application/json")};
                    if(request.Method==HttpMethod.Post)ComprasGuardadas++;else ComprasEditadas++;
                    return Json(new Abstracciones.Modelos.CompraGuardadaResponse{IdCompra=1,NumeroOrden="OC-0000000001",Total=27800});
                }
            }
            if(ruta=="/api/Plataforma")return Json(new VistaPlataforma());
            throw new InvalidOperationException("Ruta ficticia no prevista: "+ruta);
        }
        private static HttpResponseMessage Json(object datos)=>new(HttpStatusCode.OK){Content=new StringContent(JsonSerializer.Serialize(datos),Encoding.UTF8,"application/json")};
        protected override void Dispose(bool disposing){} // Compartido por clientes ficticios de distintas solicitudes.
    }
}
