using Abstracciones.Modelos;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Web.Pages.Inventario;

public class ProductoFormulario
{
    public string? Codigo { get; set; }
    public string? Nombre { get; set; }
    public string? Descripcion { get; set; }
    public string? TipoProducto { get; set; }
    public string? PoliticaFacturacion { get; set; }
    public string? PrecioVenta { get; set; }
    public int? IdImpuestoVenta {get;set;}
    public int? IdImpuestoCompra {get;set;}
    public string? PorcentajeImpuestoVenta { get; set; }
    public string? CostoPromedio { get; set; }
    public string? PorcentajeImpuestoCompra { get; set; }
    public string? Peso { get; set; }
    public string? Volumen { get; set; }
    public string? TiempoEntrega { get; set; }
    public string? Cantidad { get; set; }
    public int IdCuentaIngreso { get; set; }
    public int IdCuentaGasto { get; set; }
    public int IdBodega { get; set; }
    public int IdEstado { get; set; }
    public int IdProducto { get; set; }
}

public interface IProductoFormularioPagina
{
    IReadOnlyList<ImpuestoContable> Impuestos {get;}
    ProductoFormulario Formulario { get; }
    bool EsEdicion { get; }
    bool PuedeEnviar { get; }
    string? MensajeBloqueo { get; }
    string? CodigoVisible { get; }
    IReadOnlyList<ProductoExistenciaDetalle> Existencias { get; }
    IReadOnlyList<BodegaCatalogoItem> Bodegas { get; }
    IReadOnlyList<EstadoProductoItem> Estados { get; }
    IReadOnlyList<CuentaProductoItem> CuentasIngreso { get; }
    IReadOnlyList<CuentaProductoItem> CuentasGasto { get; }
    string? Nombre { get; }
    int Pagina { get; }
    int TamanoPagina { get; }
}

public static class ProductoEntrada
{
    private static readonly Dictionary<string, string> Tipos = new(StringComparer.OrdinalIgnoreCase)
    {
        ["bienes"] = "bienes",
        ["servicios"] = "servicios",
        ["combo"] = "combo"
    };

    private static readonly Dictionary<string, string> Politicas = new(StringComparer.OrdinalIgnoreCase)
    {
        ["cantidad ordenada"] = "cantidad ordenada",
        ["cantidad entregada"] = "cantidad entregada"
    };

    public static bool EsActivo(string? estado) =>
        string.Equals(estado?.Trim(), "Activo", StringComparison.OrdinalIgnoreCase);

    public static bool EsInactivo(string? estado) =>
        string.Equals(estado?.Trim(), "Inactivo", StringComparison.OrdinalIgnoreCase);

    public static string Texto(decimal? valor, int decimales)
    {
        if (!valor.HasValue)
            return string.Empty;

        var formato = decimales <= 0 ? "0" : "0." + new string('#', decimales);
        return valor.Value.ToString(formato, CultureInfo.InvariantCulture);
    }

    public static List<BodegaCatalogoItem> BodegasActivas(IReadOnlyList<BodegaCatalogoItem> bodegas) =>
        bodegas.Where(b => EsActivo(b.Estado)).ToList();

    public static void AsegurarBodega(
        List<BodegaCatalogoItem> bodegas, int idBodega, string nombre)
    {
        if (idBodega <= 0 || bodegas.Any(b => b.IdBodega == idBodega))
            return;

        bodegas.Insert(0, new BodegaCatalogoItem
        {
            IdBodega = idBodega,
            Nombre = string.IsNullOrWhiteSpace(nombre) ? "Bodega actual" : nombre.Trim()
        });
    }

    public static void AsegurarCuenta(
        List<CuentaProductoItem> cuentas, int idCuenta, string nombre)
    {
        if (idCuenta <= 0 || cuentas.Any(c => c.IdCuentaContable == idCuenta))
            return;

        cuentas.Insert(0, new CuentaProductoItem
        {
            IdCuentaContable = idCuenta,
            NombreCompleto = string.IsNullOrWhiteSpace(nombre) ? "Cuenta actual" : nombre.Trim()
        });
    }

    public static string? MensajeExistencias(int cantidad) => cantidad switch
    {
        0 => "No hay una existencia de origen para cambiar la bodega",
        > 1 => "El cambio de bodega es ambiguo porque el producto tiene existencias en varias bodegas",
        _ => null
    };

    public static bool TryCrear(
        ProductoFormulario formulario,
        bool esEdicion,
        int idEmpresa,
        IEnumerable<int> bodegas,
        IEnumerable<int> estados,
        IEnumerable<int> cuentasIngreso,
        IEnumerable<int> cuentasGasto,
        out ProductoEscritura? solicitud,
        out string? error)
    {
        solicitud = null;
        error = "Complete todos los campos primero";

        var codigo = formulario.Codigo?.Trim();
        var nombre = formulario.Nombre?.Trim();
        var descripcion = formulario.Descripcion?.Trim();

        if (!esEdicion && (string.IsNullOrWhiteSpace(codigo) || codigo.Length > 50))
            return false;

        if (string.IsNullOrWhiteSpace(nombre) || nombre.Length > 150)
            return false;

        if (!string.IsNullOrEmpty(descripcion) && descripcion.Length > 300)
            return false;

        if (formulario.TipoProducto == null
            || !Tipos.TryGetValue(formulario.TipoProducto.Trim(), out var tipo))
            return false;

        if (formulario.PoliticaFacturacion == null
            || !Politicas.TryGetValue(formulario.PoliticaFacturacion.Trim(), out var politica))
            return false;

        if (!TryNumero(formulario.PrecioVenta, true, 16, 2, out var precio, out error))
            return false;

        if (!TryNumero(formulario.PorcentajeImpuestoVenta, true, 4, 4, out var impuestoVenta, out error))
            return false;

        if (!TryNumero(formulario.CostoPromedio, true, 14, 4, out var costo, out error))
            return false;

        if (!TryNumero(formulario.PorcentajeImpuestoCompra, true, 4, 4, out var impuestoCompra, out error))
            return false;

        if (!TryNumero(formulario.Peso, false, 14, 4, out var peso, out error))
            return false;

        if (!TryNumero(formulario.Volumen, false, 14, 4, out var volumen, out error))
            return false;

        if (!TryEntero(formulario.TiempoEntrega, out var tiempo, out error))
            return false;

        decimal? cantidad = null;
        if (!esEdicion && !TryNumero(formulario.Cantidad, true, 14, 4, out cantidad, out error))
            return false;

        if (!Contiene(bodegas, formulario.IdBodega)
            || !Contiene(estados, formulario.IdEstado)
            || !Contiene(cuentasIngreso, formulario.IdCuentaIngreso)
            || !Contiene(cuentasGasto, formulario.IdCuentaGasto))
        {
            error = "Complete todos los campos primero";
            return false;
        }

        solicitud = new ProductoEscritura
        {
            IdEmpresa = idEmpresa,
            IdProducto = esEdicion ? formulario.IdProducto : null,
            Codigo = esEdicion ? null : codigo,
            Nombre = nombre,
            Descripcion = string.IsNullOrWhiteSpace(descripcion) ? null : descripcion,
            TipoProducto = tipo,
            PoliticaFacturacion = politica,
            PrecioVenta = precio,
            IdImpuestoVenta=formulario.IdImpuestoVenta,IdImpuestoCompra=formulario.IdImpuestoCompra,
            PorcentajeImpuestoVenta = impuestoVenta,
            CostoPromedio = costo,
            PorcentajeImpuestoCompra = impuestoCompra,
            Peso = peso,
            Volumen = volumen,
            TiempoEntrega = tiempo,
            Cantidad = cantidad,
            IdCuentaIngreso = formulario.IdCuentaIngreso,
            IdCuentaGasto = formulario.IdCuentaGasto,
            IdBodega = formulario.IdBodega,
            IdEstado = formulario.IdEstado
        };
        error = null;
        return true;
    }

    private static bool Contiene(IEnumerable<int> ids, int id) =>
        id > 0 && ids.Contains(id);

    private static bool TryEntero(string? texto, out int? valor, out string? error)
    {
        valor = null;
        error = null;
        if (string.IsNullOrWhiteSpace(texto))
        {
            error = "Complete todos los campos primero";
            return false;
        }

        var limpio = texto.Trim();
        if (limpio.Contains('-'))
        {
            error = "Debe escribir un número positivo";
            return false;
        }

        if (!Regex.IsMatch(limpio, @"^\d{1,9}$")
            || !int.TryParse(limpio, NumberStyles.None, CultureInfo.InvariantCulture, out var numero))
        {
            error = "Debe escribir un número";
            return false;
        }

        valor = numero;
        return true;
    }

    private static bool TryNumero(
        string? texto,
        bool obligatorio,
        int enteros,
        int decimales,
        out decimal? valor,
        out string? error)
    {
        valor = null;
        error = null;
        if (string.IsNullOrWhiteSpace(texto))
        {
            if (obligatorio)
            {
                error = "Complete todos los campos primero";
                return false;
            }

            return true;
        }

        var limpio = texto.Trim();
        if (limpio.Contains('-'))
        {
            error = "Debe escribir un número positivo";
            return false;
        }

        var patron = $@"^\d{{1,{enteros}}}(\.\d{{1,{decimales}}})?$";
        if (!Regex.IsMatch(limpio, patron)
            || !decimal.TryParse(limpio, NumberStyles.Number, CultureInfo.InvariantCulture, out var numero))
        {
            error = "Debe escribir un número";
            return false;
        }

        valor = numero;
        return true;
    }
}
