using Abstracciones.Interfaces.DA;
using Abstracciones.Interfaces.Flujo;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Claims;
using API.Controllers;
internal static class PruebasCuentasPorCobrar
{
    public static async Task<int> Ejecutar()
    {
        int n=0;void Caso(bool ok,string nombre){if(!ok)throw new Exception(nombre);Console.WriteLine("OK CxC API: "+nombre);n++;}
        var datos=new Datos();var servicios=new ServiceCollection();servicios.AddSingleton<ICuentaPorCobrarDA>(datos);servicios.AddScoped<ICuentaPorCobrarFlujo,Flujo.CuentaPorCobrarFlujo>();
        using var proveedor=servicios.BuildServiceProvider();using var scope=proveedor.CreateScope();
        var controlador=ActivatorUtilities.CreateInstance<CuentasPorCobrarController>(scope.ServiceProvider);
        Caso(controlador.GetType().GetCustomAttributes(typeof(AuthorizeAttribute),true).Length==1,"controlador exige autenticación y revalidación");
        controlador.ControllerContext=new ControllerContext{HttpContext=new DefaultHttpContext()};
        async Task<IActionResult> Consultar(int empresa,int usuario)=> (await controlador.ObtenerCuentasPorCobrar(empresa,usuario)).Result!;
        Caso(await Consultar(8,7) is UnauthorizedObjectResult&&datos.Consultas==0,"sin identidad no consulta ni audita");
        controlador.HttpContext.User=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,"7"),new Claim("Empresa","8")},"Bearer"));
        Caso(await Consultar(8,7) is OkObjectResult&&datos.Consultas==1&&datos.Empresa==8&&datos.Usuario==7,"DI activa controlador y consulta con contexto propio");
        Caso(await Consultar(9,7) is ForbidResult&&datos.Consultas==1,"otra empresa no consulta ni audita");
        Caso(await Consultar(8,9) is ForbidResult&&datos.Consultas==1,"no suplanta actor de bitácora");
        Caso(await Consultar(0,7) is BadRequestObjectResult&&datos.Consultas==1,"ruta inválida no ejecuta consulta");
        controlador.HttpContext.User=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,"7"),new Claim("Ambito","Plataforma"),new Claim(ClaimTypes.Role,"Superadministrador")},"Bearer"));
        Caso(await Consultar(8,7) is UnauthorizedObjectResult&&datos.Consultas==1,"identidad de plataforma no obtiene contexto empresarial");
        return n;
    }
    private sealed class Datos:ICuentaPorCobrarDA
    {
        public int Consultas,Empresa,Usuario;
        public Task<IEnumerable<CuentaPorCobrarResponse>> ObtenerCuentasPorCobrar(int idEmpresa,int idUsuario){Consultas++;Empresa=idEmpresa;Usuario=idUsuario;return Task.FromResult<IEnumerable<CuentaPorCobrarResponse>>([]);}
    }
}