using Microsoft.AspNetCore.Mvc;
using Web.Servicios;
namespace Web.Pages.Compras;
public sealed class CrearModel(ComprasApiService api):FormularioCompraModel(api){public override bool Editando=>false;public Task<IActionResult> OnGetAsync()=>Cargar(null);public Task<IActionResult> OnPostAsync()=>Guardar(null);}