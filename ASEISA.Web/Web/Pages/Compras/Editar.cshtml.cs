using Microsoft.AspNetCore.Mvc;
using Web.Servicios;
namespace Web.Pages.Compras;
public sealed class EditarModel(ComprasApiService api):FormularioCompraModel(api){[BindProperty(SupportsGet=true)]public int Id{get;set;}public override bool Editando=>true;public Task<IActionResult> OnGetAsync()=>Cargar(Id);public Task<IActionResult> OnPostAsync()=>Guardar(Id);}