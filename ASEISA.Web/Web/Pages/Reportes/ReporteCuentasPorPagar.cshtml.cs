using Abstracciones.Modelos;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Web.Helpers;
using Web.Servicios;

namespace Web.Pages.Reportes
{
    [Microsoft.AspNetCore.Authorization.Authorize(Roles="Administrador,Contador,Auxiliar")]
    public class ReporteCuentasPorPagarModel : PageModel
    {
        private readonly ReportesApiService _apiService;

        public ReporteCuentaPorPagarResponse Reporte { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public string? OrdenarPor { get; set; }

        [BindProperty(SupportsGet = true)]
        public bool Ascendente { get; set; } = true;

        [BindProperty(SupportsGet = true)]
        public bool SoloVencidas { get; set; } = false;

        [BindProperty(SupportsGet = true)]
        public DateTime FechaCorte { get; set; } = DateTime.Today;

        [TempData]
        public string? MensajeError { get; set; }

        public ReporteCuentasPorPagarModel(ReportesApiService apiService)
        {
            _apiService = apiService;
        }

        private bool ValidarFiltros()
        {
            if (ModelState.TryGetValue(nameof(FechaCorte), out var entrada) && entrada.Errors.Count > 0)
            {
                entrada.Errors.Clear();
                ModelState.AddModelError(nameof(FechaCorte), "Indique una fecha completa y válida, igual o posterior al 01/01/1753.");
            }
            if (ModelState.IsValid)
            {
                try { FechasReporte.Validar(FechaCorte); }
                catch (ValidationException ex) { ModelState.AddModelError(nameof(FechaCorte), ex.Message); }
            }
            if (ModelState.IsValid) return true;
            MensajeError = "Revise los filtros indicados antes de continuar.";
            return false;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var token = User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Seguridad/Login");

            if (!ValidarFiltros()) return Page();

            try
            {
                Reporte = await _apiService.ObtenerCuentasPorPagarAsync(
                    SoloVencidas, token, HttpContext.RequestAborted, fechaCorte: FechaCorte);

                // Ordenamiento
                if (!string.IsNullOrEmpty(OrdenarPor))
                    Reporte.Proveedores = OrdenarReportes.Ordenar(Reporte.Proveedores, OrdenarPor, Ascendente);
                else
                    Reporte.Proveedores = OrdenarReportes.Ordenar(Reporte.Proveedores, "NombreProveedor", true);

                return Page();
            }
            catch (Exception ex) when (ReportesApiService.EsErrorDeCarga(ex, HttpContext.RequestAborted))
            {
                MensajeError = "No se pudo cargar el reporte.";
                Reporte.Resumen.FechaCorte = FechaCorte;
                return Page();
            }
        }

        public async Task<IActionResult> OnPostExportarExcelAsync()
        {
            var token = User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Seguridad/Login");

            if (!ValidarFiltros()) return Page();

            try
            {
                var filtros = new Dictionary<string, string>
                {
                    { "ordenar_por", OrdenarPor ?? "" },
                    { "ascendente", Ascendente.ToString().ToLowerInvariant() },
                    { "solo_vencidas", SoloVencidas.ToString().ToLower() },
                    { "fecha_corte", FechaCorte.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) }
                };

                var archivo = await _apiService.ExportarExcelAsync(
                    "cuentasporpagar", filtros, token, HttpContext.RequestAborted);

                if (archivo == null) return RedirectToPage("./ReporteCuentasPorPagar", new { SoloVencidas, FechaCorte = FechaCorte.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), OrdenarPor, Ascendente });

                return File(archivo.Value.Contenido,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    archivo.Value.NombreArchivo);
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToPage("./ReporteCuentasPorPagar", new { SoloVencidas, FechaCorte = FechaCorte.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), OrdenarPor, Ascendente });
            }
            catch (Exception)
            {
                TempData["Error"] = "Ocurrió un error al generar el archivo Excel.";
                return RedirectToPage("./ReporteCuentasPorPagar", new { SoloVencidas, FechaCorte = FechaCorte.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), OrdenarPor, Ascendente });
            }
        }

        public async Task<IActionResult> OnPostExportarPdfAsync()
        {
            var token = User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Seguridad/Login");

            if (!ValidarFiltros()) return Page();

            try
            {
                var archivo = await _apiService.ExportarCuentasPorPagarPdfAsync(
                    SoloVencidas, token, HttpContext.RequestAborted, fechaCorte: FechaCorte);

                return File(archivo.Contenido, "application/pdf", archivo.NombreArchivo);
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToPage("./ReporteCuentasPorPagar", new { SoloVencidas, FechaCorte = FechaCorte.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), OrdenarPor, Ascendente });
            }
            catch (Exception)
            {
                TempData["Error"] = "Ocurrió un error al generar el archivo PDF.";
                return RedirectToPage("./ReporteCuentasPorPagar", new { SoloVencidas, FechaCorte = FechaCorte.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), OrdenarPor, Ascendente });
            }
        }
    }
}
