using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace Abstracciones.Modelos;

public sealed record ColumnaAdHoc(string Clave,string Vista,string Campo,string Titulo,string Tipo,string Formato);
public static class PresentacionAdHoc
{
 public static readonly CultureInfo Cultura=CultureInfo.GetCultureInfo("es-CR");
 public static string Fuente(string vista)=>vista.Replace("VW_AdHoc_","") switch {
 "DetalleFacturas"=>"Detalle de facturas","MovimientosInventario"=>"Movimientos de inventario","CuentasPorCobrar"=>"Cuentas por cobrar","CuentasPorPagar"=>"Cuentas por pagar","Asientos"=>"Contabilidad",var v=>Separar(v)};
 static string Separar(string s)=>Regex.Replace(s,"(?<=[a-záéíóúñ0-9])([A-ZÁÉÍÓÚÑ])"," $1");
 public static string Titulo(string campo,string vista)=>campo switch {
 "CodigoCuenta"=>"Código de cuenta","FechaAsiento"=>"Fecha del asiento","SaldoPendiente"=>"Saldo pendiente","IdentificacionCliente"=>"Identificación del cliente","IdentificacionProveedor"=>"Identificación del proveedor","CodigoProducto"=>"Código de producto","FechaEmision"=>"Fecha de emisión","FechaVencimiento"=>"Fecha de vencimiento","FechaActualizacion"=>"Última actualización","FechaMovimiento"=>"Fecha del movimiento","CantidadDisponible"=>"Cantidad disponible","CostoPromedio"=>"Costo promedio","NumeroOrden"=>"Número de orden","NumeroFactura" when vista.EndsWith("_Ventas")=>"Número de venta","NumeroFactura"=>"Número de factura","Estado" when vista.Contains("CuentasPor")=>"Estado del registro","Estado" when vista.EndsWith("_Ventas")=>"Estado de venta","Estado" when vista.Contains("Factura")=>"Estado de factura","Vendedor" when vista.EndsWith("_Ventas")=>"Usuario registrado en la venta","TipoFactura"=>"Tipo de factura","CondicionVenta"=>"Condición de venta","TerminoPago"=>"Término de pago","TipoProducto"=>"Tipo de producto","UnidadMedida"=>"Unidad de medida","DescripcionAsiento"=>"Descripción del asiento","DescripcionLinea"=>"Descripción de línea","TipoCuenta"=>"Tipo de cuenta","TipoMovimiento"=>"Tipo de movimiento","Observacion"=>"Observación","PorcentajeImpuesto"=>"Impuesto (%)","PorcentajeDescuento"=>"Descuento (%)",var c=>Separar(c)};
 public static string Formato(string campo,string tipo)=>campo.StartsWith("Id",StringComparison.OrdinalIgnoreCase)||campo.Contains("Codigo")||campo.Contains("Numero")||campo.Contains("Cedula")?"identificador":campo.Contains("Porcentaje")?"porcentaje":campo.Contains("Cantidad")?"cantidad":(campo is "FechaActualizacion" or "FechaMovimiento" or "FechaCreacion" or "FechaModificacion")&&tipo!="date"?"fechaHora":tipo is "date" or "datetime" or "datetime2" or "smalldatetime"?"fecha":campo is "Debe" or "Haber" or "Subtotal" or "IVA" or "Total" or "SaldoPendiente" or "MontoOriginal" or "PrecioUnitario" or "CostoPromedio" or "CostoUnitario" or "CostoTotal" or "ValorInventario" or "Descuento"?"importe":tipo is "decimal" or "numeric" or "float" or "real" or "int" or "bigint" or "smallint"?"numero":"texto";
 public static List<ColumnaAdHoc> Columnas(AdHocRequest request,IEnumerable<DiccionarioVista> diccionario){
  var ds=diccionario.ToList();
  var nombres=request.Columnas.Select(c=>ds.FirstOrDefault(v=>v.Vista.Equals(c.Vista,StringComparison.OrdinalIgnoreCase))?.Columnas.FirstOrDefault(d=>d.Columna.Equals(c.Columna,StringComparison.OrdinalIgnoreCase))?.NombreAmigable??c.Columna).ToList();
  return request.Columnas.Select((c,i)=>{
   var d=ds.FirstOrDefault(v=>v.Vista.Equals(c.Vista,StringComparison.OrdinalIgnoreCase))?.Columnas.FirstOrDefault(d=>d.Columna.Equals(c.Columna,StringComparison.OrdinalIgnoreCase));
   var repetido=nombres.Count(n=>n.Equals(nombres[i],StringComparison.OrdinalIgnoreCase))>1;
   var clave=nombres[i]+(repetido?" ("+c.Vista[(c.Vista.LastIndexOf('_')+1)..]+")":"");
   var encabezado=(request.Columnas.Any(x=>x.Vista=="VW_AdHoc_DetalleFacturas")&&c.Vista=="VW_AdHoc_Facturas"||request.Columnas.Any(x=>x.Vista=="VW_AdHoc_Facturas")&&c.Vista=="VW_AdHoc_Ventas")&&Formato(c.Columna,d?.TipoDato??"")=="importe";
   return new ColumnaAdHoc(clave,c.Vista,c.Columna,Titulo(c.Columna,c.Vista)+(encabezado?" · encabezado no sumable por línea":"")+(repetido?" · "+Fuente(c.Vista):""),d?.TipoDato??"",Formato(c.Columna,d?.TipoDato??""));
  }).ToList();
 }
 public static object? Valor(object? valor){
  if(valor is DBNull)return null;
  if(valor is not JsonElement j)return valor;
  return j.ValueKind switch {JsonValueKind.Null or JsonValueKind.Undefined=>null,JsonValueKind.String=>j.GetString(),JsonValueKind.Number=>j.TryGetDecimal(out var d)?d:null,JsonValueKind.True=>true,JsonValueKind.False=>false,_=>j.GetRawText()};
 }
 public static string Moneda(IReadOnlyDictionary<string,object> fila)=>fila.TryGetValue("Moneda",out var v)?(Convert.ToString(Valor(v),CultureInfo.InvariantCulture)??"").Trim():"";
 public static string Moneda(IReadOnlyDictionary<string,object> fila,ColumnaAdHoc columna,IEnumerable<ColumnaAdHoc> metadatos){
  var campo=metadatos.FirstOrDefault(c=>c.Vista.Equals(columna.Vista,StringComparison.OrdinalIgnoreCase)&&c.Campo.Equals("Moneda",StringComparison.OrdinalIgnoreCase));
  return campo is not null&&fila.TryGetValue(campo.Clave,out var v)?(Convert.ToString(Valor(v),CultureInfo.InvariantCulture)??"").Trim():"";
 }
 public static string Mostrar(object? valor,ColumnaAdHoc col,string moneda=""){
  var v=Valor(valor);if(v is null)return "—";
  if(col.Formato is "fecha" or "fechaHora" && DateTime.TryParse(Convert.ToString(v,CultureInfo.InvariantCulture),CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out var fecha))return fecha.ToString(col.Formato=="fecha"?"dd/MM/yyyy":"dd/MM/yyyy HH:mm",Cultura);
  if(col.Formato is "importe" or "cantidad" or "porcentaje" or "numero" && decimal.TryParse(Convert.ToString(v,CultureInfo.InvariantCulture),NumberStyles.Float,CultureInfo.InvariantCulture,out var n))return n.ToString(col.Formato=="importe"?"N2":"#,0.############################",Cultura)+(col.Formato=="porcentaje"?" %":col.Formato=="importe"&&!string.IsNullOrWhiteSpace(moneda)?" "+moneda:"");
  return v is bool b?b?"Sí":"No":Convert.ToString(v,Cultura)??"—";
 }
}

public sealed class ValidacionAdHocException(string codigo,string mensaje):System.ComponentModel.DataAnnotations.ValidationException(mensaje){public string Codigo {get;}=codigo;}
