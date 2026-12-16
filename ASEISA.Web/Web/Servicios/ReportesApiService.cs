using Abstracciones.Modelos;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Web.Servicios;

public partial class ReportesApiService(HttpClient cliente, IConfiguration configuracion)
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<LibroMayorResponse> ObtenerLibroMayorAsync(
        int idCuentaContable, DateTime fechaInicio, DateTime fechaFin, string token, CancellationToken cancelacion)
    {
        string ruta = $"Reportes/ObtenerLibroMayor?idCuentaContable={idCuentaContable}&fechaInicio={fechaInicio:yyyy-MM-dd}&fechaFin={fechaFin:yyyy-MM-dd}";

        using var respuesta = await EnviarAsync(HttpMethod.Get, ruta, token, cancelacion);

        if (!respuesta.IsSuccessStatusCode)
        {
            if (respuesta.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                var error = await ASEISA.Errores.MensajesErrores.Leer(respuesta);
                throw new InvalidOperationException(error);
            }
            respuesta.EnsureSuccessStatusCode();
        }

        return await respuesta.Content.ReadFromJsonAsync<LibroMayorResponse>(_jsonOptions, cancelacion) ?? new();
    }

    public async Task<(byte[] Contenido, string NombreArchivo)> ExportarLibroMayorPdfAsync(
        int idCuentaContable, DateTime fechaInicio, DateTime fechaFin, string token, CancellationToken cancelacion)
    {
        string ruta = $"Reportes/ExportarLibroMayorPdf?IdCuentaContable={idCuentaContable}&FechaInicio={fechaInicio:yyyy-MM-dd}&FechaFin={fechaFin:yyyy-MM-dd}";

        using var respuesta = await EnviarAsync(HttpMethod.Get, ruta, token, cancelacion);

        if (!respuesta.IsSuccessStatusCode)
        {
            if (respuesta.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                var error = await ASEISA.Errores.MensajesErrores.Leer(respuesta);
                throw new InvalidOperationException(string.IsNullOrWhiteSpace(error)
                    ? "No existen datos para exportar el Libro Mayor."
                    : error.Trim('"'));
            }
            respuesta.EnsureSuccessStatusCode();
        }

        var contenido = await respuesta.Content.ReadAsByteArrayAsync(cancelacion);
        var nombreArchivo = respuesta.Content.Headers.ContentDisposition?.FileNameStar
                            ?? respuesta.Content.Headers.ContentDisposition?.FileName?.Trim('"')
                            ?? $"LibroMayor_{idCuentaContable}_{fechaInicio:yyyyMMdd}_{fechaFin:yyyyMMdd}.pdf";

        return (contenido, nombreArchivo);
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
                var error = await ASEISA.Errores.MensajesErrores.Leer(respuesta);
                throw new InvalidOperationException(error);
            }
            respuesta.EnsureSuccessStatusCode();
        }

        return await respuesta.Content.ReadFromJsonAsync<FlujoEfectivoResponse>(_jsonOptions, cancelacion) ?? new();
    }


    public async Task<(byte[] Contenido, string NombreArchivo)> ExportarFlujoEfectivoPdfAsync(
        DateTime fechaInicio, DateTime fechaFin, bool incluirPendientes, string token, CancellationToken cancelacion)
    {
        string ruta = $"Reportes/ExportarFlujoEfectivoPdf?FechaInicio={fechaInicio:yyyy-MM-dd}" +
                      $"&FechaFin={fechaFin:yyyy-MM-dd}&IncluirPendientes={incluirPendientes.ToString().ToLower()}";

        using var respuesta = await EnviarAsync(HttpMethod.Get, ruta, token, cancelacion);

        if (!respuesta.IsSuccessStatusCode)
        {
            if (respuesta.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                var error = await ASEISA.Errores.MensajesErrores.Leer(respuesta);
                throw new InvalidOperationException(string.IsNullOrWhiteSpace(error)
                    ? "No hay movimientos de efectivo en el período seleccionado."
                    : error.Trim('"'));
            }
            respuesta.EnsureSuccessStatusCode();
        }

        var contenido = await respuesta.Content.ReadAsByteArrayAsync(cancelacion);
        var nombreArchivo = respuesta.Content.Headers.ContentDisposition?.FileNameStar
                            ?? respuesta.Content.Headers.ContentDisposition?.FileName?.Trim('"')
                            ?? $"FlujoEfectivo_{fechaInicio:yyyyMMdd}_{fechaFin:yyyyMMdd}.pdf";

        return (contenido, nombreArchivo);
    }

    public async Task<ReporteCuentaPorPagarResponse> ObtenerCuentasPorPagarAsync(
        bool soloVencidas, string token, CancellationToken cancelacion, DateTime? fechaCorte = null)
    {
        string ruta = $"Reportes/ObtenerReporteCuentaPorPagar?soloVencidas={soloVencidas.ToString().ToLower()}";
        if (fechaCorte.HasValue) ruta += "&FechaCorte=" + fechaCorte.Value.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

        using var respuesta = await EnviarAsync(HttpMethod.Get, ruta, token, cancelacion);
        respuesta.EnsureSuccessStatusCode();

        return await respuesta.Content.ReadFromJsonAsync<ReporteCuentaPorPagarResponse>(_jsonOptions, cancelacion) ?? new();
    }

    public async Task<(byte[] Contenido, string NombreArchivo)> ExportarCuentasPorPagarPdfAsync(
        bool soloVencidas,
        string token,
        CancellationToken ct = default,
        DateTime? fechaCorte = null)
    {
        var ruta = $"Reportes/ExportarCuentasPorPagarPdf?SoloVencidas={soloVencidas.ToString().ToLower()}";
        if (fechaCorte.HasValue) ruta += "&FechaCorte=" + fechaCorte.Value.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        using var respuesta = await EnviarAsync(HttpMethod.Get, ruta, token, ct);

        if (!respuesta.IsSuccessStatusCode)
        {
            if (respuesta.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                var error = await ASEISA.Errores.MensajesErrores.Leer(respuesta);
                throw new InvalidOperationException(string.IsNullOrWhiteSpace(error)
                    ? "No existen cuentas por pagar para exportar con los filtros seleccionados."
                    : error.Trim('"'));
            }
            respuesta.EnsureSuccessStatusCode();
        }

        var contenido = await respuesta.Content.ReadAsByteArrayAsync(ct);
        var nombreArchivo = respuesta.Content.Headers.ContentDisposition?.FileNameStar
                            ?? respuesta.Content.Headers.ContentDisposition?.FileName?.Trim('"')
                            ?? $"CuentasPorPagar_{(fechaCorte ?? DateTime.Today):yyyyMMdd}.pdf";

        return (contenido, nombreArchivo);
    }

    public async Task<BalanceGeneralResponse> ObtenerBalanceGeneralAsync(
        DateTime fechaCorte1, DateTime? fechaCorte2, bool incluirSinMovimiento, string token, CancellationToken cancelacion)
    {
        var query = $"fechaCorte1={fechaCorte1:yyyy-MM-dd}&incluirSinMovimiento={incluirSinMovimiento.ToString().ToLower()}";
        if (fechaCorte2.HasValue)
            query += $"&fechaCorte2={fechaCorte2.Value:yyyy-MM-dd}";

        using var respuesta = await EnviarAsync(HttpMethod.Get, $"Reportes/ObtenerBalanceGeneral?{query}", token, cancelacion);
        respuesta.EnsureSuccessStatusCode();

        return await respuesta.Content.ReadFromJsonAsync<BalanceGeneralResponse>(_jsonOptions, cancelacion) ?? new();
    }



    public async Task<(byte[] Contenido, string NombreArchivo)> ExportarBalanceGeneralPdfAsync(
        DateTime fechaCorte1, DateTime? fechaCorte2, bool incluirSinMovimiento, string token, CancellationToken cancelacion)
    {
        var query = $"FechaCorte1={fechaCorte1:yyyy-MM-dd}&IncluirSinMovimiento={incluirSinMovimiento.ToString().ToLower()}";
        if (fechaCorte2.HasValue)
            query += $"&FechaCorte2={fechaCorte2.Value:yyyy-MM-dd}";

        using var respuesta = await EnviarAsync(HttpMethod.Get, $"Reportes/ExportarBalanceGeneralPdf?{query}", token, cancelacion);

        if (!respuesta.IsSuccessStatusCode)
        {
            if (respuesta.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                var error = await ASEISA.Errores.MensajesErrores.Leer(respuesta);
                throw new InvalidOperationException(string.IsNullOrWhiteSpace(error)
                    ? "No existen datos para exportar el Balance General."
                    : error.Trim('"'));
            }
            respuesta.EnsureSuccessStatusCode();
        }

        var contenido = await respuesta.Content.ReadAsByteArrayAsync(cancelacion);
        var nombreArchivo = respuesta.Content.Headers.ContentDisposition?.FileNameStar
                            ?? respuesta.Content.Headers.ContentDisposition?.FileName?.Trim('"')
                            ?? $"BalanceGeneral_{fechaCorte1:yyyyMMdd}.pdf";

        return (contenido, nombreArchivo);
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
        var parametros = new Dictionary<string, string?>
        {
            ["FechaInicio1"] = fechaInicio1.ToString("yyyy-MM-dd"),
            ["FechaFin1"] = fechaFin1.ToString("yyyy-MM-dd"),
            ["IncluirSinMovimiento"] = incluirSinMovimiento.ToString().ToLower()
        };

        if (fechaInicio2.HasValue && fechaFin2.HasValue)
        {
            parametros["FechaInicio2"] = fechaInicio2.Value.ToString("yyyy-MM-dd");
            parametros["FechaFin2"] = fechaFin2.Value.ToString("yyyy-MM-dd");
        }

        var ruta = $"Reportes/ObtenerEstadoResultados?{ConstruirQueryString(parametros)}";
        using var respuesta = await EnviarAsync(HttpMethod.Get, ruta, token, ct);
        respuesta.EnsureSuccessStatusCode();

        return await respuesta.Content.ReadFromJsonAsync<EstadoResultadosResponse>(_jsonOptions, ct) ?? new();
    }


    public async Task<(byte[] Contenido, string NombreArchivo)> ExportarEstadoResultadosPdfAsync(
        DateTime fechaInicio1,
        DateTime fechaFin1,
        DateTime? fechaInicio2,
        DateTime? fechaFin2,
        bool incluirSinMovimiento,
        string token,
        CancellationToken ct = default)
    {
        var parametros = new Dictionary<string, string?>
        {
            ["FechaInicio1"] = fechaInicio1.ToString("yyyy-MM-dd"),
            ["FechaFin1"] = fechaFin1.ToString("yyyy-MM-dd"),
            ["IncluirSinMovimiento"] = incluirSinMovimiento.ToString().ToLower()
        };

        if (fechaInicio2.HasValue && fechaFin2.HasValue)
        {
            parametros["FechaInicio2"] = fechaInicio2.Value.ToString("yyyy-MM-dd");
            parametros["FechaFin2"] = fechaFin2.Value.ToString("yyyy-MM-dd");
        }

        var ruta = $"Reportes/ExportarEstadoResultadosPdf?{ConstruirQueryString(parametros)}";
        using var respuesta = await EnviarAsync(HttpMethod.Get, ruta, token, ct);

        if (!respuesta.IsSuccessStatusCode)
        {
            if (respuesta.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                var error = await ASEISA.Errores.MensajesErrores.Leer(respuesta);
                throw new InvalidOperationException(string.IsNullOrWhiteSpace(error)
                    ? "No existen datos para exportar el Estado de Resultados."
                    : error.Trim('"'));
            }
            respuesta.EnsureSuccessStatusCode();
        }

        var contenido = await respuesta.Content.ReadAsByteArrayAsync(ct);
        var nombreArchivo = respuesta.Content.Headers.ContentDisposition?.FileNameStar
                            ?? respuesta.Content.Headers.ContentDisposition?.FileName?.Trim('"')
                            ?? $"EstadoResultados_{fechaInicio1:yyyyMMdd}_{fechaFin1:yyyyMMdd}.pdf";

        return (contenido, nombreArchivo);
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
        var parametros = new Dictionary<string, string?>
        {
            ["FechaInicio"] = fechaInicio.ToString("yyyy-MM-dd"),
            ["FechaFin"] = fechaFin.ToString("yyyy-MM-dd"),
            ["CodigoCuentaInicio"] = codigoCuentaInicio,
            ["CodigoCuentaFin"] = codigoCuentaFin,
            ["IncluirSinMovimiento"] = incluirSinMovimiento.ToString().ToLower()
        };

        var ruta = $"Reportes/ObtenerBalanceComprobacion?{ConstruirQueryString(parametros)}";
        using var respuesta = await EnviarAsync(HttpMethod.Get, ruta, token, ct);
        respuesta.EnsureSuccessStatusCode();

        return await respuesta.Content.ReadFromJsonAsync<BalanceComprobacionResponse>(_jsonOptions, ct) ?? new();
    }


    public async Task<(byte[] Contenido, string NombreArchivo)> ExportarBalanceComprobacionPdfAsync(
        DateTime fechaInicio,
        DateTime fechaFin,
        string? codigoCuentaInicio,
        string? codigoCuentaFin,
        bool incluirSinMovimiento,
        string token,
        CancellationToken ct = default)
    {
        var parametros = new Dictionary<string, string?>
        {
            ["FechaInicio"] = fechaInicio.ToString("yyyy-MM-dd"),
            ["FechaFin"] = fechaFin.ToString("yyyy-MM-dd"),
            ["CodigoCuentaInicio"] = codigoCuentaInicio,
            ["CodigoCuentaFin"] = codigoCuentaFin,
            ["IncluirSinMovimiento"] = incluirSinMovimiento.ToString().ToLower()
        };

        var ruta = $"Reportes/ExportarBalanceComprobacionPdf?{ConstruirQueryString(parametros)}";
        using var respuesta = await EnviarAsync(HttpMethod.Get, ruta, token, ct);

        if (!respuesta.IsSuccessStatusCode)
        {
            if (respuesta.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                var error = await ASEISA.Errores.MensajesErrores.Leer(respuesta);
                throw new InvalidOperationException(string.IsNullOrWhiteSpace(error)
                    ? "No existen datos para exportar el Balance de Comprobación."
                    : error.Trim('"'));
            }
            respuesta.EnsureSuccessStatusCode();
        }

        var contenido = await respuesta.Content.ReadAsByteArrayAsync(ct);
        var nombreArchivo = respuesta.Content.Headers.ContentDisposition?.FileNameStar
                            ?? respuesta.Content.Headers.ContentDisposition?.FileName?.Trim('"')
                            ?? $"BalanceComprobacion_{fechaInicio:yyyyMMdd}_{fechaFin:yyyyMMdd}.pdf";

        return (contenido, nombreArchivo);
    }

    public async Task<ReporteCuentaPorCobrarResponse> ObtenerCuentasPorCobrarAsync(
        int? idCliente,
        bool soloVencidas,
        DateTime? fechaCorte,
        string token,
        CancellationToken ct = default)
    {
        var parametros = new Dictionary<string, string?>
        {
            ["SoloVencidas"] = soloVencidas.ToString().ToLower(),
            ["IdCliente"] = idCliente.HasValue && idCliente.Value > 0 ? idCliente.Value.ToString() : null,
            ["FechaCorte"] = fechaCorte?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)
        };

        var ruta = $"Reportes/ObtenerReporteCuentaPorCobrar?{ConstruirQueryString(parametros)}";
        using var respuesta = await EnviarAsync(HttpMethod.Get, ruta, token, ct);
        respuesta.EnsureSuccessStatusCode();

        return await respuesta.Content.ReadFromJsonAsync<ReporteCuentaPorCobrarResponse>(_jsonOptions, ct) ?? new();
    }

    public async Task<(byte[] Contenido, string NombreArchivo)> ExportarCuentasPorCobrarPdfAsync(
        int? idCliente,
        bool soloVencidas,
        DateTime? fechaCorte,
        string token,
        CancellationToken ct = default)
    {
        var parametros = new Dictionary<string, string?>
        {
            ["SoloVencidas"] = soloVencidas.ToString().ToLower(),
            ["IdCliente"] = idCliente.HasValue && idCliente.Value > 0 ? idCliente.Value.ToString() : null,
            ["FechaCorte"] = fechaCorte?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)
        };

        var ruta = $"Reportes/ExportarCuentasPorCobrarPdf?{ConstruirQueryString(parametros)}";
        using var respuesta = await EnviarAsync(HttpMethod.Get, ruta, token, ct);

        if (!respuesta.IsSuccessStatusCode)
        {
            if (respuesta.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                var error = await ASEISA.Errores.MensajesErrores.Leer(respuesta);
                throw new InvalidOperationException(string.IsNullOrWhiteSpace(error)
                    ? "No existen cuentas por cobrar para exportar con los filtros seleccionados."
                    : error.Trim('"'));
            }
            respuesta.EnsureSuccessStatusCode();
        }

        var contenido = await respuesta.Content.ReadAsByteArrayAsync(ct);
        var nombreArchivo = respuesta.Content.Headers.ContentDisposition?.FileNameStar
                            ?? respuesta.Content.Headers.ContentDisposition?.FileName?.Trim('"')
                            ?? $"CuentasPorCobrar_{(fechaCorte ?? DateTime.Today):yyyyMMdd}.pdf";

        return (contenido, nombreArchivo);
    }

    public async Task<(byte[] Contenido, string NombreArchivo)?> ExportarExcelAsync(
        string tipoReporte, Dictionary<string, string> filtros, string token, CancellationToken cancelacion)
    {
        var query = new List<string> { $"reporte={Uri.EscapeDataString(tipoReporte)}" };
        foreach (var filtro in filtros)
        {
            if (!string.IsNullOrEmpty(filtro.Value))
                query.Add($"{Uri.EscapeDataString(filtro.Key)}={Uri.EscapeDataString(filtro.Value)}");
        }

        var ruta = $"Reportes/ExportarExcel?{string.Join("&", query)}";
        using var respuesta = await EnviarAsync(HttpMethod.Get, ruta, token, cancelacion);

        if (!respuesta.IsSuccessStatusCode)
        {
            if (respuesta.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                var error = await ASEISA.Errores.MensajesErrores.Leer(respuesta);
                throw new InvalidOperationException(error);
            }
            respuesta.EnsureSuccessStatusCode();
        }

        var contenido = await respuesta.Content.ReadAsByteArrayAsync(cancelacion);
        var nombreArchivo = respuesta.Content.Headers.ContentDisposition?.FileNameStar
                            ?? respuesta.Content.Headers.ContentDisposition?.FileName?.Trim('"')
                            ?? $"Reporte_{DateTime.Now:yyyyMMdd}.xlsx";

        return (contenido, nombreArchivo);
    }

    public async Task<(byte[] Contenido, string NombreArchivo)?> ExportarPdfAsync(
        string tipoReporte, Dictionary<string, string> filtros, string token, CancellationToken ct = default)
    {
        var query = new List<string> { $"reporte={Uri.EscapeDataString(tipoReporte)}" };
        if (filtros != null)
        {
            foreach (var filtro in filtros)
            {
                if (!string.IsNullOrWhiteSpace(filtro.Value))
                    query.Add($"filtros[{Uri.EscapeDataString(filtro.Key)}]={Uri.EscapeDataString(filtro.Value)}");
            }
        }

        var ruta = $"Reportes/ExportarPdf?{string.Join("&", query)}";
        using var respuesta = await EnviarAsync(HttpMethod.Get, ruta, token, ct);

        if (!respuesta.IsSuccessStatusCode)
        {
            if (respuesta.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                var error = await ASEISA.Errores.MensajesErrores.Leer(respuesta);
                throw new InvalidOperationException(
                    string.IsNullOrWhiteSpace(error)
                        ? "No hay datos disponibles para exportar a PDF."
                        : error.Trim('"'));
            }
            respuesta.EnsureSuccessStatusCode();
        }

        var contenido = await respuesta.Content.ReadAsByteArrayAsync(ct);
        var nombreArchivo = respuesta.Content.Headers.ContentDisposition?.FileNameStar
                            ?? respuesta.Content.Headers.ContentDisposition?.FileName?.Trim('"')
                            ?? $"{tipoReporte}_{DateTime.Now:yyyyMMdd_HHmm}.pdf";

        return (contenido, nombreArchivo);
    }

    public async Task<List<DiccionarioVista>> ObtenerDiccionarioAdHocAsync(string token, CancellationToken cancelacion)
    {
        using var respuesta = await EnviarAsync(HttpMethod.Get, "Reportes/Diccionario", token, cancelacion);
        respuesta.EnsureSuccessStatusCode();

        return await respuesta.Content.ReadFromJsonAsync<List<DiccionarioVista>>(_jsonOptions, cancelacion) ?? new();
    }

    public Task<List<DiccionarioVista>> ObtenerDiccionarioAsync(string token, CancellationToken ct = default) =>
        ObtenerDiccionarioAdHocAsync(token, ct);

    public async Task<List<Dictionary<string, object>>> EjecutarReporteAdHocAsync(
        AdHocRequest request, string token, CancellationToken cancelacion)
    {
        using var respuesta = await EnviarJsonAsync(HttpMethod.Post, "Reportes/Ejecutar", request, token, cancelacion);

        if (!respuesta.IsSuccessStatusCode)
        {
            var error = await ASEISA.Errores.MensajesErrores.Leer(respuesta);
            throw new InvalidOperationException(error);
        }

        request.ConsultaId=respuesta.Headers.TryGetValues("X-AdHoc-Consulta",out var ids)?ids.FirstOrDefault():null;
        request.Truncado=respuesta.Headers.TryGetValues("X-AdHoc-Truncado",out var tr)&&tr.FirstOrDefault()=="true";
        return await respuesta.Content.ReadFromJsonAsync<List<Dictionary<string, object>>>(_jsonOptions, cancelacion) ?? new();
    }

    public async Task<(byte[] Contenido, string NombreArchivo)?> ExportarAdHocAsync(
        AdHocRequest request, string token, CancellationToken cancelacion)
    {
        using var respuesta = await EnviarJsonAsync(HttpMethod.Post, "Reportes/ExportarAdHoc", request, token, cancelacion);

        if (!respuesta.IsSuccessStatusCode)
        {
            var error = await ASEISA.Errores.MensajesErrores.Leer(respuesta);
            throw new InvalidOperationException(string.IsNullOrEmpty(error)
                ? "Error al exportar el reporte."
                : error);
        }

        var contenido = await respuesta.Content.ReadAsByteArrayAsync(cancelacion);
        var nombreArchivo = respuesta.Content.Headers.ContentDisposition?.FileNameStar
                            ?? $"AdHoc_{DateTime.Now:yyyyMMdd}.xlsx";

        return (contenido, nombreArchivo);
    }


    public async Task<(byte[] Contenido, string NombreArchivo)?> ExportarAdHocPdfAsync(
        AdHocRequest request, string token, CancellationToken cancelacion)
    {
        using var respuesta = await EnviarJsonAsync(HttpMethod.Post, "Reportes/ExportarAdHocPdf", request, token, cancelacion);

        if (!respuesta.IsSuccessStatusCode)
        {
            var error = await ASEISA.Errores.MensajesErrores.Leer(respuesta);
            throw new InvalidOperationException(string.IsNullOrEmpty(error)
                ? "Error al exportar el reporte a PDF."
                : error.Trim('"'));
        }

        var contenido = await respuesta.Content.ReadAsByteArrayAsync(cancelacion);
        var nombreArchivo = respuesta.Content.Headers.ContentDisposition?.FileNameStar
                            ?? respuesta.Content.Headers.ContentDisposition?.FileName?.Trim('"')
                            ?? $"AdHoc_{DateTime.Now:yyyyMMdd_HHmm}.pdf";

        return (contenido, nombreArchivo);
    }

    public async Task<TablaDinamicaResponse> GenerarTablaDinamicaAsync(
        TablaDinamicaRequest request, string token, CancellationToken ct = default)
    {
        using var respuesta = await EnviarJsonAsync(HttpMethod.Post, "Reportes/TablaDinamica", request, token, ct);

        if (!respuesta.IsSuccessStatusCode)
        {
            var error = await ASEISA.Errores.MensajesErrores.Leer(respuesta);
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(error)
                ? "No se pudo generar la tabla dinámica."
                : error.Trim('"'));
        }

        return await respuesta.Content.ReadFromJsonAsync<TablaDinamicaResponse>(
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }, ct)
                ?? new TablaDinamicaResponse();
    }

    public async Task<(byte[] Contenido, string NombreArchivo)> ExportarTablaDinamicaExcelAsync(
        TablaDinamicaRequest request, string token, CancellationToken ct = default)
    {
        using var respuesta = await EnviarJsonAsync(HttpMethod.Post, "Reportes/ExportarTablaDinamicaExcel", request, token, ct);

        if (!respuesta.IsSuccessStatusCode)
        {
            var error = await ASEISA.Errores.MensajesErrores.Leer(respuesta);
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(error)
                ? "No se pudo exportar la tabla dinámica a Excel."
                : error.Trim('"'));
        }

        var contenido = await respuesta.Content.ReadAsByteArrayAsync(ct);
        var nombre = respuesta.Content.Headers.ContentDisposition?.FileNameStar
                     ?? respuesta.Content.Headers.ContentDisposition?.FileName?.Trim('"')
                     ?? $"TablaDinamica_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";
        return (contenido, nombre);
    }

    public async Task<(byte[] Contenido, string NombreArchivo)> ExportarTablaDinamicaPdfAsync(
        TablaDinamicaRequest request, string token, CancellationToken ct = default)
    {
        using var respuesta = await EnviarJsonAsync(HttpMethod.Post, "Reportes/ExportarTablaDinamicaPdf", request, token, ct);

        if (!respuesta.IsSuccessStatusCode)
        {
            var error = await ASEISA.Errores.MensajesErrores.Leer(respuesta);
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(error)
                ? "No se pudo exportar la tabla dinámica a PDF."
                : error.Trim('"'));
        }

        var contenido = await respuesta.Content.ReadAsByteArrayAsync(ct);
        var nombre = respuesta.Content.Headers.ContentDisposition?.FileNameStar
                     ?? respuesta.Content.Headers.ContentDisposition?.FileName?.Trim('"')
                     ?? $"TablaDinamica_{DateTime.Now:yyyyMMdd_HHmm}.pdf";
        return (contenido, nombre);
    }


    protected static string ConstruirQueryString(IDictionary<string, string?> parametros)
    {
        var partes = parametros
            .Where(kvp => !string.IsNullOrWhiteSpace(kvp.Value))
            .Select(kvp => $"{Uri.EscapeDataString(kvp.Key)}={Uri.EscapeDataString(kvp.Value!.Trim())}");

        return string.Join("&", partes);
    }

    private async Task<HttpResponseMessage> EnviarAsync(HttpMethod metodo, string ruta,
        string token, CancellationToken cancelacion)
    {
        var baseApi = configuracion["ApiEndPoints:UrlBase"]
            ?? throw new InvalidOperationException("No se configuró la URL de la API.");

        using var solicitud = new HttpRequestMessage(metodo, $"{baseApi.TrimEnd('/')}/{ruta.TrimStart('/')}");
        solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var respuesta=await cliente.SendAsync(solicitud,cancelacion);
        if((int)respuesta.StatusCode is 401 or 403 or 404 or >=500){var estado=respuesta.StatusCode;respuesta.Dispose();throw new HttpRequestException("No fue posible completar la solicitud al servicio.",null,estado);}
        return respuesta;
    }

    private async Task<HttpResponseMessage> EnviarJsonAsync<T>(HttpMethod metodo, string ruta, T cuerpo,
        string token, CancellationToken cancelacion)
    {
        var baseApi = configuracion["ApiEndPoints:UrlBase"]
            ?? throw new InvalidOperationException("No se configuró la URL de la API.");

        using var solicitud = new HttpRequestMessage(metodo, $"{baseApi.TrimEnd('/')}/{ruta.TrimStart('/')}");
        solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        solicitud.Content = JsonContent.Create(cuerpo);

        var respuesta=await cliente.SendAsync(solicitud,cancelacion);
        if((int)respuesta.StatusCode is 401 or 403 or 404 or >=500){var estado=respuesta.StatusCode;respuesta.Dispose();throw new HttpRequestException("No fue posible completar la solicitud al servicio.",null,estado);}
        return respuesta;
    }

    public static bool EsErrorDeCarga(Exception ex, CancellationToken ct) =>
        ex is HttpRequestException or JsonException or InvalidOperationException
        || (ex is OperationCanceledException && !ct.IsCancellationRequested);
}