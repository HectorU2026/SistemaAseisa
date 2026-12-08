using Abstracciones.Modelos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text.Json;
using Web.Servicios;

namespace Web.Pages.Reportes
{
    [Authorize(Roles = "Administrador,Contador")]
    public class TablasDinamicasModel : PageModel
    {
        private readonly ReportesApiService _apiService;

        public List<DiccionarioVista> Diccionario { get; set; } = new();
        public TablaDinamicaResponse? Resultado { get; set; }

        [BindProperty]
        public string ConfiguracionJson { get; set; } = string.Empty;

        [TempData]
        public string? MensajeError { get; set; }

        public TablasDinamicasModel(ReportesApiService apiService)
        {
            _apiService = apiService;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var token = User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Seguridad/Login");

            try
            {
                Diccionario = await _apiService.ObtenerDiccionarioAdHocAsync(token, HttpContext.RequestAborted);
                return Page();
            }
            catch (Exception ex) when (ex is InvalidOperationException or JsonException)
            {
                MensajeError = "No se pudo cargar el diccionario de fuentes de datos.";
                return Page();
            }
        }

        public async Task<IActionResult> OnPostGenerarAsync()
        {
            var token = User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Seguridad/Login");

            Diccionario = await _apiService.ObtenerDiccionarioAdHocAsync(token, HttpContext.RequestAborted);

            if (string.IsNullOrWhiteSpace(ConfiguracionJson))
            {
                MensajeError = "Complete la configuración requerida antes de generar la tabla dinámica.";
                return Page();
            }

            try
            {
                var request = JsonSerializer.Deserialize<TablaDinamicaRequest>(ConfiguracionJson,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                    ?? new TablaDinamicaRequest();

                Resultado = await _apiService.GenerarTablaDinamicaAsync(request, token, HttpContext.RequestAborted);
                return Page();
            }
            catch (Exception ex) when (ex is InvalidOperationException or JsonException)
            {
                MensajeError = (ex is JsonException?"Revise la configuración seleccionada.":ex.Message);
                return Page();
            }
        }

        public async Task<IActionResult> OnPostExportarExcelAsync([FromForm] string configExportJson)
        {
            var token = User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Seguridad/Login");

            try
            {
                var request = JsonSerializer.Deserialize<TablaDinamicaRequest>(configExportJson,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                    ?? new TablaDinamicaRequest();

                var archivo = await _apiService.ExportarTablaDinamicaExcelAsync(request, token, HttpContext.RequestAborted);
                return File(archivo.Contenido,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    archivo.NombreArchivo);
            }
            catch (Exception ex) when (ex is InvalidOperationException or JsonException)
            {
                TempData["Error"] = (ex is JsonException?"Revise la configuración seleccionada.":ex.Message);
                return RedirectToPage("./TablasDinamicas");
            }
        }

        public async Task<IActionResult> OnPostExportarPdfAsync([FromForm] string configExportJson)
        {
            var token = User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Seguridad/Login");

            try
            {
                var request = JsonSerializer.Deserialize<TablaDinamicaRequest>(configExportJson,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                    ?? new TablaDinamicaRequest();

                var archivo = await _apiService.ExportarTablaDinamicaPdfAsync(request, token, HttpContext.RequestAborted);
                return File(archivo.Contenido, "application/pdf", archivo.NombreArchivo);
            }
            catch (Exception ex) when (ex is InvalidOperationException or JsonException)
            {
                TempData["Error"] = (ex is JsonException?"Revise la configuración seleccionada.":ex.Message);
                return RedirectToPage("./TablasDinamicas");
            }
        }
    }
}