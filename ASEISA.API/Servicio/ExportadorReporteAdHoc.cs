using Abstracciones.Modelos;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;
namespace Servicio;
public static class ExportadorReporteAdHoc
{
 public static List<ColumnaAdHoc> Metadatos(List<Dictionary<string,object>> datos,AdHocRequest r,List<DiccionarioVista>? diccionario)=>diccionario is not null?PresentacionAdHoc.Columnas(r,diccionario):(datos.FirstOrDefault()?.Keys??Enumerable.Empty<string>()).Select(k=>new ColumnaAdHoc(k,"",k,PresentacionAdHoc.Titulo(k,""),"",PresentacionAdHoc.Formato(k,""))).ToList();
 public static byte[] Excel(List<Dictionary<string,object>> datos,AdHocRequest request,string empresa,List<DiccionarioVista> diccionario){
  var columnas=Metadatos(datos,request,diccionario);using var libro=new XLWorkbook();var hoja=libro.AddWorksheet("Reporte");
  hoja.Cell(1,1).Value="Reporte Ad-Hoc · "+empresa;hoja.Row(1).Style.Font.Bold=true;
  for(int i=0;i<columnas.Count;i++)hoja.Cell(3,i+1).Value=columnas[i].Titulo;
  for(int f=0;f<datos.Count;f++)for(int i=0;i<columnas.Count;i++){
   var c=columnas[i];var v=PresentacionAdHoc.Valor(datos[f].GetValueOrDefault(c.Clave));var celda=hoja.Cell(f+4,i+1);
   if(v is null){celda.Value="—";continue;}
   if(c.Formato is "fecha" or "fechaHora" && DateTime.TryParse(Convert.ToString(v,CultureInfo.InvariantCulture),CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out var fecha)){celda.Value=fecha;celda.Style.DateFormat.Format=c.Formato=="fecha"?"dd/MM/yyyy":"dd/MM/yyyy hh:mm";}
   else if(c.Formato is "numero" or "cantidad" or "porcentaje" or "importe" && decimal.TryParse(Convert.ToString(v,CultureInfo.InvariantCulture),NumberStyles.Float,CultureInfo.InvariantCulture,out var numero)){
    celda.Value=numero;var moneda=PresentacionAdHoc.Moneda(datos[f],c,columnas);
    celda.Style.NumberFormat.Format=c.Formato=="importe"?"#,##0.00"+(moneda!=""?" \""+moneda.Replace("\"","")+"\"":""):c.Formato=="porcentaje"?"0.################ \"%\"":"#,##0.################";
   }else {celda.Value=Convert.ToString(v,CultureInfo.InvariantCulture)??"";}
  }
  if(datos.Count==0)hoja.Cell(4,1).Value="No existen registros para la selección.";
  hoja.Row(3).Style.Font.Bold=true;hoja.Row(3).Style.Alignment.WrapText=true;hoja.Row(3).Height=36;hoja.SheetView.FreezeRows(3);
  hoja.Columns().AdjustToContents();foreach(var c in hoja.ColumnsUsed())c.Width=Math.Clamp(c.Width,16,40);
  var filtros=libro.AddWorksheet("Filtros");var notas=new[]{("Empresa",empresa),("Fuentes",string.Join(", ",request.Columnas.Select(c=>PresentacionAdHoc.Fuente(c.Vista)).Distinct())),("Límite",request.Limite.ToString()),("Registros",datos.Count.ToString()),("Alcance",request.Truncado?"Resultado truncado: existen más registros.":"Todos los registros de esta consulta."),("Criterio","Instantánea de la consulta ejecutada. Sin conversión horaria. Moneda sólo cuando está seleccionada y documentada. Los importes de encabezado repetidos no son sumables por línea.")};
  for(int i=0;i<notas.Length;i++){filtros.Cell(i+1,1).Value=notas[i].Item1;filtros.Cell(i+1,2).Value=notas[i].Item2;filtros.Row(i+1).Height=i==5?100:35;}
  filtros.Column(1).Width=20;filtros.Column(2).Width=85;filtros.Column(2).Style.Alignment.WrapText=true;
  using var ms=new MemoryStream();libro.SaveAs(ms);return ms.ToArray();
 }
 public static byte[] Pdf(List<Dictionary<string,object>> datos,AdHocRequest request,string empresa="Empresa no documentada",List<DiccionarioVista>? diccionario=null){
  var columnas=Metadatos(datos,request,diccionario);var grupos=columnas.Chunk(5).ToList();if(grupos.Count==0)grupos.Add(Array.Empty<ColumnaAdHoc>());
  using var logo=typeof(DocumentoReportePdf).Assembly.GetManifestResourceStream("ASEISA.Reportes.Logo.png")!;using var ms=new MemoryStream();logo.CopyTo(ms);var imagen=ms.ToArray();
  return Document.Create(doc=>{foreach(var grupo in grupos){doc.Page(p=>{
   p.Size(PageSizes.A4.Landscape());p.Margin(24);p.DefaultTextStyle(x=>x.FontSize(9));
   p.Header().Row(r=>{r.ConstantItem(40).Height(48).Image(imagen).FitArea();r.RelativeItem().PaddingLeft(12).Column(c=>{c.Item().Text("ASEISA · Reporte Ad-Hoc").FontSize(18).Bold();c.Item().Text(empresa);c.Item().Text($"Bloque {grupos.IndexOf(grupo)+1} de {grupos.Count} · {datos.Count} {(datos.Count==1?"registro":"registros")} · límite {request.Limite}").FontSize(9);});});
   p.Content().PaddingTop(12).Column(col=>{
    col.Item().Text("Fuentes: "+string.Join(", ",request.Columnas.Select(c=>PresentacionAdHoc.Fuente(c.Vista)).Distinct())).FontSize(9);
    col.Item().PaddingVertical(7).Text("La fila identifica el mismo registro en todos los bloques. Instantánea de la consulta ejecutada. Sin moneda documentada: sin símbolo. Sin conversión horaria. Importes de encabezado repetidos no sumables por línea.").FontSize(8);
    if(request.Truncado)col.Item().Text("Resultado truncado: existen más registros.").Bold();
    if(datos.Count==0)col.Item().PaddingTop(12).Text("No existen registros para la selección.");
    col.Item().Table(t=>{
     t.ColumnsDefinition(d=>{d.ConstantColumn(32);foreach(var c in grupo)d.RelativeColumn(c.Formato=="texto"?2:c.Formato=="fechaHora"?1.6f:1.4f);});
     t.Header(h=>{h.Cell().Background("#F2382F").Padding(5).Text("Fila").FontColor("#FFFFFF");foreach(var c in grupo)h.Cell().Background("#F2382F").Padding(5).Text(c.Titulo).FontColor("#FFFFFF");});
     for(int i=0;i<datos.Count;i++){t.Cell().Padding(5).Text((i+1).ToString());foreach(var c in grupo)t.Cell().BorderBottom(.5f).BorderColor("#E2E8F0").Padding(5).Text(PresentacionAdHoc.Mostrar(datos[i].GetValueOrDefault(c.Clave),c,PresentacionAdHoc.Moneda(datos[i],c,columnas)));}
    });
   });
   p.Footer().AlignRight().Text(t=>{t.Span("Página ");t.CurrentPageNumber();t.Span(" de ");t.TotalPages();});
  });}}).GeneratePdf();
 }
}
