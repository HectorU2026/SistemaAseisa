using Abstracciones.Modelos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net;
using Web.Servicios;

namespace Web.Pages.Inventario;

[Authorize(Roles = "Administrador,Contador,Comprador")]
public class ExistenciaModel(ProductoApiService servicio) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? Nombre { get; set; }

    [BindProperty(SupportsGet = true)]
    public int Pagina { get; set; } = 1;

    [BindProperty(SupportsGet = true)]
    public int TamanoPagina { get; set; } = 10;

    [BindProperty(SupportsGet = true)]
    public int IdProducto { get; set; }

    [BindProperty(SupportsGet = true)]
    public int IdBodega { get; set; }

    [BindProperty(SupportsGet = true)]
    public bool Consultar { get; set; }

    public IReadOnlyList<ProductoCatalogoItem> Productos { get; private set; } = [];

    public IReadOnlyList<BodegaCatalogoItem> Bodegas { get; private set; } = [];

    public int Total { get; private set; }

    public string? ProductoSeleccionado { get; private set; }

    public string? CodigoSeleccionado { get; private set; }

    public string? BodegaSeleccionada { get; private set; }

    public ExistenciaConsulta? Resultado { get; private set; }

    public string? MensajeError { get; private set; }

    public int TotalPaginas =>
        TamanoPagina <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(Total / (double)TamanoPagina));

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!PuedeGestionar())
            return Forbid();

        var identidad = Identidad();
        if (identidad.Resultado != null)
            return identidad.Resultado;

        Normalizar();

        try
        {
            var productos = servicio.ObtenerProductosAsync(
                identidad.Token, identidad.IdEmpresa, Nombre, Pagina, TamanoPagina, ct);
            var bodegas = servicio.ObtenerBodegasAsync(identidad.Token, ct);
            await Task.WhenAll(productos, bodegas);

            Productos = productos.Result.Items ?? new List<ProductoCatalogoItem>();
            Total = productos.Result.Total;
            if (productos.Result.Pagina > 0)
                Pagina = productos.Result.Pagina;
            Bodegas = bodegas.Result;

            var elegido = Productos.FirstOrDefault(p => p.IdProducto == IdProducto);
            if (elegido != null)
            {
                ProductoSeleccionado = elegido.Nombre;
                CodigoSeleccionado = elegido.Codigo;
            }
            else if (IdProducto > 0)
            {
                var detalle = await ObtenerSeleccionAsync(identidad.Token, ct);
                ProductoSeleccionado = detalle.Nombre;
                CodigoSeleccionado = detalle.Codigo;
            }

            var bodega = Bodegas.FirstOrDefault(b => b.IdBodega == IdBodega);
            if (bodega != null)
            {
                BodegaSeleccionada = string.IsNullOrWhiteSpace(bodega.Codigo)
                    ? bodega.Nombre
                    : $"{bodega.Codigo} - {bodega.Nombre}";
            }
        }
        catch (UnauthorizedAccessException)
        {
            return RedirectToPage("/Seguridad/Login");
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
        {
            return RedirectToPage("/Seguridad/Login");
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Forbidden)
        {
            return Forbid();
        }
        catch (HttpRequestException ex)
        {
            MensajeError = string.IsNullOrWhiteSpace(ex.Message)
                ? "No se pudieron cargar los catálogos."
                : ex.Message;
            return Page();
        }
        catch (Exception ex) when (ProductoApiService.EsErrorDeCarga(ex, ct))
        {
            MensajeError = "No fue posible cargar la consulta. Intente nuevamente.";
            return Page();
        }

        if (!Consultar)
            return Page();

        if (IdProducto <= 0 || IdBodega <= 0)
        {
            MensajeError = "Complete todos los campos primero";
            return Page();
        }

        try
        {
            Resultado = await servicio.ObtenerExistenciaAsync(
                identidad.Token, identidad.IdEmpresa, IdProducto, IdBodega, ct);
        }
        catch (UnauthorizedAccessException)
        {
            return RedirectToPage("/Seguridad/Login");
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
        {
            return RedirectToPage("/Seguridad/Login");
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Forbidden)
        {
            return Forbid();
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            Resultado = null;
            MensajeError = string.IsNullOrWhiteSpace(ex.Message)
                ? "No hay una existencia para ese producto y bodega"
                : ex.Message;
        }
        catch (HttpRequestException ex)
        {
            Resultado = null;
            MensajeError = string.IsNullOrWhiteSpace(ex.Message)
                ? "No se pudo consultar la existencia."
                : ex.Message;
        }
        catch (Exception ex) when (ProductoApiService.EsErrorDeCarga(ex, ct))
        {
            Resultado = null;
            MensajeError = "No fue posible completar la operación. Intente nuevamente.";
        }

        return Page();
    }

    private async Task<(string? Nombre, string? Codigo)> ObtenerSeleccionAsync(
        string token, CancellationToken ct)
    {
        try
        {
            var producto = await servicio.ObtenerProductoAsync(token, IdProducto, ct);
            return (producto.Nombre, producto.Codigo);
        }
        catch (HttpRequestException)
        {
            return (null, null);
        }
    }

    private void Normalizar()
    {
        Nombre = string.IsNullOrWhiteSpace(Nombre) ? null : Nombre.Trim();
        if (Pagina < 1)
            Pagina = 1;
        if (TamanoPagina < 1)
            TamanoPagina = 10;
        if (TamanoPagina > 100)
            TamanoPagina = 100;
    }

    private bool PuedeGestionar() =>
        User.IsInRole("Administrador")
        || User.IsInRole("Contador")
        || User.IsInRole("Comprador");

    private (IActionResult? Resultado, string Token, int IdEmpresa) Identidad()
    {
        var token = User.FindFirst("Token")?.Value;
        if (string.IsNullOrWhiteSpace(token))
            return (RedirectToPage("/Seguridad/Login"), string.Empty, 0);

        var empresa = User.FindFirst("Empresa")?.Value;
        if (!int.TryParse(empresa, out var idEmpresa) || idEmpresa <= 0)
            return (RedirectToPage("/Seguridad/Login"), string.Empty, 0);

        return (null, token, idEmpresa);
    }
}
