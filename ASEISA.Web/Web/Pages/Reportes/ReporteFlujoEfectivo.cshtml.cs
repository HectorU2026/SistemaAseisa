using Abstracciones.Modelos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Web.Helpers;
using Web.Servicios;

namespace Web.Pages.Reportes
{
    [Microsoft.AspNetCore.Authorization.Authorize(Roles="Administrador,Contador,Auxiliar")]
    public class ReporteFlujoEfectivoModel : PageModel
    {
        private readonly ReportesApiService _apiService;

        public FlujoEfectivoResponse Reporte { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public DateTime? FechaInicio { get; set; }

        [BindProperty(SupportsGet = true)]
        public DateTime? FechaFin { get; set; }

        [BindProperty(SupportsGet = true)]
        public bool ExcluirPendientes { get; set; } = false;

        [BindProperty(SupportsGet = true)]
        public string? OrdenarPor { get; set; }

        [BindProperty(SupportsGet = true)]
        public bool Ascendente { get; set; } = true;

        public string? MensajeError { get; set; }

        [TempData]
        public string? MensajeExportacion { get; set; }

        public ReporteFlujoEfectivoModel(ReportesApiService apiService)
        {
            _apiService = apiService;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var token = User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Seguridad/Login");

            FechaInicio ??= new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            FechaFin ??= DateTime.Today;

            if (FechaInicio.Value.Date > FechaFin.Value.Date)
            {
                MensajeError = "La fecha de inicio no puede ser posterior a la fecha de fin.";
                return Page();
            }

            try
            {
                Reporte = await _apiService.ObtenerFlujoEfectivoAsync(
                    FechaInicio.Value, FechaFin.Value, !ExcluirPendientes, token, HttpContext.RequestAborted);

                if (!string.IsNullOrEmpty(OrdenarPor) && Reporte.Categorias.Any())
                {
                    Reporte.Categorias = OrdenarReportes.Ordenar(Reporte.Categorias, OrdenarPor, Ascendente);
                }
            }
            catch (InvalidOperationException ex)
            {
                MensajeError = ex.Message;
            }
            catch (Exception ex) when (ReportesApiService.EsErrorDeCarga(ex, HttpContext.RequestAborted))
            {
                MensajeError = "No se pudo cargar el reporte.";
            }

            return Page();
        }

        public async Task<IActionResult> OnPostExportarExcelAsync()
        {
            var token = User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Seguridad/Login");

            var inicio = (FechaInicio ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1)).Date;
            var fin = (FechaFin ?? DateTime.Today).Date;
            var rutaVolver = new { fechaInicio = inicio.ToString("yyyy-MM-dd"), fechaFin = fin.ToString("yyyy-MM-dd"), excluirPendientes = ExcluirPendientes };

            try
            {
                var filtros = new Dictionary<string, string>
                {
                    { "ordenar_por", OrdenarPor ?? "" },
                    { "ascendente", Ascendente.ToString().ToLowerInvariant() },
                    { "fecha_inicio", inicio.ToString("yyyy-MM-dd") },
                    { "fecha_fin", fin.ToString("yyyy-MM-dd") },
                    { "incluir_pendientes", (!ExcluirPendientes).ToString().ToLower() }
                };

                var archivo = await _apiService.ExportarExcelAsync(
                    "flujoefectivo", filtros, token, HttpContext.RequestAborted);

                if (archivo == null) return RedirectToPage("./ReporteFlujoEfectivo", rutaVolver);

                return File(archivo.Value.Contenido,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    archivo.Value.NombreArchivo);
            }
            catch (InvalidOperationException ex)
            {
                MensajeExportacion = ex.Message;
                return RedirectToPage("./ReporteFlujoEfectivo", rutaVolver);
            }
            catch (Exception)
            {
                MensajeExportacion = "Ocurrió un error al generar el archivo Excel.";
                return RedirectToPage("./ReporteFlujoEfectivo", rutaVolver);
            }
        }

        public async Task<IActionResult> OnPostExportarPdfAsync()
        {
            var token = User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Seguridad/Login");

            var inicio = (FechaInicio ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1)).Date;
            var fin = (FechaFin ?? DateTime.Today).Date;
            var rutaVolver = new { fechaInicio = inicio.ToString("yyyy-MM-dd"), fechaFin = fin.ToString("yyyy-MM-dd"), excluirPendientes = ExcluirPendientes };

            if (inicio > fin)
            {
                MensajeExportacion = "La fecha de inicio no puede ser posterior a la fecha de fin.";
                return RedirectToPage("./ReporteFlujoEfectivo", rutaVolver);
            }

            try
            {
                var archivo = await _apiService.ExportarFlujoEfectivoPdfAsync(
                    inicio, fin, !ExcluirPendientes, token, HttpContext.RequestAborted);

                return File(archivo.Contenido, "application/pdf", archivo.NombreArchivo);
            }
            catch (InvalidOperationException ex)
            {
                MensajeExportacion = ex.Message;
                return RedirectToPage("./ReporteFlujoEfectivo", rutaVolver);
            }
            catch (Exception)
            {
                MensajeExportacion = "Ocurrió un error al generar el archivo PDF.";
                return RedirectToPage("./ReporteFlujoEfectivo", rutaVolver);
            }
        }
    }
}