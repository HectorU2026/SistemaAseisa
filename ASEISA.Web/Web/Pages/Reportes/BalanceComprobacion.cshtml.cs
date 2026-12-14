using Abstracciones.Modelos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Web.Servicios;

namespace Web.Pages.Reportes
{
    public class BalanceComprobacionModel : PageModel
    {
        private readonly ReportesApiService _apiService;

        public BalanceComprobacionResponse Reporte { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public DateTime FechaInicio { get; set; } = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

        [BindProperty(SupportsGet = true)]
        public DateTime FechaFin { get; set; } = DateTime.Today;

        [BindProperty(SupportsGet = true)]
        public string? CodigoCuentaInicio { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? CodigoCuentaFin { get; set; }

        [BindProperty(SupportsGet = true)]
        public bool IncluirSinMovimiento { get; set; } = false;

        [TempData]
        public string? MensajeError { get; set; }

        public BalanceComprobacionModel(ReportesApiService apiService)
        {
            _apiService = apiService;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var token = User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Seguridad/Login");

            try
            {
                Reporte = await _apiService.ObtenerBalanceComprobacionAsync(
                    FechaInicio,
                    FechaFin,
                    CodigoCuentaInicio,
                    CodigoCuentaFin,
                    IncluirSinMovimiento,
                    token,
                    HttpContext.RequestAborted);

                return Page();
            }
            catch (Exception ex) when (ReportesApiService.EsErrorDeCarga(ex, HttpContext.RequestAborted))
            {
                MensajeError = "No se pudo cargar el Balance de Comprobación. Intente nuevamente.";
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
                    { "fecha_inicio", FechaInicio.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) },
                    { "fecha_fin", FechaFin.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) },
                    { "incluir_sin_mov", IncluirSinMovimiento.ToString().ToLower() }
                };

                if (!string.IsNullOrWhiteSpace(CodigoCuentaInicio))
                    filtros.Add("codigo_cuenta_inicio", CodigoCuentaInicio.Trim());

                if (!string.IsNullOrWhiteSpace(CodigoCuentaFin))
                    filtros.Add("codigo_cuenta_fin", CodigoCuentaFin.Trim());

                var archivo = await _apiService.ExportarExcelAsync(
                    "balancecomprobacion", filtros, token, HttpContext.RequestAborted);

                if (archivo == null)
                    return RedirectToPage("./BalanceComprobacion", new { FechaInicio = FechaInicio.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), FechaFin = FechaFin.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), CodigoCuentaInicio, CodigoCuentaFin, IncluirSinMovimiento });

                return File(archivo.Value.Contenido,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    archivo.Value.NombreArchivo);
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToPage("./BalanceComprobacion", new { FechaInicio = FechaInicio.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), FechaFin = FechaFin.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), CodigoCuentaInicio, CodigoCuentaFin, IncluirSinMovimiento });
            }
            catch (Exception)
            {
                TempData["Error"] = "Ocurrió un error al generar el archivo Excel.";
                return RedirectToPage("./BalanceComprobacion", new { FechaInicio = FechaInicio.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), FechaFin = FechaFin.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), CodigoCuentaInicio, CodigoCuentaFin, IncluirSinMovimiento });
            }
        }


        public async Task<IActionResult> OnPostExportarPdfAsync()
        {
            var token = User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Seguridad/Login");

            try
            {
                var archivo = await _apiService.ExportarBalanceComprobacionPdfAsync(
                    FechaInicio,
                    FechaFin,
                    CodigoCuentaInicio,
                    CodigoCuentaFin,
                    IncluirSinMovimiento,
                    token,
                    HttpContext.RequestAborted);

                return File(archivo.Contenido, "application/pdf", archivo.NombreArchivo);
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToPage("./BalanceComprobacion", new { FechaInicio = FechaInicio.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), FechaFin = FechaFin.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), CodigoCuentaInicio, CodigoCuentaFin, IncluirSinMovimiento });
            }
            catch (Exception)
            {
                TempData["Error"] = "Ocurrió un error al generar el archivo PDF.";
                return RedirectToPage("./BalanceComprobacion", new { FechaInicio = FechaInicio.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), FechaFin = FechaFin.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), CodigoCuentaInicio, CodigoCuentaFin, IncluirSinMovimiento });
            }
        }
    }
}
