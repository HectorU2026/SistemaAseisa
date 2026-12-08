using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
namespace Servicio;

public sealed record IndicadorReportePdf(string Titulo,string Valor,string Detalle);
public sealed record ColumnaReportePdf(string Titulo,float Ancho,bool Monetaria=false,bool Destacar=false,Func<string,string>? ColorTexto=null);

// Plantilla optativa para los reportes nuevos. No cambia generadores de otros módulos.
public static class DocumentoReportePdf
{
 private const string Oscuro="#202535",Rojo="#F2382F",Borde="#E2E8F0",Gris="#64748B";
 private static readonly Lazy<byte[]> Logo=new(()=>{
  using var entrada=typeof(DocumentoReportePdf).Assembly.GetManifestResourceStream("ASEISA.Reportes.Logo.png")
   ??throw new InvalidOperationException("No se encontró el recurso gráfico del reporte.");
  using var copia=new MemoryStream();entrada.CopyTo(copia);return copia.ToArray();
 });
public static byte[] Generar(
    string titulo,
    string empresa,
    IReadOnlyDictionary<string, string> filtros,
    IEnumerable<IndicadorReportePdf> indicadores,
    ColumnaReportePdf[] columnas,
    IEnumerable<string[]> filas,
    string tituloResultados = "Detalle de operaciones",
    bool expandirIndicadores = false,
    bool modoCompacto = false)
{
  return Document.Create(documento=>documento.Page(pagina=>{
   pagina.Size(PageSizes.A4.Landscape()); pagina.Margin(modoCompacto ? 20 : 24); pagina.DefaultTextStyle(x=>x.FontSize(8).FontColor(Oscuro));
   pagina.Header().Column(col=>{
    col.Item().Row(row=>{
     row.ConstantItem(44).Height(58).Image(Logo.Value).FitArea();
     row.RelativeItem().PaddingLeft(12).Column(c=>{
      c.Item().Text("ASEISA · REPORTES").FontSize(8).FontColor(Gris).SemiBold();
      c.Item().PaddingTop(3).Text(titulo).FontSize(21).Bold();
      c.Item().PaddingTop(3).Text(empresa).FontSize(11).SemiBold();
     });
     row.ConstantItem(138).AlignRight().Column(c=>{
      c.Item().Text("GENERADO").FontSize(7).FontColor(Gris);
      c.Item().Text(DateTime.Now.ToString("dd/MM/yyyy HH:mm")).FontSize(9);
     });
    });
    col.Item().PaddingTop(8).LineHorizontal(3).LineColor(Rojo);
   });
    pagina.Content().PaddingVertical(modoCompacto ? 8 : 12).Column(col => {
        col.Spacing(modoCompacto ? 6 : 10);
          foreach (var grupo in indicadores.Chunk(3))col.Item().ShowEntire().Row(row=>{
     row.Spacing(10);
     foreach(var indicador in grupo)row.RelativeItem().Border(1).BorderColor(Borde).Background("#F8FAFC").Padding(modoCompacto ? 7 : 10).Column(c => {
         c.Item().Text(indicador.Titulo).FontSize(8).FontColor(Gris).SemiBold();
      c.Item().PaddingVertical(4).Text(indicador.Valor).FontSize(15).Bold().FontColor(Oscuro);
      c.Item().Text(indicador.Detalle).FontSize(8).FontColor(Gris);
     });
     if(!expandirIndicadores)for(var i=grupo.Length;i<3;i++)row.RelativeItem();
    });
    col.Item().Border(1).BorderColor(Borde)
    .Padding(modoCompacto ? 6 : 9).Column(c => {
            c.Item().Text("FILTROS APLICADOS").FontSize(8).SemiBold().FontColor(Gris);
     foreach(var filtro in filtros.Where(x=>x.Key!="Reglas"))c.Item().PaddingTop(3).Text(t=>{t.Span(filtro.Key+": ").SemiBold();t.Span(filtro.Value);});
    });
    if(filtros.TryGetValue("Reglas",out var reglas))col.Item().BorderLeft(3).BorderColor(Rojo).Background("#F1F5F9").Padding(9).Column(c=>{
     c.Item().Text("CRITERIOS DEL REPORTE").FontSize(7).FontColor(Gris).SemiBold();c.Item().PaddingTop(3).Text(reglas).FontSize(8);
    });
    col.Item().PaddingTop(2).Text(tituloResultados).FontSize(11).Bold();
    col.Item().Table(tabla=>{
     tabla.ColumnsDefinition(c=>{foreach(var columna in columnas)c.RelativeColumn(columna.Ancho);});
     tabla.Header(h=>{foreach(var columna in columnas){
      var celda=h.Cell().Background(Oscuro).PaddingVertical(modoCompacto ? 5 : 8).PaddingHorizontal(5);
             if (columna.Monetaria)celda=celda.AlignRight();
      celda.Text(columna.Titulo).FontColor(Colors.White).FontSize(7.5f).SemiBold();
     }});
     var indice=0;
     foreach(var fila in filas){
      if(fila.Length!=columnas.Length)throw new InvalidOperationException("El número de columnas del reporte no es válido.");
      for(var i=0;i<fila.Length;i++){
       var celda=tabla.Cell().ShowEntire().Background(indice%2==0?"#FFFFFF":"#F4F7FA").BorderBottom(.5f).BorderColor(Borde).PaddingVertical(8).PaddingHorizontal(5);
       if(columnas[i].Monetaria)celda=celda.AlignRight();
       var texto=celda.Text(fila[i]).FontSize(7.5f);
       if(columnas[i].Destacar)texto.SemiBold().FontColor(Oscuro);
       if(columnas[i].ColorTexto is not null)texto.SemiBold().FontColor(columnas[i].ColorTexto!(fila[i]));
      }
      indice++;
     }
    });
   });
   pagina.Footer().BorderTop(.5f).BorderColor(Borde).PaddingTop(7).Row(row=>{
    row.RelativeItem().Text("ASEISA · Sistema de gestión empresarial").FontSize(7).FontColor(Gris);
    row.RelativeItem().AlignRight().Text(t=>{t.Span("Página ");t.CurrentPageNumber();t.Span(" de ");t.TotalPages();});
   });
  })).GeneratePdf();
 }
}
