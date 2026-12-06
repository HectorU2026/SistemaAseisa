using Abstracciones.Modelos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net;
using Web.Servicios;

namespace Web.Pages.Inventario;

[Authorize(Roles = "Administrador,Contador,Comprador")]
public class EditarModel(ProductoApiService servicio) : PageModel, IProductoFormularioPagina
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

    public bool EsEdicion => true;
    public bool PuedeEnviar { get; private set; }
    public bool ProductoEncontrado { get; private set; }
    public string? MensajeBloqueo { get; private set; }
    public string? CodigoVisible { get; private set; }
    public IReadOnlyList<ProductoExistenciaDetalle> Existencias { get; private set; } = [];
    public IReadOnlyList<BodegaCatalogoItem> Bodegas { get; private set; } = [];
    public IReadOnlyList<EstadoProductoItem> Estados { get; private set; } = [];
    public IReadOnlyList<CuentaProductoItem> CuentasIngreso { get; private set; } = [];
    public IReadOnlyList<CuentaProductoItem> CuentasGasto { get; private set; } = [];
    public string? MensajeError { get; private set; }
    private IActionResult? Acceso { get; set; }

    public async Task<IActionResult> OnGetAsync(int idProducto, CancellationToken ct)
    {
        NormalizarFiltros();
        var identidad = Identidad();
        if (identidad.Resultado != null)
            return identidad.Resultado;

        var producto = await ObtenerProductoAsync(identidad.Token, idProducto, ct);
        if (Acceso != null)
            return Acceso;
        if (producto == null)
            return Page();

        Precargar(producto);
        await CargarCatalogosAsync(identidad.Token, producto, ct);
        if (Acceso != null)
            return Acceso;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int idProducto, CancellationToken ct)
    {
        NormalizarFiltros();
        var identidad = Identidad();
        if (identidad.Resultado != null)
            return identidad.Resultado;

        Formulario.IdProducto = idProducto;
        var producto = await ObtenerProductoAsync(identidad.Token, idProducto, ct);
        if (Acceso != null)
            return Acceso;
        if (producto == null)
            return Page();

        CodigoVisible = producto.Codigo;
        await CargarCatalogosAsync(identidad.Token, producto, ct);
        if (Acceso != null)
            return Acceso;
        if (!string.IsNullOrWhiteSpace(MensajeError) || !PuedeEnviar)
            return Page();

        if (!ProductoEntrada.TryCrear(
                Formulario,
                true,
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
            var mensaje = await servicio.EditarProductoAsync(identidad.Token, solicitud!, ct);
            TempData["MensajeExito"] = string.IsNullOrWhiteSpace(mensaje)
                ? "Producto editado con éxito"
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
                ? "No se pudo editar el producto."
                : ex.Message;
            return Page();
        }
        catch (Exception ex) when (ProductoApiService.EsErrorDeCarga(ex, ct))
        {
            MensajeError = "No fue posible completar la operación. Intente nuevamente.";
            return Page();
        }
    }

    private void Precargar(ProductoDetalle producto)
    {
        CodigoVisible = producto.Codigo;
        Formulario = new ProductoFormulario
        {
            IdProducto = producto.IdProducto,
            Nombre = producto.Nombre,
            Descripcion = producto.Descripcion,
            TipoProducto = producto.TipoProducto,
            PoliticaFacturacion = producto.PoliticaFacturacion,
            PrecioVenta = ProductoEntrada.Texto(producto.PrecioVenta, 2),
            IdImpuestoVenta=producto.IdImpuestoVenta,IdImpuestoCompra=producto.IdImpuestoCompra,
            PorcentajeImpuestoVenta = ProductoEntrada.Texto(producto.PorcentajeImpuestoVenta, 4),
            CostoPromedio = ProductoEntrada.Texto(producto.CostoPromedio, 4),
            PorcentajeImpuestoCompra = ProductoEntrada.Texto(producto.PorcentajeImpuestoCompra, 4),
            Peso = ProductoEntrada.Texto(producto.Peso, 4),
            Volumen = ProductoEntrada.Texto(producto.Volumen, 4),
            TiempoEntrega = producto.TiempoEntrega.ToString(System.Globalization.CultureInfo.InvariantCulture),
            IdCuentaIngreso = producto.IdCuentaIngreso,
            IdCuentaGasto = producto.IdCuentaGasto,
            IdEstado = producto.IdEstado,
            IdBodega = producto.Existencias.Count == 1 ? producto.Existencias[0].IdBodega : 0
        };
    }

    private async Task<ProductoDetalle?> ObtenerProductoAsync(
        string token, int idProducto, CancellationToken ct)
    {
        if (idProducto <= 0)
        {
            MensajeError = "El producto no existe";
            return null;
        }

        try
        {
            var producto = await servicio.ObtenerProductoAsync(token, idProducto, ct);
            ProductoEncontrado = true;
            Existencias = producto.Existencias ?? new List<ProductoExistenciaDetalle>();
            return producto;
        }
        catch (UnauthorizedAccessException)
        {
            Acceso = RedirectToPage("/Seguridad/Login");
            return null;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
        {
            Acceso = RedirectToPage("/Seguridad/Login");
            return null;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Forbidden)
        {
            Acceso = Forbid();
            return null;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            MensajeError = string.IsNullOrWhiteSpace(ex.Message)
                ? "El producto no existe"
                : ex.Message;
            return null;
        }
        catch (HttpRequestException ex)
        {
            MensajeError = string.IsNullOrWhiteSpace(ex.Message)
                ? "No se pudo consultar el producto."
                : ex.Message;
            return null;
        }
        catch (Exception ex) when (ProductoApiService.EsErrorDeCarga(ex, ct))
        {
            MensajeError = "No fue posible cargar el producto. Intente nuevamente.";
            return null;
        }
    }

    private async Task CargarCatalogosAsync(
        string token, ProductoDetalle producto, CancellationToken ct)
    {
        try
        {
            Impuestos=await servicio.ObtenerImpuestosAsync(token,ct);
            var bodegas = servicio.ObtenerBodegasAsync(token, ct);
            var estados = servicio.ObtenerEstadosAsync(token, ct);
            var cuentas = servicio.ObtenerCuentasAsync(token, ct);
            await Task.WhenAll(bodegas, estados, cuentas);

            var opcionesBodega = ProductoEntrada.BodegasActivas(bodegas.Result);
            var ingreso = cuentas.Result.ToList();
            var gasto = cuentas.Result.ToList();
            ProductoEntrada.AsegurarCuenta(ingreso, producto.IdCuentaIngreso, producto.CuentaIngreso);
            ProductoEntrada.AsegurarCuenta(gasto, producto.IdCuentaGasto, producto.CuentaGasto);

            var bloqueo = ProductoEntrada.MensajeExistencias(producto.Existencias.Count);
            if (producto.Existencias.Count == 1)
            {
                var actual = producto.Existencias[0];
                ProductoEntrada.AsegurarBodega(opcionesBodega, actual.IdBodega, actual.Bodega);
            }

            Bodegas = opcionesBodega;
            Estados = estados.Result;
            CuentasIngreso = ingreso;
            CuentasGasto = gasto;
            MensajeBloqueo = bloqueo;
            PuedeEnviar = bloqueo == null
                && opcionesBodega.Count > 0
                && Estados.Count > 0
                && ingreso.Count > 0
                && gasto.Count > 0;

            if (PuedeEnviar)
                return;

            MensajeBloqueo ??= opcionesBodega.Count == 0
                ? "No hay bodegas activas para editar el producto."
                : ingreso.Count == 0 || gasto.Count == 0
                    ? "No hay cuentas contables activas para editar el producto."
                    : "No hay estados disponibles para editar el producto.";
        }
        catch (Exception ex) when (ProductoApiService.EsErrorDeCarga(ex, ct) || ex is HttpRequestException)
        {
            PuedeEnviar = false;
            if (ex is UnauthorizedAccessException
                || (ex is HttpRequestException httpAcceso && httpAcceso.StatusCode == HttpStatusCode.Unauthorized))
            {
                Acceso = RedirectToPage("/Seguridad/Login");
                return;
            }

            if (ex is HttpRequestException prohibido && prohibido.StatusCode == HttpStatusCode.Forbidden)
            {
                Acceso = Forbid();
                return;
            }

            if (string.IsNullOrWhiteSpace(MensajeError))
            {
                MensajeError = ex is HttpRequestException http && !string.IsNullOrWhiteSpace(http.Message)
                    ? http.Message
                    : "No fue posible cargar los catálogos. Intente nuevamente.";
            }
        }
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
