using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Web.Modelos;
namespace Web.Pages.Configuracion;
[Authorize]
public sealed class IndexModel:PageModel{
 public IEnumerable<AccesoConfiguracion> Accesos=>CentroConfiguracion.Para(User);
 public IActionResult OnGet(){if(User.IsInRole("Superadministrador"))return RedirectToPage("/Plataforma/Index");if(CentroConfiguracion.Visible(User))return Page();if(User.IsInRole("Contador")||User.IsInRole("Auxiliar"))return RedirectToPage("/Contabilidad/Index_Contabilidad");return Forbid();}
}
