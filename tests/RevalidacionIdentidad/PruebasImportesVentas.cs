using Abstracciones.Modelos;
using System.ComponentModel.DataAnnotations;
internal static class PruebasImportesVentas {
 public static Task<int> Ejecutar(){int n=0;void Caso(bool ok,string nombre){if(!ok)throw new Exception(nombre);Console.WriteLine("OK Importes Ventas: "+nombre);n++;}
 CotizacionRequest Datos()=>new(){Subtotal=.01m,Total=.01m,Impuesto=0,Descuento=999,Detalles=[new(){IdProducto=1,Cantidad=2,PrecioUnitario=15000,PorcentajeDescuento=0,PorcentajeImpuesto=13,Subtotal=.01m}]};
 var c=Datos();ImportesCotizacion.Calcular(c);Caso(c.Subtotal==30000&&c.Impuesto==3900&&c.Total==33900&&c.Descuento==0&&c.Detalles[0].Subtotal==30000,"servidor calcula 2 x 15000 + IVA 13 sin confiar en totales recibidos");
 c=Datos();c.Detalles[0].PorcentajeDescuento=10;ImportesCotizacion.Calcular(c);Caso(c.Descuento==3000&&c.Impuesto==3510&&c.Total==30510,"descuento antes de IVA");
 c=Datos();c.Detalles[0].PorcentajeImpuesto=0;ImportesCotizacion.Calcular(c);Caso(c.Total==30000&&c.Impuesto==0,"exención explícita no se cambia a tarifa actual del catálogo");
 c=Datos();c.Detalles=[new(){IdProducto=1,Cantidad=1,PrecioUnitario=.05m,PorcentajeImpuesto=10},new(){IdProducto=2,Cantidad=1,PrecioUnitario=.05m,PorcentajeImpuesto=10}];ImportesCotizacion.Calcular(c);Caso(c.Subtotal==.10m&&c.Impuesto==.02m&&c.Total==.12m,"redondeo comercial por línea consistente con totales persistidos");
 foreach(var cambio in new Action<CotizacionRequest>[] {d=>d.Detalles[0].PrecioUnitario=-1,d=>d.Detalles[0].PrecioUnitario=1.001m,d=>d.Detalles[0].Cantidad=0,d=>d.Detalles[0].Cantidad=.00001m,d=>d.Detalles[0].PorcentajeImpuesto=101,d=>d.Detalles[0].PorcentajeDescuento=-1,d=>d.Detalles.Clear(),d=>d.Detalles[0].Cantidad=99999999999999m}){c=Datos();cambio(c);bool error=false;try{ImportesCotizacion.Calcular(c);}catch(ValidationException){error=true;}Caso(error,"datos inválidos o fuera de rango se rechazan antes de persistir");}
 return Task.FromResult(n);}
}
