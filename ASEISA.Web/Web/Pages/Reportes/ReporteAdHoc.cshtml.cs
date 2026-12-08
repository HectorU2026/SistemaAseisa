using Abstracciones.Modelos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text.Json;
using Web.Servicios;

namespace Web.Pages.Reportes
{
    public class ReporteAdHocModel : PageModel
    {
        private readonly ReportesApiService _apiService;

        public List<DiccionarioVista> Diccionario { get; set; } = new();
        public List<Dictionary<string, object>> Resultados { get; set; } = new();
        public List<string> ColumnasParaMostrar { get; set; } = new();

        [BindProperty]
        public List<string> ColumnasSeleccionadasJson { get; set; } = new();

        [TempData]
        public string? MensajeError { get; set; }

        public ReporteAdHocModel(ReportesApiService apiService)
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
                MensajeError = "No se pudo cargar el diccionario de datos.";
                return Page();
            }
        }

        public async Task<IActionResult> OnPostEjecutarAsync()
        {
            var token = User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Seguridad/Login");

            try
            {
                Diccionario = await _apiService.ObtenerDiccionarioAdHocAsync(token, HttpContext.RequestAborted);

                if (ColumnasSeleccionadasJson == null || !ColumnasSeleccionadasJson.Any())
                {
                    MensajeError = "Debe seleccionar al menos una columna.";
                    return Page();
                }

                var columnas = ColumnasSeleccionadasJson
                    .Select(json => JsonSerializer.Deserialize<AdHocColumnaRequest>(json))
                    .Where(x => x != null)
                    .ToList();

                var request = new AdHocRequest { Columnas = columnas! };
                Resultados = await _apiService.EjecutarReporteAdHocAsync(request, token, HttpContext.RequestAborted);

                ColumnasParaMostrar = Resultados.FirstOrDefault()?.Keys.ToList() ?? new List<string>();

                return Page();
            }
            catch (Exception ex) when (ex is InvalidOperationException or JsonException)
            {
                MensajeError = "Error al ejecutar el reporte: " + (ex is JsonException?"Revise la configuración seleccionada.":ex.Message);
                return Page();
            }
        }

        public async Task<IActionResult> OnPostExportarExcelAsync([FromForm] string columnasJson)
        {
            var token = User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Seguridad/Login");

            if (string.IsNullOrEmpty(columnasJson))
            {
                TempData["Error"] = "No hay columnas seleccionadas para exportar.";
                return RedirectToPage("./ReporteAdHoc");
            }

            try
            {
                var listaDeStrings = System.Text.Json.JsonSerializer.Deserialize<List<string>>(columnasJson);

                if (listaDeStrings == null || !listaDeStrings.Any())
                {
                    TempData["Error"] = "No se encontraron columnas válidas.";
                    return RedirectToPage("./ReporteAdHoc");
                }

                var columnasObjetos = listaDeStrings
                    .Select(json => System.Text.Json.JsonSerializer.Deserialize<AdHocColumnaRequest>(json))
                    .Where(x => x != null)
                    .ToList();

                var request = new AdHocRequest { Columnas = columnasObjetos! };

                var archivo = await _apiService.ExportarAdHocAsync(request, token, HttpContext.RequestAborted);

                if (archivo == null) return RedirectToPage("./ReporteAdHoc");

                return File(archivo.Value.Contenido,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    archivo.Value.NombreArchivo);
            }
            catch (Exception ex) when (ex is InvalidOperationException or JsonException)
            {
                TempData["Error"] = "Error al exportar: " + (ex is JsonException?"Revise la configuración seleccionada.":ex.Message);
                return RedirectToPage("./ReporteAdHoc");
            }
        }

        public async Task<IActionResult> OnPostExportarPdfAsync([FromForm] string columnasJson)
        {
            var token = User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Seguridad/Login");

            if (string.IsNullOrEmpty(columnasJson))
            {
                TempData["Error"] = "No hay columnas seleccionadas para exportar.";
                return RedirectToPage("./ReporteAdHoc");
            }

            try
            {
                var listaDeStrings = JsonSerializer.Deserialize<List<string>>(columnasJson);

                if (listaDeStrings == null || !listaDeStrings.Any())
                {
                    TempData["Error"] = "No se encontraron columnas válidas.";
                    return RedirectToPage("./ReporteAdHoc");
                }

                var columnasObjetos = listaDeStrings
                    .Select(json => JsonSerializer.Deserialize<AdHocColumnaRequest>(json))
                    .Where(x => x != null)
                    .ToList();

                var request = new AdHocRequest { Columnas = columnasObjetos! };

                var archivo = await _apiService.ExportarAdHocPdfAsync(request, token, HttpContext.RequestAborted);

                if (archivo == null) return RedirectToPage("./ReporteAdHoc");

                return File(archivo.Value.Contenido, "application/pdf", archivo.Value.NombreArchivo);
            }
            catch (Exception ex) when (ex is InvalidOperationException or JsonException)
            {
                TempData["Error"] = "Error al exportar a PDF: " + (ex is JsonException?"Revise la configuración seleccionada.":ex.Message);
                return RedirectToPage("./ReporteAdHoc");
            }
        }
    }
}