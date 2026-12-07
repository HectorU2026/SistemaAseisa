using Abstracciones.Modelos;
using ClosedXML.Excel;
using Flujo.Helpers;
namespace Servicio;

public static class ExportadorAnalisisVentas
{
 public static Dictionary<string,string> Filtros(AnalisisVentasResponse datos,AnalisisVentasFiltro filtro)=>new()
 {
  ["Período"]=$"{filtro.Desde:dd/MM/yyyy} al {filtro.Hasta:dd/MM/yyyy}",
  ["Estados"]=filtro.Estados.Length==0 ? "Todos los estados" : string.Join("; ",datos.Estados.Where(x=>filtro.Estados.Contains(x.Clave)).GroupBy(x=>x.Grupo).Select(g=>g.Key+": "+string.Join(", ",g.Select(x=>x.Nombre).Distinct()))),
  ["Búsqueda"]=string.IsNullOrWhiteSpace(filtro.Busqueda)?"Todas":filtro.Busqueda,
  ["Orden"]=$"{filtro.Orden} {(filtro.Descendente ? "descendente" : "ascendente")}",
  ["Reglas"]=PresentacionReportes.ReglasVentas
 };
 public static byte[] Excel(AnalisisVentasResponse datos,AnalisisVentasFiltro filtro)
 {
  var filas=datos.Operaciones.Select(x=>new Dictionary<string,object>{
   ["Documento"]=x.Numero,["Origen"]=x.OrigenComercial,["Fecha"]=x.Fecha,["Cliente"]=x.Cliente,
   ["Etapa"]=x.Etapa,["Estado"]=x.Estado,["Moneda"]=x.Moneda,["TipoCambio"]=(object?)x.TipoCambio??"Sin documentar",
   ["Subtotal"]=x.Subtotal,["Descuento"]=x.Descuento,["Impuesto"]=x.Impuesto,["TotalDocumento"]=x.Total,
   ["TotalVendido"]=x.EsFacturada ? x.Total : 0m}).ToList();
  using var libro=new XLWorkbook(new MemoryStream(ExcelHelper.GenerarExcelGenerico(filas,"Análisis de ventas",datos.Empresa)));
  var resumen=datos.Resumen.Select(x=>new Dictionary<string,object>{["Moneda"]=x.Moneda,["Órdenes"]=x.Ordenes,
   ["Facturas"]=x.Facturas,["TotalVendido"]=(object?)x.TotalVendido??"Sin moneda documentada",["ImpuestoVendido"]=(object?)x.ImpuestoVendido??"Sin moneda documentada"}).ToList();
  FormatoReporteExcel.AgregarHoja(libro,resumen,"Resumen",datos.Empresa);
  var filtros=Filtros(datos,filtro).Select(x=>new Dictionary<string,object>{["Filtro"]=x.Key,["Valor"]=x.Value}).ToList();
  filtros.Insert(0,new(){["Filtro"]="Órdenes únicas en todos los resultados",["Valor"]=datos.TotalOrdenes});
  FormatoReporteExcel.AgregarHoja(libro,filtros,"Filtros",datos.Empresa);
  var reporte=libro.Worksheet("Reporte");
  double[] anchos=[25,25,14,35,21,23,15,19,24,24,24,24,24];
  for(var i=0;i<anchos.Length;i++)reporte.Column(i+1).Width=anchos[i];
  reporte.Column(4).Style.Alignment.WrapText=true;
  for(var i=0;i<datos.Operaciones.Count;i++){
   var fila=i+5;
   FormatoReporteExcel.Importes(reporte.Range(fila,9,fila,13),datos.Operaciones[i].Moneda);
   reporte.Cell(fila,8).Style.NumberFormat.Format="0.######";
   reporte.Range(fila,12,fila,13).Style.Font.Bold=true;
  }
  reporte.Rows(5,datos.Operaciones.Count+4).AdjustToContents();
  var hojaResumen=libro.Worksheet("Resumen");
  hojaResumen.Column(1).Width=22;hojaResumen.Columns(2,3).Width=16;hojaResumen.Columns(4,5).Width=32;
  for(var i=0;i<datos.Resumen.Count;i++){
   var fila=i+5;hojaResumen.Row(fila).Height=34;
   hojaResumen.Range(fila,1,fila,5).Style.Font.FontSize=12;
   hojaResumen.Cell(fila,1).Style.Font.Bold=true;
   FormatoReporteExcel.Importes(hojaResumen.Range(fila,4,fila,5),datos.Resumen[i].Moneda);
   hojaResumen.Cell(fila,4).Style.Font.Bold=true;hojaResumen.Cell(fila,4).Style.Font.FontColor=XLColor.FromHtml("#202535");
  }
  FormatoReporteExcel.Filtros(libro.Worksheet("Filtros"),filtros.Count);
  using var salida=new MemoryStream();libro.SaveAs(salida);return salida.ToArray();
 }
 public static byte[] Pdf(AnalisisVentasResponse datos,AnalisisVentasFiltro filtro)
 {
  var indicadores=new List<IndicadorReportePdf>{new("Órdenes de venta únicas",datos.TotalOrdenes.ToString("N0"),"En todos los resultados filtrados.")};
  indicadores.AddRange(datos.Resumen.Select(x=>new IndicadorReportePdf("Monto total vendido · "+x.Moneda,
   PresentacionReporteVentas.Importe(x.TotalVendido,x.Moneda),$"{x.Ordenes} órdenes · {x.Facturas} facturas\nIVA: {PresentacionReporteVentas.Importe(x.ImpuestoVendido,x.Moneda)}")));
  ColumnaReportePdf[] columnas=[new("Documento / Fecha",1.3f),new("Cliente / Origen",1.65f),new("Etapa / Estado",1.35f),new("Moneda / T. cambio",.85f),new("Subtotal",1.1f,true),new("Descuento",1.05f,true),new("Impuesto",1.1f,true),new("Total",1.15f,true,true)];
  var filas=datos.Operaciones.Select(x=>new[]{ $"{x.Numero}\n{x.Fecha:dd/MM/yyyy}",$"{x.Cliente}\nOrigen: {x.OrigenComercial}",
   $"{x.Etapa}\n{x.Estado}",$"{x.Moneda}\n{x.TipoCambio?.ToString("0.######")??"Sin documentar"}",
   PresentacionReporteVentas.Importe(x.Subtotal,x.Moneda),PresentacionReporteVentas.Importe(x.Descuento,x.Moneda),
   PresentacionReporteVentas.Importe(x.Impuesto,x.Moneda),PresentacionReporteVentas.Importe(x.Total,x.Moneda)});
  return DocumentoReportePdf.Generar("Análisis de ventas",datos.Empresa,Filtros(datos,filtro),indicadores,columnas,filas);
 }
}

// Formato común de exportaciones, sin tocar valores, filtros ni estilos de los reportes anteriores.
public static class FormatoReporteExcel
{
 public static void AgregarHoja(XLWorkbook libro,List<Dictionary<string,object>> filas,string titulo,string empresa)
 {
  using var hoja=new XLWorkbook(new MemoryStream(ExcelHelper.GenerarExcelGenerico(filas,titulo,empresa)));
  hoja.Worksheet(1).CopyTo(libro,titulo);
 }
 public static void Filtros(IXLWorksheet hoja,int cantidad)
 {
  hoja.Column(1).Width=36;hoja.Column(2).Width=95;
  hoja.Range(5,1,cantidad+4,2).Style.Alignment.WrapText=true;
  hoja.Range(5,1,cantidad+4,2).Style.Alignment.Vertical=XLAlignmentVerticalValues.Top;
  // AdjustToContents no siempre mide el texto ajustado: estimar líneas tras fijar anchos.
  for(var fila=5;fila<cantidad+5;fila++){
   var lineas=1;
   for(var col=1;col<=2;col++){
    var capacidad=Math.Max(1,(int)(hoja.Column(col).Width*.8));
    var total=hoja.Cell(fila,col).GetString().Split('\n').Sum(t=>Math.Max(1,(int)Math.Ceiling(t.Length/(double)capacidad)));
    lineas=Math.Max(lineas,total);
   }
   hoja.Row(fila).Height=Math.Max(30,18*lineas+12);
  }
 }
 public static void Importes(IXLRange rango,string moneda)
 {
  rango.Style.NumberFormat.Format=PresentacionReportes.FormatoExcel(moneda);
  rango.Style.Alignment.Horizontal=XLAlignmentHorizontalValues.Right;
 }
}
