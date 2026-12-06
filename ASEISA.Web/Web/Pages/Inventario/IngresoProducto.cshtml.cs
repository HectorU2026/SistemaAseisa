using Abstracciones.Modelos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Globalization;
using System.Net;
using System.Security.Claims;
using Web.Servicios;

namespace Web.Pages.Inventario;

[Authorize(Roles = "Administrador,Contador,Comprador")]
public class IngresoProductoModel(ProductoApiService servicio) : PageModel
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

    [BindProperty(SupportsGet=true)]public int? IdOrdenCompra {get;set;}
    [BindProperty]public Guid ClaveOperacion {get;set;}
    [BindProperty]
    public int IdContacto { get; set; }

    [BindProperty]
    public string? FechaEntrega { get; set; }

    [BindProperty]
    public string? TipoOperacion { get; set; }

    [BindProperty]
    public string? CantidadTexto { get; set; }

    [BindProperty]
    public string Estado { get; set; } = "Borrador";

    [BindProperty]
    public string? CotizacionCompra { get; set; }

    [BindProperty]
    public bool Confirmar { get; set; }

    [BindProperty]
    public bool RevisionLista { get; set; }

    [BindProperty]
    public int RevisionProducto { get; set; }

    [BindProperty]
    public int RevisionBodega { get; set; }

    [BindProperty]
    public string? RevisionTipo { get; set; }

    [BindProperty]
    public string? RevisionCantidad { get; set; }

    [BindProperty]
    public string? RevisionEstado { get; set; }

    [BindProperty]
    public string? ExistenciaEstado { get; set; }

    [BindProperty]
    public string? DisponibleTexto { get; set; }

    [BindProperty]
    public string? CodigoProducto { get; set; }

    [BindProperty]
    public string? NombreProducto { get; set; }

    [BindProperty]
    public string? NombreBodega { get; set; }

    [BindProperty]
    public string? NombreContacto { get; set; }

    public IReadOnlyList<ProductoCatalogoItem> Productos { get; private set; } = [];

    public IReadOnlyList<BodegaCatalogoItem> Bodegas { get; private set; } = [];

    public IReadOnlyList<ContactoIngresoItem> Contactos { get; private set; } = [];

    public int Total { get; private set; }

    public string? Efecto { get; private set; }

    public string? MensajeError { get; private set; }

    public int TotalPaginas =>
        TamanoPagina <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(Total / (double)TamanoPagina));

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!PuedeGestionar())
            return Forbid();

        if (string.IsNullOrWhiteSpace(Estado))
            Estado = "Borrador";

        if(IdOrdenCompra.HasValue){ClaveOperacion=Guid.NewGuid();TipoOperacion="recepcion";Estado="Listo";}
        var identidad = Identidad();
        if (identidad.Resultado != null)
            return identidad.Resultado;

        var acceso = await CargarCatalogosAsync(identidad.Token, identidad.IdEmpresa, ct);
        return acceso ?? Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!PuedeGestionar())
            return Forbid();

        var identidad = Identidad();
        if (identidad.Resultado != null)
            return identidad.Resultado;

        var acceso = await CargarCatalogosAsync(identidad.Token, identidad.IdEmpresa, ct);
        if (acceso != null)
            return acceso;
        if (!string.IsNullOrWhiteSpace(MensajeError))
            return Page();

        if (!DatosValidos(out var cantidad, out var fecha, out var error))
        {
            MensajeError = error;
            RevisionLista = false;
            return Page();
        }

        if(IdOrdenCompra.HasValue&&ClaveOperacion==Guid.Empty){MensajeError="Vuelva a abrir la recepción desde la compra antes de registrarla.";return Page();}
        var listo = string.Equals(Estado, "Listo", StringComparison.Ordinal);
        if (listo && (!RevisionCoincide() || !Confirmar))
            return await PrepararConfirmacionAsync(identidad.Token, identidad.IdEmpresa, cantidad, ct);

        if (listo && !Confirmar)
        {
            MensajeError = "Confirme el registro en Listo antes de continuar.";
            return Page();
        }

        try
        {
            var mensaje = await servicio.RegistrarIngresoProductoAsync(
                identidad.Token,
                new IngresoProductoRegistro
                {
                    IdOrdenCompra=IdOrdenCompra,
                    ClaveOperacion=IdOrdenCompra.HasValue?ClaveOperacion:null,
                    IdEmpresa = identidad.IdEmpresa,
                    IdUsuario = identidad.IdUsuario,
                    IdProducto = IdProducto,
                    IdBodega = IdBodega,
                    IdContacto = IdContacto,
                    FechaEntrega = fecha,
                    TipoOperacion = TipoOperacion ?? string.Empty,
                    Cantidad = cantidad,
                    CotizacionCompra = string.IsNullOrWhiteSpace(CotizacionCompra)
                        ? null
                        : CotizacionCompra.Trim(),
                    Estado = Estado
                },
                ct);

            TempData["MensajeExito"] = string.IsNullOrWhiteSpace(mensaje)
                ? "Ingreso de producto registrado con éxito"
                : mensaje;
            return IdOrdenCompra.HasValue?RedirectToPage("/Compras/Detalle",new{Id=IdOrdenCompra.Value}):RedirectToPage("/Inventario/Listado");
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
                ? "No se pudo registrar el ingreso de producto."
                : ex.Message;
            return Page();
        }
        catch (Exception ex) when (ProductoApiService.EsErrorDeCarga(ex, ct))
        {
            MensajeError = "No fue posible completar la operación. Intente nuevamente.";
            return Page();
        }
    }

    private async Task<IActionResult> PrepararConfirmacionAsync(
        string token, int idEmpresa, decimal cantidad, CancellationToken ct)
    {
        try
        {
            var existencia = await servicio.ConsultarExistenciaAsync(
                token, idEmpresa, IdProducto, IdBodega, ct, permitirSinExistencia: true);
            ExistenciaEstado = existencia is null ? "inexistente" : "encontrada";
            DisponibleTexto = existencia is null ? null : CantidadInventario.Texto(existencia.CantidadDisponible);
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
            ExistenciaEstado = null;
            DisponibleTexto = null;
            RevisionLista = false;
            MensajeError = string.IsNullOrWhiteSpace(ex.Message)
                ? "No se pudo consultar la existencia. No se registró el ingreso."
                : ex.Message;
            return Page();
        }
        catch (Exception ex) when (ProductoApiService.EsErrorDeCarga(ex, ct))
        {
            ExistenciaEstado = null;
            DisponibleTexto = null;
            RevisionLista = false;
            MensajeError = "No fue posible consultar la existencia. No se registró el ingreso.";
            return Page();
        }

        RevisionLista = true;
        RevisionProducto = IdProducto;
        RevisionBodega = IdBodega;
        RevisionTipo = TipoOperacion;
        RevisionCantidad = CantidadInventario.Texto(cantidad);
        CantidadTexto = RevisionCantidad;
        RevisionEstado = Estado;
        Confirmar = false;
        Efecto = DescribirEfecto(cantidad);
        QuitarRevisionDelModelState();
        return Page();
    }

    private void QuitarRevisionDelModelState()
    {
        ModelState.Remove(nameof(RevisionLista));
        ModelState.Remove(nameof(RevisionProducto));
        ModelState.Remove(nameof(RevisionBodega));
        ModelState.Remove(nameof(RevisionTipo));
        ModelState.Remove(nameof(RevisionCantidad));
        ModelState.Remove(nameof(RevisionEstado));
        ModelState.Remove(nameof(ExistenciaEstado));
        ModelState.Remove(nameof(DisponibleTexto));
        ModelState.Remove(nameof(CantidadTexto));
        ModelState.Remove(nameof(Confirmar));
    }

    private bool DatosValidos(out decimal cantidad, out DateTime fecha, out string? error)
    {
        cantidad = 0;
        fecha = default;
        error = null;
        TipoOperacion = TipoOperacion?.Trim();
        Estado = string.IsNullOrWhiteSpace(Estado) ? "Borrador" : Estado.Trim();
        CotizacionCompra = string.IsNullOrWhiteSpace(CotizacionCompra) ? null : CotizacionCompra.Trim();

        if (IdProducto <= 0 || IdBodega <= 0 || IdContacto <= 0
            || string.IsNullOrWhiteSpace(FechaEntrega)
            || !Contactos.Any(c => c.IdContacto == IdContacto)
            || !Bodegas.Any(b => b.IdBodega == IdBodega))
        {
            error = "Complete todos los campos primero";
            return false;
        }

        if (TipoOperacion is not ("recepcion" or "entrega")
            || Estado is not ("Borrador" or "Listo"))
        {
            error = "Tipo de operación o estado no permitido";
            return false;
        }

        if (!DateTime.TryParseExact(
                FechaEntrega,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out fecha))
        {
            error = "Complete todos los campos primero";
            return false;
        }

        if (CotizacionCompra != null && CotizacionCompra.Length > 50)
        {
            error = "La cotización de compra admite como máximo 50 caracteres.";
            return false;
        }

        return CantidadInventario.TryLeer(CantidadTexto, out cantidad, out error);
    }

    private bool RevisionCoincide() =>
        RevisionLista
        && RevisionProducto == IdProducto
        && RevisionBodega == IdBodega
        && string.Equals(RevisionTipo, TipoOperacion, StringComparison.Ordinal)
        && string.Equals(RevisionCantidad, CantidadTexto?.Trim(), StringComparison.Ordinal)
        && string.Equals(RevisionEstado, Estado, StringComparison.Ordinal);

    private string DescribirEfecto(decimal cantidad)
    {
        if (string.Equals(Estado, "Borrador", StringComparison.Ordinal))
            return "Borrador: no modifica las existencias.";

        var recepcion = string.Equals(TipoOperacion, "recepcion", StringComparison.Ordinal);
        if (recepcion && ExistenciaEstado == "inexistente")
            return "Recepción en Listo: crea la existencia con esta cantidad y deja la reservada en cero.";

        if (recepcion)
            return "Recepción en Listo: suma la cantidad a la disponible. La reservada no cambia.";

        if (ExistenciaEstado == "inexistente")
            return "Entrega en Listo: no hay una fila de existencia. El API rechazará la operación.";

        if (CantidadInventario.TryLeer(DisponibleTexto, out var disponible, out _) && disponible < cantidad)
            return "Entrega en Listo: la disponible no alcanza. El API rechazará la operación.";

        return "Entrega en Listo: resta la cantidad de la disponible. La reservada no cambia.";
    }

    private async Task<IActionResult?> CargarCatalogosAsync(string token, int idEmpresa, CancellationToken ct)
    {
        Normalizar();
        try
        {
            var productos = servicio.ObtenerProductosAsync(token, idEmpresa, Nombre, Pagina, TamanoPagina, ct);
            var bodegas = servicio.ObtenerBodegasAsync(token, ct);
            var contactos = servicio.ObtenerContactosIngresoAsync(token, ct);
            await Task.WhenAll(productos, bodegas, contactos);

            Productos = productos.Result.Items ?? new List<ProductoCatalogoItem>();
            Total = productos.Result.Total;
            if (productos.Result.Pagina > 0)
                Pagina = productos.Result.Pagina;
            Bodegas = bodegas.Result;
            Contactos = contactos.Result;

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

            var contacto = Contactos.FirstOrDefault(c => c.IdContacto == IdContacto);
            if (contacto != null)
                NombreContacto = $"{contacto.Nombre} ({contacto.RolContacto})";

            if (RevisionLista)
                Efecto = CantidadInventario.TryLeer(CantidadTexto, out var cantidad, out _)
                    ? DescribirEfecto(cantidad)
                    : null;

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

    private (IActionResult? Resultado, string Token, int IdEmpresa, int IdUsuario) Identidad()
    {
        var token = User.FindFirst("Token")?.Value;
        if (string.IsNullOrWhiteSpace(token))
            return (RedirectToPage("/Seguridad/Login"), string.Empty, 0, 0);

        var empresa = User.FindFirst("Empresa")?.Value;
        var usuario = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(empresa, out var idEmpresa) || idEmpresa <= 0
            || !int.TryParse(usuario, out var idUsuario) || idUsuario <= 0)
        {
            return (RedirectToPage("/Seguridad/Login"), string.Empty, 0, 0);
        }

        return (null, token, idEmpresa, idUsuario);
    }
}
