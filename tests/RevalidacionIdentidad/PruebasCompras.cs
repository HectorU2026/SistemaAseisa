using Abstracciones.Interfaces.DA;
using Abstracciones.Modelos;
using System.ComponentModel.DataAnnotations;
using Web.Modelos;
internal static class PruebasCompras
{
 public static async Task<int> Ejecutar()
 {
  int n=0;void Caso(bool ok,string nombre){if(!ok)throw new Exception(nombre);Console.WriteLine("OK Compras: "+nombre);n++;}
  var catalogo=new CompraCatalogosResponse{Productos=[new(){IdProducto=1,PorcentajeIVA=13},new(){IdProducto=2,PorcentajeIVA=4}]};
  CompraRequest Datos()=>new(){IdProveedor=1,IdTerminoPago=1,Productos=[new(){IdProducto=1,Cantidad=2,PrecioUnitario=10000},new(){IdProducto=2,Cantidad=1,PrecioUnitario=5000}]};
  var r=ComprasVista.Calcular(Datos(),catalogo);Caso(r.Subtotal==25000&&r.IVA==2800&&r.Total==27800,"ejemplo mixto 13 % y 4 % exacto con decimal");
  var d=Datos();d.PorcentajeDescuento=10;r=ComprasVista.Calcular(d,catalogo);Caso(r.Descuento==2500&&r.IVA==2520&&r.Total==25020,"descuento proporcional antes de IVA mixto");
  d.PorcentajeDescuento=100;r=ComprasVista.Calcular(d,catalogo);Caso(r.Total==0&&r.IVA==0,"descuento total no genera IVA artificial");
  d=Datos();d.Productos=[new(){IdProducto=2,Cantidad=1,PrecioUnitario=.01m},new(){IdProducto=1,Cantidad=1,PrecioUnitario=.01m}];d.PorcentajeDescuento=50;r=ComprasVista.Calcular(d,catalogo);Caso(r.Descuento==.01m&&r.Total==.01m,"reparto de centavos determinista sin pérdida");
  foreach(var alteracion in new Action<CompraRequest>[] {x=>x.PorcentajeDescuento=-1,x=>x.PorcentajeDescuento=101,x=>x.Productos.Clear(),x=>x.Productos[0].Cantidad=0,x=>x.Productos[0].PrecioUnitario=-1,x=>x.Productos[0].PrecioUnitario=.001m,x=>x.Productos.Add(x.Productos[0]),x=>x.Productos[0].IdProducto=999}){d=Datos();alteracion(d);bool fallo=false;try{ComprasVista.Calcular(d,catalogo);}catch(ValidationException){fallo=true;}Caso(fallo,"rechazo de cálculo inválido: "+n);}
  var compra=new CompraResponse{Estado="Solicitud de cotización"};Caso(ComprasVista.Editable(compra)&&ComprasVista.Transicion(compra,"Solicitud enviada")&&ComprasVista.Transicion(compra,"Orden de compra"),"transiciones de solicitud normalizadas sin IDs fijos");
  compra.Estado="Solicitud enviada";Caso(!ComprasVista.Transicion(compra,"Solicitud de cotización")&&ComprasVista.Transicion(compra,"Orden de compra"),"no retrocede de enviada");
  compra.Estado="Orden de compra";compra.IdCuentaPagar=4;Caso(!ComprasVista.Editable(compra),"obligación financiera impide edición");compra.IdCuentaPagar=null;compra.ConfirmacionLlegada=true;Caso(!ComprasVista.Editable(compra),"recepción impide edición");compra.Estado="Cancelada";compra.ConfirmacionLlegada=false;Caso(!ComprasVista.Editable(compra)&&!ComprasVista.Transicion(compra,"Orden de compra"),"cancelada sólo consulta");
  var da=new DatosFalsos();var flujo=new Flujo.CompraFlujo(da);await flujo.Agregar(8,7,Datos());Caso(da.Agregadas==1&&da.Empresa==8&&da.Usuario==7,"flujo reutiliza DA sin inventar actor o empresa");
  d=Datos();d.ConfirmacionLlegada=true;bool invalida=false;try{await flujo.Agregar(8,7,d);}catch(ValidationException){invalida=true;}Caso(invalida&&da.Agregadas==1,"no permite simular recepción en el registro");
  invalida=false;try{await flujo.CambiarEstado(8,7,1,new(){IdEstado=9});}catch(ValidationException){invalida=true;}Caso(invalida&&da.Cambios==0,"estado requiere versión antes de llamar DA");
  await flujo.CambiarEstado(8,7,1,new(){IdEstado=9,VersionEsperada=DateTime.UtcNow});Caso(da.Cambios==1,"cambio validado delega una sola operación atómica");
  var enorme=Datos();enorme.Productos[0].PrecioUnitario=9999999999999999.99m;var errores=new List<ValidationResult>();Caso(!Validator.TryValidateObject(enorme,new ValidationContext(enorme),errores,true),"subtotal incompatible con DECIMAL SQL se rechaza antes de persistir");
  return n;
 }
 private sealed class DatosFalsos:ICompraDA
 {
  public int Agregadas,Cambios,Empresa,Usuario;
  public Task<CompraGuardadaResponse> Agregar(int e,int u,CompraRequest r){Agregadas++;Empresa=e;Usuario=u;return Task.FromResult(new CompraGuardadaResponse{IdCompra=1});}
  public Task<int> CambiarEstado(int e,int u,int c,CompraCambioEstadoRequest d){Cambios++;return Task.FromResult(c);}
  public Task<CompraGuardadaResponse> Editar(int e,int u,int c,CompraRequest r)=>throw new NotSupportedException();
  public Task<int> Anular(int e,int u,int c)=>throw new NotSupportedException();
  public Task<CompraPaginaResponse> Obtener(int e,int u,CompraFiltro f)=>throw new NotSupportedException();
  public Task<CompraResponse?> Obtener(int e,int u,int c)=>throw new NotSupportedException();
  public Task<CompraCatalogosResponse> ObtenerCatalogos(int e,int u)=>throw new NotSupportedException();
  public Task<ComprasFacturarResponse> FacturarOrdenCompra(ComprasFacturarRequest r)=>throw new NotSupportedException();
 }
}