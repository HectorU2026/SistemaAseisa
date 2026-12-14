using Abstracciones.Modelos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Web.Servicios;

namespace Web.Pages.Reportes
{
    [Microsoft.AspNetCore.Authorization.Authorize(Roles="Administrador,Contador,Auxiliar")]
    public class BalanceGeneralModel : PageModel
    {
        private readonly ReportesApiService _apiService;

        public BalanceGeneralResponse Reporte { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public DateTime FechaCorte1 { get; set; } = DateTime.Today;

        [BindProperty(SupportsGet = true)]
        public DateTime? FechaCorte2 { get; set; }

        [BindProperty(SupportsGet = true)]
        public bool IncluirSinMovimiento { get; set; } = false;

        [TempData]
        public string? MensajeError { get; set; }

        public BalanceGeneralModel(ReportesApiService apiService)
        {
            _apiService = apiService;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var token = User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Seguridad/Login");

            try
            {
                Reporte = await _apiService.ObtenerBalanceGeneralAsync(
                    FechaCorte1, FechaCorte2, IncluirSinMovimiento, token, HttpContext.RequestAborted);

                return Page();
            }
            catch (Exception ex) when (ReportesApiService.EsErrorDeCarga(ex, HttpContext.RequestAborted))
            {
                MensajeError = "No se pudo cargar el Balance General. Intente nuevamente.";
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
            { "fecha_corte_1", FechaCorte1.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) },
            { "incluir_sin_mov", IncluirSinMovimiento.ToString().ToLower() }
        };

                if (FechaCorte2.HasValue)
                    filtros.Add("fecha_corte_2", FechaCorte2.Value.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));

                var archivo = await _apiService.ExportarExcelAsync(
                    "balancegeneral", filtros, token, HttpContext.RequestAborted);

                if (archivo == null)
                    return RedirectToPage("./BalanceGeneral", new { FechaCorte1 = FechaCorte1.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), FechaCorte2 = FechaCorte2?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), IncluirSinMovimiento });

                return File(archivo.Value.Contenido,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    archivo.Value.NombreArchivo);
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToPage("./BalanceGeneral", new { FechaCorte1 = FechaCorte1.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), FechaCorte2 = FechaCorte2?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), IncluirSinMovimiento });
            }
            catch (Exception)
            {
                TempData["Error"] = "Ocurrió un error al generar el archivo Excel.";
                return RedirectToPage("./BalanceGeneral", new { FechaCorte1 = FechaCorte1.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), FechaCorte2 = FechaCorte2?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), IncluirSinMovimiento });
            }
        }


        public async Task<IActionResult> OnPostExportarPdfAsync()
        {
            var token = User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Seguridad/Login");

            try
            {
                var archivo = await _apiService.ExportarBalanceGeneralPdfAsync(
                    FechaCorte1, FechaCorte2, IncluirSinMovimiento, token, HttpContext.RequestAborted);

                return File(archivo.Contenido, "application/pdf", archivo.NombreArchivo);
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToPage("./BalanceGeneral", new { FechaCorte1 = FechaCorte1.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), FechaCorte2 = FechaCorte2?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), IncluirSinMovimiento });
            }
            catch (Exception)
            {
                TempData["Error"] = "Ocurrió un error al generar el archivo PDF.";
                return RedirectToPage("./BalanceGeneral", new { FechaCorte1 = FechaCorte1.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), FechaCorte2 = FechaCorte2?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), IncluirSinMovimiento });
            }
        }
    }
}
