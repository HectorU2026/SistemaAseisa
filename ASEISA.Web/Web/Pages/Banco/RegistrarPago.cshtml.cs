using Abstracciones.Interfaces.Reglas;
using Abstracciones.Modelos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using System.Text.Json;

namespace Web.Pages.Banco
{
    public class RegistrarPagoModel : PageModel
    {
        private readonly IConfiguracion _configuracion;

        [BindProperty]
        public PagoClienteRequest Pago { get; set; } = new();

        public List<CuentaBancariaResponse> CuentasBancarias { get; set; } = new();
        public List<CuentaPorCobrarResponse> CuentasPorCobrar { get; set; } = new();

        public string SimboloMoneda => MonedaBanco.Simbolo(
            CuentasPorCobrar.FirstOrDefault(c=>c.IdCuentaCobrar==Pago.IdCuentaCobrar)?.Moneda
            ?? CuentasBancarias.FirstOrDefault(c=>c.IdCuentaBancaria==Pago.IdCuentaBancaria)?.Moneda);

        public string? MensajeError { get; set; }

        public RegistrarPagoModel(IConfiguracion configuracion)
        {
            _configuracion = configuracion;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            if (User.FindFirst("Empresa") is null)
                return RedirectToPage("/Seguridad/Login");

            if (ObtenerContextoSesion() == null) return Challenge();
            await CargarCatalogos();
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (User.FindFirst("Empresa") is null)
                return RedirectToPage("/Seguridad/Login");

            if (ObtenerContextoSesion() == null) return Challenge();

            if (!ModelState.IsValid || !Pago.IdCuentaCobrar.HasValue || Pago.IdCuentaCobrar <= 0
                || !Pago.IdCuentaBancaria.HasValue || Pago.IdCuentaBancaria <= 0
                || !Pago.FechaPago.HasValue
                || !Pago.Monto.HasValue || Pago.Monto <= 0
                || string.IsNullOrWhiteSpace(Pago.MetodoPago))
            {
                MensajeError = "Por favor, complete todos los campos obligatorios correctamente.";
                await CargarCatalogos();
                return Page();
            }

            // Requerido por BancoFlujo.RegistrarPagoCliente
            Pago.IdEstado = 1;

            try{
            string endpoint = _configuracion.ObtenerMetodo("ApiEndPoints", "RegistrarPagoCliente");
            var cliente = ObtenerClienteConToken();
            using var respuesta = await cliente.PostAsJsonAsync(endpoint, Pago);

            if (respuesta.IsSuccessStatusCode)
            {
                TempData["Exito"] = "Pago de factura registrado con éxito.";
                return RedirectToPage("/Banco/Bancos");
            }
            else
            {
                var error = await ASEISA.Errores.MensajesErrores.Leer(respuesta);
                MensajeError = string.IsNullOrWhiteSpace(error)
                    ? "Ocurrió un error al registrar el pago."
                    : error.Trim('"');
                await CargarCatalogos();
                return Page();
            }
            }catch(HttpRequestException ex){
                var estado=ex.StatusCode.HasValue?(int)ex.StatusCode.Value:503;
                Response.StatusCode=estado;
                MensajeError=ASEISA.Errores.MensajesErrores.ParaEscritura(estado);
                try{await CargarCatalogos();}catch(HttpRequestException){/* Conservar valores y clave; no repetir el POST. */}
                return Page();
            }catch(TaskCanceledException){
                Response.StatusCode=504;MensajeError=ASEISA.Errores.MensajesErrores.ParaEscritura(504);
                return Page();
            }
        }
        private async Task CargarCatalogos()
        {
            var cliente = ObtenerClienteConToken();
            var opciones = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

            // 1. Cargar cuentas bancarias activas de la empresa
            string endpointCuentas = _configuracion.ObtenerMetodo("ApiEndPoints", "ObtenerCuentasBancarias");
            var respCuentas = await cliente.GetAsync(endpointCuentas);
            if (respCuentas.IsSuccessStatusCode)
            {
                var contenido = await respCuentas.Content.ReadAsStringAsync();
                var todas = JsonSerializer.Deserialize<List<CuentaBancariaResponse>>(contenido, opciones) ?? new();
                CuentasBancarias = todas.Where(c => c.IdEstado == 1).ToList();
            }

            // 2. Cargar facturas pendientes (Cuentas por Cobrar) con la ruta real de la API
            var contexto = ObtenerContextoSesion();
            string endpointCxc = _configuracion.ObtenerMetodo("ApiEndPoints", "ObtenerCuentasPorCobrar");
            if (contexto != null && !string.IsNullOrWhiteSpace(endpointCxc))
            {
                var (idEmpresa, idUsuario) = contexto.Value;
                string cuentasBase=_configuracion.ObtenerMetodo("ApiEndPoints", "ObtenerCuentasBancarias");
                string urlCxc=new Uri(new Uri(cuentasBase),"catalogo-cobros").AbsoluteUri;
                var respCxc = await cliente.GetAsync(urlCxc);
                if (respCxc.IsSuccessStatusCode)
                {
                    var contenidoCxc = await respCxc.Content.ReadAsStringAsync();
                    CuentasPorCobrar = JsonSerializer.Deserialize<List<CuentaPorCobrarResponse>>(contenidoCxc, opciones) ?? new();
                }
            }
        }

        private (int IdEmpresa, int IdUsuario)? ObtenerContextoSesion()
        {
            var usuarioStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                             ?? User.FindFirst("IdUsuario")?.Value;

            var empresaStr = User.FindFirst("IdEmpresa")?.Value
                             ?? User.FindFirst("Empresa")?.Value;

            if (!int.TryParse(usuarioStr, out int idUsuario) || idUsuario <= 0)
                return null;

            if (!int.TryParse(empresaStr, out int idEmpresa) || idEmpresa <= 0)
            {
                return null;
            }

            return (idEmpresa, idUsuario);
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