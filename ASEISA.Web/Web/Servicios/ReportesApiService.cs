using Abstracciones.Interfaces.Reglas;
using Abstracciones.Modelos;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Web.Servicios;

public class ReportesApiService(HttpClient cliente, IConfiguration configuracion)
{

    public async Task<LibroMayorResponse> ObtenerLibroMayorAsync(
        int idCuentaContable, DateTime fechaInicio, DateTime fechaFin, string token, CancellationToken cancelacion)
    {
        string ruta = $"Reportes/ObtenerLibroMayor?idCuentaContable={idCuentaContable}&fechaInicio={fechaInicio:yyyy-MM-dd}&fechaFin={fechaFin:yyyy-MM-dd}";

        using var respuesta = await EnviarAsync(HttpMethod.Get, ruta, token, cancelacion);

        if (!respuesta.IsSuccessStatusCode)
        {
            if (respuesta.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                var error = await respuesta.Content.ReadAsStringAsync(cancelacion);
                throw new InvalidOperationException(error);
            }
            respuesta.EnsureSuccessStatusCode();
        }

        return await respuesta.Content.ReadFromJsonAsync<LibroMayorResponse>(cancellationToken: cancelacion) ?? new();
    }


    public async Task<FlujoEfectivoResponse> ObtenerFlujoEfectivoAsync(
    DateTime fechaInicio, DateTime fechaFin, bool incluirPendientes, string token, CancellationToken cancelacion)
    {
        string ruta = $"Reportes/ObtenerFlujoEfectivo?fechaInicio={fechaInicio:yyyy-MM-dd}" +
                      $"&fechaFin={fechaFin:yyyy-MM-dd}&incluirPendientes={incluirPendientes.ToString().ToLower()}";

        using var respuesta = await EnviarAsync(HttpMethod.Get, ruta, token, cancelacion);

        if (!respuesta.IsSuccessStatusCode)
        {
            if (respuesta.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                var error = await respuesta.Content.ReadAsStringAsync(cancelacion);
                throw new InvalidOperationException(error);
            }
            respuesta.EnsureSuccessStatusCode();
        }

        return await respuesta.Content.ReadFromJsonAsync<FlujoEfectivoResponse>(cancellationToken: cancelacion) ?? new();
    }



    public async Task<ReporteCuentaPorPagarResponse> ObtenerCuentasPorPagarAsync(
        bool soloVencidas, string token, CancellationToken cancelacion)
    {
        string ruta = $"Reportes/ObtenerReporteCuentaPorPagar?soloVencidas={soloVencidas}";

        using var respuesta = await EnviarAsync(HttpMethod.Get, ruta, token, cancelacion);
        respuesta.EnsureSuccessStatusCode();

        return await respuesta.Content.ReadFromJsonAsync<ReporteCuentaPorPagarResponse>(
            cancellationToken: cancelacion) ?? new();
    }

    public async Task<BalanceGeneralResponse> ObtenerBalanceGeneralAsync(
        DateTime fechaCorte1, DateTime? fechaCorte2, bool incluirSinMovimiento, string token, CancellationToken cancelacion)
    {
        var baseApi = configuracion["ApiEndPoints:UrlBase"]
            ?? throw new InvalidOperationException("No se configuró la URL de la API.");

        var query = $"fechaCorte1={fechaCorte1:yyyy-MM-dd}&incluirSinMovimiento={incluirSinMovimiento.ToString().ToLower()}";
        if (fechaCorte2.HasValue)
            query += $"&fechaCorte2={fechaCorte2.Value:yyyy-MM-dd}";

        var url = $"{baseApi.TrimEnd('/')}/Reportes/ObtenerBalanceGeneral?{query}";

        using var solicitud = new HttpRequestMessage(HttpMethod.Get, url);
        solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var respuesta = await cliente.SendAsync(solicitud, cancelacion);
        respuesta.EnsureSuccessStatusCode();

        return await respuesta.Content.ReadFromJsonAsync<BalanceGeneralResponse>(cancellationToken: cancelacion)
            ?? new BalanceGeneralResponse();
    }

    public async Task<BalanceComprobacionResponse> ObtenerBalanceComprobacionAsync(
    DateTime fechaInicio,
    DateTime fechaFin,
    string? codigoCuentaInicio,
    string? codigoCuentaFin,
    bool incluirSinMovimiento,
    string token,
    CancellationToken ct = default)
    {
        var endpoint = _configuracion.ObtenerMetodo("ApiEndPoints", "ObtenerBalanceComprobacion");

        var query = new List<string>
    {
        $"FechaInicio={fechaInicio:yyyy-MM-dd}",
        $"FechaFin={fechaFin:yyyy-MM-dd}",
        $"IncluirSinMovimiento={incluirSinMovimiento.ToString().ToLower()}"
    };

        if (!string.IsNullOrWhiteSpace(codigoCuentaInicio))
            query.Add($"CodigoCuentaInicio={Uri.EscapeDataString(codigoCuentaInicio.Trim())}");

        if (!string.IsNullOrWhiteSpace(codigoCuentaFin))
            query.Add($"CodigoCuentaFin={Uri.EscapeDataString(codigoCuentaFin.Trim())}");

        var request = new HttpRequestMessage(HttpMethod.Get, $"{endpoint}?{string.Join("&", query)}");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var response = await _httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        var contenido = await response.Content.ReadAsStringAsync(ct);
        return System.Text.Json.JsonSerializer.Deserialize<BalanceComprobacionResponse>(
            contenido,
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new BalanceComprobacionResponse();
    }

    public async Task<ReporteCuentaPorCobrarResponse> ObtenerCuentasPorCobrarAsync(
    int? idCliente,
    bool soloVencidas,
    DateTime? fechaCorte,
    string token,
    CancellationToken ct = default)
    {
        var endpoint = _configuracion.ObtenerMetodo("ApiEndPoints", "ObtenerReporteCuentaPorCobrar");

        var query = new List<string>
    {
        $"SoloVencidas={soloVencidas.ToString().ToLower()}"
    };

        if (idCliente.HasValue && idCliente.Value > 0)
            query.Add($"IdCliente={idCliente.Value}");

        if (fechaCorte.HasValue)
            query.Add($"FechaCorte={fechaCorte.Value:yyyy-MM-dd}");

        var request = new HttpRequestMessage(HttpMethod.Get, $"{endpoint}?{string.Join("&", query)}");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var response = await _httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        var contenido = await response.Content.ReadAsStringAsync(ct);
        return System.Text.Json.JsonSerializer.Deserialize<ReporteCuentaPorCobrarResponse>(
            contenido,
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new ReporteCuentaPorCobrarResponse();
    }


    protected static string ConstruirQueryString(IDictionary<string, string?> parametros)
    {
        var partes = parametros
            .Where(kvp => !string.IsNullOrWhiteSpace(kvp.Value))
            .Select(kvp => $"{Uri.EscapeDataString(kvp.Key)}={Uri.EscapeDataString(kvp.Value!.Trim())}");

        return string.Join("&", partes);
    }


    public async Task<(byte[] Contenido, string NombreArchivo)?> ExportarExcelAsync(
        string tipoReporte, Dictionary<string, string> filtros, string token, CancellationToken cancelacion)
    {
        var baseApi = configuracion["ApiEndPoints:UrlBase"]
            ?? throw new InvalidOperationException("No se configuró la URL de la API.");


        var query = new List<string> { $"reporte={tipoReporte}" };
        foreach (var filtro in filtros)
        {
            if (!string.IsNullOrEmpty(filtro.Value))
                query.Add($"{filtro.Key}={Uri.EscapeDataString(filtro.Value)}");
        }

        var url = $"{baseApi.TrimEnd('/')}/Reportes/ExportarExcel?{string.Join("&", query)}";

        using var solicitud = new HttpRequestMessage(HttpMethod.Get, url);
        solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var respuesta = await cliente.SendAsync(solicitud, cancelacion);

        if (!respuesta.IsSuccessStatusCode)
        {
            if (respuesta.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                var error = await respuesta.Content.ReadAsStringAsync(cancelacion);
                throw new InvalidOperationException(error);
            }
            respuesta.EnsureSuccessStatusCode();
        }

        var contenido = await respuesta.Content.ReadAsByteArrayAsync(cancelacion);
        var nombreArchivo = respuesta.Content.Headers.ContentDisposition?.FileNameStar
                            ?? $"Reporte_{DateTime.Now:yyyyMMdd}.xlsx";

        return (contenido, nombreArchivo);
    }

    public async Task<List<DiccionarioVista>> ObtenerDiccionarioAdHocAsync(string token, CancellationToken cancelacion)
    {
        var baseApi = configuracion["ApiEndPoints:UrlBase"] ?? throw new InvalidOperationException("Falta URL");
        var url = $"{baseApi.TrimEnd('/')}/Reportes/Diccionario";

        using var solicitud = new HttpRequestMessage(HttpMethod.Get, url);
        solicitud.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        using var respuesta = await cliente.SendAsync(solicitud, cancelacion);
        respuesta.EnsureSuccessStatusCode();

        return await respuesta.Content.ReadFromJsonAsync<List<DiccionarioVista>>(cancellationToken: cancelacion) ?? new();
    }


    public async Task<List<Dictionary<string, object>>> EjecutarReporteAdHocAsync(
        AdHocRequest request, string token, CancellationToken cancelacion)
    {
        var baseApi = configuracion["ApiEndPoints:UrlBase"] ?? throw new InvalidOperationException("Falta URL");
        var url = $"{baseApi.TrimEnd('/')}/Reportes/Ejecutar";

        using var solicitud = new HttpRequestMessage(HttpMethod.Post, url);
        solicitud.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        solicitud.Content = JsonContent.Create(request);

        using var respuesta = await cliente.SendAsync(solicitud, cancelacion);

        if (!respuesta.IsSuccessStatusCode)
        {
            var error = await respuesta.Content.ReadAsStringAsync(cancelacion);
            throw new InvalidOperationException(error);
        }

        return await respuesta.Content.ReadFromJsonAsync<List<Dictionary<string, object>>>(cancellationToken: cancelacion) ?? new();
    }


    public async Task<(byte[] Contenido, string NombreArchivo)?> ExportarAdHocAsync(
    AdHocRequest request, string token, CancellationToken cancelacion)
    {
        var baseApi = configuracion["ApiEndPoints:UrlBase"]
            ?? throw new InvalidOperationException("No se configuró la URL de la API.");

        var url = $"{baseApi.TrimEnd('/')}/Reportes/ExportarAdHoc";

        using var solicitud = new HttpRequestMessage(HttpMethod.Post, url);
        solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        solicitud.Content = JsonContent.Create(request);

        using var respuesta = await cliente.SendAsync(solicitud, cancelacion);

        if (!respuesta.IsSuccessStatusCode)
        {
            var error = await respuesta.Content.ReadAsStringAsync(cancelacion);
            throw new InvalidOperationException(string.IsNullOrEmpty(error)
                ? "Error al exportar el reporte."
                : error);
        }

        var contenido = await respuesta.Content.ReadAsByteArrayAsync(cancelacion);
        var nombreArchivo = respuesta.Content.Headers.ContentDisposition?.FileNameStar
                            ?? $"AdHoc_{DateTime.Now:yyyyMMdd}.xlsx";

        return (contenido, nombreArchivo);
    }


    private async Task<HttpResponseMessage> EnviarAsync(HttpMethod metodo, string ruta,
        string token, CancellationToken cancelacion)
    {
        var baseApi = configuracion["ApiEndPoints:UrlBase"]
            ?? throw new InvalidOperationException("No se configuró la URL de la API.");

        using var solicitud = new HttpRequestMessage(metodo, $"{baseApi.TrimEnd('/')}/{ruta.TrimStart('/')}");
        solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await cliente.SendAsync(solicitud, cancelacion);
    }


    public async Task<EstadoResultadosResponse> ObtenerEstadoResultadosAsync(
    DateTime fechaInicio1,
    DateTime fechaFin1,
    DateTime? fechaInicio2,
    DateTime? fechaFin2,
    bool incluirSinMovimiento,
    string token,
    CancellationToken ct = default)
    {
        var endpoint = _configuracion.ObtenerMetodo("ApiEndPoints", "ObtenerEstadoResultados");

        var query = new List<string>
    {
        $"FechaInicio1={fechaInicio1:yyyy-MM-dd}",
        $"FechaFin1={fechaFin1:yyyy-MM-dd}",
        $"IncluirSinMovimiento={incluirSinMovimiento.ToString().ToLower()}"
    };

        if (fechaInicio2.HasValue && fechaFin2.HasValue)
        {
            query.Add($"FechaInicio2={fechaInicio2.Value:yyyy-MM-dd}");
            query.Add($"FechaFin2={fechaFin2.Value:yyyy-MM-dd}");
        }

        var request = new HttpRequestMessage(HttpMethod.Get, $"{endpoint}?{string.Join("&", query)}");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var response = await _httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        var contenido = await response.Content.ReadAsStringAsync(ct);
        return System.Text.Json.JsonSerializer.Deserialize<EstadoResultadosResponse>(
            contenido,
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new EstadoResultadosResponse();
    }

    public static bool EsErrorDeCarga(Exception ex, CancellationToken ct) =>
        ex is HttpRequestException or System.Text.Json.JsonException or InvalidOperationException
        || (ex is OperationCanceledException && !ct.IsCancellationRequested);
}