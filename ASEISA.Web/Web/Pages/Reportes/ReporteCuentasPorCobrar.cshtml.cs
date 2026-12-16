using Abstracciones.Modelos;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Web.Helpers;
using Web.Servicios;

namespace Web.Pages.Reportes
{
    public class ReporteCuentasPorCobrarModel : PageModel
    {
        private readonly ReportesApiService _apiService;

        public ReporteCuentaPorCobrarResponse Reporte { get; set; } = new();
        public List<(int IdCliente, string NombreCliente)> ListaClientes { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public int? IdCliente { get; set; }

        [BindProperty(SupportsGet = true)]
        public bool SoloVencidas { get; set; } = false;

        [BindProperty(SupportsGet = true)]
        public DateTime FechaCorte { get; set; } = DateTime.Today;

        [BindProperty(SupportsGet = true)]
        public string? OrdenarPor { get; set; }

        [BindProperty(SupportsGet = true)]
        public bool Ascendente { get; set; } = true;

        [TempData]
        public string? MensajeError { get; set; }

        public ReporteCuentasPorCobrarModel(ReportesApiService apiService)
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
            if (!ModelState.IsValid)
            {
                MensajeError = "Revise los filtros indicados antes de continuar.";
                // Conservar la selección sin consultar un catálogo con una fecha inválida.
                if (IdCliente is > 0)
                    ListaClientes.Add((IdCliente.Value, "Cliente seleccionado"));
                return false;
            }
            return true;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var token = User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Seguridad/Login");

            if (!ValidarFiltros()) return Page();

            try
            {
                // Cargar listado completo de clientes con saldo para poblar el selector
                var reporteCompleto = await _apiService.ObtenerCuentasPorCobrarAsync(
                    null, false, FechaCorte, token, HttpContext.RequestAborted);

                ListaClientes = reporteCompleto.Clientes
                    .Select(c => (c.IdCliente, c.NombreCliente))
                    .Distinct()
                    .OrderBy(c => c.NombreCliente)
                    .ToList();

                if (IdCliente is > 0 && !ListaClientes.Any(c => c.IdCliente == IdCliente.Value))
                    ListaClientes.Add((IdCliente.Value, "Cliente seleccionado (sin facturas pendientes)"));

                // Cargar el reporte aplicando los filtros seleccionados
                if (IdCliente.HasValue || SoloVencidas)
                {
                    Reporte = await _apiService.ObtenerCuentasPorCobrarAsync(
                        IdCliente, SoloVencidas, FechaCorte, token, HttpContext.RequestAborted);
                }
                else
                {
                    Reporte = reporteCompleto;
                }

                if (!string.IsNullOrEmpty(OrdenarPor))
                    Reporte.Clientes = OrdenarReportes.Ordenar(Reporte.Clientes, OrdenarPor, Ascendente);
                else
                    Reporte.Clientes = OrdenarReportes.Ordenar(Reporte.Clientes, "NombreCliente", true);

                return Page();
            }
            catch (Exception ex) when (ReportesApiService.EsErrorDeCarga(ex, HttpContext.RequestAborted))
            {
                MensajeError = "No se pudo cargar el reporte de Cuentas por Cobrar. Intente nuevamente.";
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
                    { "solo_vencidas", SoloVencidas.ToString().ToLower() },
                    { "fecha_corte", FechaCorte.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) }
                };

                if (IdCliente.HasValue && IdCliente.Value > 0)
                    filtros.Add("id_cliente", IdCliente.Value.ToString());

                var archivo = await _apiService.ExportarExcelAsync(
                    "cuentasporcobrar", filtros, token, HttpContext.RequestAborted);

                if (archivo == null)
                    return RedirectToPage("./ReporteCuentasPorCobrar", new { IdCliente, SoloVencidas, OrdenarPor, Ascendente, FechaCorte = FechaCorte.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) });

                return File(archivo.Value.Contenido,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    archivo.Value.NombreArchivo);
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToPage("./ReporteCuentasPorCobrar", new { IdCliente, SoloVencidas, OrdenarPor, Ascendente, FechaCorte = FechaCorte.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) });
            }
            catch (Exception)
            {
                TempData["Error"] = "Ocurrió un error al generar el archivo Excel.";
                return RedirectToPage("./ReporteCuentasPorCobrar", new { IdCliente, SoloVencidas, OrdenarPor, Ascendente, FechaCorte = FechaCorte.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) });
            }
        }

        public async Task<IActionResult> OnPostExportarPdfAsync()
        {
            var token = User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(token)) return RedirectToPage("/Seguridad/Login");

            if (!ValidarFiltros()) return Page();

            try
            {
                var archivo = await _apiService.ExportarCuentasPorCobrarPdfAsync(
                    IdCliente, SoloVencidas, FechaCorte, token, HttpContext.RequestAborted);

                return File(archivo.Contenido, "application/pdf", archivo.NombreArchivo);
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToPage("./ReporteCuentasPorCobrar", new { IdCliente, SoloVencidas, OrdenarPor, Ascendente, FechaCorte = FechaCorte.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) });
            }
            catch (Exception)
            {
                TempData["Error"] = "Ocurrió un error al generar el archivo PDF.";
                return RedirectToPage("./ReporteCuentasPorCobrar", new { IdCliente, SoloVencidas, OrdenarPor, Ascendente, FechaCorte = FechaCorte.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) });
            }
        }
    }
}
