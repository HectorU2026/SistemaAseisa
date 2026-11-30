using Abstracciones.Modelos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net;
using Web.Servicios;

namespace Web.Pages.Inventario;

[Authorize(Roles = "Administrador,Contador,Comprador")]
public class InventarioFisicoModel(ProductoApiService servicio) : PageModel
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

    [BindProperty]
    public string? Contado { get; set; }

    [BindProperty]
    public string? CantidadLibros { get; set; }

    [BindProperty]
    public string? DisponibleTexto { get; set; }

    [BindProperty]
    public string? ReservadaTexto { get; set; }

    [BindProperty]
    public string? CodigoProducto { get; set; }

    [BindProperty]
    public string? NombreProducto { get; set; }

    [BindProperty]
    public string? NombreBodega { get; set; }

    [BindProperty]
    public bool Vigente { get; set; }

    [BindProperty]
    public bool Confirmar { get; set; }

    public IReadOnlyList<ProductoCatalogoItem> Productos { get; private set; } = [];

    public IReadOnlyList<BodegaCatalogoItem> Bodegas { get; private set; } = [];

    public int Total { get; private set; }

    public bool PuedeRegistrar { get; private set; }

    public decimal? Diferencia { get; private set; }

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

        var acceso = await CargarBusquedaAsync(identidad.Token, identidad.IdEmpresa, ct);
        if (acceso != null)
            return acceso;
        if (!string.IsNullOrWhiteSpace(MensajeError))
            return Page();

        if (!Consultar)
            return Page();

        if (IdProducto <= 0 || IdBodega <= 0)
        {
            MensajeError = "Complete todos los campos primero";
            return Page();
        }

        var consulta = await ConsultarExistenciaAsync(identidad.Token, identidad.IdEmpresa, ct);
        return consulta ?? Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!PuedeGestionar())
            return Forbid();

        var identidad = Identidad();
        if (identidad.Resultado != null)
            return identidad.Resultado;

        var acceso = await CargarBusquedaAsync(identidad.Token, identidad.IdEmpresa, ct);
        if (acceso != null)
            return acceso;
        if (!string.IsNullOrWhiteSpace(MensajeError))
        {
            Vigente = false;
            PuedeRegistrar = false;
            return Page();
        }

        if (!Vigente
            || !CantidadInventario.TryLeer(CantidadLibros, out var libros, out _)
            || !CantidadInventario.TryLeer(DisponibleTexto, out _, out _)
            || !CantidadInventario.TryLeer(ReservadaTexto, out _, out _))
        {
            Vigente = false;
            PuedeRegistrar = false;
            MensajeError = "Debe consultar la existencia antes de registrar el conteo.";
            return Page();
        }

        PuedeRegistrar = true;
        if (!CantidadInventario.TryLeer(Contado, out var contado, out var error))
        {
            MensajeError = error;
            PrepararDiferencia(libros);
            return Page();
        }

        Diferencia = libros - contado;
        if (!Confirmar)
        {
            MensajeError = "Confirme el reemplazo de la cantidad disponible antes de registrar.";
            return Page();
        }

        try
        {
            var mensaje = await servicio.RegistrarInventarioFisicoAsync(
                identidad.Token,
                new InventarioFisicoRegistro
                {
                    IdProducto = IdProducto,
                    IdBodega = IdBodega,
                    CantidadDelInventario = libros,
                    ContadoFisicamente = contado
                },
                ct);

            TempData["MensajeExito"] = string.IsNullOrWhiteSpace(mensaje)
                ? "Registrado correctamente"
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
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Conflict)
        {
            InvalidarConsulta();
            MensajeError = string.IsNullOrWhiteSpace(ex.Message)
                ? "Las existencias cambiaron; debe revisar el conteo"
                : ex.Message;
            return Page();
        }
        catch (HttpRequestException ex)
        {
            if (ex.StatusCode == HttpStatusCode.BadRequest
                && ex.Message.Contains("No hay una existencia", StringComparison.OrdinalIgnoreCase))
            {
                InvalidarConsulta();
            }
            else
            {
                PuedeRegistrar = true;
                PrepararDiferencia(libros);
            }

            MensajeError = string.IsNullOrWhiteSpace(ex.Message)
                ? "No se pudo registrar el inventario físico."
                : ex.Message;
            return Page();
        }
        catch (Exception ex) when (ProductoApiService.EsErrorDeCarga(ex, ct))
        {
            PuedeRegistrar = true;
            PrepararDiferencia(libros);
            MensajeError = "No fue posible completar la operación. Intente nuevamente.";
            return Page();
        }
    }

    private async Task<IActionResult?> ConsultarExistenciaAsync(string token, int idEmpresa, CancellationToken ct)
    {
        try
        {
            var existencia = await servicio.ObtenerExistenciaAsync(
                token, idEmpresa, IdProducto, IdBodega, ct);
            CantidadLibros = CantidadInventario.Texto(existencia.CantidadDisponible);
            DisponibleTexto = CantidadLibros;
            ReservadaTexto = CantidadInventario.Texto(existencia.CantidadReservada);
            Vigente = true;
            PuedeRegistrar = true;
            Contado = null;
            Confirmar = false;
            Diferencia = null;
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
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            InvalidarConsulta();
            MensajeError = string.IsNullOrWhiteSpace(ex.Message)
                ? "No hay una existencia para ese producto y bodega"
                : ex.Message;
            return null;
        }
        catch (HttpRequestException ex)
        {
            InvalidarConsulta();
            MensajeError = string.IsNullOrWhiteSpace(ex.Message)
                ? "No se pudo consultar la existencia."
                : ex.Message;
            return null;
        }
        catch (Exception ex) when (ProductoApiService.EsErrorDeCarga(ex, ct))
        {
            InvalidarConsulta();
            MensajeError = "No fue posible consultar la existencia. Intente nuevamente.";
            return null;
        }
    }

    private void InvalidarConsulta()
    {
        Vigente = false;
        PuedeRegistrar = false;
        CantidadLibros = null;
        DisponibleTexto = null;
        ReservadaTexto = null;
        Contado = null;
        Confirmar = false;
        Diferencia = null;
    }

    private void PrepararDiferencia(decimal libros)
    {
        if (CantidadInventario.TryLeer(Contado, out var contado, out _))
            Diferencia = libros - contado;
    }

    private async Task<IActionResult?> CargarBusquedaAsync(
        string token, int idEmpresa, CancellationToken ct)
    {
        Normalizar();
        try
        {
            var productos = servicio.ObtenerProductosAsync(
                token, idEmpresa, Nombre, Pagina, TamanoPagina, ct);
            var bodegas = servicio.ObtenerBodegasAsync(token, ct);
            await Task.WhenAll(productos, bodegas);

            Productos = productos.Result.Items ?? new List<ProductoCatalogoItem>();
            Total = productos.Result.Total;
            if (productos.Result.Pagina > 0)
                Pagina = productos.Result.Pagina;
            Bodegas = bodegas.Result;

            var elegido = Productos.FirstOrDefault(p => p.IdProducto == IdProducto);
            if (elegido != null)
            {
                NombreProducto = elegido.Nombre;
                CodigoProducto = elegido.Codigo;
            }
            else if (IdProducto > 0)
            {
                try
                {
                    var detalle = await servicio.ObtenerProductoAsync(token, IdProducto, ct);
                    NombreProducto = detalle.Nombre;
                    CodigoProducto = detalle.Codigo;
                }
                catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
                {
                    NombreProducto = null;
                    CodigoProducto = null;
                }
            }

            var bodega = Bodegas.FirstOrDefault(b => b.IdBodega == IdBodega);
            if (bodega != null)
            {
                NombreBodega = string.IsNullOrWhiteSpace(bodega.Codigo)
                    ? bodega.Nombre
                    : $"{bodega.Codigo} - {bodega.Nombre}";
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
            return null;
        }
        catch (Exception ex) when (ProductoApiService.EsErrorDeCarga(ex, ct))
        {
            MensajeError = "No fue posible cargar la consulta. Intente nuevamente.";
            return null;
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
