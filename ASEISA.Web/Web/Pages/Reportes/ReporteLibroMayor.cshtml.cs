using Abstracciones.Modelos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Web.Helpers;
using Web.Servicios;

namespace Web.Pages.Reportes
{
    [Microsoft.AspNetCore.Authorization.Authorize(Roles="Administrador,Contador,Auxiliar")]
    public class ReporteLibroMayorModel : PageModel
    {
        private readonly ReportesApiService _apiService;
        private readonly CuentaContableApiService _cuentaApiService;

        public List<CuentaContableResponse> Cuentas { get; set; } = new();
        public LibroMayorResponse Reporte { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public int IdCuentaContable { get; set; }

        [BindProperty(SupportsGet = true)]
        public DateTime FechaInicio { get; set; } = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

        [BindProperty(SupportsGet = true)]
        public DateTime FechaFin { get; set; } = DateTime.Today;

        [BindProperty(SupportsGet = true)]
        public string? OrdenarPor { get; set; }

        [BindProperty(SupportsGet = true)]
        public bool Ascendente { get; set; } = true;

        [TempData]
        public string? MensajeError { get; set; }

        public ReporteLibroMayorModel(ReportesApiService apiService, CuentaContableApiService cuentaApiService)
        {
            _apiService = apiService;
            _cuentaApiService = cuentaApiService;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var token = User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Seguridad/Login");

            try
            {
                var cuentasFila = await _cuentaApiService.ObtenerAsync(token, HttpContext.RequestAborted);

                Cuentas = cuentasFila.Select(c => new CuentaContableResponse
                {
                    IdCuentaContable = c.IdCuentaContable,
                    NombreCompleto = $"{c.Codigo} - {c.Nombre}"
                }).ToList();

                if (IdCuentaContable > 0)
                {
                    Reporte = await _apiService.ObtenerLibroMayorAsync(
                        IdCuentaContable, FechaInicio, FechaFin, token, HttpContext.RequestAborted);

                    if (!string.IsNullOrEmpty(OrdenarPor))
                    {
                        Reporte.Movimientos = OrdenarReportes.Ordenar(Reporte.Movimientos, OrdenarPor, Ascendente);
                    }
                }

                return Page();
            }
            catch (Exception ex) when (ReportesApiService.EsErrorDeCarga(ex, HttpContext.RequestAborted))
            {
                MensajeError = "No se pudo cargar la información: " + ex.Message;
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
                    { "ordenar_por", OrdenarPor ?? "" },
                    { "ascendente", Ascendente.ToString().ToLowerInvariant() },
            { "id_cuenta_contable", IdCuentaContable.ToString() },
            { "fecha_inicio", FechaInicio.ToString("yyyy-MM-dd") },
            { "fecha_fin", FechaFin.ToString("yyyy-MM-dd") }
        };

                var archivo = await _apiService.ExportarExcelAsync(
                    "libromayor", filtros, token, HttpContext.RequestAborted);

                if (archivo == null) return RedirectToPage("./LibroMayor");

                return File(archivo.Value.Contenido,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    archivo.Value.NombreArchivo);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error al exportar: " + ex.Message;
                return RedirectToPage("./LibroMayor", new { IdCuentaContable, FechaInicio, FechaFin });
            }
        }

        public async Task<IActionResult> OnPostExportarPdfAsync()
        {
            var token = User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Seguridad/Login");

            try
            {
                var archivo = await _apiService.ExportarLibroMayorPdfAsync(
                    IdCuentaContable, FechaInicio, FechaFin, token, HttpContext.RequestAborted);

                return File(archivo.Contenido, "application/pdf", archivo.NombreArchivo);
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToPage("./LibroMayor", new { IdCuentaContable, FechaInicio, FechaFin, OrdenarPor, Ascendente });
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error al exportar a PDF: " + ex.Message;
                return RedirectToPage("./LibroMayor", new { IdCuentaContable, FechaInicio, FechaFin, OrdenarPor, Ascendente });
            }
        }
    }
}
