using Abstracciones.Modelos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Web.Servicios;

namespace Web.Pages.Reportes
{
    public class EstadoResultadosModel : PageModel
    {
        private readonly ReportesApiService _apiService;

        public EstadoResultadosResponse Reporte { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public DateTime FechaInicio1 { get; set; } = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

        [BindProperty(SupportsGet = true)]
        public DateTime FechaFin1 { get; set; } = DateTime.Today;

        [BindProperty(SupportsGet = true)]
        public DateTime? FechaInicio2 { get; set; }

        [BindProperty(SupportsGet = true)]
        public DateTime? FechaFin2 { get; set; }

        [BindProperty(SupportsGet = true)]
        public bool IncluirSinMovimiento { get; set; } = false;

        [TempData]
        public string? MensajeError { get; set; }

        public EstadoResultadosModel(ReportesApiService apiService)
        {
            _apiService = apiService;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var token = User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Seguridad/Login");

            try
            {
                Reporte = await _apiService.ObtenerEstadoResultadosAsync(
                    FechaInicio1, FechaFin1, FechaInicio2, FechaFin2, IncluirSinMovimiento, token, HttpContext.RequestAborted);

                return Page();
            }
            catch (Exception ex) when (ReportesApiService.EsErrorDeCarga(ex, HttpContext.RequestAborted))
            {
                MensajeError = "No se pudo cargar el Estado de Resultados. Intente nuevamente.";
                return Page();
            }
        }

        public async Task<IActionResult> OnPostExportarExcelAsync()
        {
            var token = User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Seguridad/Login");

            try
            {
                var filtros = new Dictionary<string, string>
                {
                    { "fecha_inicio_1", FechaInicio1.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) },
                    { "fecha_fin_1", FechaFin1.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) },
                    { "incluir_sin_mov", IncluirSinMovimiento.ToString().ToLower() }
                };

                if (FechaInicio2.HasValue && FechaFin2.HasValue)
                {
                    filtros.Add("fecha_inicio_2", FechaInicio2.Value.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
                    filtros.Add("fecha_fin_2", FechaFin2.Value.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
                }

                var archivo = await _apiService.ExportarExcelAsync(
                    "estadoresultados", filtros, token, HttpContext.RequestAborted);

                if (archivo == null)
                    return RedirectToPage("./EstadoResultados", new { FechaInicio1 = FechaInicio1.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), FechaFin1 = FechaFin1.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), FechaInicio2 = FechaInicio2?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), FechaFin2 = FechaFin2?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), IncluirSinMovimiento });

                return File(archivo.Value.Contenido,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    archivo.Value.NombreArchivo);
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToPage("./EstadoResultados", new { FechaInicio1 = FechaInicio1.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), FechaFin1 = FechaFin1.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), FechaInicio2 = FechaInicio2?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), FechaFin2 = FechaFin2?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), IncluirSinMovimiento });
            }
            catch (Exception)
            {
                TempData["Error"] = "Ocurrió un error al generar el archivo Excel.";
                return RedirectToPage("./EstadoResultados", new { FechaInicio1 = FechaInicio1.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), FechaFin1 = FechaFin1.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), FechaInicio2 = FechaInicio2?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), FechaFin2 = FechaFin2?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), IncluirSinMovimiento });
            }
        }

        public async Task<IActionResult> OnPostExportarPdfAsync()
        {
            var token = User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Seguridad/Login");

            try
            {
                var archivo = await _apiService.ExportarEstadoResultadosPdfAsync(
                    FechaInicio1, FechaFin1, FechaInicio2, FechaFin2, IncluirSinMovimiento, token, HttpContext.RequestAborted);

                return File(archivo.Contenido, "application/pdf", archivo.NombreArchivo);
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToPage("./EstadoResultados", new { FechaInicio1 = FechaInicio1.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), FechaFin1 = FechaFin1.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), FechaInicio2 = FechaInicio2?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), FechaFin2 = FechaFin2?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), IncluirSinMovimiento });
            }
            catch (Exception)
            {
                TempData["Error"] = "Ocurrió un error al generar el archivo PDF.";
                return RedirectToPage("./EstadoResultados", new { FechaInicio1 = FechaInicio1.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), FechaFin1 = FechaFin1.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), FechaInicio2 = FechaInicio2?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), FechaFin2 = FechaFin2?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), IncluirSinMovimiento });
            }
        }
    }
}
