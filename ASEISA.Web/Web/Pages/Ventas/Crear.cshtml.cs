using Microsoft.AspNetCore.Authorization;
using ASEISA.Errores;
using System.Net;
using Abstracciones.Interfaces.Reglas;
using Abstracciones.Modelos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text.Json;

namespace Web.Pages.Ventas
{
    [Authorize(Roles = "Administrador,Vendedor")]
    [CulturaCotizacion]
    public class CrearModel : PageModel
    {
        private readonly IConfiguracion _configuracion;
        private readonly IHttpClientFactory _clientes;

        [BindProperty]
        public CotizacionRequest Cotizacion { get; set; } = new();

        public List<ContactoResponse> Clientes { get; set; } = new();
        public List<ProductoCatalogoItem> Productos { get; set; } = new();
        public string? MensajeError { get; set; }
        public List<ResponsableVentaItem> Responsables {get;set;}=new();
        public string? NombreResponsableActual {get;set;}

        public CrearModel(IConfiguracion configuracion,IHttpClientFactory clientes)
        {
            _configuracion = configuracion;_clientes=clientes;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            if (ObtenerIdEmpresa()<=0)
                return RedirectToPage("/Seguridad/Login");

            Cotizacion.NumeroCotizacion = $"COT-{DateTime.Now:yyyyMMdd-HHmm}";
            Cotizacion.FechaEmision = DateTime.Today;
            Cotizacion.FechaVencimiento = DateTime.Today.AddDays(15);
            Cotizacion.Moneda = "CRC";
            Cotizacion.TipoCambio = 1.00m;

            await CargarCatalogosAsync();
            if(!User.IsInRole("Administrador"))Cotizacion.IdVendedorResponsable=Responsables.SingleOrDefault()?.IdUsuario;
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (User.FindFirst("Empresa") is null)
                return RedirectToPage("/Seguridad/Login");

            if(User.IsInRole("Administrador")&&!Cotizacion.IdVendedorResponsable.HasValue){Response.StatusCode=400;MensajeError="Seleccione al responsable comercial, incluida su propia cuenta si realiza la gestión.";await CargarCatalogosAsync();return Page();}
            if(!ModelState.IsValid){Response.StatusCode=400;MensajeError="Revise los campos numéricos: utilice números sin separadores de miles y punto decimal.";await CargarCatalogosAsync();return Page();}
            try{ImportesCotizacion.Calcular(Cotizacion);}catch(System.ComponentModel.DataAnnotations.ValidationException e){Response.StatusCode=400;MensajeError=e.Message;await CargarCatalogosAsync();return Page();}
            if(Cotizacion.IdCliente<=0||string.IsNullOrWhiteSpace(Cotizacion.NumeroCotizacion)){Response.StatusCode=400;MensajeError="Seleccione el cliente e indique los datos obligatorios de la cotización.";await CargarCatalogosAsync();return Page();}
            Cotizacion.IdEmpresa=ObtenerIdEmpresa();
            Cotizacion.IdEstado=0; // Resuelto por nombre en el servidor.
            Cotizacion.Moneda=string.IsNullOrWhiteSpace(Cotizacion.Moneda)?"CRC":Cotizacion.Moneda;
            Cotizacion.TipoCambio??=1m;
            try{
            string endpoint = _configuracion.ObtenerMetodo("ApiEndPoints", "RegistrarCotizacionFlujo");
            var cliente = ObtenerClienteConToken();
            using var respuesta = await cliente.PostAsJsonAsync(endpoint, Cotizacion);

            if (respuesta.IsSuccessStatusCode)
            {
                TempData["Exito"] = $"Cotización {Cotizacion.NumeroCotizacion} creada con éxito.";
                return RedirectToPage("/Ventas/Ventas");
            }
            else
            {
                Response.StatusCode=(int)respuesta.StatusCode;
                MensajeError = await MensajesErrores.Leer(respuesta);
                await CargarCatalogosAsync();
                return Page();
            }
            }
            catch(HttpRequestException ex){
                if(ex.StatusCode==HttpStatusCode.Unauthorized)return Challenge();
                if(ex.StatusCode==HttpStatusCode.Forbidden)return Forbid();
                Response.StatusCode=(int)(ex.StatusCode??HttpStatusCode.ServiceUnavailable);
                MensajeError=MensajesErrores.DesdeExcepcion(ex,ex.Message!="CATALOGO_COTIZACION_NO_CONFIGURADO");
                try{await CargarCatalogosAsync();}catch(HttpRequestException){} // Conservar el error del guardado y los valores ingresados.
                return Page();
            }
        }
        private async Task CargarCatalogosAsync()
        {
            var cliente = ObtenerClienteConToken();
            var opciones = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            int idEmpresa = ObtenerIdEmpresa();

            string endpointContactos = _configuracion.ObtenerMetodo("ApiEndPoints", "ObtenerContactos").TrimEnd('/')+"/catalogo-ventas";
            string endpointProductos = $"{_configuracion.ObtenerMetodo("ApiEndPoints", "ObtenerProductos")}?IdEmpresa={idEmpresa}&Pagina=1&TamanoPagina=500";

            Responsables=await Web.Servicios.CatalogoResponsablesVenta.Cargar(cliente,_configuracion,HttpContext.RequestAborted);
            var tareaContactos = cliente.GetAsync(endpointContactos);
            var tareaProductos = cliente.GetAsync(endpointProductos);

            await Task.WhenAll(tareaContactos, tareaProductos);

            if(!tareaContactos.Result.IsSuccessStatusCode)throw new HttpRequestException(await MensajesErrores.Leer(tareaContactos.Result),null,tareaContactos.Result.StatusCode);
            if(!tareaProductos.Result.IsSuccessStatusCode)throw new HttpRequestException(await MensajesErrores.Leer(tareaProductos.Result),null,tareaProductos.Result.StatusCode);
            if (tareaContactos.Result.IsSuccessStatusCode)
            {
                var jsonContactos = await tareaContactos.Result.Content.ReadAsStringAsync();
                var todos = JsonSerializer.Deserialize<List<ContactoResponse>>(jsonContactos, opciones) ?? new();
                Clientes = todos
                    .Where(c => c.IdCliente.HasValue && c.IdCliente.Value > 0 && c.IdEstado == 1)
                    .OrderBy(c => c.Nombre)
                    .ToList();
            }

            if (tareaProductos.Result.IsSuccessStatusCode)
            {
                var jsonProductos = await tareaProductos.Result.Content.ReadAsStringAsync();
                var catalogo = JsonSerializer.Deserialize<ProductoCatalogoRespuesta>(jsonProductos, opciones);
                Productos = (catalogo?.Items ?? Enumerable.Empty<ProductoCatalogoItem>())
                    .Where(p => p.IdEstado == 1)
                    .OrderBy(p => p.Nombre)
                    .ToList();
            }
        }

        private int ObtenerIdEmpresa()
        {
            var empresaStr = User.FindFirst("Empresa")?.Value;
            return int.TryParse(empresaStr, out int idEmpresa) && idEmpresa > 0 ? idEmpresa : 0;
        }

        private HttpClient ObtenerClienteConToken()
        {
            var tokenClaim = HttpContext.User.Claims.FirstOrDefault(c => c.Type == "Token");
            var cliente = _clientes.CreateClient();
            if (tokenClaim != null)
            {
                cliente.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", tokenClaim.Value);
            }
            return cliente;
        }
    }
}