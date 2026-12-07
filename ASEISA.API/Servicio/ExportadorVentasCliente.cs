using Abstracciones.Modelos;
using ClosedXML.Excel;
using Flujo.Helpers;
namespace Servicio;
public static class ExportadorVentasCliente
{
 public static Dictionary<string,string> Filtros(VentasClienteResponse datos,VentasClienteFiltro filtro)=>new()
 {
  ["Período"]=$"{filtro.Desde:dd/MM/yyyy} al {filtro.Hasta:dd/MM/yyyy}",
  ["Cliente"]=filtro.IdCliente.HasValue?datos.Clientes.FirstOrDefault(x=>x.IdCliente==filtro.IdCliente)?.Nombre??"Cliente seleccionado":"Todos",
  ["Incluir inactivos"]=filtro.IncluirInactivos?"Sí":"No",["Búsqueda"]=filtro.Busqueda??"Todas",
  ["Orden"]=$"{filtro.Orden} {(filtro.Descendente?"descendente":"ascendente")} dentro de cada moneda",
  ["Reglas"]=PresentacionReportes.ReglasVentas+" El cliente procede de la venta vinculada a la factura. Nombre y vigencia son datos actuales del catálogo; no representan una instantánea histórica. Cada compra corresponde a una factura vigente."
 };
 public static byte[] Excel(VentasClienteResponse datos,VentasClienteFiltro filtro)
 {
  var filas=datos.Grupos.Select(x=>new Dictionary<string,object>{["Cliente"]=x.Cliente,["Estado"]=x.Estado,["Moneda"]=x.Moneda,["Operaciones"]=x.Operaciones,
   ["Subtotal"]=(object?)x.Subtotal??"Sin moneda documentada",["Descuento"]=(object?)x.Descuento??"Sin moneda documentada",["Impuesto"]=(object?)x.Impuesto??"Sin moneda documentada",["TotalVendido"]=(object?)x.TotalVendido??"Sin moneda documentada"}).ToList();
  using var libro=new XLWorkbook(new MemoryStream(ExcelHelper.GenerarExcelGenerico(filas,"Ventas por cliente",datos.Empresa)));
  var resumen=datos.Resumen.Select(x=>new Dictionary<string,object>{["Moneda"]=x.Moneda,["Clientes"]=x.Clientes,["Operaciones"]=x.Operaciones,["TotalVendido"]=(object?)x.TotalVendido??"Sin moneda documentada",["Impuesto"]=(object?)x.Impuesto??"Sin moneda documentada"}).ToList();
  FormatoReporteExcel.AgregarHoja(libro,resumen,"Resumen",datos.Empresa);
  var filtros=Filtros(datos,filtro).Select(x=>new Dictionary<string,object>{["Filtro"]=x.Key,["Valor"]=x.Value}).ToList();
  FormatoReporteExcel.AgregarHoja(libro,filtros,"Filtros",datos.Empresa);
  var reporte=libro.Worksheet("Reporte");reporte.Column(1).Width=38;reporte.Column(2).Width=30;reporte.Columns(3,4).Width=16;reporte.Columns(5,8).Width=25;
  for(var i=0;i<datos.Grupos.Count;i++)FormatoReporteExcel.Importes(reporte.Range(i+5,5,i+5,8),datos.Grupos[i].Moneda);
  var hoja=libro.Worksheet("Resumen");hoja.Columns(1,3).Width=18;hoja.Columns(4,5).Width=29;
  for(var i=0;i<datos.Resumen.Count;i++){FormatoReporteExcel.Importes(hoja.Range(i+5,4,i+5,5),datos.Resumen[i].Moneda);hoja.Row(i+5).Height=32;hoja.Cell(i+5,4).Style.Font.Bold=true;}
  FormatoReporteExcel.Filtros(libro.Worksheet("Filtros"),filtros.Count);
  using var salida=new MemoryStream();libro.SaveAs(salida);return salida.ToArray();
 }
 public static byte[] Pdf(VentasClienteResponse datos,VentasClienteFiltro filtro)
 {
  var indicadores=new List<IndicadorReportePdf>{new("Clientes con compras",datos.TotalClientes.ToString("N0"),CantidadReporte.Mostrar(datos.TotalOperaciones,"compra","compras"))};
  indicadores.AddRange(datos.Resumen.Select(x=>new IndicadorReportePdf("Monto total vendido · "+x.Moneda,PresentacionReportes.Importe(x.TotalVendido,x.Moneda),CantidadReporte.Mostrar(x.Operaciones,"compra","compras")+" · "+CantidadReporte.Mostrar(x.Clientes,"cliente","clientes"))));
  ColumnaReportePdf[] columnas=[new("Cliente / Estado",2.4f),new("Moneda",.7f),new("Operaciones",.8f,true),new("Subtotal",1.2f,true),new("Descuento",1.1f,true),new("Impuesto",1.1f,true),new("Total vendido",1.3f,true,true)];
  var filas=datos.Grupos.Select(x=>new[]{x.Cliente+"\n"+x.Estado,x.Moneda,x.Operaciones.ToString(),PresentacionReportes.Importe(x.Subtotal,x.Moneda),PresentacionReportes.Importe(x.Descuento,x.Moneda),PresentacionReportes.Importe(x.Impuesto,x.Moneda),PresentacionReportes.Importe(x.TotalVendido,x.Moneda)});
  return DocumentoReportePdf.Generar("Ventas por cliente",datos.Empresa,Filtros(datos,filtro),indicadores,columnas,filas,"Resultados por cliente y moneda");
 }
}
