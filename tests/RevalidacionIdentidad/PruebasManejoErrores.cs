using ASEISA.Errores;
using ASEISA.Errores.Api;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using System.Data.Common;
using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Web.Errores;
using Web.Pages.Seguridad;
internal static class PruebasManejoErrores
{
    public static async Task<int> Ejecutar()
    {
        int total=0;void Caso(bool ok,string nombre){if(!ok)throw new Exception(nombre);Console.WriteLine("OK "+nombre);total++;}
        var services=new ServiceCollection();services.AddLogging();services.AddOptions();services.AddAntiforgery();services.AddDataProtection().UseEphemeralDataProtectionProvider();
        var auth=new AutenticacionFake();services.AddSingleton<IAuthenticationService>(auth);
        await using var proveedor=services.BuildServiceProvider();
        DefaultHttpContext Contexto(){var c=new DefaultHttpContext{RequestServices=proveedor,TraceIdentifier="referencia-sintetica"};c.Response.Body=new MemoryStream();return c;}
        string Contenido(HttpContext c)=>Encoding.UTF8.GetString(((MemoryStream)c.Response.Body).ToArray());
        foreach(var estado in new[]{400,401,403,404,405,409,429,500,503,504}){
            var c=Contexto();await RespuestaErrorApi.Escribir(c,MensajesErrores.Estado(estado));using var json=JsonDocument.Parse(Contenido(c));
            Caso(c.Response.StatusCode==estado&&json.RootElement.GetProperty("status").GetInt32()==estado&&json.RootElement.TryGetProperty("codigo",out _)&&json.RootElement.TryGetProperty("mensaje",out _)&&c.Response.ContentType!.Contains("application/problem+json"),"ProblemDetails y contrato anterior preservan HTTP "+estado);
        }
        Caso(ErroresSql.Traducir(51502,"RegistrarPagoFactura").Estado==400,"Pago sin clave válida se rechaza sin error interno");
        Caso(ErroresSql.Traducir(51502,"AsegurarCuentaPorCobrarFactura").Estado==400,"CxC inválida se informa como validación");
        Caso(ErroresSql.Traducir(51506,"AsegurarCuentaPorCobrarFactura").Estado==409,"CxC inconsistente impide confirmar sin ocultar el conflicto");
        Caso(ErroresSql.Traducir(51508,"AsegurarCuentaPorCobrarFactura").Estado==409&&ErroresSql.Traducir(51508,"AsegurarCuentaPorCobrarFactura").Codigo=="CONTABILIDAD_51508","Catálogo de CxC ausente es precondición funcional específica, no indisponibilidad");
        Caso(ErroresSql.Traducir(51508,"RegistrarPagoCliente").Estado==409&&ErroresSql.Traducir(51508,"RegistrarPagoCliente").Codigo=="CONTABILIDAD_51508","Catálogo de cobros ausente es precondición funcional específica, no indisponibilidad");
        Caso(ErroresSql.Traducir(51303,"ProtegerRolesUsuario").Codigo=="ULTIMO_ADMINISTRADOR"&&ErroresSql.Traducir(51303,"AgregarDistribucionAnalitica").Estado==400,"Número SQL repetido se traduce según procedimiento");
        Caso(ErroresSql.Traducir(208,"procedimiento-inexistente").Estado==500&&ErroresSql.Traducir(51999,"desconocido").Estado==500,"SQL técnico/desconocido no se convierte en validación 400");
        Caso(ErroresSql.Traducir(-2,null).Estado==504&&ErroresSql.Traducir(53,null).Estado==503&&ErroresSql.Traducir(2627,null).Estado==409,"Timeout, indisponibilidad y duplicidad SQL se distinguen");
        Caso(ErroresSql.Traducir(51410,"InhabilitarCuentaContable").Codigo=="CUENTA_SUBCUENTAS_ACTIVAS"&&ErroresSql.Traducir(51410,"InhabilitarCuentaContable").Estado==409,"Cuenta raíz con subcuentas explica restricción legítima");
        Caso(ErroresSql.Traducir(51412,"HabilitarCuentaContable").Codigo=="CUENTA_PRINCIPAL_INACTIVA"&&MensajesErrores.Codigo("CUENTA_PRINCIPAL_INACTIVA",409).Mensaje.Contains("principal"),"Hija bloqueada explica cómo habilitar la principal");
        foreach(var exception in new Exception[]{new InvalidOperationException("System.Exception dbo.USUARIO Password=secreto"),new SqlFake(208,"desconocido"),new HttpRequestException("Bearer ficticio",null,HttpStatusCode.ServiceUnavailable),new TimeoutException("privado")}){
            var c=Contexto();var ejecutada=false;var middleware=new MiddlewareErroresApi(_=>{ejecutada=true;throw exception;},NullLogger.Instance);await middleware.InvokeAsync(c);
            Caso(ejecutada&&!Contenido(c).Contains("dbo.")&&!Contenido(c).Contains("secreto")&&!Contenido(c).Contains("Bearer ficticio")&&c.Response.StatusCode>=500,"Excepción controlada sin información técnica: "+exception.GetType().Name);
        }
        async Task<ObjectResult> Filtrar(object valor,int estado){var c=Contexto();var action=new ActionContext(c,new RouteData(),new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor());var ctx=new ResultExecutingContext(action,[],new ObjectResult(valor){StatusCode=estado},new object());await new FiltroErroresApi().OnResultExecutionAsync(ctx,()=>Task.FromResult(new ResultExecutedContext(action,[],ctx.Result,new object())));return (ObjectResult)ctx.Result;}
        var resultado=await Filtrar("System.Data.SqlClient.SqlException dbo.USUARIO",400);Caso(resultado.StatusCode==500&&!((ProblemDetails)resultado.Value!).Detail!.Contains("dbo."),"BadRequest que contiene una excepción técnica se normaliza sin filtrar detalles");
        resultado=await Filtrar(new ValidationProblemDetails(new Dictionary<string,string[]>{{"Correo",["Ingrese un correo válido."]}}),400);var problema=(ProblemDetails)resultado.Value!;
        Caso(resultado.StatusCode==400&&problema.Extensions.ContainsKey("errors")&&problema.Detail==MensajesErrores.Estado(400).Mensaje,"Validación conserva errores por campo y mensaje general en español");
        foreach(var texto in new[]{"https://privado.invalid/#token=abc","SqlException: SELECT * FROM dbo.USUARIO","Bearer eyJprivado.clave.firma","<html>excepción</html>"})Caso(MensajesErrores.Sanear(texto,503)==MensajesErrores.Estado(503).Mensaje,"Texto técnico/privado sustituido por mensaje seguro");
        using(var respuesta=new HttpResponseMessage(HttpStatusCode.Conflict){Content=new StringContent("{\"codigo\":\"CORREO_DUPLICADO\",\"mensaje\":\"ignorado\"}",Encoding.UTF8,"application/problem+json")})Caso((await MensajesErrores.Leer(respuesta)).Contains("correo electrónico"),"Lector común interpreta código de negocio ProblemDetails");
        using(var respuesta=new HttpResponseMessage(HttpStatusCode.BadRequest){Content=new StringContent("\"Ingrese el nombre.\"",Encoding.UTF8,"application/json")})Caso(await MensajesErrores.Leer(respuesta)=="Ingrese el nombre.","Lector conserva contrato anterior de texto JSON");
        using(var respuesta=new HttpResponseMessage(HttpStatusCode.ServiceUnavailable){Content=new StringContent("<html>System.Exception</html>",Encoding.UTF8,"text/html")})Caso(!(await MensajesErrores.Leer(respuesta)).Contains("Exception"),"HTML de dependencia no se muestra como error JSON");
        foreach(var ruta in new[]{"https://externo.invalid","//externo.invalid","/\\externo.invalid","/%2fexterno.invalid","/Error/503","/Seguridad/Reintentar?returnUrl=/Error","/ruta?token=privado","/ruta%0d%0aLocation:otro"})Caso(RutasError.Local(ruta)=="/","Retorno externo/privado/recursivo rechazado");
        Caso(RutasError.Local("/Usuarios/Detalle/2?tab=roles")=="/Usuarios/Detalle/2?tab=roles","Retorno local válido conservado");
        var retry=new ReintentarModel();Caso(((LocalRedirectResult)retry.OnGet("/Usuarios/Index")).Url=="/Usuarios/Index","Reintento válido vuelve al destino sin repetir POST");
        var vistas=new RenderizadorErrores(null!,null!,null!);var jsonContexto=Contexto();jsonContexto.Request.Headers.Accept="application/json";await vistas.Escribir(jsonContexto,503,true,"/Usuarios/Index");
        Caso(jsonContexto.Response.StatusCode==503&&Contenido(jsonContexto).Contains("SESION_NO_VERIFICADA")&&!Contenido(jsonContexto).Contains("<html"),"Falla de sesión AJAX devuelve JSON 503 sin HTML ni datos protegidos");
        var salida=new LogoutModel{PageContext=new Microsoft.AspNetCore.Mvc.RazorPages.PageContext{HttpContext=Contexto()}};salida.OnGet();Caso(auth.Salidas==0,"GET de salida no cambia la sesión");await salida.OnPostAsync();Caso(auth.Salidas==1,"POST de salida sólo elimina autenticación local sin API");
        var anti=proveedor.GetRequiredService<IAntiforgery>();var emisor=Contexto();var token=anti.GetAndStoreTokens(emisor);var cookie=emisor.Response.Headers.SetCookie.ToString().Split(';')[0];
        DefaultHttpContext Peticion(bool incluirToken){var c=Contexto();c.Request.Method="POST";c.Request.Headers.Cookie=cookie;if(incluirToken)c.Request.Headers["RequestVerificationToken"]=token.RequestToken;c.User=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,"7"),new Claim(ClaimTypes.Name,"sintetico")},"Cookies"));return c;}
        var receptor=Peticion(true);var salidaContexto=new AuthorizationFilterContext(new ActionContext(receptor,new RouteData(),new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor()),[]);await new AntiforgerySalidaFilter(anti).OnAuthorizationAsync(salidaContexto);await anti.ValidateRequestAsync(receptor);
        Caso(salidaContexto.Result==null&&receptor.User.Identity?.IsAuthenticated!=true,"Token de pantalla de sesión fallida sigue validando CSRF al salir sin API");
        receptor=Peticion(false);salidaContexto=new(new ActionContext(receptor,new RouteData(),new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor()),[]);await new AntiforgerySalidaFilter(anti).OnAuthorizationAsync(salidaContexto);
        Caso(salidaContexto.Result is BadRequestResult,"Salida rechaza POST sin token antifalsificación");
        receptor=Peticion(true);receptor.Request.Headers["RequestVerificationToken"]="token-alterado";
        salidaContexto=new(new ActionContext(receptor,new RouteData(),new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor()),[]);await new AntiforgerySalidaFilter(anti).OnAuthorizationAsync(salidaContexto);
        Caso(salidaContexto.Result is BadRequestResult,"Salida rechaza token antifalsificación alterado");
        receptor=Peticion(true);receptor.Request.Headers.Cookie="otra-cookie=no-valida";
        salidaContexto=new(new ActionContext(receptor,new RouteData(),new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor()),[]);await new AntiforgerySalidaFilter(anti).OnAuthorizationAsync(salidaContexto);
        Caso(salidaContexto.Result is BadRequestResult,"Salida rechaza token sin la cookie antifalsificación correspondiente");
        emisor=Peticion(false);var tokenAutenticado=anti.GetAndStoreTokens(emisor);receptor=Peticion(false);receptor.Request.Headers["RequestVerificationToken"]=tokenAutenticado.RequestToken;
        salidaContexto=new(new ActionContext(receptor,new RouteData(),new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor()),[]);await new AntiforgerySalidaFilter(anti).OnAuthorizationAsync(salidaContexto);await anti.ValidateRequestAsync(receptor);
        Caso(salidaContexto.Result==null&&receptor.User.Identity?.IsAuthenticated==true,"Salida normal conserva validación antifalsificación de identidad autenticada");
        var transporte=new TransporteFake(HttpStatusCode.OK,"text/html");var handler=new ErroresHttpHandler(NullLogger<ErroresHttpHandler>.Instance){InnerHandler=transporte};using(var cliente=new HttpClient(handler)){bool rechazo=false;try{await cliente.GetAsync("https://ejemplo.invalid");}catch(HttpRequestException e){rechazo=e.StatusCode==HttpStatusCode.ServiceUnavailable;}Caso(rechazo&&transporte.Envios==1,"Respuesta HTML inesperada se rechaza y no se reintenta");}
        transporte=new(HttpStatusCode.GatewayTimeout,"application/problem+json");handler=new(NullLogger<ErroresHttpHandler>.Instance){InnerHandler=transporte};using(var cliente=new HttpClient(handler)){bool rechazo=false;try{await cliente.PostAsync("https://ejemplo.invalid",new StringContent("{}"));}catch(HttpRequestException e){rechazo=e.StatusCode==HttpStatusCode.GatewayTimeout;}Caso(rechazo&&transporte.Envios==1,"Escritura con timeout no se repite automáticamente");}
        var formulario=new FormularioFake{Correo="persona@example.invalid",ContrasenaActual="secreto-sintetico"};
        var pc=new Microsoft.AspNetCore.Mvc.RazorPages.PageContext(new ActionContext(Contexto(),new RouteData(),new Microsoft.AspNetCore.Mvc.RazorPages.PageActionDescriptor(),new Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary()));formulario.PageContext=pc;
        pc.HttpContext.Request.Method="POST";formulario.ModelState.SetModelValue("Correo","persona@example.invalid","persona@example.invalid");formulario.ModelState.SetModelValue("ContrasenaActual","secreto-sintetico","secreto-sintetico");formulario.ModelState.AddModelError("Correo","Revise el correo.");
        var ejecucion=new PageHandlerExecutingContext(pc,[],null!,new Dictionary<string,object?>(),formulario);var finalPagina=new PageHandlerExecutedContext(pc,[],null!,formulario){Result=new Microsoft.AspNetCore.Mvc.RazorPages.PageResult()};
        await new FiltroErroresPagina().OnPageHandlerExecutionAsync(ejecucion,()=>Task.FromResult(finalPagina));
        Caso(formulario.Correo=="persona@example.invalid"&&formulario.ModelState["Correo"]!.Errors.Count==1,"Error de formulario conserva datos no sensibles y validación por campo");
        Caso(formulario.ContrasenaActual==null&&formulario.ModelState["ContrasenaActual"]!.RawValue==null&&formulario.ModelState["ContrasenaActual"]!.AttemptedValue==null,"Error de formulario limpia contraseña enlazada y valores intentados");
        pc.HttpContext.Items[ErroresHttpHandler.Fallo]=504;await new FiltroErroresPagina().OnPageHandlerExecutionAsync(ejecucion,()=>Task.FromResult(finalPagina));
        Caso(pc.HttpContext.Response.StatusCode==504&&formulario.MensajeError?.Contains("Verifique el resultado")==true,"Timeout capturado por PageModel mantiene 504 e informa incertidumbre de escritura");
        pc.HttpContext.Items[ErroresHttpHandler.Fallo]=401;finalPagina.Result=new RedirectToPageResult("/Seguridad/Login");var salidasAntes=auth.Salidas;
        await new FiltroErroresPagina().OnPageHandlerExecutionAsync(ejecucion,()=>Task.FromResult(finalPagina));
        Caso(finalPagina.Result is UnauthorizedResult&&auth.Salidas==salidasAntes+1,"401 de dependencia cierra cookie local y no se oculta con una redirección");
        pc.HttpContext.Items[ErroresHttpHandler.Fallo]=403;finalPagina.Result=new RedirectToPageResult("/Contacto/Listado_Contacto");
        await new FiltroErroresPagina().OnPageHandlerExecutionAsync(ejecucion,()=>Task.FromResult(finalPagina));
        Caso(finalPagina.Result is StatusCodeResult negado&&negado.StatusCode==403,"403 de dependencia no queda oculto por redirect del módulo");
        pc.HttpContext.Items.Remove(ErroresHttpHandler.Fallo);pc.HttpContext.Request.Headers.Accept="application/json";finalPagina.Result=new Microsoft.AspNetCore.Mvc.RazorPages.PageResult();
        await new FiltroErroresPagina().OnPageHandlerExecutionAsync(ejecucion,()=>Task.FromResult(finalPagina));
        Caso(finalPagina.Result is JsonResult validacionJson&&validacionJson.StatusCode==400,"Validación AJAX recibe JSON 400 en lugar de HTML de formulario");
        using(var respuesta=new HttpResponseMessage(HttpStatusCode.BadRequest){Content=new StringContent("{\"title\":\"Solicitud no válida\",\"detail\":\"Revise los datos.\",\"errors\":{\"Correo\":[\"Ingrese un correo válido.\"]}}",Encoding.UTF8,"application/problem+json")})
            Caso(await MensajesErrores.Leer(respuesta)=="Ingrese un correo válido.","Lector no pierde validación por campo detrás de un detail genérico");
        using(var respuesta=new HttpResponseMessage(HttpStatusCode.Conflict){Content=new StringContent("{\"Codigo\":\"CORREO_DUPLICADO\",\"Mensaje\":\"ignorado\"}",Encoding.UTF8,"application/json")})
            Caso((await MensajesErrores.Leer(respuesta)).Contains("correo electrónico"),"Lector conserva casing de contratos anteriores");
        resultado=await Filtrar(new{Codigo="CORREO_DUPLICADO",Mensaje="ignorado"},409);
        Caso(((ProblemDetails)resultado.Value!).Extensions["codigo"]?.ToString()=="CORREO_DUPLICADO","Filtro API conserva código de objeto PascalCase al normalizar");
        var privado=new InvalidOperationException("Password=NO_MOSTRAR; SELECT secreto; token=NO_MOSTRAR");
        Caso(!MensajesErrores.Ubicacion(privado).Contains("NO_MOSTRAR")&&!MensajesErrores.Ubicacion(privado).Contains("SELECT"),"Ubicación interna no registra Message ni datos privados");
        foreach(var tipo in new[]{"application/json","application/pdf","application/octet-stream","text/plain"}){
            var contenido=Encoding.UTF8.GetBytes(tipo=="application/json"?"{\"items\":[{\"id\":1}],\"total\":1}":"contenido-sintetico");
            var transporteContenido=new TransporteContenido(new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(contenido)});
            transporteContenido.Respuesta.Content.Headers.ContentType=new System.Net.Http.Headers.MediaTypeHeaderValue(tipo);
            using var cliente=new HttpClient(new ErroresHttpHandler(NullLogger<ErroresHttpHandler>.Instance){InnerHandler=transporteContenido});
            using var respuesta=await cliente.GetAsync("https://api.example.invalid/recurso");
            Caso(ReferenceEquals(respuesta,transporteContenido.Respuesta)&&(await respuesta.Content.ReadAsByteArrayAsync()).SequenceEqual(contenido)&&respuesta.Content.Headers.ContentType!.MediaType==tipo,"Transporte conserva instancia, bytes y tipo de éxito: "+tipo);
        }
        foreach(var estadoEsperado in new[]{HttpStatusCode.BadRequest,HttpStatusCode.Conflict,HttpStatusCode.UnprocessableEntity,HttpStatusCode.Forbidden,HttpStatusCode.NotFound}){
            var transporteContenido=new TransporteContenido(new HttpResponseMessage(estadoEsperado){Content=new StringContent("{\"codigo\":\"CASO_FICTICIO\",\"mensaje\":\"Revise los datos.\"}",Encoding.UTF8,"application/json")});
            using var cliente=new HttpClient(new ErroresHttpHandler(NullLogger<ErroresHttpHandler>.Instance){InnerHandler=transporteContenido});
            using var respuesta=await cliente.GetAsync("https://api.example.invalid/recurso");
            Caso(respuesta.StatusCode==estadoEsperado&&(await respuesta.Content.ReadAsStringAsync()).Contains("CASO_FICTICIO"),"Transporte conserva cuerpo de negocio HTTP "+(int)estadoEsperado);
        }
        var redireccion=new TransporteContenido(new HttpResponseMessage(HttpStatusCode.Redirect){Content=new StringContent("")});
        using(var cliente=new HttpClient(new ErroresHttpHandler(NullLogger<ErroresHttpHandler>.Instance){InnerHandler=redireccion})){
            var rechazo=false;try{await cliente.GetAsync("https://api.example.invalid/recurso");}catch(HttpRequestException e){rechazo=e.StatusCode==HttpStatusCode.ServiceUnavailable;}
            Caso(rechazo,"Redirección inesperada de API produce 503, no listado vacío 200 ni login HTML");
        }
        var pdf=new FileContentResult(Encoding.UTF8.GetBytes("%PDF-sintetico"),"application/pdf"){FileDownloadName="prueba.pdf"};
        var salidaArchivo=new ResultExecutingContext(new ActionContext(Contexto(),new RouteData(),new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor()),[],pdf,new object());
        bool ejecutorLlamado=false;await new FiltroErroresApi().OnResultExecutionAsync(salidaArchivo,()=>{ejecutorLlamado=true;return Task.FromResult(new ResultExecutedContext(salidaArchivo,[],salidaArchivo.Result,new object()));});
        Caso(ejecutorLlamado&&ReferenceEquals(salidaArchivo.Result,pdf)&&pdf.FileDownloadName=="prueba.pdf","Filtro API conserva archivo exitoso y nombre de descarga");
        return total;
    }
    private sealed class FormularioFake:Microsoft.AspNetCore.Mvc.RazorPages.PageModel
    {
        [BindProperty]public string Correo{get;set;}="";
        [BindProperty]public string? ContrasenaActual{get;set;}
        public string? MensajeError{get;set;}
    }
    private sealed class TransporteContenido(HttpResponseMessage respuesta):HttpMessageHandler{public HttpResponseMessage Respuesta=>respuesta;protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r,CancellationToken ct)=>Task.FromResult(respuesta);}
    private sealed class SqlFake:DbException{public int Number{get;}public string Procedure{get;}public SqlFake(int n,string p){Number=n;Procedure=p;}}
    private sealed class TransporteFake(HttpStatusCode status,string tipo):HttpMessageHandler{public int Envios;protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r,CancellationToken ct){Envios++;return Task.FromResult(new HttpResponseMessage(status){Content=new StringContent("{}",Encoding.UTF8,tipo)});}}
    private sealed class AutenticacionFake:IAuthenticationService
    {
        public int Salidas;public Task<AuthenticateResult> AuthenticateAsync(HttpContext c,string? s)=>Task.FromResult(AuthenticateResult.NoResult());public Task ChallengeAsync(HttpContext c,string? s,AuthenticationProperties? p)=>Task.CompletedTask;public Task ForbidAsync(HttpContext c,string? s,AuthenticationProperties? p)=>Task.CompletedTask;public Task SignInAsync(HttpContext c,string? s,ClaimsPrincipal u,AuthenticationProperties? p)=>Task.CompletedTask;public Task SignOutAsync(HttpContext c,string? s,AuthenticationProperties? p){Salidas++;return Task.CompletedTask;}
    }
}