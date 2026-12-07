using Abstracciones.Modelos;
using ClosedXML.Excel;
using Flujo.Helpers;
namespace Servicio;
public static class ExportadorVentasVendedor
{
 public static Dictionary<string,string> Filtros(VentasVendedorResponse datos,VentasVendedorFiltro filtro)=>new()
 {
  ["Período"]=$"{filtro.Desde:dd/MM/yyyy} al {filtro.Hasta:dd/MM/yyyy}",
  ["Responsable"]=filtro.SinVendedor?"Sin vendedor identificado":filtro.IdVendedor.HasValue?datos.Vendedores.FirstOrDefault(x=>x.IdUsuario==filtro.IdVendedor)?.Nombre??"Responsable seleccionado":"Todos",
  ["Incluir inactivos"]=filtro.IncluirInactivos?"Sí":"No",["Búsqueda"]=filtro.Busqueda??"Todas",
  ["Orden"]=$"{filtro.Orden} {(filtro.Descendente?"descendente":"ascendente")} dentro de cada moneda",
  ["Reglas"]=PresentacionReportes.ReglasVentas+" La atribución procede del responsable histórico de la venta, no de quien factura. Cada operación es una factura vigente."
 };
 public static byte[] Excel(VentasVendedorResponse datos,VentasVendedorFiltro filtro)
 {
  var filas=datos.Grupos.Select(x=>new Dictionary<string,object>{["Vendedor"]=x.Vendedor,["Estado"]=x.Estado,["Moneda"]=x.Moneda,["Operaciones"]=x.Operaciones,
   ["Subtotal"]=(object?)x.Subtotal??"Sin moneda documentada",["Descuento"]=(object?)x.Descuento??"Sin moneda documentada",["Impuesto"]=(object?)x.Impuesto??"Sin moneda documentada",["TotalVendido"]=(object?)x.TotalVendido??"Sin moneda documentada"}).ToList();
  using var libro=new XLWorkbook(new MemoryStream(ExcelHelper.GenerarExcelGenerico(filas,"Ventas por vendedor",datos.Empresa)));
  var resumen=datos.Resumen.Select(x=>new Dictionary<string,object>{["Moneda"]=x.Moneda,["Vendedores"]=x.Vendedores,["Operaciones"]=x.Operaciones,["TotalVendido"]=(object?)x.TotalVendido??"Sin moneda documentada",["Impuesto"]=(object?)x.Impuesto??"Sin moneda documentada"}).ToList();
  Agregar(libro,resumen,"Resumen",datos.Empresa);
  var filtros=Filtros(datos,filtro).Select(x=>new Dictionary<string,object>{["Filtro"]=x.Key,["Valor"]=x.Value}).ToList();
  filtros.Insert(0,new(){["Filtro"]="Operaciones sin vendedor identificado",["Valor"]=datos.SinVendedor});Agregar(libro,filtros,"Filtros",datos.Empresa);
  var reporte=libro.Worksheet("Reporte");reporte.Column(1).Width=38;reporte.Column(2).Width=30;reporte.Columns(3,4).Width=16;reporte.Columns(5,8).Width=25;
  for(var i=0;i<datos.Grupos.Count;i++)FormatoReporteExcel.Importes(reporte.Range(i+5,5,i+5,8),datos.Grupos[i].Moneda);
  var hoja=libro.Worksheet("Resumen");hoja.Columns(1,3).Width=18;hoja.Columns(4,5).Width=29;
  for(var i=0;i<datos.Resumen.Count;i++){FormatoReporteExcel.Importes(hoja.Range(i+5,4,i+5,5),datos.Resumen[i].Moneda);hoja.Row(i+5).Height=32;hoja.Cell(i+5,4).Style.Font.Bold=true;}
  libro.Worksheet("Filtros").Column(1).Width=35;libro.Worksheet("Filtros").Column(2).Width=110;libro.Worksheet("Filtros").Column(2).Style.Alignment.WrapText=true;libro.Worksheet("Filtros").Rows(5,filtros.Count+4).AdjustToContents();
  using var salida=new MemoryStream();libro.SaveAs(salida);return salida.ToArray();
 }
 private static void Agregar(XLWorkbook libro,List<Dictionary<string,object>> filas,string titulo,string empresa)
 {
  using var hoja=new XLWorkbook(new MemoryStream(ExcelHelper.GenerarExcelGenerico(filas,titulo,empresa)));hoja.Worksheet(1).CopyTo(libro,titulo);
 }
 public static byte[] Pdf(VentasVendedorResponse datos,VentasVendedorFiltro filtro)
 {
  var indicadores=new List<IndicadorReportePdf>{new("Responsables identificados",datos.TotalVendedores.ToString("N0"),$"{datos.TotalOperaciones} operaciones · {datos.SinVendedor} sin vendedor identificado")};
  indicadores.AddRange(datos.Resumen.Select(x=>new IndicadorReportePdf("Monto total vendido · "+x.Moneda,PresentacionReportes.Importe(x.TotalVendido,x.Moneda),$"{x.Operaciones} operaciones · {x.Vendedores} responsables")));
  ColumnaReportePdf[] columnas=[new("Responsable / Estado",2.4f),new("Moneda",.7f),new("Operaciones",.8f,true),new("Subtotal",1.2f,true),new("Descuento",1.1f,true),new("Impuesto",1.1f,true),new("Total vendido",1.3f,true,true)];
  var filas=datos.Grupos.Select(x=>new[]{x.Vendedor+"\n"+x.Estado,x.Moneda,x.Operaciones.ToString(),PresentacionReportes.Importe(x.Subtotal,x.Moneda),PresentacionReportes.Importe(x.Descuento,x.Moneda),PresentacionReportes.Importe(x.Impuesto,x.Moneda),PresentacionReportes.Importe(x.TotalVendido,x.Moneda)});
  return DocumentoReportePdf.Generar("Ventas por vendedor",datos.Empresa,Filtros(datos,filtro),indicadores,columnas,filas);
 }
}
