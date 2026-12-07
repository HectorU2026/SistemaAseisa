extern alias Recepcion;
using System.Text.Json;
using WebModelos=Abstracciones.Modelos;
using ApiModelos=Recepcion::Abstracciones.Modelos;
internal static class PruebasContratosMerge
{
 public static int Ejecutar(){int n=0;void Caso(bool ok,string texto){if(!ok)throw new Exception(texto);Console.WriteLine("OK Contratos merge: "+texto);n++;}
 string[] Forma(Type tipo)=>tipo.GetProperties().Select(p=>p.Name+":"+p.PropertyType).OrderBy(x=>x).ToArray();
 foreach(var par in new[]{(typeof(WebModelos.IngresoProductoListadoItem),typeof(ApiModelos.IngresoProductoListadoItem)),(typeof(WebModelos.IngresoProductoDetalle),typeof(ApiModelos.IngresoProductoDetalle)),(typeof(WebModelos.IngresoProductoListadoRespuesta),typeof(ApiModelos.IngresoProductoListadoRespuesta))})
 Caso(Forma(par.Item1).SequenceEqual(Forma(par.Item2)),"API y Web conservan forma pública de "+par.Item1.Name);
 var clave=Guid.NewGuid();var web=new WebModelos.IngresoProductoRegistro{IdEmpresa=8,IdUsuario=7,IdProducto=2,IdBodega=3,IdContacto=4,IdOrdenCompra=5,ClaveOperacion=clave,Cantidad=.125m,Estado="Listo",TipoOperacion="recepcion",FechaEntrega=new(2026,12,6)};
 var api=JsonSerializer.Deserialize<ApiModelos.IngresoProducto>(JsonSerializer.Serialize(web))!;
 Caso(api.IdEmpresa==8&&api.IdUsuario==7&&api.IdOrdenCompra==5&&api.ClaveOperacion==clave&&api.Cantidad==.125m,"registro HTTP conserva empresa, actor, orden, clave y cantidad decimal");
 var detalle=new ApiModelos.IngresoProductoDetalle{IdIngresoProducto=6,IdEmpresa=8,Cantidad=.125m,CantidadDisponible=2.5m,Estado="Listo",NombreProducto="Ficticio"};
 var vuelta=JsonSerializer.Deserialize<WebModelos.IngresoProductoDetalle>(JsonSerializer.Serialize(detalle))!;
 Caso(vuelta.IdIngresoProducto==6&&vuelta.IdEmpresa==8&&vuelta.Cantidad==.125m&&vuelta.CantidadDisponible==2.5m&&vuelta.Estado=="Listo","detalle API se deserializa en Web sin perder saldos ni identidad");
 return n;
 }
}
