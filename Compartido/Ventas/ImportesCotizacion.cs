using System.ComponentModel.DataAnnotations;
namespace Abstracciones.Modelos;
public static class ImportesCotizacion {
 const decimal Limite=9999999999999999.99m;
 static decimal Redondear(decimal n)=>decimal.Round(n,2,MidpointRounding.AwayFromZero);
 public static void Calcular(CotizacionRequest c){
  if(c?.Detalles is null||c.Detalles.Count is <1 or >500)throw new ValidationException("Ingrese entre una y 500 líneas de cotización.");
  decimal subtotal=0,descuento=0,impuesto=0;
  try{checked{foreach(var d in c.Detalles){
   if(d is null||d.IdProducto<=0||d.Cantidad<=0||d.Cantidad>99999999999999.9999m||decimal.Round(d.Cantidad,4)!=d.Cantidad)throw new ValidationException("Cada línea requiere un producto y una cantidad positiva de hasta cuatro decimales.");
   if(d.PrecioUnitario<0||d.PrecioUnitario>Limite||decimal.Round(d.PrecioUnitario,2)!=d.PrecioUnitario)throw new ValidationException("El precio unitario debe ser no negativo y admitir hasta dos decimales.");
   var pd=d.PorcentajeDescuento??0;var pi=d.PorcentajeImpuesto??0;
   if(pd<0||pd>100||pi<0||pi>100||decimal.Round(pd,4)!=pd||decimal.Round(pi,4)!=pi)throw new ValidationException("Descuento e IVA deben estar entre 0 y 100 y admitir hasta cuatro decimales.");
   var bruto=Redondear(d.Cantidad*d.PrecioUnitario);if(bruto>Limite)throw new ValidationException("El importe de la línea excede el límite permitido.");
   var rebaja=Redondear(bruto*pd/100);var neto=bruto-rebaja;var iva=Redondear(neto*pi/100);
   d.Subtotal=neto;d.PorcentajeDescuento=pd;d.PorcentajeImpuesto=pi;
   subtotal+=bruto;descuento+=rebaja;impuesto+=iva;
  }
  var total=subtotal-descuento+impuesto;
  if(subtotal>Limite||descuento>Limite||impuesto>Limite||total>Limite)throw new ValidationException("Los importes de la cotización exceden el límite permitido.");
  c.Subtotal=subtotal;c.Descuento=descuento;c.Impuesto=impuesto;c.Total=total;
  }}catch(OverflowException){throw new ValidationException("Los importes de la cotización exceden el límite permitido.");}
 }
}
