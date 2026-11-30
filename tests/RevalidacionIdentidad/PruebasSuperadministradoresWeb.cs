using ASEISA.Plataforma;
using Abstracciones.Interfaces.Reglas;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Security.Claims;
using System.Text.Json;
using Web.Pages.Plataforma;
using Web.Servicios;
internal static class PruebasSuperadministradoresWeb
{
    public static async Task<int> Ejecutar()
    {
        int total=0;void Caso(bool ok,string nombre){if(!ok)throw new Exception(nombre);Console.WriteLine("OK "+nombre);total++;}
        PersonaPlataforma Persona()=>new(){Nombre="Persona",PrimerApellido="Sintetica",Correo="persona@example.invalid",Identificacion="1-2345-6789",Telefono="12345678"};
        var op=new OperacionSuper{Operacion="Crear",Datos=Persona()};var canon=op.Canonica();
        Caso(op.Datos!.Identificacion=="123456789"&&op.Datos.Telefono=="1234-5678","Normalización de cédula y teléfono en superadministración");
        Caso(canon==op.Canonica(),"Representación de intención estable entre solicitudes");
        foreach(var invalida in new OperacionSuper[]{new(){Operacion="Rol",IdUsuario=2},new(){Operacion="Crear",IdUsuario=2,Datos=Persona()},new(){Operacion="Estado",IdUsuario=2},new(){Operacion="Datos",IdUsuario=2}})
        {bool rechazada=false;try{invalida.Canonica();}catch(ArgumentException){rechazada=true;}Caso(rechazada,"Contrato rechaza operación o campos incompatibles: "+invalida.Operacion);}
        op=new(){Operacion="Crear",Datos=Persona()};op.Datos.Identificacion="1--2345-6789";bool malFormato=false;try{op.Canonica();}catch(ValidationException){malFormato=true;}
        Caso(malFormato,"Formato incorrecto no se corrige silenciosamente en servidor");
        Caso(typeof(OperacionSuper).GetProperty("IdEmpresa")==null&&typeof(OperacionSuper).GetProperty("Rol")==null,"No se aceptan empresa ni rol en el contrato");
        var services=new ServiceCollection();services.AddLogging();services.AddRazorPages();using var proveedor=services.BuildServiceProvider();
        SuperadministradorModel Crear(Servidor servidor,int? id=null)
        {
            var http=new DefaultHttpContext{RequestServices=proveedor};http.User=new(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,"1"),new Claim(ClaimTypes.Role,"Superadministrador"),new Claim("Token","jwt-sintetico")},"Prueba"));
            var ruta=new RouteData();if(id.HasValue)ruta.Values["id"]=id.Value;
            var modelo=new SuperadministradorModel(new PlataformaApiService(new HttpClient(servidor),new Config()));var estado=new ModelStateDictionary();
            modelo.PageContext=new PageContext(new ActionContext(http,ruta,new PageActionDescriptor(),estado));modelo.PageContext.ViewData=new ViewDataDictionary(proveedor.GetRequiredService<IModelMetadataProvider>(),estado);
            modelo.TempData=new TempDataDictionary(http,new Temp());modelo.Datos=Persona();return modelo;
        }
        var servidor=new Servidor();var pagina=Crear(servidor,1);var resultado=await pagina.OnGetAsync();
        Caso(resultado is ForbidResult&&servidor.Consultas==0,"Acceso directo a la propia cuenta bloqueado antes de HTTP");
        pagina=Crear(servidor,1);pagina.ContrasenaActual="ficticia";await pagina.OnPostAccionAsync("Estado",false);
        Caso(servidor.Mutaciones==0&&pagina.ContrasenaActual==null,"POST propio no ejecuta operación y elimina la contraseña");
        servidor=new();pagina=Crear(servidor);resultado=await pagina.OnPostGuardarAsync();
        Caso(resultado is PageResult&&servidor.Intenciones==0&&servidor.Mutaciones==0,"Registro exige contraseña actual antes de emitir intención");
        servidor=new();pagina=Crear(servidor);pagina.ContrasenaActual="credencial-ficticia";resultado=await pagina.OnPostGuardarAsync();
        Caso(resultado is RedirectToPageResult&&servidor.Intenciones==1&&servidor.Mutaciones==1,"Alta encadena intención y ejecución por HTTP simulado");
        Caso(servidor.UltimaOperacion=="Crear"&&servidor.AutorizacionCorrecta,"Alta conserva Bearer y operación autorizada");
        Caso(pagina.ContrasenaActual==null&&!pagina.ModelState.ContainsKey("ContrasenaActual")&&!pagina.TempData.Values.Any(v=>v?.ToString()=="credencial-ficticia"),"Contraseña no persiste en modelo, ModelState ni TempData");
        servidor=new(){EstadoEjecucion=HttpStatusCode.Forbidden};pagina=Crear(servidor);pagina.ContrasenaActual="incorrecta";resultado=await pagina.OnPostGuardarAsync();
        Caso(resultado is PageResult&&!pagina.ModelState.IsValid&&pagina.ContrasenaActual==null,"Confirmación rechazada presenta error controlado sin conservar contraseña");
        servidor=new(){EstadoIntencion=HttpStatusCode.TooManyRequests};pagina=Crear(servidor);pagina.ContrasenaActual="ficticia";resultado=await pagina.OnPostGuardarAsync();
        Caso(resultado is PageResult&&servidor.Mutaciones==0&&pagina.ContrasenaActual==null,"Límite de confirmaciones impide ejecución");
        servidor=new();pagina=Crear(servidor,2);await pagina.OnGetAsync();pagina.Datos.Nombre="Editado";resultado=await pagina.OnPostGuardarAsync();
        Caso(resultado is RedirectToPageResult&&servidor.Intenciones==0&&servidor.UltimaOperacion=="Datos","Editar datos sin cambiar correo no solicita contraseña");
        servidor=new();pagina=Crear(servidor,2);await pagina.OnGetAsync();pagina.Datos.Correo="nuevo@example.invalid";resultado=await pagina.OnPostGuardarAsync();
        Caso(resultado is PageResult&&servidor.Mutaciones==0,"Cambio de correo exige contraseña actual");
        servidor=new();pagina=Crear(servidor,2);await pagina.OnGetAsync();pagina.Datos.Correo="nuevo@example.invalid";pagina.ContrasenaActual="ficticia";resultado=await pagina.OnPostGuardarAsync();
        Caso(resultado is RedirectToPageResult&&servidor.Intenciones==1&&servidor.UltimaOperacion=="Correo","Cambio de correo utiliza confirmación vinculada");
        servidor=new();pagina=Crear(servidor,2);pagina.ContrasenaActual="ficticia";resultado=await pagina.OnPostAccionAsync("Enlace",null);
        Caso(resultado is RedirectToPageResult&&servidor.Intenciones==1&&servidor.UltimaOperacion=="Enlace","Enlace administrativo exige confirmación");
        servidor=new();pagina=Crear(servidor,2);pagina.ContrasenaActual="ficticia";resultado=await pagina.OnPostAccionAsync("Estado",false);
        Caso(resultado is RedirectToPageResult&&servidor.Intenciones==1&&servidor.UltimaOperacion=="Estado","Cambio de estado exige confirmación");
        return total;
    }
    private sealed class Servidor:HttpMessageHandler
    {
        public int Consultas,Intenciones,Mutaciones;public string? UltimaOperacion;public bool AutorizacionCorrecta=true;
        public HttpStatusCode EstadoIntencion=HttpStatusCode.OK,EstadoEjecucion=HttpStatusCode.OK;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
        {
            AutorizacionCorrecta&=request.Headers.Authorization?.Scheme=="Bearer"&&request.Headers.Authorization.Parameter=="jwt-sintetico";
            if(request.Method==HttpMethod.Get){Consultas++;return new(HttpStatusCode.OK){Content=JsonContent.Create(new[]{new SuperadministradorDetalle{IdUsuario=2,Nombre="Persona",PrimerApellido="Sintetica",Correo="persona@example.invalid",Identificacion="123456789",NombreUsuario="psintetica.6789",Estado="Activo",CorreoVerificado=true}})};}
            var json=await request.Content!.ReadAsStringAsync(ct);using var body=JsonDocument.Parse(json);
            if(request.RequestUri!.AbsolutePath.EndsWith("/confirmacion")){Intenciones++;return new(EstadoIntencion){Content=JsonContent.Create(new ConfirmacionSuper{Confirmacion=new string('A',64)})};}
            Mutaciones++;var datos=body.RootElement.TryGetProperty("solicitud",out var solicitud)?solicitud:body.RootElement;UltimaOperacion=datos.GetProperty("operacion").GetString();
            return new(EstadoEjecucion){Content=JsonContent.Create(new ResultadoSuper{IdUsuario=2,EnvioProgramado=true})};
        }
    }
    private sealed class Config:IConfiguracion{public string ObtenerValor(string v)=>"https://aseisa.example.invalid/api";public string ObtenerMetodo(string s,string m)=>throw new NotImplementedException();}
    private sealed class Temp:ITempDataProvider{public IDictionary<string,object> LoadTempData(HttpContext c)=>new Dictionary<string,object>();public void SaveTempData(HttpContext c,IDictionary<string,object> v){}}
}