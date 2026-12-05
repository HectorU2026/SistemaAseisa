using Abstracciones.Modelos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Globalization;
using System.Net;
using Web.Servicios;

namespace Web.Pages.Inventario;

[Authorize(Roles = "Administrador,Contador,Comprador")]
public class IngresosModel(ProductoApiService servicio) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? Busqueda { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? IdBodega { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? TipoOperacion { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Estado { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateTime? FechaEntregaDesde { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateTime? FechaEntregaHasta { get; set; }

    [BindProperty(SupportsGet = true)]
    public int Pagina { get; set; } = 1;

    [BindProperty(SupportsGet = true)]
    public int TamanoPagina { get; set; } = 10;

    public IReadOnlyList<IngresoProductoListadoItem> Ingresos { get; private set; } = [];

    public IReadOnlyList<BodegaCatalogoItem> Bodegas { get; private set; } = [];

    public int Total { get; private set; }

    public string? MensajeError { get; private set; }

    public int TotalPaginas =>
        TamanoPagina <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(Total / (double)TamanoPagina));

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!PuedeGestionar())
            return Forbid();

        var token = User.FindFirst("Token")?.Value;
        if (string.IsNullOrWhiteSpace(token))
            return RedirectToPage("/Seguridad/Login");

        Normalizar();

        try
        {
            Bodegas = await servicio.ObtenerBodegasAsync(token, ct);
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
                ? "No se pudieron consultar las bodegas."
                : ex.Message;
            return Page();
        }
        catch (Exception ex) when (ProductoApiService.EsErrorDeCarga(ex, ct))
        {
            MensajeError = "No fue posible cargar el historial. Intente nuevamente.";
            return Page();
        }

        if (FechaEntregaDesde.HasValue
            && FechaEntregaHasta.HasValue
            && FechaEntregaDesde.Value.Date > FechaEntregaHasta.Value.Date)
        {
            MensajeError = "El rango de fechas no es válido";
            return Page();
        }

        if (PaginaDesborda())
        {
            MensajeError = "La página solicitada no es válida";
            return Page();
        }

        try
        {
            var ingresos = await servicio.ObtenerIngresosProductoAsync(
                token,
                Busqueda,
                IdBodega,
                TipoOperacion,
                Estado,
                FechaEntregaDesde,
                FechaEntregaHasta,
                Pagina,
                TamanoPagina,
                ct);

            Ingresos = ingresos.Items?.ToList() ?? [];
            Total = ingresos.Total;
            if (ingresos.Pagina > 0)
                Pagina = ingresos.Pagina;
            if (ingresos.TamanoPagina > 0)
                TamanoPagina = ingresos.TamanoPagina;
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
                ? "No se pudo consultar el historial de ingresos."
                : ex.Message;
        }
        catch (Exception ex) when (ProductoApiService.EsErrorDeCarga(ex, ct))
        {
            MensajeError = "No fue posible cargar el historial. Intente nuevamente.";
        }

        return Page();
    }

    public string PresentarCantidad(decimal cantidad) =>
        cantidad.ToString("0.####", CultureInfo.InvariantCulture);

    public string PresentarTipo(string? tipo)
    {
        var texto = tipo?.Trim().ToLowerInvariant();
        return texto switch
        {
            "recepcion" => "Recepción",
            "entrega" => "Entrega",
            null or "" => "—",
            _ => tipo!.Trim()
        };
    }

    public string ClaseEstado(string? estado)
    {
        if (string.Equals(estado?.Trim(), "Listo", StringComparison.OrdinalIgnoreCase))
            return "contacto-estado activo";

        if (string.Equals(estado?.Trim(), "Borrador", StringComparison.OrdinalIgnoreCase))
            return "contacto-estado";

        return "contacto-estado";
    }

    private void Normalizar()
    {
        Busqueda = string.IsNullOrWhiteSpace(Busqueda) ? null : Busqueda.Trim();
        TipoOperacion = string.IsNullOrWhiteSpace(TipoOperacion) ? null : TipoOperacion.Trim();
        Estado = string.IsNullOrWhiteSpace(Estado) ? null : Estado.Trim();
        if (IdBodega is <= 0)
            IdBodega = null;
        if (Pagina < 1)
            Pagina = 1;
        if (TamanoPagina < 1)
            TamanoPagina = 10;
        if (TamanoPagina > 100)
            TamanoPagina = 100;
    }

    private bool PaginaDesborda() =>
        Pagina > 1 && Pagina - 1 > int.MaxValue / TamanoPagina;

    private bool PuedeGestionar() =>
        User.IsInRole("Administrador")
        || User.IsInRole("Contador")
        || User.IsInRole("Comprador");
}
