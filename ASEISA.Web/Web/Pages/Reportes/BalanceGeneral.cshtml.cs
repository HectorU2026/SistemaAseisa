using Abstracciones.Modelos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Web.Servicios;

namespace Web.Pages.Reportes
{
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
    }
}