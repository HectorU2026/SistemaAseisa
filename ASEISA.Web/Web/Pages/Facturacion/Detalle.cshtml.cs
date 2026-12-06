using Abstracciones.Modelos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using Web.Servicios;

namespace Web.Pages.Facturacion;

[Authorize(Roles = "Vendedor,Contador")]
public class DetalleModel(FacturaApiService servicio) : PageModel
{
    public FacturaDetalle? Factura { get; private set; }

    public string? MensajeExito { get; private set; }

    public string? MensajeError { get; private set; }

    public async Task<IActionResult> OnGetAsync(int idFactura, CancellationToken ct)
    {
        MensajeExito = TempData["MensajeExito"] as string;
        var mensajeOperacion = TempData["MensajeError"] as string;

        if (idFactura <= 0)
        {
            MensajeError = "La factura solicitada no es válida.";
            return Page();
        }

        var token = User.FindFirst("Token")?.Value;
        if (string.IsNullOrWhiteSpace(token))
            return RedirectToPage("/Seguridad/Login");

        try
        {
            Factura = await servicio.ObtenerFacturaAsync(token, idFactura, ct);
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
            MensajeError = string.IsNullOrWhiteSpace(ex.Message)
                ? "La factura no existe."
                : ASEISA.Errores.MensajesErrores.DesdeExcepcion(ex,!HttpMethods.IsGet(Request.Method));
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.BadRequest)
        {
            MensajeError = string.IsNullOrWhiteSpace(ex.Message)
                ? "No se pudo consultar la factura."
                : ASEISA.Errores.MensajesErrores.DesdeExcepcion(ex,!HttpMethods.IsGet(Request.Method));
        }
        catch (Exception ex) when (FacturaApiService.EsErrorDeCarga(ex, ct))
        {
            MensajeError = "No fue posible cargar el detalle de la factura. Intente nuevamente.";
        }

        if (string.IsNullOrWhiteSpace(MensajeError))
            MensajeError = mensajeOperacion;

        return Page();
    }

    public Task<IActionResult> OnPostConfirmarAsync(
        int idFactura,
        string? versionFila,
        CancellationToken ct)
    {
        return EjecutarCambioEstadoAsync(
            idFactura,
            versionFila,
            servicio.ConfirmarFacturaAsync,
            ct);
    }

    public Task<IActionResult> OnPostRestablecerAsync(
        int idFactura,
        string? versionFila,
        CancellationToken ct)
    {
        // El API no impide restablecer una factura Emitida que ya tenga notas de crédito.
        return EjecutarCambioEstadoAsync(
            idFactura,
            versionFila,
            servicio.RestablecerFacturaAsync,
            ct);
    }

    public Task<IActionResult> OnPostInactivarAsync(
        int idFactura,
        string? versionFila,
        string? motivoAnulacion,
        CancellationToken ct)
    {
        if (!User.IsInRole("Contador"))
            return Task.FromResult<IActionResult>(Forbid());

        var motivo = motivoAnulacion?.Trim();
        if (string.IsNullOrWhiteSpace(motivo) || motivo.Length > 500)
        {
            TempData["MensajeError"] = "El motivo de anulación es obligatorio.";
            return Task.FromResult<IActionResult>(RedirectToPage(new { idFactura }));
        }

        return EjecutarCambioEstadoAsync(
            idFactura,
            versionFila,
            (token, id, version, tokenCt) =>
                servicio.InactivarFacturaAsync(token, id, version, motivo, tokenCt),
            ct);
    }

    public Task<IActionResult> OnPostReactivarAsync(
        int idFactura,
        string? versionFila,
        CancellationToken ct)
    {
        return EjecutarCambioEstadoAsync(
            idFactura,
            versionFila,
            servicio.ReactivarFacturaAsync,
            ct);
    }

    public async Task<IActionResult> OnPostRegistrarPagoAsync(
        int idFactura,
        string? monto,
        string? metodoPago,
        CancellationToken ct, Guid? claveOperacion = null)
    {
        if (!User.IsInRole("Contador"))
            return Forbid();

        if (idFactura <= 0)
        {
            TempData["MensajeError"] = "La factura solicitada no es válida.";
            return RedirectToPage(new { idFactura });
        }

        var metodo = metodoPago?.Trim();
        var montoValido = TryInterpretarMonto(monto, out var montoPago);
        var metodoValido = !string.IsNullOrWhiteSpace(metodo) && metodo.Length <= 50;

        if (!montoValido || !metodoValido)
        {
            TempData["MensajeError"] = "Por favor, rellene los campos obligatorios";
            return RedirectToPage(new { idFactura });
        }

        var token = User.FindFirst("Token")?.Value;
        if (string.IsNullOrWhiteSpace(token))
            return RedirectToPage("/Seguridad/Login");

        try
        {
            var factura = await servicio.ObtenerFacturaAsync(token, idFactura, ct);

            if (montoPago > factura.SaldoPendiente)
            {
                TempData["MensajeError"] = "El monto no puede ser mayor al saldo pendiente";
                return RedirectToPage(new { idFactura });
            }

            var resultado = await servicio.RegistrarPagoFacturaAsync(
                token,
                idFactura,
                montoPago,
                metodo!,
                ct, claveOperacion);
            TempData["MensajeExito"] = string.IsNullOrWhiteSpace(resultado.Mensaje)
                ? "Pago registrado"
                : resultado.Mensaje;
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
            TempData["MensajeError"] = string.IsNullOrWhiteSpace(ex.Message)
                ? "La factura no existe."
                : ex.Message;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.BadRequest)
        {
            TempData["MensajeError"] = string.IsNullOrWhiteSpace(ex.Message)
                ? "No se pudo completar la operación."
                : ex.Message;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Conflict)
        {
            TempData["MensajeError"] = string.IsNullOrWhiteSpace(ex.Message)
                ? "La factura fue modificada por otro usuario."
                : ex.Message;
        }
        catch (Exception ex) when (FacturaApiService.EsErrorDeCarga(ex, ct))
        {
            TempData["MensajeError"] =
                "No fue posible completar la operación. Intente nuevamente.";
        }

        return RedirectToPage(new { idFactura });
    }

    public async Task<IActionResult> OnPostRegistrarNotaCreditoAsync(
        int idFactura,
        string? motivo,
        string? monto,
        string? descripcionAdicional,
        CancellationToken ct)
    {
        if (!User.IsInRole("Contador"))
            return Forbid();

        if (idFactura <= 0)
        {
            TempData["MensajeError"] = "La factura solicitada no es válida.";
            return RedirectToPage(new { idFactura });
        }

        var motivoNormalizado = motivo?.Trim();
        var descripcion = string.IsNullOrWhiteSpace(descripcionAdicional)
            ? null
            : descripcionAdicional.Trim();
        var montoValido = TryInterpretarMonto(monto, out var montoNota);
        var motivoValido = !string.IsNullOrWhiteSpace(motivoNormalizado)
            && motivoNormalizado.Length <= 500;
        var descripcionValida = descripcion == null || descripcion.Length <= 500;

        if (!montoValido || !motivoValido || !descripcionValida)
        {
            TempData["MensajeError"] = "Por favor, rellene los campos obligatorios";
            return RedirectToPage(new { idFactura });
        }

        var token = User.FindFirst("Token")?.Value;
        if (string.IsNullOrWhiteSpace(token))
            return RedirectToPage("/Seguridad/Login");

        try
        {
            var factura = await servicio.ObtenerFacturaAsync(token, idFactura, ct);

            if (montoNota > factura.Total)
            {
                TempData["MensajeError"] =
                    "La suma de notas de crédito no puede superar el total de la factura";
                return RedirectToPage(new { idFactura });
            }

            var resultado = await servicio.RegistrarNotaCreditoAsync(
                token,
                idFactura,
                motivoNormalizado!,
                montoNota,
                descripcion,
                ct);
            var mensaje = string.IsNullOrWhiteSpace(resultado.Mensaje)
                ? "Nota de crédito registrada"
                : resultado.Mensaje.Trim();
            if (!string.IsNullOrWhiteSpace(resultado.NumeroNotaCredito))
                mensaje = $"{mensaje} {resultado.NumeroNotaCredito.Trim()}";
            TempData["MensajeExito"] = mensaje;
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
            TempData["MensajeError"] = string.IsNullOrWhiteSpace(ex.Message)
                ? "La factura no existe."
                : ex.Message;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.BadRequest)
        {
            TempData["MensajeError"] = string.IsNullOrWhiteSpace(ex.Message)
                ? "No se pudo completar la operación."
                : ex.Message;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Conflict)
        {
            TempData["MensajeError"] = string.IsNullOrWhiteSpace(ex.Message)
                ? "La factura fue modificada por otro usuario."
                : ex.Message;
        }
        catch (Exception ex) when (FacturaApiService.EsErrorDeCarga(ex, ct))
        {
            TempData["MensajeError"] =
                "No fue posible completar la operación. Intente nuevamente.";
        }

        return RedirectToPage(new { idFactura });
    }

    public Task<IActionResult> OnGetDescargarPdfAsync(int idFactura, CancellationToken ct)
    {
        return DescargarDocumentoAsync(
            idFactura,
            "application/pdf",
            servicio.DescargarPdfAsync,
            ct);
    }

    public Task<IActionResult> OnGetDescargarXmlAsync(int idFactura, CancellationToken ct)
    {
        return DescargarDocumentoAsync(
            idFactura,
            "application/xml",
            servicio.DescargarXmlAsync,
            ct);
    }

    public async Task<IActionResult> OnPostEnviarFacturaAsync(int idFactura, CancellationToken ct)
    {
        if (!User.IsInRole("Contador"))
            return Forbid();

        if (idFactura <= 0)
        {
            TempData["MensajeError"] = "La factura solicitada no es válida.";
            return RedirectToPage(new { idFactura });
        }

        var token = User.FindFirst("Token")?.Value;
        if (string.IsNullOrWhiteSpace(token))
            return RedirectToPage("/Seguridad/Login");

        try
        {
            var resultado = await servicio.EnviarFacturaAsync(token, idFactura, ct);
            TempData["MensajeExito"] = string.IsNullOrWhiteSpace(resultado.Mensaje)
                ? "La factura fue enviada exitosamente"
                : resultado.Mensaje;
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
            TempData["MensajeError"] = string.IsNullOrWhiteSpace(ex.Message)
                ? "La factura no existe."
                : ex.Message;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.BadRequest)
        {
            TempData["MensajeError"] = string.IsNullOrWhiteSpace(ex.Message)
                ? "No se pudo completar la operación."
                : ex.Message;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.InternalServerError)
        {
            TempData["MensajeError"] = string.IsNullOrWhiteSpace(ex.Message)
                ? "No fue posible completar la operación."
                : ex.Message;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.BadGateway)
        {
            TempData["MensajeError"] = string.IsNullOrWhiteSpace(ex.Message)
                ? "No se pudo enviar el correo de la factura"
                : ex.Message;
        }
        catch (Exception ex) when (FacturaApiService.EsErrorDeCarga(ex, ct))
        {
            TempData["MensajeError"] =
                "No fue posible completar la operación. Intente nuevamente.";
        }

        return RedirectToPage(new { idFactura });
    }

    private async Task<IActionResult> DescargarDocumentoAsync(
        int idFactura,
        string tipoContenido,
        Func<string, int, CancellationToken, Task<FacturaArchivoDescarga>> descarga,
        CancellationToken ct)
    {
        if (!User.IsInRole("Contador"))
            return Forbid();

        if (idFactura <= 0)
        {
            TempData["MensajeError"] = "La factura solicitada no es válida.";
            return RedirectToPage(new { idFactura });
        }

        var token = User.FindFirst("Token")?.Value;
        if (string.IsNullOrWhiteSpace(token))
            return RedirectToPage("/Seguridad/Login");

        try
        {
            var archivo = await descarga(token, idFactura, ct);
            return File(archivo.Contenido, tipoContenido, archivo.NombreArchivo);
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
            TempData["MensajeError"] = string.IsNullOrWhiteSpace(ex.Message)
                ? "La factura no existe."
                : ex.Message;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.BadRequest)
        {
            TempData["MensajeError"] = string.IsNullOrWhiteSpace(ex.Message)
                ? "No se pudo completar la operación."
                : ex.Message;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.InternalServerError)
        {
            TempData["MensajeError"] = string.IsNullOrWhiteSpace(ex.Message)
                ? "No fue posible completar la operación."
                : ex.Message;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.BadGateway)
        {
            TempData["MensajeError"] = string.IsNullOrWhiteSpace(ex.Message)
                ? "No se pudo completar la operación."
                : ex.Message;
        }
        catch (Exception ex) when (FacturaApiService.EsErrorDeCarga(ex, ct))
        {
            TempData["MensajeError"] =
                "No fue posible completar la operación. Intente nuevamente.";
        }

        return RedirectToPage(new { idFactura });
    }

    private async Task<IActionResult> EjecutarCambioEstadoAsync(
        int idFactura,
        string? versionFila,
        Func<string, int, byte[], CancellationToken, Task<FacturaCambioEstadoRespuesta>> operacion,
        CancellationToken ct)
    {
        if (!User.IsInRole("Contador"))
            return Forbid();

        if (idFactura <= 0)
        {
            TempData["MensajeError"] = "La factura solicitada no es válida.";
            return RedirectToPage(new { idFactura });
        }

        if (!TryDecodificarVersion(versionFila, out var version))
        {
            TempData["MensajeError"] = "La versión de la factura es obligatoria.";
            return RedirectToPage(new { idFactura });
        }

        var token = User.FindFirst("Token")?.Value;
        if (string.IsNullOrWhiteSpace(token))
            return RedirectToPage("/Seguridad/Login");

        try
        {
            var resultado = await operacion(token, idFactura, version, ct);
            TempData["MensajeExito"] = string.IsNullOrWhiteSpace(resultado.Mensaje)
                ? "La operación se completó correctamente."
                : resultado.Mensaje;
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
            TempData["MensajeError"] = string.IsNullOrWhiteSpace(ex.Message)
                ? "La factura no existe."
                : ex.Message;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.BadRequest)
        {
            TempData["MensajeError"] = string.IsNullOrWhiteSpace(ex.Message)
                ? "No se pudo completar la operación."
                : ex.Message;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Conflict)
        {
            TempData["MensajeError"] = string.IsNullOrWhiteSpace(ex.Message)
                ? "La factura fue modificada por otro usuario."
                : ex.Message;
        }
        catch (Exception ex) when (FacturaApiService.EsErrorDeCarga(ex, ct))
        {
            TempData["MensajeError"] =
                "No fue posible completar la operación. Intente nuevamente.";
        }

        return RedirectToPage(new { idFactura });
    }

    private static bool TryDecodificarVersion(string? versionFila, out byte[] version)
    {
        version = Array.Empty<byte>();

        if (string.IsNullOrWhiteSpace(versionFila))
            return false;

        try
        {
            version = Convert.FromBase64String(versionFila);
        }
        catch (FormatException)
        {
            return false;
        }

        return version.Length == 8;
    }

    private static bool TryInterpretarMonto(string? texto, out decimal monto)
    {
        monto = 0;

        if (string.IsNullOrWhiteSpace(texto))
            return false;

        var valor = texto.Trim();
        if (!Regex.IsMatch(valor, @"^\d{1,16}(\.\d{1,2})?$"))
            return false;

        if (!decimal.TryParse(
                valor,
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out monto))
        {
            return false;
        }

        return monto >= 0.01m && monto <= 9999999999999999.99m;
    }
}
