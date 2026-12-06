using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using ASEISA.Errores;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
namespace Web.Errores;
public sealed class FiltroErroresPagina:IAsyncPageFilter
{
    public const string Aviso="AvisoErrorSistema";
    public Task OnPageHandlerSelectionAsync(PageHandlerSelectedContext context)=>Task.CompletedTask;
    public async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context,PageHandlerExecutionDelegate siguiente)
    {
        var resultado=await siguiente();
        if(resultado.Exception is HttpRequestException http && http.StatusCode is System.Net.HttpStatusCode.BadRequest or System.Net.HttpStatusCode.Conflict or System.Net.HttpStatusCode.TooManyRequests && context.HandlerInstance is PageModel pagina){
            resultado.ExceptionHandled=true;pagina.ModelState.AddModelError("",MensajesErrores.DesdeExcepcion(http));resultado.Result=new PageResult();
        }
        int? estado=context.HttpContext.Items.TryGetValue(ErroresHttpHandler.Fallo,out var fallo)&&fallo is int codigo?codigo:null;
        if(estado is 401 or 403 or 404){
            if(estado==401){context.HttpContext.Items[Web.Servicios.SesionCookieEvents.Revocada]=true;await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);}
            resultado.Result=estado==401?new UnauthorizedResult():new StatusCodeResult(estado.Value);
        }
        if((resultado.Result is null or PageResult)&&estado>=400){
            context.HttpContext.Response.StatusCode=estado.Value;
            if(estado>=500&&HttpMethods.IsGet(context.HttpContext.Request.Method))resultado.Result=new StatusCodeResult(estado.Value);
            else {
                var mensaje=estado>=500?MensajesErrores.ParaEscritura(estado.Value):MensajesErrores.Estado(estado.Value).Mensaje;
                var propiedad=context.HandlerInstance.GetType().GetProperty("MensajeError");
                if(estado>=500&&propiedad?.CanWrite==true&&propiedad.PropertyType==typeof(string)&&!(estado==503&&Equals(propiedad.GetValue(context.HandlerInstance),MensajesErrores.Codigo("CATALOGO_COTIZACION_NO_CONFIGURADO",503).Mensaje)))propiedad.SetValue(context.HandlerInstance,mensaje);
                else if(!context.ModelState.Values.Any(v=>v.Errors.Count>0)&&propiedad?.GetValue(context.HandlerInstance) is not string){
                    context.ModelState.AddModelError("",mensaje);context.HttpContext.Items[Aviso]=mensaje;
                }
            }
        }
        foreach(var entrada in context.ModelState.ToArray()){
            if(entrada.Value==null)continue;
            var errores=entrada.Value.Errors.ToArray();entrada.Value.Errors.Clear();foreach(var error in errores)entrada.Value.Errors.Add(MensajesErrores.Sanear(error.ErrorMessage));
            if(EsClave(entrada.Key)){entrada.Value.RawValue=null;entrada.Value.AttemptedValue=null;}
        }
        if(context.HandlerInstance is PageModel modelo){
            foreach(var nombre in new[]{"MensajeError","ErrorMessage"}){
                var campo=modelo.GetType().GetProperty(nombre);if(campo?.CanWrite==true&&campo.PropertyType==typeof(string)&&campo.GetValue(modelo) is string mensaje)campo.SetValue(modelo,MensajesErrores.Sanear(mensaje,503));
            }
            foreach(var enlazada in modelo.GetType().GetProperties().Where(p=>p.GetCustomAttributes(typeof(BindPropertyAttribute),true).Length>0)){
                if(enlazada.CanWrite&&enlazada.PropertyType==typeof(string)&&EsClave(enlazada.Name))enlazada.SetValue(modelo,null);
                else if(enlazada.PropertyType.IsClass&&enlazada.PropertyType!=typeof(string)&&enlazada.GetValue(modelo) is object valor)
                    foreach(var campo in valor.GetType().GetProperties().Where(p=>p.CanWrite&&p.PropertyType==typeof(string)&&EsClave(p.Name))){
                        // La clave de configuración contable identifica una operación, no una credencial.
                        if(valor is Abstracciones.Modelos.ConfiguracionContable&&campo.Name=="Clave")continue;
                        campo.SetValue(valor,null);
                    }
            }
        }
        // Un error de una petición JSON no se convierte en un formulario HTML.
        if(RutasError.EsJson(context.HttpContext.Request)){
            var errores=context.ModelState.Where(e=>e.Value?.Errors.Count>0).ToDictionary(e=>e.Key,e=>e.Value!.Errors.Select(v=>v.ErrorMessage).ToArray());
            if(estado>=400||errores.Count>0){
                var error=MensajesErrores.Estado(estado>=400?estado.Value:400);
                resultado.Result=new JsonResult(new{type="about:blank",title=error.Titulo,status=error.Estado,detail=error.Mensaje,codigo=error.Codigo,mensaje=error.Mensaje,errors=errores,traceId=context.HttpContext.TraceIdentifier}){StatusCode=error.Estado};
            }
        }
    }
    private static bool EsClave(string nombre)=>nombre.Contains("Contrasena",StringComparison.OrdinalIgnoreCase)||nombre.Contains("Password",StringComparison.OrdinalIgnoreCase)||nombre=="Clave";
}