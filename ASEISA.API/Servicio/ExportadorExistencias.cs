using Abstracciones.Modelos;
using ClosedXML.Excel;
using Flujo.Helpers;
namespace Servicio;
public static class ExportadorExistencias{
 public static Dictionary<string,string> Filtros(ExistenciasResponse datos,ExistenciasFiltro filtro)=>new(){
  ["Producto"]=filtro.IdProducto.HasValue?datos.Catalogos.Productos.FirstOrDefault(p=>p.IdProducto==filtro.IdProducto)?.Nombre??"Producto seleccionado":"Todos",
  ["Tipo"]=string.IsNullOrEmpty(filtro.Tipo)?"Todos":PresentacionExistencias.Tipo(filtro.Tipo),
  ["Bodega"]=filtro.IdBodega.HasValue?datos.Catalogos.Bodegas.FirstOrDefault(b=>b.IdBodega==filtro.IdBodega)?.Nombre??"Bodega seleccionada":"Todas las bodegas registradas",
  ["Sólo sin existencias"]=filtro.SinExistencias?"Sí":"No",["Búsqueda"]=filtro.Busqueda??"Todas",
  ["Orden"]=$"{filtro.Orden} {(filtro.Descendente?"descendente":"ascendente")}",["Consulta"]="Disponibilidad actual; sin reconstrucción histórica",["Reglas"]=PresentacionExistencias.Reglas
 };
 public static byte[] Excel(ExistenciasResponse datos,ExistenciasFiltro filtro){
  var filas=datos.Filas.Select(x=>new Dictionary<string,object>{["Código"]=x.Codigo,["Producto"]=x.Nombre,["Tipo"]=PresentacionExistencias.Tipo(x.Tipo),["Bodega"]=x.Bodega,["Unidad"]=x.UnidadMedida??"Sin documentar",["Disponible"]=(object?)x.Disponible??"No aplica",["Reservada"]=(object?)x.Reservada??"No aplica",["CostoRegistrado"]=(object?)x.Costo??"Sin costo registrado",["OrigenCosto"]=x.OrigenCosto,["MonedaCosto"]="Sin documentar",["Disponibilidad"]=x.Estado,["RegistroExistencia"]=!x.Inventariable?"No aplica":x.TieneRegistro?"Registrado":"Sin registro",["Actualización"]=(object?)x.Actualizacion??"Sin registro"}).ToList();
  using var libro=new XLWorkbook(new MemoryStream(ExcelHelper.GenerarExcelGenerico(filas,"Reporte de existencias",datos.Empresa)));
  var resumen=new List<Dictionary<string,object>>{new(){["Indicador"]="Productos distintos",["Cantidad"]=datos.Resumen.TotalProductos},new(){["Indicador"]="Con existencias",["Cantidad"]=datos.Resumen.ConExistencias},new(){["Indicador"]="Sin existencias",["Cantidad"]=datos.Resumen.SinExistencias},new(){["Indicador"]="No aplica",["Cantidad"]=datos.Resumen.NoAplica},new(){["Indicador"]="Filas producto/bodega",["Cantidad"]=datos.Resumen.TotalFilas}};
  FormatoReporteExcel.AgregarHoja(libro,resumen,"Resumen",datos.Empresa);libro.Worksheet("Resumen").Column(1).Width=35;libro.Worksheet("Resumen").Column(2).Width=20;
  var filtros=Filtros(datos,filtro).Select(x=>new Dictionary<string,object>{["Filtro"]=x.Key,["Valor"]=x.Value}).ToList();FormatoReporteExcel.AgregarHoja(libro,filtros,"Filtros",datos.Empresa);FormatoReporteExcel.Filtros(libro.Worksheet("Filtros"),filtros.Count);
  var hoja=libro.Worksheet("Reporte");double[] anchos=[24,40,17,26,18,20,20,26,17,20,22,20,23];for(int i=0;i<anchos.Length;i++)hoja.Column(i+1).Width=anchos[i];hoja.Columns(2,5).Style.Alignment.WrapText=true;hoja.Columns(9,13).Style.Alignment.WrapText=true;
  hoja.Columns(6,8).Style.NumberFormat.Format="#,##0.0000;[Red]-#,##0.0000";
  for(int i=0;i<datos.Filas.Count;i++){hoja.Row(i+5).Height=Math.Max(38,18*Math.Ceiling(datos.Filas[i].Nombre.Length/30d)+12);hoja.Cell(i+5,11).Style.Font.FontColor=XLColor.FromHtml(PresentacionExistencias.Color(datos.Filas[i].Estado));}
  using var salida=new MemoryStream();libro.SaveAs(salida);return salida.ToArray();
 }
 public static byte[] Pdf(ExistenciasResponse datos,ExistenciasFiltro filtro){
  IndicadorReportePdf[] indicadores=[new("Productos consultados",datos.Resumen.TotalProductos.ToString("N0"),$"{datos.Resumen.TotalFilas} filas · {datos.Resumen.NoAplica} no inventariables"),new("Con existencias",datos.Resumen.ConExistencias.ToString("N0"),"Productos con disponibilidad positiva en el alcance."),new("Sin existencias",datos.Resumen.SinExistencias.ToString("N0"),"Productos sin disponibilidad positiva en el alcance.")];
  ColumnaReportePdf[] columnas=[new("Código",1.1f),new("Producto / Tipo",1.8f),new("Bodega / Unidad",1.4f),new("Disponible",.9f,true),new("Reservada",.9f,true),new("Costo / Origen",1.35f,true),new("Disponibilidad",1.1f,ColorTexto:PresentacionExistencias.Color)];
  var filas=datos.Filas.Select(x=>new[]{x.Codigo,x.Nombre+"\n"+PresentacionExistencias.Tipo(x.Tipo),x.Bodega+"\n"+(x.UnidadMedida??"Sin unidad documentada"),PresentacionExistencias.Numero(x.Disponible),PresentacionExistencias.Numero(x.Reservada),PresentacionExistencias.Costo(x.Costo)+"\n"+x.OrigenCosto,x.Estado});
  return DocumentoReportePdf.Generar("Reporte de existencias",datos.Empresa,Filtros(datos,filtro),indicadores,columnas,filas,"Disponibilidad actual por producto y bodega",expandirIndicadores:true);
 }
}
