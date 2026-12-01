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
        builder.Services.AddHttpClient();builder.Services.AddHttpClient("SesionSeguridad");builder.Services.AddHttpClient<PlataformaApiService>();builder.Services.AddHttpClient<ComprasApiService>();builder.Services.AddHttpClient<FacturaApiService>();builder.Services.AddHttpClient<TerminoPagoApiService>();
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
        var formularioPago=await Enviar("/Banco/RegistrarPago");
        Caso(formularioPago.Estado==200&&formularioPago.Html.Contains("FAC-PRUEBA")&&formularioPago.Html.Contains("CUENTA-FICTICIA"),"Registrar Pago carga ambos catálogos y renderiza formulario real");
        string TokenPago(Respuesta r)=>WebUtility.HtmlDecode(Regex.Match(r.Html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);
        var camposPago=new Dictionary<string,string>{{"__RequestVerificationToken",TokenPago(formularioPago)},{"Pago.IdCuentaCobrar","1"},{"Pago.IdCuentaBancaria","1"},{"Pago.FechaPago","2026-11-29T12:00"},{"Pago.Monto","10"},{"Pago.MetodoPago","Transferencia"}};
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
        edicionCompra=await Enviar("/Compras/Editar/1");camposCompra["__RequestVerificationToken"]=Antiforgery(edicionCompra);transporte.ConflictoCompra=true;editada=await Enviar("/Compras/Editar/1","POST",camposCompra);Caso(editada.Estado==409&&editada.Html.Contains("fue modificada")&&transporte.ComprasEditadas==1,"Compras conserva datos ante conflicto concurrente");transporte.ConflictoCompra=false;
        compras=await Enviar("/Compras/Listado");var anulada=await Enviar("/Compras/Listado?handler=Anular","POST",new(){{"__RequestVerificationToken",Antiforgery(compras)},{"id","1"}});Caso(anulada.Estado==302&&transporte.CompraCancelada,"Compras anulación POST conserva PRG");detalleCompra=await Enviar("/Compras/Detalle/1");Caso(detalleCompra.Estado==200&&detalleCompra.Html.Contains("La compra está cancelada")&&!detalleCompra.Html.Contains("Confirmar orden"),"Compra cancelada sólo ofrece consulta");
        transporte.FalloCatalogo=true;crearCompra=await Enviar("/Compras/Crear");Caso(crearCompra.Estado==503&&!crearCompra.Html.Contains("Compra registrada exitosamente"),"Compras catálogo caído no muestra listado vacío ni éxito");transporte.FalloCatalogo=false;
        cookies.Clear();transporte.Cliente=true;await Login();var consultasAntes=transporte.ComprasConsultadas;compras=await Enviar("/Compras/Listado");Caso(compras.Estado==403&&transporte.ComprasConsultadas==consultasAntes,"Cliente sin rol empresarial no accede ni por URL directa");transporte.Cliente=false;
        return total;
    }
    private static string FalloLocal()=>throw new InvalidOperationException("detalle-ficticio-no-publicar");
    private sealed record Respuesta(int Estado,string Destino,string Html);
    private sealed class Config:IConfiguracion{
        public string ObtenerValor(string k)=>"https://api.example.invalid/api";
        public string ObtenerMetodo(string s,string n)=>"https://api.example.invalid/api/"+(n switch{
            "Login"=>"Autenticacion/Login","ActualizarUltimoAcceso"=>"Usuario/ActualizarUltimoAcceso",
            "ObtenerCotizacionesFlujo"=>"Cotizacion/ObtenerCotizacionesFlujo","ObtenerTerminosPago"=>"TerminoPago",
            "ObtenerCuentasBancarias"=>"Banco/ObtenerCuentasBancarias","RegistrarPagoCliente"=>"Banco/RegistrarPagoCliente","ObtenerMovimientos"=>"Banco/ObtenerMovimientos",
            "ObtenerCuentasPorCobrar"=>"CuentasPorCobrar/empresa","ObtenerFacturas"=>"Factura","ObtenerEstadosFactura"=>"Factura/estados",
            _=>throw new NotSupportedException(n)});
    }
    private sealed class ApiFalsa:HttpMessageHandler{
        public bool Super,NoDisponible,Revocada,Multirrol,Cliente;public bool CompraCancelada,ConflictoCompra,FalloCatalogo;public int ComprasGuardadas,ComprasEditadas,ComprasConsultadas;public bool CompraConTotalesManipulados;public HttpStatusCode EstadoTerminos=HttpStatusCode.OK,EstadoCuentas=HttpStatusCode.OK;public int FacturasConsultadas,Pagos;public bool PagoRechazado,ClientesVacios;private string tokenEmitido="";public bool JwtIncorrecto;public int Auxiliares,Logins;public HttpStatusCode EstadoLogin=HttpStatusCode.OK;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct){
            var rol=Super?"Superadministrador":Cliente?"Cliente":"Administrador";var roles=Multirrol&&!Cliente?new[]{"Administrador","Contador"}:new[]{rol};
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
            if(request.Headers.Authorization?.Scheme!="Bearer"||request.Headers.Authorization.Parameter!=tokenEmitido)JwtIncorrecto=true;
            if(request.RequestUri.AbsolutePath.EndsWith("/Sesion"))return Revocada?new(HttpStatusCode.Unauthorized){Content=new StringContent("{}",Encoding.UTF8,"application/json")}:NoDisponible?new(HttpStatusCode.ServiceUnavailable){Content=new StringContent("{}",Encoding.UTF8,"application/json")}:Json(new{IdUsuario=7,IdEmpresa=Super?(int?)null:8,NombreUsuario="persona",Correo="persona@example.invalid",Roles=roles,ExpiraUtc=DateTimeOffset.UtcNow.AddMinutes(10)});
            if(request.Headers.Authorization?.Scheme!="Bearer"||string.IsNullOrWhiteSpace(request.Headers.Authorization.Parameter))JwtIncorrecto=true;
            var ruta=request.RequestUri.AbsolutePath;
            if(ruta=="/api/Banco/ObtenerCuentasBancarias")return Json(new[]{new{IdCuentaBancaria=1,IdEmpresa=8,IdEstado=1,NumeroCuenta="CUENTA-FICTICIA",TipoCuenta="Corriente",Moneda="CRC"}});
            if(ruta=="/api/Banco/ObtenerMovimientos")return Json(new{Items=Array.Empty<object>(),Total=0});
            if(ruta=="/api/Banco/RegistrarPagoCliente"){Pagos++;return PagoRechazado?new(HttpStatusCode.BadRequest){Content=new StringContent("\"El monto a pagar no puede superar el saldo pendiente de la factura.\"",Encoding.UTF8,"application/json")}:Json("Pago registrado");}
            if(ruta=="/api/Cotizacion/ObtenerCotizacionesFlujo")return Json(new{pagina=1,tamanoPagina=10,total=1,items=new[]{new{IdCotizacion=1,NombreCliente=ClientesVacios?null:"Cliente ficticio",NumeroCotizacion="COT-PRUEBA",Estado="Cotización",FechaEmision=DateTime.UtcNow}}});
            if(ruta=="/api/TerminoPago")return EstadoTerminos==HttpStatusCode.OK?Json(Array.Empty<object>()):new(EstadoTerminos){Content=new StringContent("{}",Encoding.UTF8,"application/json")};
            if(ruta=="/api/CuentasPorCobrar/empresa/8/usuario/7")return EstadoCuentas==HttpStatusCode.OK?Json(new[]{new{IdCuentaCobrar=1,NombreCliente="Cliente ficticio",NumeroFactura="FAC-PRUEBA",FechaEmision=DateTime.UtcNow,FechaVencimiento=DateTime.UtcNow,SaldoPendiente=100,EstadoMorosidad="Al día"}}):new(EstadoCuentas){Content=new StringContent("{}",Encoding.UTF8,"application/json")};
            if(ruta is "/api/Factura" or "/api/Factura/estados"){FacturasConsultadas++;return Json(Array.Empty<object>());}
            if(ruta.StartsWith("/api/Compra")){
                ComprasConsultadas++;
                if(ruta=="/api/Compra/catalogos")return FalloCatalogo?new(HttpStatusCode.ServiceUnavailable){Content=new StringContent("{}",Encoding.UTF8,"application/json")}:Json(new Abstracciones.Modelos.CompraCatalogosResponse{Moneda="CRC",
                    Proveedores=[new(){IdProveedor=1,Nombre="Proveedor ficticio",IdTerminoPagoPredeterminado=1}],Productos=[new(){IdProducto=1,Nombre="Producto A",Codigo="A",CostoReferencia=10000,PorcentajeIVA=13},new(){IdProducto=2,Nombre="Producto B",Codigo="B",CostoReferencia=5000,PorcentajeIVA=4}],TerminosPago=[new(){IdTerminoPago=1,Nombre="Pago inmediato",DiasCredito=0}],Estados=[new(){IdEstado=10,Nombre="Solicitud de cotizacion"},new(){IdEstado=11,Nombre="Solicitud enviada"},new(){IdEstado=12,Nombre="Orden de compra"},new(){IdEstado=13,Nombre="Cancelada"}]});
                var compra=new Abstracciones.Modelos.CompraResponse{Moneda="CRC",IdCompra=1,IdEmpresa=8,IdProveedor=1,Proveedor="Proveedor ficticio",NumeroOrden="OC-0000000001",IdTerminoPago=1,TerminoPago="Pago inmediato",IdEstado=CompraCancelada?13:10,Estado=CompraCancelada?"Cancelada":"Solicitud de cotizacion",FechaRegistro=new DateTime(2026,12,1),FechaCreacion=new DateTime(2026,12,1),Productos=[new(){IdProducto=1,Codigo="A",Producto="Producto A",Cantidad=2,PrecioUnitario=10000,PorcentajeIVA=13}],Subtotal=20000,IVA=2600,Total=22600};
                if(ruta=="/api/Compra/1/anular"){CompraCancelada=true;return Json(1);}
                if(ruta=="/api/Compra/1/estado")return ConflictoCompra?new(HttpStatusCode.Conflict){Content=new StringContent("\"La compra cambió. Vuelva a consultarla.\"",Encoding.UTF8,"application/json")}:Json(1);
                if(request.Method==HttpMethod.Get)return ruta=="/api/Compra"?Json(new Abstracciones.Modelos.CompraPaginaResponse{Compras=[compra],Paginacion=new(){TotalRegistros=1,Pagina=1,TamanoPagina=20,TotalPaginas=1}}):Json(compra);
                if(request.Method==HttpMethod.Post||request.Method==HttpMethod.Put){
                    var cuerpo=await request.Content!.ReadFromJsonAsync<Abstracciones.Modelos.CompraRequest>(cancellationToken:ct);if(cuerpo!.IdProveedor!=1)throw new Exception("Proveedor ficticio inválido");
                    var bruto=await request.Content.ReadAsStringAsync(ct);CompraConTotalesManipulados=bruto.Contains("idEmpresa")||bruto.Contains("total\"");
                    if(ConflictoCompra)return new(HttpStatusCode.Conflict){Content=new StringContent("\"La compra fue modificada. Vuelva a consultarla.\"",Encoding.UTF8,"application/json")};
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