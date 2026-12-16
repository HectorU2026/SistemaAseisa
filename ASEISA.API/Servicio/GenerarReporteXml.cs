using ClosedXML.Excel;
using System.Text.RegularExpressions;

namespace Flujo.Helpers
{
    public static class ExcelHelper
    {
        // Paleta
        private static readonly XLColor Oscuro = XLColor.FromHtml("#202535");
        private static readonly XLColor Rojo = XLColor.FromHtml("#F2382F");      // Rojo ASEISA
        private static readonly XLColor GrisTexto = XLColor.FromHtml("#cbd5e1");
        private static readonly XLColor GrisBorde = XLColor.FromHtml("#cbd5e1");
        private static readonly XLColor Cebra = XLColor.FromHtml("#f1f5f9");

        public static byte[] GenerarExcelGenerico(
            List<Dictionary<string, object>> filas,
            string nombreReporte,
            string nombreEmpresa)
        {
            filas ??= new List<Dictionary<string, object>>();

            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Reporte");
            worksheet.ShowGridLines = false;
            worksheet.TabColor = Rojo;

            // FILTRAMOS LAS COLUMNAS: Ignoramos las que empiezan con "Id" o terminan en "Id"
            var columnas = filas.FirstOrDefault()?.Keys
                .Where(c => !c.StartsWith("Id", StringComparison.OrdinalIgnoreCase) &&
                            !c.EndsWith("Id", StringComparison.OrdinalIgnoreCase))
                .ToList() ?? new List<string>();

                        if (columnas.Count == 0)
                        {
                            columnas.Add("Información");

                            filas = new List<Dictionary<string, object>>
                {
                    new Dictionary<string, object>
                    {
                        ["Información"] = "No existen registros para los filtros seleccionados."
                    }
                };
            }

            int totalColumnas = columnas.Count;

            int anchoBanner = Math.Max(totalColumnas, 4);

            // 1. BANNER SUPERIOR (titulo + subtitulo) y linea de acento
            var banner = worksheet.Range(1, 1, 2, anchoBanner);
            banner.Style.Fill.BackgroundColor = Oscuro;

            worksheet.Range(1, 1, 1, anchoBanner).Merge();
            var celdaTitulo = worksheet.Cell(1, 1);
            celdaTitulo.Value = nombreReporte;
            celdaTitulo.Style.Font.Bold = true;
            celdaTitulo.Style.Font.FontSize = 18;
            celdaTitulo.Style.Font.FontColor = XLColor.White;
            celdaTitulo.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            celdaTitulo.Style.Alignment.Indent = 1;
            worksheet.Row(1).Height = 34;

            worksheet.Range(2, 1, 2, anchoBanner).Merge();
            var celdaSubtitulo = worksheet.Cell(2, 1);
            celdaSubtitulo.Value = $"Empresa: {nombreEmpresa} | Generado: {DateTime.Now:dd/MM/yyyy HH:mm}";
            celdaSubtitulo.Style.Font.Italic = true;
            celdaSubtitulo.Style.Font.FontSize = 11;
            celdaSubtitulo.Style.Font.FontColor = GrisTexto;
            celdaSubtitulo.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            celdaSubtitulo.Style.Alignment.Indent = 1;
            worksheet.Row(2).Height = 20;

            worksheet.Range(3, 1, 3, anchoBanner).Style.Fill.BackgroundColor = Rojo;
            worksheet.Row(3).Height = 4;

            // 2. ENCABEZADOS DE LA TABLA (solo las columnas filtradas)
            int col = 1;
            foreach (var nombreColumna in columnas)
            {
                var celda = worksheet.Cell(4, col);
                celda.Value = SepararPalabras(nombreColumna);    // "MontoTotal" -> "Monto Total"
                celda.Style.Font.Bold = true;
                celda.Style.Font.FontSize = 11;
                celda.Style.Fill.BackgroundColor = Rojo;
                celda.Style.Font.FontColor = XLColor.White;
                celda.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                celda.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                celda.Style.Alignment.WrapText = true;
                col++;
            }
            worksheet.Row(4).Height = 26;

            // 3. DATOS Y FORMATOS (solo las columnas filtradas)
            int fila = 5;
            foreach (var item in filas)
            {
                col = 1;
                foreach (var nombreColumna in columnas)
                {
                    item.TryGetValue(nombreColumna, out var valor);
                    var celda = worksheet.Cell(fila, col);
                    celda.Style.Font.FontSize = 10;
                    celda.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

                    if (valor is DateTime fecha)
                    {
                        celda.Value = fecha;
                        celda.Style.DateFormat.Format = "dd/MM/yyyy";
                        celda.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    }
                    else if (valor is decimal monto)
                    {
                        celda.Value = monto;
                        celda.Style.NumberFormat.Format = "#,##0.00;[Red]-#,##0.00";   // negativos en rojo
                        celda.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                    }
                    else if (valor is double || valor is int || valor is long)
                    {
                        celda.Value = Convert.ToDouble(valor);
                        celda.Style.NumberFormat.Format = "#,##0;[Red]-#,##0";
                        celda.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                    }
                    else
                    {
                        var texto = valor?.ToString() ?? "";
                        celda.Value = texto;
                        celda.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

                        // EXTRA: Pintar de rojo si el estado es "Vencida"
                        if (texto.Contains("Vencida", StringComparison.OrdinalIgnoreCase))
                        {
                            celda.Style.Font.FontColor = XLColor.FromHtml("#a64d42");
                            celda.Style.Font.Bold = true;
                        }
                    }
                    col++;
                }
                fila++;
            }

            // 4. ESTILOS GLOBALES DE LA TABLA
            var rangoTabla = worksheet.Range(4, 1, fila - 1, totalColumnas);
            rangoTabla.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            rangoTabla.Style.Border.OutsideBorderColor = GrisBorde;
            rangoTabla.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            rangoTabla.Style.Border.InsideBorderColor = GrisBorde;

            // Filas cebra
            for (int i = 5; i < fila; i++)
            {
                worksheet.Range(i, 1, i, totalColumnas).Style.Fill.BackgroundColor =
                    (i % 2 == 0) ? Cebra : XLColor.White;
            }

            // Filtros desplegables en los encabezados
            rangoTabla.SetAutoFilter();

            // 5. AJUSTES FINALES
            worksheet.Columns(1, totalColumnas).AdjustToContents(4);   // desde la fila 4: el banner no ensancha la columna A
            foreach (var c in worksheet.Columns(1, totalColumnas))
            {
                c.Width = Math.Min(Math.Max(c.Width + 3, 14), 55);    // minimo 14, maximo 55, con aire
            }

            worksheet.SheetView.FreezeRows(4);
            worksheet.SheetView.ZoomScale = 100;

            // Impresion: horizontal, 1 pagina de ancho, encabezado repetido
            worksheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
            worksheet.PageSetup.PagesWide = 1;
            worksheet.PageSetup.PagesTall = 0;
            worksheet.PageSetup.SetRowsToRepeatAtTop(4, 4);

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        // Reutiliza los formatos existentes, incluyendo números decimales como celdas numéricas.
        public static byte[] GenerarExcelContable(List<Dictionary<string,object>> filas,
            List<Dictionary<string,object>> resumen,Dictionary<string,string> filtros,string titulo,string subtitulo="ASEISA · importes en moneda base")
        {
            using var libro=new XLWorkbook(new MemoryStream(GenerarExcelGenerico(filas,titulo,subtitulo)));
            if(resumen.Count>0){
                using var totales=new XLWorkbook(new MemoryStream(GenerarExcelGenerico(resumen,"Resumen — "+titulo,"ASEISA")));
                totales.Worksheet(1).CopyTo(libro,"Resumen");
            }
            var valores=filtros.Select(x=>new Dictionary<string,object>{{"Filtro",x.Key},{"Valor",x.Value}}).ToList();
            if(valores.Count>0){
                using var opciones=new XLWorkbook(new MemoryStream(GenerarExcelGenerico(valores,"Filtros aplicados","ASEISA")));
                var hojaFiltros=opciones.Worksheet(1).CopyTo(libro,"Filtros");
                hojaFiltros.Column(2).Width=80;
                foreach(var fila in hojaFiltros.RowsUsed().Where(r=>r.RowNumber()>=5)){
                    fila.Cell(2).Style.Alignment.WrapText=true;
                    fila.Height=Math.Max(18,14*fila.Cell(2).GetString().Split('\n').Sum(t=>Math.Max(1,Math.Ceiling(t.Length/75d))));
                }
            }
            using var salida=new MemoryStream();libro.SaveAs(salida);return salida.ToArray();
        }

        // "MontoTotal" -> "Monto Total", "numero_factura" -> "Numero factura"
        private static string SepararPalabras(string nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre)) return nombre;
            var texto = nombre.Replace('_', ' ');
            texto = Regex.Replace(texto, "(?<=[a-z0-9])(?=[A-Z])", " ");
            return char.ToUpper(texto[0]) + texto.Substring(1);
        }
    }
}