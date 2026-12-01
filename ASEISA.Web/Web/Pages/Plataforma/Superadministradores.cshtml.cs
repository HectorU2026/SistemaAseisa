using ASEISA.Plataforma;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Web.Servicios;
namespace Web.Pages.Plataforma;
[Authorize(Roles="Superadministrador")]
public sealed class SuperadministradoresModel:PlataformaPageModel
{
    public SuperadministradoresModel(PlataformaApiService api):base(api){}
    [BindProperty(SupportsGet=true)]public string? Busqueda{get;set;}
    [BindProperty(SupportsGet=true)]public string? Estado{get;set;}
    public int Actor=>int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var id)?id:0;
    public List<SuperadministradorDetalle> Usuarios{get;set;}=new();
    public async Task<IActionResult> OnGetAsync(){try{Usuarios=await Api.Superadministradores(Token);return Page();}catch(Exception e){return Error(e);}}
}