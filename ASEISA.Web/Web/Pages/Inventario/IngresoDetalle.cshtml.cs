using Abstracciones.Modelos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Globalization;
using System.Net;
using Web.Servicios;

namespace Web.Pages.Inventario;

[Authorize(Roles = "Administrador,Contador,Comprador")]
public class IngresoDetalleModel(ProductoApiService servicio) : PageModel
{
    public int Id { get; set; }

    public IngresoProductoDetalle? Detalle { get; private set; }

    public string? MensajeError { get; private set; }

    public string? MensajeExito { get; private set; }

    public bool EsBorrador =>
        string.Equals(Detalle?.Estado?.Trim(), "Borrador", StringComparison.OrdinalIgnoreCase);

    public bool SinExistencia =>
        Detalle is not null
        && Detalle.CantidadDisponible is null
        && Detalle.CantidadReservada is null;

    public bool MuestraDatosAdicionales =>
        Detalle is not null
        && (!string.IsNullOrWhiteSpace(Detalle.CotizacionCompra)
            || Detalle.IdCotizacion is > 0
            || Detalle.IdDistribucionAnalitica is > 0);

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct)
    {
        Id = id;
        MensajeExito = TempData["MensajeExito"] as string;
        if (!PuedeGestionar())
            return Forbid();

        return await CargarAsync(ct);
    }

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken ct)
    {
        Id = id;
        if (!PuedeGestionar())
            return Forbid();

        var token = User.FindFirst("Token")?.Value;
        if (string.IsNullOrWhiteSpace(token))
            return RedirectToPage("/Seguridad/Login");

        if (Id <= 0)
        {
            MensajeError = "El movimiento no existe";
            return Page();
        }

        try
        {
            var mensaje = await servicio.ConfirmarIngresoProductoAsync(token, Id, ct);
            TempData["MensajeExito"] = string.IsNullOrWhiteSpace(mensaje)
                ? "Ingreso de producto confirmado con éxito"
                : mensaje;
            return RedirectToPage(new { id = Id });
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
                ? "No se pudo confirmar el ingreso de producto."
                : ex.Message;
        }
        catch (Exception ex) when (ProductoApiService.EsErrorDeCarga(ex, ct))
        {
            MensajeError = "No fue posible completar la operación. Intente nuevamente.";
        }

        return await CargarAsync(ct);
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

        return "contacto-estado";
    }

    public string MensajeConfirmacion()
    {
        if (Detalle == null)
            return "Se modificarán las existencias según el tipo de movimiento.";

        var cantidad = PresentarCantidad(Detalle.Cantidad);
        var producto = string.IsNullOrWhiteSpace(Detalle.NombreProducto)
            ? "el producto"
            : Detalle.NombreProducto;
        var bodega = string.IsNullOrWhiteSpace(Detalle.NombreBodega)
            ? "la bodega"
            : Detalle.NombreBodega;
        var tipo = Detalle.TipoOperacion?.Trim().ToLowerInvariant();

        if (tipo == "recepcion")
        {
            return $"Se sumará {cantidad} a la existencia disponible de {producto} en {bodega}.";
        }

        if (tipo == "entrega")
        {
            return $"Se restará {cantidad} de la existencia disponible de {producto} en {bodega}.";
        }

        return "Se modificarán las existencias según el tipo de movimiento.";
    }

    private async Task<IActionResult> CargarAsync(CancellationToken ct)
    {
        var token = User.FindFirst("Token")?.Value;
        if (string.IsNullOrWhiteSpace(token))
            return RedirectToPage("/Seguridad/Login");

        if (Id <= 0)
        {
            if (string.IsNullOrWhiteSpace(MensajeError))
                MensajeError = "El movimiento no existe";
            return Page();
        }

        try
        {
            Detalle = await servicio.ObtenerIngresoProductoAsync(token, Id, ct);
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
            Detalle = null;
            if (string.IsNullOrWhiteSpace(MensajeError))
            {
                MensajeError = string.IsNullOrWhiteSpace(ex.Message)
                    ? "El movimiento no existe"
                    : ex.Message;
            }
        }
        catch (HttpRequestException ex)
        {
            if (string.IsNullOrWhiteSpace(MensajeError))
            {
                MensajeError = string.IsNullOrWhiteSpace(ex.Message)
                    ? "No se pudo consultar el ingreso de producto."
                    : ex.Message;
            }
        }
        catch (Exception ex) when (ProductoApiService.EsErrorDeCarga(ex, ct))
        {
            if (string.IsNullOrWhiteSpace(MensajeError))
                MensajeError = "No fue posible cargar el ingreso. Intente nuevamente.";
        }

        return Page();
    }

    private bool PuedeGestionar() =>
        User.IsInRole("Administrador")
        || User.IsInRole("Contador")
        || User.IsInRole("Comprador");
}
