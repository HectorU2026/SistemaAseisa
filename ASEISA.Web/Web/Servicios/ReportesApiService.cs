using System.Net.Http.Headers;
using System.Net.Http.Json;
using Abstracciones.Modelos;

namespace Web.Servicios;

public class ReportesApiService(HttpClient cliente, IConfiguration configuracion)
{
    // Obtener el reporte de Cuentas por Pagar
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

    // Exportar XLS de Reporte
    public async Task<(byte[] Contenido, string NombreArchivo)?> ExportarExcelAsync(
        string tipoReporte, Dictionary<string, string> filtros, string token, CancellationToken cancelacion)
    {
        var baseApi = configuracion["ApiEndPoints:UrlBase"]
            ?? throw new InvalidOperationException("No se configuró la URL de la API.");

        // Armamos la URL: ?reporte=cuentasporpagar&soloVencidas=true&idProveedor=1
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

    // Método base para enviar la petición
    private async Task<HttpResponseMessage> EnviarAsync(HttpMethod metodo, string ruta,
        string token, CancellationToken cancelacion)
    {
        var baseApi = configuracion["ApiEndPoints:UrlBase"]
            ?? throw new InvalidOperationException("No se configuró la URL de la API.");

        using var solicitud = new HttpRequestMessage(metodo, $"{baseApi.TrimEnd('/')}/{ruta.TrimStart('/')}");
        solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await cliente.SendAsync(solicitud, cancelacion);
    }

    public static bool EsErrorDeCarga(Exception ex, CancellationToken ct) =>
        ex is HttpRequestException or System.Text.Json.JsonException or InvalidOperationException
        || (ex is OperationCanceledException && !ct.IsCancellationRequested);
}