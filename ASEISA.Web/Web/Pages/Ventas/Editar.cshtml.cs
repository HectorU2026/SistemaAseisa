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
    public class EditarModel : PageModel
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

        public EditarModel(IConfiguracion configuracion,IHttpClientFactory clientes)
        {
            _configuracion = configuracion;_clientes=clientes;
        }

        public async Task<IActionResult> OnGetAsync(int idCotizacion)
        {
            if (ObtenerIdEmpresa()<=0)
                return RedirectToPage("/Seguridad/Login");

            var cliente = ObtenerClienteConToken();
            var opciones = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

            string endpointDetalle = $"{_configuracion.ObtenerMetodo("ApiEndPoints", "ObtenerCotizacionPorId")}/{idCotizacion}";
            var respCotizacion = await cliente.GetAsync(endpointDetalle);

            if (!respCotizacion.IsSuccessStatusCode)
            {
                TempData["Error"] = "No se encontró la cotización solicitada.";
                return RedirectToPage("/Ventas/Ventas");
            }

            var jsonCot = await respCotizacion.Content.ReadAsStringAsync();
            var detallada = JsonSerializer.Deserialize<CotizacionResponseDetallada>(jsonCot, opciones);

            if (detallada == null)
            {
                TempData["Error"] = "No se pudo leer la información de la cotización.";
                return RedirectToPage("/Ventas/Ventas");
            }

            // El identificador del catálogo puede cambiar: validar el nombre del estado.
            if (!string.Equals(detallada.NombreEstado, "Cotización", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "Solo se pueden editar cotizaciones que se encuentren en estado 'Cotización'.";
                return RedirectToPage("/Ventas/Ventas");
            }

            NombreResponsableActual=detallada.NombreVendedorResponsable;
            Cotizacion = new CotizacionRequest
            {
                IdCotizacion = detallada.IdCotizacion,
                IdEmpresa = detallada.IdEmpresa,
                IdCliente = detallada.IdCliente,
                IdVendedorResponsable=detallada.IdVendedorResponsable,
                NumeroCotizacion = detallada.NumeroCotizacion,
                FechaEmision = detallada.FechaEmision,
                FechaVencimiento = detallada.FechaVencimiento,
                Moneda = string.IsNullOrWhiteSpace(detallada.Moneda) ? "CRC" : detallada.Moneda,
                TipoCambio = detallada.TipoCambio ?? 1.00m,
                Subtotal = detallada.Subtotal,
                Impuesto = detallada.Impuesto,
                Descuento = detallada.Descuento,
                Total = detallada.Total,
                IdEstado = detallada.IdEstado,
                Detalles = detallada.Detalles.Select(d => new DetalleCotizacionRequest
                {
                    IdDetalleCotizacion = d.IdDetalleCotizacion,
                    IdCotizacion = d.IdCotizacion,
                    IdProducto = d.IdProducto,
                    Cantidad = d.Cantidad,
                    PrecioUnitario = d.PrecioUnitario,
                    PorcentajeDescuento = d.PorcentajeDescuento,
                    PorcentajeImpuesto = d.PorcentajeImpuesto,
                    Subtotal = d.Subtotal
                }).ToList()
            };

            await CargarCatalogosAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (User.FindFirst("Empresa") is null)
                return RedirectToPage("/Seguridad/Login");

            if(!ModelState.IsValid){Response.StatusCode=400;MensajeError="Revise los campos numéricos: utilice números sin separadores de miles y punto decimal.";await CargarCatalogosAsync();return Page();}
            try{ImportesCotizacion.Calcular(Cotizacion);}catch(System.ComponentModel.DataAnnotations.ValidationException e){Response.StatusCode=400;MensajeError=e.Message;await CargarCatalogosAsync();return Page();}
            if(Cotizacion.IdCliente<=0||string.IsNullOrWhiteSpace(Cotizacion.NumeroCotizacion)||Cotizacion.IdCotizacion<=0){Response.StatusCode=400;MensajeError="Seleccione el cliente e indique los datos obligatorios de la cotización.";await CargarCatalogosAsync();return Page();}
            Cotizacion.IdEmpresa=ObtenerIdEmpresa();

            Cotizacion.Moneda=string.IsNullOrWhiteSpace(Cotizacion.Moneda)?"CRC":Cotizacion.Moneda;
            Cotizacion.TipoCambio??=1m;
            foreach(var d in Cotizacion.Detalles)d.IdCotizacion=Cotizacion.IdCotizacion;
            try{
            string endpoint = _configuracion.ObtenerMetodo("ApiEndPoints", "EditarCotizacionFlujo");
            var cliente = ObtenerClienteConToken();
            var respuesta = await cliente.PutAsJsonAsync(endpoint, Cotizacion);

            if (respuesta.IsSuccessStatusCode)
            {
                TempData["Exito"] = $"Cotización {Cotizacion.NumeroCotizacion} actualizada con éxito.";
                return RedirectToPage("/Ventas/Ventas");
            }
            else
            {
                Response.StatusCode=(int)respuesta.StatusCode;
                MensajeError=await MensajesErrores.Leer(respuesta);
                await CargarCatalogosAsync();
                return Page();
            }
            }catch(HttpRequestException e){
                if(e.StatusCode==HttpStatusCode.Unauthorized)return Challenge();if(e.StatusCode==HttpStatusCode.Forbidden)return Forbid();
                Response.StatusCode=(int)(e.StatusCode??HttpStatusCode.ServiceUnavailable);MensajeError=MensajesErrores.DesdeExcepcion(e,true);
                try{await CargarCatalogosAsync();}catch(HttpRequestException){}return Page();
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