using Abstracciones.Modelos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Web.Helpers;
using Web.Servicios;

namespace Web.Pages.Reportes
{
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

        [TempData]
        public string? MensajeError { get; set; }

        public ReporteCuentasPorPagarModel(ReportesApiService apiService)
        {
            _apiService = apiService;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var token = User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Seguridad/Login");

            try
            {
                // Llamada directa, sin trucos raros
                Reporte = await _apiService.ObtenerCuentasPorPagarAsync(
                    SoloVencidas, token, HttpContext.RequestAborted);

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
                Reporte.Resumen.FechaCorte = DateTime.Today; // Para que no salga 01/01/0001
                return Page();
            }
        }

        public async Task<IActionResult> OnPostExportarExcelAsync()
        {
            var token = User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Seguridad/Login");

            try
            {
                // 1. Armamos el diccionario con los filtros de ESTE reporte específico
                var filtros = new Dictionary<string, string>
                {
                    { "solo_vencidas", SoloVencidas.ToString().ToLower() }
                };

                // 2. Llamamos al servicio genérico
                var archivo = await _apiService.ExportarExcelAsync(
                    "cuentasporpagar", filtros, token, HttpContext.RequestAborted);

                if (archivo == null) return RedirectToPage("./ReporteCuentasPorPagar");

                return File(archivo.Value.Contenido,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    archivo.Value.NombreArchivo);
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToPage("./ReporteCuentasPorPagar", new { soloVencidas = SoloVencidas });
            }
            catch (Exception)
            {
                TempData["Error"] = "Ocurrió un error al generar el archivo Excel.";
                return RedirectToPage("./ReporteCuentasPorPagar", new { soloVencidas = SoloVencidas });
            }
        }
    }
}