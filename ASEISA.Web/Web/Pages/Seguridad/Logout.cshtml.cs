using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Web.Errores;
namespace Web.Pages.Seguridad;
[TypeFilter(typeof(AntiforgerySalidaFilter),Order=-1000)]
[AllowAnonymous,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class LogoutModel:PageModel
{
    public ErrorPaginaVista Vista{get;}=new(){ConfirmarSalida=true};
    public void OnGet(){} // GET muestra confirmación y no cambia la autenticación.
    public async Task<IActionResult> OnPostAsync()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToPage("/Seguridad/Login");
    }
}