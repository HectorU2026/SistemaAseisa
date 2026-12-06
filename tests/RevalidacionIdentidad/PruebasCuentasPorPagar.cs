using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using API.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
internal static class PruebasCuentasPorPagar {
 public static async Task<int> Ejecutar(){int n=0;void Caso(bool ok,string nombre){if(!ok)throw new Exception(nombre);Console.WriteLine("OK CxP integración: "+nombre);n++;}
 var f=new Falso();var c=new CuentasPorPagarController(f){ControllerContext=new(){HttpContext=new DefaultHttpContext()}};
 var autorizacion=(AuthorizeAttribute)c.GetType().GetCustomAttributes(typeof(AuthorizeAttribute),true).Single();
 Caso(autorizacion.Roles=="Administrador,Contador,Auxiliar","listado financiero exige roles propios sin habilitar Comprador");
 Caso((await c.ObtenerCuentasPorPagar(8)).Result is ForbidResult&&f.Llamadas==0,"sin identidad no consulta");
 c.HttpContext.User=new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier,"7"),new Claim("Empresa","8")],"Bearer"));
 Caso((await c.ObtenerCuentasPorPagar(9)).Result is ForbidResult&&f.Llamadas==0,"empresa manipulada no consulta");
 Caso((await c.ObtenerCuentasPorPagar(0)).Result is OkObjectResult&&f.Empresa==8&&f.Llamadas==1,"empresa se obtiene del contexto vigente");
 c.HttpContext.User=new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier,"7"),new Claim("Empresa","8"),new Claim(ClaimTypes.Role,"Superadministrador")],"Bearer"));
 Caso((await c.ObtenerCuentasPorPagar(8)).Result is ForbidResult&&f.Llamadas==1,"plataforma no consulta datos empresariales");return n;}
 sealed class Falso:ICuentasPorPagarFlujo {public int Llamadas,Empresa;public Task<IEnumerable<CuentaPorPagar>> ObtenerCuentasPorPagar(int e,string? b,int? s,DateTime? d){Llamadas++;Empresa=e;return Task.FromResult<IEnumerable<CuentaPorPagar>>([]);}}
}
