using Abstracciones.Modelos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net;
using Web.Servicios;

namespace Web.Pages.Inventario;

[Authorize(Roles = "Administrador,Contador,Comprador")]
public class RegistrarModel(ProductoApiService servicio) : PageModel, IProductoFormularioPagina
{
    public IReadOnlyList<ImpuestoContable> Impuestos {get;private set;}=[];
    [BindProperty]
    public ProductoFormulario Formulario { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? Nombre { get; set; }

    [BindProperty(SupportsGet = true)]
    public int Pagina { get; set; } = 1;

    [BindProperty(SupportsGet = true)]
    public int TamanoPagina { get; set; } = 10;

    public bool EsEdicion => false;
    public bool PuedeEnviar { get; private set; } = true;
    public string? MensajeBloqueo { get; private set; }
    public string? CodigoVisible => null;
    public IReadOnlyList<ProductoExistenciaDetalle> Existencias { get; private set; } = [];
    public IReadOnlyList<BodegaCatalogoItem> Bodegas { get; private set; } = [];
    public IReadOnlyList<EstadoProductoItem> Estados { get; private set; } = [];
    public IReadOnlyList<CuentaProductoItem> CuentasIngreso { get; private set; } = [];
    public IReadOnlyList<CuentaProductoItem> CuentasGasto { get; private set; } = [];
    public string? MensajeError { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        NormalizarFiltros();
        var identidad = Identidad();
        if (identidad.Resultado != null)
            return identidad.Resultado;

        var acceso = await CargarCatalogosAsync(identidad.Token, ct);
        return acceso ?? Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        NormalizarFiltros();
        var identidad = Identidad();
        if (identidad.Resultado != null)
            return identidad.Resultado;

        var acceso = await CargarCatalogosAsync(identidad.Token, ct);
        if (acceso != null)
            return acceso;
        if (!string.IsNullOrWhiteSpace(MensajeError))
            return Page();

        if (!PuedeEnviar)
            return Page();

        if (!ProductoEntrada.TryCrear(
                Formulario,
                false,
                identidad.IdEmpresa,
                Bodegas.Select(b => b.IdBodega),
                Estados.Select(e => e.IdEstado),
                CuentasIngreso.Select(c => c.IdCuentaContable),
                CuentasGasto.Select(c => c.IdCuentaContable),
                out var solicitud,
                out var error))
        {
            MensajeError = error;
            return Page();
        }

        try
        {
            var mensaje = await servicio.RegistrarProductoAsync(identidad.Token, solicitud!, ct);
            TempData["MensajeExito"] = string.IsNullOrWhiteSpace(mensaje)
                ? "Producto registrado con éxito"
                : mensaje;
            return RedirectToPage("/Inventario/Listado", new { Nombre, Pagina, TamanoPagina });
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
                ? "No se pudo registrar el producto."
                : ex.Message;
            return Page();
        }
        catch (Exception ex) when (ProductoApiService.EsErrorDeCarga(ex, ct))
        {
            MensajeError = "No fue posible completar la operación. Intente nuevamente.";
            return Page();
        }
    }

    private async Task<IActionResult?> CargarCatalogosAsync(string token, CancellationToken ct)
    {
        try
        {
            Impuestos=await servicio.ObtenerImpuestosAsync(token,ct);
            var bodegas = servicio.ObtenerBodegasAsync(token, ct);
            var estados = servicio.ObtenerEstadosAsync(token, ct);
            var cuentas = servicio.ObtenerCuentasAsync(token, ct);
            await Task.WhenAll(bodegas, estados, cuentas);

            var activas = ProductoEntrada.BodegasActivas(bodegas.Result);
            Bodegas = activas;
            Estados = estados.Result;
            CuentasIngreso = cuentas.Result.ToList();
            CuentasGasto = cuentas.Result.ToList();
            PuedeEnviar = activas.Count > 0 && Estados.Count > 0 && cuentas.Result.Count > 0;
            if (!PuedeEnviar)
            {
                MensajeBloqueo = activas.Count == 0
                    ? "No hay bodegas activas para registrar el producto."
                    : cuentas.Result.Count == 0
                        ? "No hay cuentas contables activas para registrar el producto."
                        : "No hay estados disponibles para registrar el producto.";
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
                ? "No se pudieron cargar los catálogos."
                : ex.Message;
            PuedeEnviar = false;
        }
        catch (Exception ex) when (ProductoApiService.EsErrorDeCarga(ex, ct))
        {
            MensajeError = "No fue posible cargar los catálogos. Intente nuevamente.";
            PuedeEnviar = false;
        }

        return null;
    }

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

    private void NormalizarFiltros()
    {
        Nombre = string.IsNullOrWhiteSpace(Nombre) ? null : Nombre.Trim();
        if (Pagina < 1)
            Pagina = 1;
        if (TamanoPagina < 1)
            TamanoPagina = 10;
        if (TamanoPagina > 100)
            TamanoPagina = 100;
    }
}
