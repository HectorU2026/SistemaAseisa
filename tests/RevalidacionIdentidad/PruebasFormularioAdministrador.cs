using ASEISA.Plataforma;
using Web.Pages.Plataforma;
using Web.Servicios;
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
internal static class PruebasFormularioAdministrador
{
    public static async Task<int> Ejecutar()
    {
        int total=0;
        void Caso(bool correcto,string nombre){if(!correcto)throw new Exception(nombre);Console.WriteLine("OK "+nombre);total++;}
        foreach(var moneda in new[]{"CRC","USD","EUR","","crc"})
        {
            var empresa=new EmpresaPlataforma{MonedaBase=moneda};var validaciones=new List<ValidationResult>();
            var valida=Validator.TryValidateProperty(moneda,new ValidationContext(empresa){MemberName=nameof(EmpresaPlataforma.MonedaBase)},validaciones);
            Caso(valida==(moneda is "CRC" or "USD"),"Moneda base: "+(moneda==""?"vacía":moneda));
        }
        var persona=new PersonaPlataforma {Nombre="Persona",PrimerApellido="Prueba",Correo="persona@example.invalid",Identificacion="1-2345-6789"};
        var errores=new List<ValidationResult>();
        Caso(Validator.TryValidateObject(persona,new ValidationContext(persona),errores,true),"Alta de persona física no requiere razón social");
        persona.TipoCliente="Persona jurídica";errores.Clear();
        Caso(!Validator.TryValidateObject(persona,new ValidationContext(persona),errores,true)&&errores.Any(e=>e.MemberNames.Contains("TipoCliente")),"API rechaza tipo jurídico para la persona administradora");
        Caso(typeof(PersonaPlataforma).GetProperty("NombreRazonSocial")==null,"Razón social no forma parte del contrato de la persona");
        persona.TipoCliente="Persona física";
        var services=new ServiceCollection();services.AddLogging();services.AddRazorPages();
        using var proveedor=services.BuildServiceProvider();
        AdministradorModel Crear(ServidorFake servidor,int? empresa=null)
        {
            var http=new DefaultHttpContext {RequestServices=proveedor};
            http.User=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim("Token","token-sintetico"),new Claim(ClaimTypes.Role,"Superadministrador")},"Prueba"));
            var ruta=new RouteData();if(empresa.HasValue)ruta.Values["empresa"]=empresa.Value;
            var page=new AdministradorModel(new PlataformaApiService(new HttpClient(servidor),new ConfigFake()));
            var estado=new ModelStateDictionary();
            page.PageContext=new PageContext(new ActionContext(http,ruta,new Microsoft.AspNetCore.Mvc.RazorPages.PageActionDescriptor(),estado));
            page.PageContext.ViewData=new ViewDataDictionary(proveedor.GetRequiredService<IModelMetadataProvider>(),estado);
            page.TempData=new TempDataDictionary(http,new TempDataFake());
            page.Alta=persona;
            return page;
        }
        var servidor=new ServidorFake();var pagina=Crear(servidor,11);
        await pagina.OnGetAsync(null);
        Caso(pagina.EmpresaFija&&pagina.Empresa.RazonSocial=="Empresa activa","Empresa fija se obtiene de la respuesta del backend");
        pagina.IdEmpresaSeleccionada=22;
        var resultado=await pagina.OnPostGuardarAsync(null);
        Caso(resultado is RedirectToPageResult&&servidor.UltimaAlta=="/api/Plataforma/empresas/11/administradores","Empresa de ruta no puede sustituirse con un campo POST");
        servidor=new();pagina=Crear(servidor);await pagina.OnGetAsync(null);
        Caso(!pagina.EmpresaFija&&pagina.EmpresasActivas.Select(e=>e.IdEmpresa).SequenceEqual(new[]{11}),"Selector general sólo ofrece empresas activas");
        pagina.IdEmpresaSeleccionada=22;await pagina.OnPostGuardarAsync(null);
        Caso(servidor.Altas==0&&!pagina.ModelState.IsValid,"Empresa inactiva rechazada antes del alta");
        servidor=new();pagina=Crear(servidor);pagina.IdEmpresaSeleccionada=999;await pagina.OnPostGuardarAsync(null);
        Caso(servidor.Altas==0,"Empresa inexistente rechazada");
        servidor=new();pagina=Crear(servidor);await pagina.OnPostGuardarAsync(null);
        Caso(servidor.Altas==0&&pagina.ModelState.ContainsKey("IdEmpresaSeleccionada"),"Selección de empresa obligatoria con error de campo");
        servidor=new();pagina=Crear(servidor);pagina.IdEmpresaSeleccionada=11;resultado=await pagina.OnPostGuardarAsync(null);
        Caso(resultado is RedirectToPageResult&&servidor.Altas==1,"Alta general dirige la solicitud a la empresa activa elegida");
        servidor=new();pagina=Crear(servidor,22);await pagina.OnPostGuardarAsync(null);
        Caso(servidor.Altas==0,"Empresa fija inactiva no permite registrar");
        servidor=new(){RechazarAlta=true};pagina=Crear(servidor);pagina.IdEmpresaSeleccionada=11;resultado=await pagina.OnPostGuardarAsync(null);
        Caso(resultado is Microsoft.AspNetCore.Mvc.RazorPages.PageResult&&pagina.Alta.Correo==persona.Correo&&pagina.IdEmpresaSeleccionada==11,"Error del backend conserva datos y selección");
        return total;
    }
    private sealed class ServidorFake:HttpMessageHandler
    {
        public int Altas;public string? UltimaAlta;public bool RechazarAlta;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
        {
            if(request.Method==HttpMethod.Post){Altas++;UltimaAlta=request.RequestUri!.AbsolutePath;return Task.FromResult(new HttpResponseMessage(RechazarAlta?HttpStatusCode.Conflict:HttpStatusCode.OK){Content=new StringContent("{}")});}
            var vista=new VistaPlataforma {Empresas=new(){new(){IdEmpresa=11,RazonSocial="Empresa activa",Estado="Activo"},new(){IdEmpresa=22,RazonSocial="Empresa inactiva",Estado="Inactivo"}}};
            var consulta=request.RequestUri!.Query;
            if(consulta=="?empresa=11")vista.Empresas= vista.Empresas.Where(e=>e.IdEmpresa==11).ToList();
            if(consulta=="?empresa=22")vista.Empresas= vista.Empresas.Where(e=>e.IdEmpresa==22).ToList();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(vista)});
        }
    }
    private sealed class ConfigFake:IConfiguracion
    {public string ObtenerValor(string key)=>"https://aseisa.example.invalid/api";public string ObtenerMetodo(string seccion,string nombre)=>throw new NotSupportedException();}
    private sealed class TempDataFake:ITempDataProvider
    {
        public IDictionary<string,object> LoadTempData(HttpContext context)=>new Dictionary<string,object>();
        public void SaveTempData(HttpContext context,IDictionary<string,object> values){}
    }
}
