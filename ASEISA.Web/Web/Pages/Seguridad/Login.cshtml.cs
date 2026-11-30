using Abstracciones.Interfaces.Reglas;
using Abstracciones.Modelos;
using Abstracciones.Modelos.Seguridad;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Web.Servicios;
using Web.Errores;
using ASEISA.Errores;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json;

namespace Web.Pages.Seguridad
{
    public class LoginModel : PageModel
    {
        private readonly IConfiguracion _configuracion;
        private readonly IHttpClientFactory _httpClientFactory;

        [BindProperty]
        public Login loginInfo { get; set; } = new Login
        {
            Correo = "",
            ContrasenaHash = ""
        };

        public string? MensajeError { get; private set; }
        public string? MensajeInformativo => User.Identity?.IsAuthenticated!=true&&Request.Query["aviso"]=="sesion-finalizada" ? "Su sesión ha expirado o dejó de ser válida. Inicie sesión nuevamente." : null;

        public LoginModel(
            IConfiguracion configuracion,
            IHttpClientFactory httpClientFactory)
        {
            _configuracion = configuracion;
            _httpClientFactory = httpClientFactory;
        }

        public IActionResult OnGet()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToPage(User.IsInRole("Superadministrador") ? "/Plataforma/Index" : "/Index");

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            NormalizarErrores();
            if (!ModelState.IsValid) return Page();
            var correo = loginInfo.Correo.Trim();
            try
            {
                var endpoint = _configuracion.ObtenerMetodo("ApiEndPointsSeguridad", "Login");
                using var solicitud = new HttpRequestMessage(HttpMethod.Post, endpoint) {
                    Content = JsonContent.Create(new Login { Correo = correo, ContrasenaHash = loginInfo.ContrasenaHash })
                };
                // Un 401 de este endpoint representa credenciales rechazadas, no una cookie revocada.
                solicitud.Options.Set(ErroresHttpHandler.CredencialesLogin, true);
                using var respuesta = await _httpClientFactory.CreateClient().SendAsync(solicitud);
                if (!respuesta.IsSuccessStatusCode)
                {
                    Response.StatusCode = (int)respuesta.StatusCode;
                    MensajeError = respuesta.StatusCode == System.Net.HttpStatusCode.Unauthorized
                        ? "No fue posible iniciar sesión. Verifique sus credenciales."
                        : MensajesErrores.Estado((int)respuesta.StatusCode).Mensaje;
                    if (RutasError.EsJson(Request))
                        return new JsonResult(new { status=Response.StatusCode, mensaje=MensajeError }) { StatusCode=Response.StatusCode };
                    return Page();
                }
                var token = await respuesta.Content.ReadFromJsonAsync<Token>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (token?.ValidacionExitosa != true || string.IsNullOrWhiteSpace(token.AccessToken))
                {
                    MensajeError = token?.CodigoEstado switch {
                        "PENDIENTE"=>"Su cuenta está pendiente de aprobación por un administrador.",
                        "RECHAZADO"=>"Su solicitud de registro fue rechazada. Consulte con la administración.",
                        "INACTIVO"=>"Su cuenta está inactiva. Consulte con la administración.",
                        "NO_DISPONIBLE"=>"Su cuenta no tiene acceso habilitado. Consulte con la administración.",
                        _=>"No fue posible validar su sesión. Verifique sus credenciales." };
                    return Page();
                }
                var jwt = Autenticacion.leerToken(token.AccessToken);

                if (jwt == null)
                    throw new JsonException("Token inválido.");

                var fechaExpiracion = jwt.ValidTo;

                if (fechaExpiracion <= DateTime.UtcNow)
                {
                    MensajeError = "La sesión recibida ya expiró. Intente iniciar sesión nuevamente.";
                    return Page();
                }

                var claims = Autenticacion.GenerarClaims(jwt, token.AccessToken);

                var identidad = new ClaimsIdentity(
                    claims,
                    CookieAuthenticationDefaults.AuthenticationScheme
                );

                var fechaExpiracionCookie = fechaExpiracion < DateTime.UtcNow.AddMinutes(120)
                    ? fechaExpiracion
                    : DateTime.UtcNow.AddMinutes(120);

                var propiedadesAutenticacion = new AuthenticationProperties
                {
                    IsPersistent = false,
                    ExpiresUtc = new DateTimeOffset(fechaExpiracionCookie, TimeSpan.Zero),
                    AllowRefresh = false
                };

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(identidad),
                    propiedadesAutenticacion
                );
                if(identidad.HasClaim(ClaimTypes.Role,"Superadministrador"))return RedirectToPage("/Plataforma/Index");

                var returnUrl = Web.Errores.RutasError.Local(Request.Query["ReturnUrl"]);
                return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                    ? LocalRedirect(returnUrl) : RedirectToPage("/Index");
            }
            catch (HttpRequestException)
            {
                Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                MensajeError = "No fue posible conectar con el servidor de seguridad. Intente nuevamente más tarde.";
            }
            catch (TaskCanceledException)
            {
                Response.StatusCode = StatusCodes.Status504GatewayTimeout;
                MensajeError = "La conexión tardó demasiado. Intente nuevamente.";
            }
            catch (JsonException)
            {
                Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                MensajeError = "No fue posible verificar la respuesta del servicio de seguridad. Intente nuevamente más tarde.";
            }
            catch (Exception)
            {
                Response.StatusCode = StatusCodes.Status500InternalServerError;
                MensajeError = "Ocurrió un error inesperado al iniciar sesión. Intente nuevamente más tarde.";
            }
            return Page();
        }

        private void NormalizarErrores()
        {
            var correoVacio =
                string.IsNullOrWhiteSpace(loginInfo?.Correo);

            var claveVacia =
                string.IsNullOrWhiteSpace(loginInfo?.ContrasenaHash);

            ModelState.Clear();

            if (correoVacio)
            {
                ModelState.AddModelError(
                    "loginInfo.Correo",
                    "Ingrese su correo electrónico."
                );
            }
            else if (!new EmailAddressAttribute().IsValid(loginInfo.Correo))
            {
                ModelState.AddModelError(
                    "loginInfo.Correo",
                    "Ingrese un correo electrónico válido."
                );
            }

            if (claveVacia)
            {
                ModelState.AddModelError(
                    "loginInfo.ContrasenaHash",
                    "Ingrese su contraseña."
                );
            }
        }

    }
}
