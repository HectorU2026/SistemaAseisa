using Abstracciones.Interfaces.Reglas;
using Abstracciones.Modelos;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Web.Servicios;

public class ProductoApiService(HttpClient cliente, IConfiguracion configuracion)
{
    public async Task<List<ImpuestoContable>> ObtenerImpuestosAsync(string token,CancellationToken ct){
        var url=configuracion.ObtenerValor("ApiEndPoints:UrlBase").TrimEnd('/')+"/Producto/impuestos";
        using var req=new HttpRequestMessage(HttpMethod.Get,url);req.Headers.Authorization=new AuthenticationHeaderValue("Bearer",token);
        using var res=await cliente.SendAsync(req,ct);res.EnsureSuccessStatusCode();return await res.Content.ReadFromJsonAsync<List<ImpuestoContable>>(cancellationToken:ct)??throw new InvalidOperationException("Catálogo de impuestos inválido.");
    }
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<ProductoCatalogoRespuesta> ObtenerProductosAsync(
        string token,
        int idEmpresa,
        string? nombre,
        int pagina,
        int tamanoPagina,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new UnauthorizedAccessException(
                "No se encontró el token de autenticación.");
        }

        var endpoint = configuracion.ObtenerMetodo("ApiEndPoints", "ObtenerProductos");
        var consulta = new List<string>
        {
            $"idEmpresa={idEmpresa}",
            $"pagina={pagina}",
            $"tamanoPagina={tamanoPagina}"
        };

        if (!string.IsNullOrWhiteSpace(nombre))
        {
            consulta.Add($"nombre={Uri.EscapeDataString(nombre.Trim())}");
        }

        using var solicitud = new HttpRequestMessage(
            HttpMethod.Get,
            $"{endpoint}?{string.Join("&", consulta)}");

        solicitud.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        using var respuesta = await cliente.SendAsync(solicitud, ct);

        if (respuesta.StatusCode == HttpStatusCode.BadRequest)
        {
            var texto = await ASEISA.Errores.MensajesErrores.Leer(respuesta,ct);
            throw new HttpRequestException(
                string.IsNullOrWhiteSpace(texto)
                    ? "No se pudo consultar los productos."
                    : texto,
                null,
                HttpStatusCode.BadRequest);
        }

        if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new HttpRequestException(
                "La sesión no está autorizada para consultar productos.",
                null,
                HttpStatusCode.Unauthorized);
        }

        if (respuesta.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpRequestException(
                "No tiene permisos para consultar productos.",
                null,
                HttpStatusCode.Forbidden);
        }

        respuesta.EnsureSuccessStatusCode();

        var resultado = await respuesta.Content
            .ReadFromJsonAsync<ProductoCatalogoRespuesta>(Json, ct);

        if (resultado == null)
        {
            throw new InvalidOperationException(
                "La API no devolvió el catálogo de productos.");
        }

        resultado.Items ??= new List<ProductoCatalogoItem>();
        return resultado;
    }

    public Task<IReadOnlyList<BodegaCatalogoItem>> ObtenerBodegasAsync(
        string token, CancellationToken ct) =>
        ObtenerListaAsync<BodegaCatalogoItem>(
            token, "ObtenerBodegas", "No se pudieron consultar las bodegas.", ct);

    public Task<IReadOnlyList<EstadoProductoItem>> ObtenerEstadosAsync(
        string token, CancellationToken ct) =>
        ObtenerListaAsync<EstadoProductoItem>(
            token, "ObtenerEstadosProducto", "No se pudieron consultar los estados.", ct);

    public Task<IReadOnlyList<CuentaProductoItem>> ObtenerCuentasAsync(
        string token, CancellationToken ct) =>
        ObtenerListaAsync<CuentaProductoItem>(
            token, "ObtenerCuentasProducto", "No se pudieron consultar las cuentas.", ct);

    public async Task<ProductoDetalle> ObtenerProductoAsync(
        string token, int idProducto, CancellationToken ct)
    {
        ValidarToken(token);
        var endpoint = configuracion.ObtenerMetodo("ApiEndPoints", "ObtenerProducto");
        using var solicitud = Crear(HttpMethod.Get, $"{endpoint}/{idProducto}", token);
        using var respuesta = await cliente.SendAsync(solicitud, ct);
        await LanzarSiErrorAsync(respuesta, "No se pudo consultar el producto.", ct);

        var producto = await respuesta.Content.ReadFromJsonAsync<ProductoDetalle>(Json, ct);
        if (producto == null)
        {
            throw new InvalidOperationException("La API no devolvió el producto.");
        }

        producto.Existencias ??= new List<ProductoExistenciaDetalle>();
        return producto;
    }

    public Task<string> RegistrarProductoAsync(
        string token, ProductoEscritura producto, CancellationToken ct) =>
        EnviarEscrituraAsync(token, HttpMethod.Post, "RegistrarProducto", producto, ct);

    public Task<string> EditarProductoAsync(
        string token, ProductoEscritura producto, CancellationToken ct) =>
        EnviarEscrituraAsync(token, HttpMethod.Post, "EditarProducto", producto, ct);

    public Task<string> InhabilitarProductoAsync(
        string token, int idProducto, CancellationToken ct) =>
        EnviarEscrituraAsync(
            token,
            HttpMethod.Post,
            "InhabilitarProducto",
            new { idProducto },
            ct);

    public Task<string> RegistrarBodegaAsync(
        string token, BodegaRegistro bodega, CancellationToken ct) =>
        EnviarEscrituraAsync(token, HttpMethod.Post, "RegistrarBodega", bodega, ct);

    public Task<IReadOnlyList<ContactoIngresoItem>> ObtenerContactosIngresoAsync(
        string token, CancellationToken ct) =>
        ObtenerListaAsync<ContactoIngresoItem>(
            token, "ObtenerContactosIngreso", "No se pudieron consultar los contactos.", ct);

    public Task<string> RegistrarInventarioFisicoAsync(
        string token, InventarioFisicoRegistro inventario, CancellationToken ct) =>
        EnviarEscrituraAsync(token, HttpMethod.Post, "RegistrarInventarioFisico", inventario, ct);

    public async Task<IngresoProductoListadoRespuesta> ObtenerIngresosProductoAsync(
        string token,
        string? busqueda,
        int? idBodega,
        string? tipoOperacion,
        string? estado,
        DateTime? fechaEntregaDesde,
        DateTime? fechaEntregaHasta,
        int pagina,
        int tamanoPagina,
        CancellationToken ct)
    {
        ValidarToken(token);
        var endpoint = configuracion.ObtenerMetodo("ApiEndPoints", "ObtenerIngresosProducto");
        var consulta = new List<string>
        {
            $"pagina={pagina}",
            $"tamanoPagina={tamanoPagina}"
        };

        if (!string.IsNullOrWhiteSpace(busqueda))
            consulta.Add($"busqueda={Uri.EscapeDataString(busqueda.Trim())}");

        if (idBodega is > 0)
            consulta.Add($"idBodega={idBodega.Value}");

        if (!string.IsNullOrWhiteSpace(tipoOperacion))
            consulta.Add($"tipoOperacion={Uri.EscapeDataString(tipoOperacion.Trim())}");

        if (!string.IsNullOrWhiteSpace(estado))
            consulta.Add($"estado={Uri.EscapeDataString(estado.Trim())}");

        if (fechaEntregaDesde.HasValue)
            consulta.Add($"fechaEntregaDesde={fechaEntregaDesde.Value:yyyy-MM-dd}");

        if (fechaEntregaHasta.HasValue)
            consulta.Add($"fechaEntregaHasta={fechaEntregaHasta.Value:yyyy-MM-dd}");

        using var solicitud = Crear(HttpMethod.Get, $"{endpoint}?{string.Join("&", consulta)}", token);
        using var respuesta = await cliente.SendAsync(solicitud, ct);
        await LanzarSiErrorAsync(respuesta, "No se pudo consultar el historial de ingresos.", ct);

        var resultado = await respuesta.Content
            .ReadFromJsonAsync<IngresoProductoListadoRespuesta>(Json, ct);

        if (resultado == null)
        {
            throw new InvalidOperationException(
                "La API no devolvió el historial de ingresos.");
        }

        resultado.Items ??= [];
        return resultado;
    }

    public async Task<IngresoProductoDetalle> ObtenerIngresoProductoAsync(
        string token, int idIngresoProducto, CancellationToken ct)
    {
        ValidarToken(token);
        var endpoint = configuracion.ObtenerMetodo("ApiEndPoints", "ObtenerIngresoProducto");
        using var solicitud = Crear(HttpMethod.Get, $"{endpoint}/{idIngresoProducto}", token);
        using var respuesta = await cliente.SendAsync(solicitud, ct);
        await LanzarSiErrorAsync(respuesta, "No se pudo consultar el ingreso de producto.", ct);

        var detalle = await respuesta.Content.ReadFromJsonAsync<IngresoProductoDetalle>(Json, ct);
        if (detalle == null)
        {
            throw new InvalidOperationException("La API no devolvió el ingreso de producto.");
        }

        return detalle;
    }

    public async Task<string> ConfirmarIngresoProductoAsync(
        string token, int idIngresoProducto, CancellationToken ct)
    {
        ValidarToken(token);
        var endpoint = configuracion.ObtenerMetodo("ApiEndPoints", "ConfirmarIngresoProducto");
        using var solicitud = Crear(HttpMethod.Post, $"{endpoint}/{idIngresoProducto}", token);
        using var respuesta = await cliente.SendAsync(solicitud, ct);
        await LanzarSiErrorAsync(respuesta, "No se pudo confirmar el ingreso de producto.", ct);
        return await LeerTextoAsync(respuesta, ct);
    }

    public Task<string> RegistrarIngresoProductoAsync(
        string token, IngresoProductoRegistro ingreso, CancellationToken ct) =>
        EnviarEscrituraAsync(token, HttpMethod.Post, "RegistrarIngresoProducto", ingreso, ct);

    public async Task<ExistenciaConsulta> ObtenerExistenciaAsync(
        string token,
        int idEmpresa,
        int idProducto,
        int idBodega,
        CancellationToken ct) =>
        await ConsultarExistenciaAsync(token, idEmpresa, idProducto, idBodega, ct)
        ?? throw new InvalidOperationException("La API no devolvió la existencia.");

    public async Task<ExistenciaConsulta?> ConsultarExistenciaAsync(
        string token,
        int idEmpresa,
        int idProducto,
        int idBodega,
        CancellationToken ct,
        bool permitirSinExistencia = false)
    {
        ValidarToken(token);
        var endpoint = configuracion.ObtenerMetodo("ApiEndPoints", "ObtenerExistencia");
        var ruta = $"{endpoint}?idEmpresa={idEmpresa}&idProducto={idProducto}&idBodega={idBodega}";
        if (permitirSinExistencia)
            ruta += "&permitirSinExistencia=true";

        using var solicitud = Crear(HttpMethod.Get, ruta, token);
        using var respuesta = await cliente.SendAsync(solicitud, ct);
        await LanzarSiErrorAsync(respuesta, "No se pudo consultar la existencia.", ct);
        if (permitirSinExistencia && respuesta.StatusCode == HttpStatusCode.NoContent)
            return null;

        var existencia = await respuesta.Content.ReadFromJsonAsync<ExistenciaConsulta>(Json, ct);
        if (existencia == null)
        {
            throw new InvalidOperationException("La API no devolvió la existencia.");
        }

        return existencia;
    }

    public static bool EsErrorDeCarga(Exception ex, CancellationToken ct) =>
        ex is HttpRequestException or JsonException or InvalidOperationException
        || (ex is OperationCanceledException && !ct.IsCancellationRequested);

    private async Task<IReadOnlyList<T>> ObtenerListaAsync<T>(
        string token,
        string metodo,
        string mensajePredeterminado,
        CancellationToken ct)
    {
        ValidarToken(token);
        var endpoint = configuracion.ObtenerMetodo("ApiEndPoints", metodo);
        using var solicitud = Crear(HttpMethod.Get, endpoint, token);
        using var respuesta = await cliente.SendAsync(solicitud, ct);
        await LanzarSiErrorAsync(respuesta, mensajePredeterminado, ct);

        var lista = await respuesta.Content.ReadFromJsonAsync<List<T>>(Json, ct);
        return lista ?? new List<T>();
    }

    private async Task<string> EnviarEscrituraAsync(
        string token,
        HttpMethod metodoHttp,
        string metodo,
        object cuerpo,
        CancellationToken ct)
    {
        ValidarToken(token);
        var endpoint = configuracion.ObtenerMetodo("ApiEndPoints", metodo);
        using var solicitud = Crear(metodoHttp, endpoint, token);
        solicitud.Content = JsonContent.Create(cuerpo, options: JsonEscritura);
        using var respuesta = await cliente.SendAsync(solicitud, ct);
        await LanzarSiErrorAsync(respuesta, "No se pudo completar la operación.", ct);
        return await LeerTextoAsync(respuesta, ct);
    }

    private static void ValidarToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new UnauthorizedAccessException(
                "No se encontró el token de autenticación.");
        }
    }

    private static HttpRequestMessage Crear(HttpMethod metodo, string? ruta, string token)
    {
        var solicitud = new HttpRequestMessage(metodo, ruta);
        solicitud.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
        return solicitud;
    }

    private static async Task LanzarSiErrorAsync(
        HttpResponseMessage respuesta,
        string mensajePredeterminado,
        CancellationToken ct)
    {
        if (respuesta.IsSuccessStatusCode)
            return;

        var texto = await LeerTextoAsync(respuesta, ct);
        var mensaje = MensajeDeError(texto, mensajePredeterminado);

        if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
            mensaje = "La sesión no está autorizada para esta operación.";

        if (respuesta.StatusCode == HttpStatusCode.Forbidden)
            mensaje = "No tiene permisos para esta operación.";

        throw new HttpRequestException(mensaje, null, respuesta.StatusCode);
    }

    private static string MensajeDeError(string texto, string mensajePredeterminado)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return mensajePredeterminado;

        var recortado = texto.Trim();
        if (!recortado.StartsWith('{'))
            return recortado;

        try
        {
            using var json = JsonDocument.Parse(recortado);
            if (json.RootElement.ValueKind != JsonValueKind.Object)
                return mensajePredeterminado;

            if (PropiedadTexto(json.RootElement, "mensaje", out var mensaje))
                return mensaje;

            if (PropiedadTexto(json.RootElement, "detail", out var detalle))
                return detalle;
        }
        catch (JsonException)
        {
            return mensajePredeterminado;
        }

        return mensajePredeterminado;
    }

    private static bool PropiedadTexto(JsonElement objeto, string nombre, out string valor)
    {
        foreach (var propiedad in objeto.EnumerateObject())
        {
            if (!propiedad.Name.Equals(nombre, StringComparison.OrdinalIgnoreCase))
                continue;

            if (propiedad.Value.ValueKind == JsonValueKind.String)
            {
                var texto = propiedad.Value.GetString()?.Trim();
                if (!string.IsNullOrWhiteSpace(texto))
                {
                    valor = texto;
                    return true;
                }
            }

            break;
        }

        valor = string.Empty;
        return false;
    }

    private static async Task<string> LeerTextoAsync(
        HttpResponseMessage respuesta, CancellationToken ct)
    {
        var texto = (await respuesta.Content.ReadAsStringAsync(ct)).Trim();
        if (texto.Length >= 2 && texto[0] == '"' && texto[^1] == '"')
        {
            try
            {
                return JsonSerializer.Deserialize<string>(texto) ?? texto;
            }
            catch (JsonException)
            {
                return texto.Trim('"');
            }
        }

        return texto;
    }

    private static readonly JsonSerializerOptions JsonEscritura = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };
}
