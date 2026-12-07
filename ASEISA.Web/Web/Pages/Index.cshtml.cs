using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Web.Pages
{
    public class IndexModel : PageModel
    {
        public async Task<IActionResult> OnGetDatosAsync()
        {
            if(User.Identity?.IsAuthenticated!=true)return Unauthorized();
            if(User.IsInRole("Superadministrador"))return Forbid();
            var token=User.FindFirst("Token")?.Value;if(string.IsNullOrWhiteSpace(token))return Unauthorized();
            Response.Headers.CacheControl="no-store";
            var servicio=HttpContext.RequestServices.GetRequiredService<Web.Servicios.PanelPrincipalApiService>();
            return new JsonResult(await servicio.Consultar(token,HttpContext.RequestAborted));
        }

        public IActionResult OnGet()
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return RedirectToPage("/Seguridad/Login");
            }

            if(User.IsInRole("Superadministrador"))return RedirectToPage("/Plataforma/Index");
            return Page();
        }
    }
}
