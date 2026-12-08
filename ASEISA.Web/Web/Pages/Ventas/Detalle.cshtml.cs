using Abstracciones.Interfaces.Reglas;
using Abstracciones.Modelos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text.Json;

namespace Web.Pages.Ventas
{

    [Authorize(Roles = "Administrador,Vendedor,Contador")]
    public class DetalleModel : PageModel
    {
        private readonly IConfiguracion _configuracion;

        public CotizacionResponseDetallada Cotizacion { get; set; } = new();
        public string? MensajeError { get; set; }

        [BindProperty]
        public int Id { get; set; }

        public DetalleModel(IConfiguracion configuracion)
        {
            _configuracion = configuracion;
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var tokenClaim = User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(tokenClaim)) return RedirectToPage("/Seguridad/Login");

            if (Id <= 0) return RedirectToPage("/Ventas/Ventas");

            try
            {
                string endpointDetalle = $"{_configuracion.ObtenerMetodo("ApiEndPoints", "ObtenerCotizacionPorId")}/{Id}";

                var cliente = ObtenerClienteConToken();
                var respuesta = await cliente.GetAsync(endpointDetalle);

                if (respuesta.IsSuccessStatusCode)
                {
                    var contenido = await respuesta.Content.ReadAsStringAsync();
                    var opciones = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    Cotizacion = JsonSerializer.Deserialize<CotizacionResponseDetallada>(contenido, opciones) ?? new();

                    if (Cotizacion == null || Cotizacion.IdCotizacion == 0)
                    {
                        MensajeError = "No se encontró la cotización.";
                    }
                }
                else
                {
                    MensajeError = "Error al cargar el detalle de la cotización.";
                }
            }
            catch (Exception ex)
            {
                MensajeError = "Error al cargar el detalle: " + ex.Message;
            }

            return Page();
        }

        private HttpClient ObtenerClienteConToken()
        {
            var tokenClaim = HttpContext.User.Claims.FirstOrDefault(c => c.Type == "Token");
            var cliente = new HttpClient();

            if (tokenClaim != null)
            {
                cliente.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", tokenClaim.Value);
            }

            return cliente;
        }
    }
}