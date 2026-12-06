using Abstracciones.Interfaces.Flujo;
using Abstracciones.Interfaces.DA;
using Abstracciones.Modelos;
using API.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
internal static class PruebasCuentasPorPagar {
 public static async Task<int> Ejecutar(){int n=0;void Caso(bool ok,string nombre){if(!ok)throw new Exception(nombre);Console.WriteLine("OK CxP integración: "+nombre);n++;}
 var f=new Falso();var c=new CuentasPorPagarController(f,null!){ControllerContext=new(){HttpContext=new DefaultHttpContext()}};
 var autorizacion=(AuthorizeAttribute)c.GetType().GetCustomAttributes(typeof(AuthorizeAttribute),true).Single();
 Caso(autorizacion.Roles=="Administrador,Contador,Auxiliar","listado financiero exige roles propios sin habilitar Comprador");
 Caso((await c.ObtenerCuentasPorPagar()).Result is ForbidResult&&f.Llamadas==0,"sin identidad no consulta");
 Caso((await c.Estados()).Result is ForbidResult&&f.Catalogos==0,"catálogo sin identidad no consulta");
 c.HttpContext.User=new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier,"7"),new Claim("Empresa","8")],"Bearer"));
 c.Request.QueryString=new("?idEmpresa=9");
 Caso((await c.ObtenerCuentasPorPagar()).Result is OkObjectResult&&f.Empresa==8&&f.Llamadas==1,"empresa enviada por query no sustituye contexto vigente");
 Caso((await c.Estados()).Result is OkObjectResult&&f.Catalogos==1,"catálogo protegido devuelve IDs del servidor");
 c.HttpContext.User=new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier,"7"),new Claim("Empresa","8"),new Claim(ClaimTypes.Role,"Superadministrador")],"Bearer"));
 Caso((await c.ObtenerCuentasPorPagar()).Result is ForbidResult&&f.Llamadas==1,"plataforma no consulta datos empresariales");
 Caso((await c.Estados()).Result is ForbidResult&&f.Catalogos==1,"plataforma no consulta catálogo empresarial");
 var da=new Datos();var flujo=new Flujo.CuentasPorPagarFlujo(da);
 var estados=(await flujo.ObtenerEstados()).ToList();Caso(estados.Single(e=>e.NombreEstado=="Pendiente").IdEstado==13,"Pendiente conserva ID 13 sin confundirlo con Activo 1");
 foreach(var filtro in new (string? B,int? S,DateTime? F)[]{(null,null,null),("Proveedor",null,null),("FP-005",null,null),(null,13,null),(null,null,new(2026,12,6)),("FP-005",13,new(2026,12,6))}){
   await flujo.ObtenerCuentasPorPagar(8,filtro.B,filtro.S,filtro.F);
   Caso(da.Empresa==8&&da.Busqueda==filtro.B&&da.Estado==filtro.S&&da.Fecha==filtro.F,"filtros individuales/combinados conservan parámetros: "+filtro);
 }
 var antes=da.Listados;bool denegado=false;try{await flujo.ObtenerCuentasPorPagar(8,null,1,null);}catch(ValidationException){denegado=true;}
 Caso(denegado&&da.Listados==antes,"estado ajeno a CxP no produce un listado vacío engañoso");
 await flujo.ObtenerCuentasPorPagar(8,"  FP-005  ",null,new DateTime(2026,12,6,12,30,0));Caso(da.Busqueda=="FP-005"&&da.Fecha==new DateTime(2026,12,6),"normaliza texto y fecha sin cambiar la búsqueda");
 return n;}
 sealed class Falso:ICuentasPorPagarFlujo {public int Llamadas,Empresa,Catalogos;public Task<IEnumerable<EstadoCuentaPorPagar>> ObtenerEstados(){Catalogos++;return Task.FromResult<IEnumerable<EstadoCuentaPorPagar>>([new(){IdEstado=13,NombreEstado="Pendiente"}]);}public Task<IEnumerable<CuentaPorPagar>> ObtenerCuentasPorPagar(int e,string? b,int? s,DateTime? d){Llamadas++;Empresa=e;return Task.FromResult<IEnumerable<CuentaPorPagar>>([]);}}
 sealed class Datos:ICuentasPorPagarDA {public int Empresa,Listados;public string? Busqueda;public int? Estado;public DateTime? Fecha;public Task<IEnumerable<EstadoCuentaPorPagar>> ObtenerEstados()=>Task.FromResult<IEnumerable<EstadoCuentaPorPagar>>([new(){IdEstado=13,NombreEstado="Pendiente"},new(){IdEstado=37,NombreEstado="Pagada"}]);public Task<IEnumerable<CuentaPorPagar>> ObtenerCuentasPorPagar(int e,string? b,int? s,DateTime? d){Empresa=e;Busqueda=b;Estado=s;Fecha=d;Listados++;return Task.FromResult<IEnumerable<CuentaPorPagar>>([]);}}
}
