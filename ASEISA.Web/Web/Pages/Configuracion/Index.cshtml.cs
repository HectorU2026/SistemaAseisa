using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Web.Modelos;
namespace Web.Pages.Configuracion;
[Authorize]
public sealed class IndexModel:PageModel{
 public IEnumerable<AccesoConfiguracion> Accesos=>CentroConfiguracion.Para(User);
 public IActionResult OnGet(){if(User.IsInRole("Superadministrador"))return RedirectToPage("/Plataforma/Index");return CentroConfiguracion.Visible(User)?Page():Forbid();}
}
