using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using API.Controllers;
using Microsoft.AspNetCore.Mvc;
using System.Reflection;
using System.Text.Json;
public static class PruebasDatos{
 public static async Task<int> Ejecutar(){int total=0;void Caso(bool c,string n){if(!c)throw new Exception(n);total++;}
 var llamadas=0;var activos=Proxy.De<IActivoFijoFlujo>((m,a)=>{llamadas++;return m.Name=="ObtenerHistorialDepreciacion"?Task.FromResult(Enumerable.Empty<DepreciacionHistorialResponse>()):Task.FromResult(1);});
 var c=new ActivoFijoController(activos){ControllerContext=new(){HttpContext=new DefaultHttpContext{User=Identidad.Principal("Administrador")}}};
 var d=new ActivoFijoRequest{IdEmpresa=999,IdUsuario=999};Caso(await c.RegistrarActivoFijo(d) is OkObjectResult&&d.IdEmpresa==23&&d.IdUsuario==17,"Activos reemplaza empresa/actor manipulados");
 var dep=new CalcularDepreciacionRequest{IdEmpresa=999,IdUsuario=999};Caso(await c.CalcularDepreciacion(dep) is OkObjectResult&&dep.IdEmpresa==23&&dep.IdUsuario==17,"Depreciación reemplaza contexto manipulado");
 var antes=llamadas;Caso((await c.ObtenerHistorialDepreciacion(999,1)).Result is NotFoundResult&&llamadas==antes,"historial ajeno no ejecuta flujo");
 var usuario=Proxy.De<IUsuarioFlujo>((m,a)=>m.Name=="ObtenerEmpresaUsuarioActivo"?Task.FromResult<int?>(23):throw new Exception(m.Name));
 var producto=Proxy.De<IProductoFlujo>((m,a)=>m.Name=="ObtenerProductos"?Task.FromResult(new ProductoCatalogoRespuesta{Items=[new(){IdProducto=1,Nombre="Producto publico",PrecioVenta=200,CostoPromedio=100,PorcentajeImpuestoCompra=13,CuentaIngreso="Cuenta privada",CuentaGasto="Cuenta privada",IdCuentaGasto=9,IdCuentaIngreso=10}]}):throw new Exception(m.Name));
 foreach(var rol in new[]{"Vendedor","Auxiliar","Administrador","Contador","Comprador","Vendedor|Comprador","Vendedor|Contador"}){
  var pc=new ProductoController(producto,usuario){ControllerContext=new(){HttpContext=new DefaultHttpContext{User=Identidad.Principal(rol)}}};
  var r=await pc.ObtenerProductos(new(){IdEmpresa=23});var json=JsonSerializer.Serialize(((OkObjectResult)r.Result!).Value);
  var privado=rol is not("Vendedor" or "Auxiliar");Caso(json.Contains("CostoPromedio")==privado&&json.Contains("PorcentajeImpuestoCompra")==privado&&json.Contains("CuentaGasto")==privado&&json.Contains("CuentaIngreso")==privado,"payload catálogo según rol "+rol);Caso(json.Contains("PrecioVenta")&&json.Contains("Producto publico"),"catálogo general conservado "+rol);
 }
 var banco=Proxy.De<IBancoFlujo>((m,a)=>m.Name=="ObtenerCuentasBancarias"?Task.FromResult<ActionResult>(new OkObjectResult(new[]{new CuentaBancariaResponse{IdCuentaBancaria=1,NumeroCuenta="Cuenta publica",SaldoActual=999,NombreCuentaContable="Cuenta privada"}})):throw new Exception(m.Name));
 var bc=new BancoController(banco,usuario){ControllerContext=new(){HttpContext=new DefaultHttpContext{User=Identidad.Principal("Auxiliar")}}};
 var br=(OkObjectResult)await bc.ObtenerCuentasBancarias();var bj=JsonSerializer.Serialize(br.Value);Caso(!bj.Contains("SaldoActual")&&!bj.Contains("CuentaContable")&&bj.Contains("Cuenta publica"),"Auxiliar recibe catálogo bancario mínimo");
 var registrar=Proxy.De<IBancoFlujo>((m,a)=>{var cuenta=(CuentaBancariaRequest)a![0]!;Caso(cuenta.IdEmpresa==23&&cuenta.IdUsuario==17,"Banco pasa actor/empresa vigentes al flujo");return Task.FromResult("1");});
 var reg=new BancoController(registrar,usuario){ControllerContext=new(){HttpContext=new DefaultHttpContext{User=Identidad.Principal("Administrador")}}};await reg.RegistrarCuentaBancaria(new(){IdEmpresa=999,IdUsuario=999});
 var inesperado=Proxy.De<IBancoFlujo>((m,a)=>Task.FromResult<ActionResult>(new OkObjectResult(new{SaldoActual=999})));var cerrado=new BancoController(inesperado,usuario){ControllerContext=new(){HttpContext=new DefaultHttpContext{User=Identidad.Principal("Auxiliar")}}};Caso(await cerrado.ObtenerCuentasBancarias() is StatusCodeResult{StatusCode:503},"catálogo desconocido no expone saldo por omisión");
 return total;
 }
}
public class Proxy:DispatchProxy{
 public Func<MethodInfo,object?[]?,object?> Funcion=null!;
 protected override object? Invoke(MethodInfo? m,object?[]? a)=>Funcion(m!,a);
 public static T De<T>(Func<MethodInfo,object?[]?,object?> funcion)where T:class{var p=Create<T,Proxy>();((Proxy)(object)p).Funcion=funcion;return p;}
}
