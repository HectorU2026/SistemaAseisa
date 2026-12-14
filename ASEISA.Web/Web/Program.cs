using Web.Errores;
using Abstracciones.Interfaces.Reglas;
using Microsoft.AspNetCore.Authentication.Cookies;
using Web.Servicios;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authentication;

var builder = WebApplication.CreateBuilder(args);
// No registrar URL/query ni cabeceras privadas en trazas automáticas.
builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics",LogLevel.Warning);
builder.Logging.AddFilter("System.Net.Http.HttpClient",LogLevel.Warning);

builder.Services.AddScoped<RenderizadorErrores>();
builder.Services.AddScoped<EventosCookieErrores>();
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/", "SES008");
    options.Conventions.AllowAnonymousToPage("/Seguridad/AccesoDenegado");

    options.Conventions.AllowAnonymousToPage("/Seguridad/Login");
    options.Conventions.AllowAnonymousToPage("/Seguridad/Logout");
    options.Conventions.AllowAnonymousToPage("/Seguridad/Registro_aseisa");
    options.Conventions.AllowAnonymousToPage("/Seguridad/Cambiar_Contrasena");
    options.Conventions.AllowAnonymousToPage("/Seguridad/Restablecer_Contrasena");
    options.Conventions.AllowAnonymousToPage("/Error");
}).AddMvcOptions(o=>{o.Filters.Add<FiltroErroresPagina>();o.Filters.Add<FiltroPermisosPagina>();});

builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationHandler,Web.Seguridad.ManejadorPermisoPagina>();
builder.Services.AddAuthorization(o=>o.AddPolicy("SES008",p=>p.RequireAuthenticatedUser().AddRequirements(new Web.Seguridad.RequisitoPermisoPagina())));
builder.Services.AddScoped<IConfiguracion, Configuracion>();
builder.Services.AddHttpClient<ContabilidadApiService>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<ErroresHttpHandler>();
builder.Services.ConfigureHttpClientDefaults(c=>c.RemoveAllLoggers().ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler{AllowAutoRedirect=false}).AddHttpMessageHandler<ErroresHttpHandler>());
builder.Services.AddHttpClient();
builder.Services.AddScoped<SesionCookieEvents>();
builder.Services.AddHttpClient("SesionSeguridad",c=>c.Timeout=TimeSpan.FromSeconds(10))
    .ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler {AllowAutoRedirect=false});
builder.Services.AddHttpClient<PlataformaApiService>().ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler {AllowAutoRedirect=false});
builder.Services.AddHttpClient<UsuariosApiService>()
    .ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler {AllowAutoRedirect=false});
builder.Services.AddHttpClient<ComprasApiService>();
builder.Services.AddHttpClient<ContactoApiService>();
builder.Services.AddHttpClient<TerminoPagoApiService>();
builder.Services.AddHttpClient<MetodoPagoApiService>();
builder.Services.AddHttpClient<DistribucionAnaliticaApiService>();
builder.Services.AddHttpClient<CuentaContableApiService>();
builder.Services.AddHttpClient<ProductoApiService>();
builder.Services.AddHttpClient<FacturaApiService>();
builder.Services.AddHttpClient<PanelPrincipalApiService>();
builder.Services.AddHttpClient<BitacoraOperacionesApiService>();
builder.Services.AddHttpClient<ReportesApiService>();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Seguridad/Login";
        options.LogoutPath = "/Seguridad/Logout";
        options.AccessDeniedPath = "/Seguridad/AccesoDenegado";

        options.ExpireTimeSpan = TimeSpan.FromMinutes(120);
        options.SlidingExpiration = false;

        options.EventsType = typeof(EventosCookieErrores);
    });

var app = builder.Build();
ValidacionEndpoints.Validar(builder.Configuration, app.Logger);

// Configuración del entorno
if (!app.Environment.IsDevelopment())
{

    app.UseHsts();
}

app.UseExceptionHandler(handler=>handler.Run(async context=>{
    var logger=context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("ErrorWebFinal");
    logger.LogError("Fallo al procesar la respuesta. Referencia {Referencia}.",context.TraceIdentifier);
    try{await context.RequestServices.GetRequiredService<RenderizadorErrores>().Escribir(context,500);}
    catch{context.Response.StatusCode=500;context.Response.ContentType="text/html; charset=utf-8";await context.Response.WriteAsync("<!doctype html><html lang='es'><title>Error · ASEISA</title><h1>ASEISA</h1><p>No fue posible completar la solicitud.</p></html>");}
}));
app.UseMiddleware<ErroresWebMiddleware>();
app.UseStatusCodePages(c=>c.HttpContext.RequestServices.GetRequiredService<RenderizadorErrores>().Escribir(c.HttpContext,c.HttpContext.Response.StatusCode));
app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
// Una URL sin endpoint no requiere consultar la sesión para mostrar un 404 público sin datos.
app.Use(async(context,next)=>{
    if(context.GetEndpoint()==null){await context.RequestServices.GetRequiredService<RenderizadorErrores>().Escribir(context,404);return;}
    await next(context);
});

app.UseAuthentication();
app.Use(async(context,next)=>
{
    if(context.Items.ContainsKey(SesionCookieEvents.NoDisponible))
    {
        context.Response.StatusCode=503;context.Response.Headers.CacheControl="no-store";
        await context.RequestServices.GetRequiredService<RenderizadorErrores>().Escribir(context,503,sesion:true,retorno:RutasError.Retorno(context.Request));return;
    }
    await next(context);
});
app.Use(async(context,next)=>{
    if(context.User.IsInRole("Superadministrador") && context.GetEndpoint()!=null && context.Request.Path!="/Seguridad/Reintentar" && !context.Request.Path.StartsWithSegments("/Plataforma")
       && context.GetEndpoint()?.Metadata.GetMetadata<Microsoft.AspNetCore.Authorization.IAllowAnonymous>()==null)
    {context.Response.Redirect("/Plataforma");return;}
    await next(context);
});
app.UseAuthorization();

app.MapRazorPages();

app.Run();
