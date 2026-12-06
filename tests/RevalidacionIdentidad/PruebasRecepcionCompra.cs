using Abstracciones.Modelos;
using Abstracciones.Interfaces.DA;
using Flujo;
public static class PruebasRecepcionCompra {
 public static async Task<int> Ejecutar(){int n=0;void Caso(bool ok,string nombre){if(!ok)throw new Exception(nombre);Console.WriteLine("OK Recepción compra: "+nombre);n++;}
 var da=new RecepcionDA();var flujo=new IngresoProductoFlujo(da);
 IngresoProducto Datos()=>new(){IdEmpresa=1,IdUsuario=2,IdProducto=3,IdBodega=4,IdContacto=5,FechaEntrega=new(2026,12,1),TipoOperacion="recepcion",Cantidad=2,Estado="Listo",IdOrdenCompra=7,ClaveOperacion=Guid.NewGuid()};
 var d=Datos();d.ClaveOperacion=null;Caso(await flujo.RegistrarIngresoProducto(d)==14&&da.Llamadas==0,"no admite recepción vinculada sin clave");
 d=Datos();d.ClaveOperacion=Guid.Empty;Caso(await flujo.RegistrarIngresoProducto(d)==14&&da.Llamadas==0,"rechaza clave vacía");
 d=Datos();d.Cantidad=0;Caso(await flujo.RegistrarIngresoProducto(d)==14&&da.Llamadas==0,"recepción vinculada positiva");
 d=Datos();d.TipoOperacion="entrega";Caso(await flujo.RegistrarIngresoProducto(d)==14&&da.Llamadas==0,"no vincula entregas a compras");
 d=Datos();d.IdOrdenCompra=-1;Caso(await flujo.RegistrarIngresoProducto(d)==14&&da.Llamadas==0,"identificador de orden válido");
 d=Datos();d.Cantidad=0.00001m;Caso(await flujo.RegistrarIngresoProducto(d)==14&&da.Llamadas==0,"no redondea cantidades recibidas silenciosamente");
 d=Datos();var clave=d.ClaveOperacion;Caso(await flujo.RegistrarIngresoProducto(d)==1&&da.Ultima==d&&da.Ultima.ClaveOperacion==clave,"propaga vínculo y clave al DA una sola vez");
 d=Datos();d.IdOrdenCompra=null;d.ClaveOperacion=null;Caso(await flujo.RegistrarIngresoProducto(d)==1&&da.Llamadas==2,"conserva recepción genérica existente");
 d=Datos();d.Cantidad=0.5m;Caso(await flujo.RegistrarIngresoProducto(d)==1&&da.Ultima!.Cantidad==0.5m,"permite cantidades parciales decimales");
 var filtro=new IngresoProductoFiltro{Busqueda="  OC-prueba  ",IdBodega=-1,TipoOperacion=" RECEPCION ",Pagina=0,TamanoPagina=1000};
 await flujo.ObtenerIngresosProducto(7,filtro);Caso(da.EmpresaConsulta==7&&da.Filtro==filtro&&filtro.Busqueda=="OC-prueba"&&filtro.IdBodega==null&&filtro.TipoOperacion=="recepcion"&&filtro.Pagina==1&&filtro.TamanoPagina==100,"consulta conserva empresa, normaliza y limita paginación");
 int antes=da.Consultas;Caso(await flujo.ObtenerIngresoProducto(0,7)==null&&da.Consultas==antes,"detalle con ID inválido no llama DA");
 Caso(await flujo.ObtenerIngresoProducto(1,0)==null&&da.Consultas==antes,"detalle sin empresa no llama DA");
 await flujo.ObtenerIngresoProducto(3,7);Caso(da.IdConsulta==3&&da.EmpresaConsulta==7,"detalle usa empresa explícita");
 antes=da.Confirmaciones;Caso(await flujo.ConfirmarIngresoProducto(3,7,0)==0&&da.Confirmaciones==antes,"confirmación sin actor no llama DA");
 Caso(await flujo.ConfirmarIngresoProducto(3,7,8)==1&&da.IdConsulta==3&&da.EmpresaConsulta==7&&da.Actor==8,"confirmación conserva identidad y empresa");
 return n;}
 sealed class RecepcionDA:IIngresoProductoDA {
 public int EmpresaConsulta,IdConsulta,Consultas,Confirmaciones,Actor;public IngresoProductoFiltro? Filtro;
 public Task<IngresoProductoListadoRespuesta> ObtenerIngresosProducto(int e,IngresoProductoFiltro f){EmpresaConsulta=e;Filtro=f;Consultas++;return Task.FromResult(new IngresoProductoListadoRespuesta());}
 public Task<IngresoProductoDetalle?> ObtenerIngresoProducto(int id,int e){IdConsulta=id;EmpresaConsulta=e;Consultas++;return Task.FromResult<IngresoProductoDetalle?>(null);}
 public Task<int> ConfirmarIngresoProducto(int id,int e,int a){IdConsulta=id;EmpresaConsulta=e;Actor=a;Confirmaciones++;return Task.FromResult(1);}
public int Llamadas;public IngresoProducto? Ultima;public Task<int> RegistrarIngresoProducto(IngresoProducto d){Llamadas++;Ultima=d;return Task.FromResult(1);}}
}
