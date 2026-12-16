using Abstracciones.Interfaces.Reglas;
using Abstracciones.Modelos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using System.Text.Json;
using static Abstracciones.Modelos.Facturacion;

namespace Web.Pages.Ventas
{
    public class RespuestaPaginadaCotizacion
    {
        public int Pagina { get; set; }
        public int TamanoPagina { get; set; }
        public int Total { get; set; }
        public List<CotizacionResponse> items { get; set; } = new();
    }

    [Authorize(Roles = "Administrador,Vendedor,Contador")]
    public class VentasModel : PageModel
    {
        private readonly IConfiguracion _configuracion;
        public List<CotizacionResponse> Cotizaciones { get; set; } = new();
        public List<TerminoPagoResponse> TerminosPago { get; set; } = new();

        public VentasModel(IConfiguracion configuracion)
        {
            _configuracion = configuracion;
        }

        public async Task OnGetAsync(string? busqueda, int? idEstado)
        {
            if (User.FindFirst("Empresa") is null)
            {
                RedirectToPage("/Seguridad/Login");
                return;
            }

            var cliente = ObtenerClienteConToken();
            var opciones = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

            string endpointBase = _configuracion.ObtenerMetodo("ApiEndPoints", "ObtenerCotizacionesFlujo");
            var queryParams = new List<string> { "pagina=1", "tamanoPagina=100" };
            if (!string.IsNullOrWhiteSpace(busqueda))
                queryParams.Add($"busqueda={Uri.EscapeDataString(busqueda)}");
            if (idEstado.HasValue)
                queryParams.Add($"idEstado={idEstado}");

            string url = $"{endpointBase}?{string.Join("&", queryParams)}";
            string endpointTerminos = _configuracion.ObtenerMetodo("ApiEndPoints", "ObtenerTerminosPago").TrimEnd('/')+"/catalogo-facturacion";

            var tareaCotizaciones = cliente.GetAsync(url);
            var tareaTerminos = cliente.GetAsync(endpointTerminos);
            await Task.WhenAll(tareaCotizaciones, tareaTerminos);

            if (tareaCotizaciones.Result.IsSuccessStatusCode)
            {
                var contenido = await tareaCotizaciones.Result.Content.ReadAsStringAsync();
                var resultado = JsonSerializer.Deserialize<RespuestaPaginadaCotizacion>(contenido, opciones);
                Cotizaciones = resultado?.items ?? new();
            }

            if (tareaTerminos.Result.IsSuccessStatusCode)
            {
                var contenidoTerminos = await tareaTerminos.Result.Content.ReadAsStringAsync();
                TerminosPago = JsonSerializer.Deserialize<List<TerminoPagoResponse>>(contenidoTerminos, opciones) ?? new();
            }
        }

        public async Task<IActionResult> OnPostAvanzarAsync(int idCotizacion)
        {
            string endpointBase = _configuracion.ObtenerMetodo("ApiEndPoints", "AvanzarCotizacionEnviadaFlujo");
            string url = $"{endpointBase}?idCotizacion={idCotizacion}";

            var cliente = ObtenerClienteConToken();
            var respuesta = await cliente.PutAsync(url, null);

            if (respuesta.IsSuccessStatusCode)
                TempData["Exito"] = "Cotización avanzada a 'Cotización Enviada'.";
            else
            {
                var error = await respuesta.Content.ReadAsStringAsync();
                TempData["Error"] = string.IsNullOrWhiteSpace(error)
                    ? "Error al avanzar la cotización. Verifique que su información esté completa."
                    : error.Trim('"');
            }

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostCancelarAsync(int idCotizacion)
        {
            string endpointBase = _configuracion.ObtenerMetodo("ApiEndPoints", "CancelarCotizacionFlujo");
            string url = $"{endpointBase}?idCotizacion={idCotizacion}";

            var cliente = ObtenerClienteConToken();
            var respuesta = await cliente.PutAsync(url, null);

            if (respuesta.IsSuccessStatusCode)
                TempData["Exito"] = "Cotización cancelada correctamente.";
            else
            {
                var error = await respuesta.Content.ReadAsStringAsync();
                TempData["Error"] = string.IsNullOrWhiteSpace(error)
                    ? "Error al cancelar la cotización."
                    : error.Trim('"');
            }

            return RedirectToPage();
        }
        public async Task<IActionResult> OnPostAceptarAsync(int idCotizacion)
        {
            string endpointBase = _configuracion.ObtenerMetodo("ApiEndPoints", "AvanzarCotizacionAOrdenDeVenta");
            string url = $"{endpointBase}?idCotizacion={idCotizacion}";

            var cliente = ObtenerClienteConToken();
            var respuesta = await cliente.PutAsync(url, null);

            if (respuesta.IsSuccessStatusCode)
                TempData["Exito"] = "Cotización convertida a Orden de Venta.";
            else
                TempData["Error"] = await ASEISA.Errores.MensajesErrores.Leer(respuesta);

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostRechazarAsync(int idCotizacion)
        {
            string endpointBase = _configuracion.ObtenerMetodo("ApiEndPoints", "RetrocederCotizacionEnviada");
            string url = $"{endpointBase}?idCotizacion={idCotizacion}";

            var cliente = ObtenerClienteConToken();
            var respuesta = await cliente.PutAsync(url, null);

            if (respuesta.IsSuccessStatusCode)
                TempData["Exito"] = "Cotización devuelta a borrador.";
            else
                TempData["Error"] = "Error al rechazar la cotización.";

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostEnviarAsync(int idCotizacion, string correoDestino)
        {
            var cliente = ObtenerClienteConToken();

            string endpointEnviar = _configuracion.ObtenerMetodo("ApiEndPoints", "EnviarCotizacionPorCorreo");
            string urlEnviar = $"{endpointEnviar}?idCotizacion={idCotizacion}&correo={Uri.EscapeDataString(correoDestino)}";
            var respEnviar = await cliente.PutAsync(urlEnviar, null);

            if (respEnviar.IsSuccessStatusCode)
                TempData["Exito"] = "Cotización enviada por correo exitosamente.";
            else
                TempData["Error"] = "Error al enviar la cotización por correo.";

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostFacturarAsync(int idCotizacion, FacturarRequest request)
        {
            if (request.FechaFactura == null)
                request.FechaFactura = DateTime.Now;

            request.CondicionVenta = request.CondicionVenta switch
            {
                "01" => "Contado",
                "02" => "Crédito",
                _ => request.CondicionVenta
            };

            if (request.CondicionVenta == "Crédito"
                && (!request.IdTerminoPago.HasValue || request.IdTerminoPago.Value <= 0))
            {
                TempData["Error"] = "Debe seleccionar un término de pago para crédito.";
                return RedirectToPage();
            }

            if (request.CondicionVenta == "Contado")
                request.IdTerminoPago = null; 

            string endpointBase = _configuracion.ObtenerMetodo("ApiEndPoints", "FacturarOrdenDeVenta");
            string url = $"{endpointBase}/{idCotizacion}";

            var cliente = ObtenerClienteConToken();
            var respuesta = await cliente.PostAsJsonAsync(url, request);

            if (respuesta.IsSuccessStatusCode)
                TempData["Exito"] = "Comprobante generado correctamente.";
            else
            {
                var error = await ASEISA.Errores.MensajesErrores.Leer(respuesta);
                TempData["Error"] = "Error al facturar: " + error;
            }

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostRetrocederAsync(int idCotizacion)
        {
            string endpointBase = _configuracion.ObtenerMetodo("ApiEndPoints", "RetrocederAEnviada");
            string url = $"{endpointBase}?idCotizacion={idCotizacion}";

            var cliente = ObtenerClienteConToken();
            var respuesta = await cliente.PutAsync(url, null);

            if (respuesta.IsSuccessStatusCode)
                TempData["Exito"] = "Cotización retrocedida a 'Cotización Enviada' correctamente.";
            else
                TempData["Error"] = "Error al retroceder la cotización.";

            return RedirectToPage();
        }

        private HttpClient ObtenerClienteConToken()
        {
            var tokenClaim = HttpContext.User.Claims.FirstOrDefault(c => c.Type == "Token");
            var cliente = HttpContext.RequestServices.GetRequiredService<IHttpClientFactory>().CreateClient();

            if (tokenClaim != null)
            {
                cliente.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", tokenClaim.Value);
            }

            return cliente;
        }
    }
}