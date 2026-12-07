using Abstracciones.Modelos;
using ClosedXML.Excel;
using Flujo.Helpers;
namespace Servicio;
public static class ExportadorAnalisisCompras
{
 public static Dictionary<string,string> Filtros(AnalisisComprasResponse datos,AnalisisComprasFiltro filtro)=>new(){
  ["Período de emisión de órdenes"]=$"{filtro.Desde:dd/MM/yyyy} al {filtro.Hasta:dd/MM/yyyy}",
  ["Proveedor"]=filtro.IdProveedor.HasValue?datos.Proveedores.FirstOrDefault(x=>x.IdProveedor==filtro.IdProveedor)?.Nombre??"Proveedor seleccionado":"Todos",
  ["Estados"]=filtro.Estados.Length==0?"Todos los estados":string.Join("; ",datos.Estados.Where(e=>filtro.Estados.Contains(e.IdEstado)).Select(e=>e.Nombre)),
  ["Búsqueda"]=string.IsNullOrWhiteSpace(filtro.Busqueda)?"Todas":filtro.Busqueda,
  ["Orden"]=$"{filtro.Orden} {(filtro.Descendente?"descendente":"ascendente")}"+(filtro.Orden=="total"?" dentro de cada moneda":""),
  ["Reglas"]=PresentacionComprasReporte.Reglas
 };
 public static byte[] Excel(AnalisisComprasResponse datos,AnalisisComprasFiltro filtro){
  var filas=datos.Operaciones.Select(x=>new Dictionary<string,object>{["Orden"]=x.Numero,["Fecha"]=x.Fecha,["Proveedor"]=x.Proveedor,["Estado"]=x.Estado,["Factura"]=x.Factura??"Sin factura vinculada",["Moneda"]=x.Moneda,["Subtotal"]=x.Subtotal,["Descuento"]=x.Descuento,["Impuesto"]=x.Impuesto,["TotalDocumento"]=x.Total,["CompraFacturada"]=x.EsFacturada?x.Total:0m}).ToList();
  using var libro=new XLWorkbook(new MemoryStream(ExcelHelper.GenerarExcelGenerico(filas,"Análisis de compras",datos.Empresa)));
  FormatoReporteExcel.AgregarHoja(libro,datos.Resumen.Select(x=>new Dictionary<string,object>{["Moneda"]=x.Moneda,["Órdenes"]=x.Ordenes,["Facturas"]=x.Facturas,["TotalComprado"]=(object?)x.TotalComprado??"Sin moneda documentada",["ImpuestoComprado"]=(object?)x.ImpuestoComprado??"Sin moneda documentada"}).ToList(),"Resumen",datos.Empresa);
  var filtros=Filtros(datos,filtro).Select(x=>new Dictionary<string,object>{["Filtro"]=x.Key,["Valor"]=x.Value}).ToList();
  filtros.Insert(0,new(){["Filtro"]="Documentos sin moneda histórica",["Valor"]=datos.SinMoneda});
  FormatoReporteExcel.AgregarHoja(libro,filtros,"Filtros",datos.Empresa);FormatoReporteExcel.Filtros(libro.Worksheet("Filtros"),filtros.Count);
  var hoja=libro.Worksheet("Reporte");double[] anchos=[24,15,40,25,28,24,25,25,25,25,25];for(int i=0;i<anchos.Length;i++)hoja.Column(i+1).Width=anchos[i];
  hoja.Columns(3,6).Style.Alignment.WrapText=true;
  for(int i=0;i<datos.Operaciones.Count;i++){FormatoReporteExcel.Importes(hoja.Range(i+5,7,i+5,11),datos.Operaciones[i].Moneda);hoja.Row(i+5).Height=Math.Max(34,18*Math.Ceiling(datos.Operaciones[i].Proveedor.Length/30d)+12);hoja.Cell(i+5,10).Style.Font.Bold=true;}
  var resumen=libro.Worksheet("Resumen");resumen.Column(1).Width=25;resumen.Columns(2,3).Width=18;resumen.Columns(4,5).Width=32;
  for(int i=0;i<datos.Resumen.Count;i++){FormatoReporteExcel.Importes(resumen.Range(i+5,4,i+5,5),datos.Resumen[i].Moneda);resumen.Row(i+5).Height=34;}
  using var salida=new MemoryStream();libro.SaveAs(salida);return salida.ToArray();
 }
 public static IReadOnlyList<IndicadorReportePdf> Indicadores(AnalisisComprasResponse datos){
  var indicadores=new List<IndicadorReportePdf>{new("Órdenes de compra",datos.TotalOrdenes.ToString("N0"),$"{datos.TotalRegistros} documentos · {datos.SinMoneda} sin moneda histórica")};
  indicadores.AddRange(datos.Resumen.Where(PresentacionComprasReporte.MostrarTarjeta).Select(x=>new IndicadorReportePdf("Monto comprado (facturado) · "+x.Moneda,PresentacionReportes.Importe(x.TotalComprado,x.Moneda),CantidadReporte.Mostrar(x.Facturas,"factura","facturas")+" · IVA: "+PresentacionReportes.Importe(x.ImpuestoComprado,x.Moneda))));
  return indicadores;
 }
 public static byte[] Pdf(AnalisisComprasResponse datos,AnalisisComprasFiltro filtro){
  var indicadores=Indicadores(datos);
  ColumnaReportePdf[] columnas=[new("Orden / Fecha",1.25f),new("Proveedor / Factura",1.8f),new("Estado",1.05f,ColorTexto:PresentacionComprasReporte.ColorEstado),new("Moneda",.9f),new("Subtotal",1.15f,true),new("Descuento",1.05f,true),new("Impuesto",1.05f,true),new("Total documento",1.15f,true,true)];
  var filas=datos.Operaciones.Select(x=>new[]{$"{x.Numero}\n{x.Fecha:dd/MM/yyyy}",$"{x.Proveedor}\n{x.Factura??"Sin factura vinculada"}",x.Estado,PresentacionComprasReporte.Moneda(x.Moneda),PresentacionComprasReporte.Importe(x.Subtotal,x.Moneda),PresentacionComprasReporte.Importe(x.Descuento,x.Moneda),PresentacionComprasReporte.Importe(x.Impuesto,x.Moneda),PresentacionComprasReporte.Importe(x.Total,x.Moneda)});
  return DocumentoReportePdf.Generar("Análisis de compras",datos.Empresa,Filtros(datos,filtro),indicadores,columnas,filas,"Detalle de compras y solicitudes",expandirIndicadores:true);
 }
}
