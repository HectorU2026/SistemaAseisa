using Abstracciones.Modelos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net;
using Web.Servicios;

namespace Web.Pages.Inventario;

[Authorize(Roles = "Administrador,Contador,Comprador")]
public class RegistrarBodegaModel(ProductoApiService servicio) : PageModel
{
    [BindProperty]
    public BodegaRegistro Formulario { get; set; } = new();

    public IReadOnlyList<EstadoProductoItem> Estados { get; private set; } = [];

    public string? MensajeError { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!PuedeGestionar())
            return Forbid();

        var identidad = Identidad();
        if (identidad.Resultado != null)
            return identidad.Resultado;

        var acceso = await CargarEstadosAsync(identidad.Token, ct);
        return acceso ?? Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!PuedeGestionar())
            return Forbid();

        var identidad = Identidad();
        if (identidad.Resultado != null)
            return identidad.Resultado;

        var acceso = await CargarEstadosAsync(identidad.Token, ct);
        if (acceso != null)
            return acceso;

        var codigo = Formulario.Codigo?.Trim();
        var nombre = Formulario.Nombre?.Trim();
        var ubicacion = Formulario.Ubicacion?.Trim();

        if (string.IsNullOrWhiteSpace(codigo)
            || codigo.Length > 50
            || string.IsNullOrWhiteSpace(nombre)
            || nombre.Length > 150
            || string.IsNullOrWhiteSpace(ubicacion)
            || ubicacion.Length > 300
            || Formulario.IdEstado <= 0
            || Estados.All(e => e.IdEstado != Formulario.IdEstado))
        {
            MensajeError = "Debe rellenar todos los campos";
            return Page();
        }

        Formulario.Codigo = codigo;
        Formulario.Nombre = nombre;
        Formulario.Ubicacion = ubicacion;

        try
        {
            var mensaje = await servicio.RegistrarBodegaAsync(identidad.Token, Formulario, ct);
            TempData["MensajeExito"] = string.IsNullOrWhiteSpace(mensaje)
                ? "Bodega registrada con éxito"
                : mensaje;
            return RedirectToPage("/Inventario/Listado");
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
                ? "No se pudo registrar la bodega."
                : ex.Message;
            return Page();
        }
        catch (Exception ex) when (ProductoApiService.EsErrorDeCarga(ex, ct))
        {
            MensajeError = "No fue posible completar la operación. Intente nuevamente.";
            return Page();
        }
    }

    private async Task<IActionResult?> CargarEstadosAsync(string token, CancellationToken ct)
    {
        try
        {
            Estados = await servicio.ObtenerEstadosAsync(token, ct);
            if (Formulario.IdEstado <= 0)
            {
                var activo = Estados.FirstOrDefault(e =>
                    string.Equals(e.NombreEstado?.Trim(), "Activo", StringComparison.OrdinalIgnoreCase));
                if (activo != null)
                    Formulario.IdEstado = activo.IdEstado;
            }

            return null;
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
                ? "No se pudieron consultar los estados."
                : ex.Message;
            return null;
        }
        catch (Exception ex) when (ProductoApiService.EsErrorDeCarga(ex, ct))
        {
            MensajeError = "No fue posible cargar los estados. Intente nuevamente.";
            return null;
        }
    }

    private bool PuedeGestionar() =>
        User.IsInRole("Administrador")
        || User.IsInRole("Contador")
        || User.IsInRole("Comprador");

    private (IActionResult? Resultado, string Token) Identidad()
    {
        var token = User.FindFirst("Token")?.Value;
        if (string.IsNullOrWhiteSpace(token))
            return (RedirectToPage("/Seguridad/Login"), string.Empty);

        var empresa = User.FindFirst("Empresa")?.Value;
        if (!int.TryParse(empresa, out var idEmpresa) || idEmpresa <= 0)
            return (RedirectToPage("/Seguridad/Login"), string.Empty);

        return (null, token);
    }
}
