using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Web.Errores;
namespace Web.Pages.Seguridad;
// Hereda autorización global: el middleware de cookies vuelve a comprobar la sesión antes del handler.
public sealed class ReintentarModel:PageModel
{
    public IActionResult OnGet(string? returnUrl)=>LocalRedirect(RutasError.Local(returnUrl));
}