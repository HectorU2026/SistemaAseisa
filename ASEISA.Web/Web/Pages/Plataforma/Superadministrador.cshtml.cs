using ASEISA.Plataforma;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.Security.Claims;
using Web.Servicios;
namespace Web.Pages.Plataforma;
[Authorize(Roles="Superadministrador")]
public sealed class SuperadministradorModel:PlataformaPageModel
{
    public SuperadministradorModel(PlataformaApiService api):base(api){}
    [BindProperty,ValidateNever]public PersonaPlataforma Datos{get;set;}=new();
    [BindProperty]public string? ContrasenaActual{get;set;}
    public SuperadministradorDetalle? Usuario{get;set;}
    private int? Id=>int.TryParse(RouteData.Values["id"]?.ToString(),out var id)&&id>0?id:null;
    private async Task Cargar()
    {
        if(RouteData.Values["id"]!=null&&!Id.HasValue)throw new UsuariosApiException(System.Net.HttpStatusCode.NotFound);
        if(Id.HasValue){if(User.FindFirstValue(ClaimTypes.NameIdentifier)==Id.Value.ToString())throw new UsuariosApiException(System.Net.HttpStatusCode.Forbidden);Usuario=(await Api.Superadministradores(Token,Id)).SingleOrDefault()??throw new UsuariosApiException(System.Net.HttpStatusCode.NotFound);}
    }
    private void Limpiar(){ContrasenaActual=null;ModelState.Remove(nameof(ContrasenaActual));}
    private IActionResult Fallo(Exception e)
    {
        if(e is UsuariosApiException api && api.Estado is System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.TooManyRequests)
        {ModelState.AddModelError("",api.Estado==System.Net.HttpStatusCode.TooManyRequests?"Límite de intentos alcanzado. Espere antes de volver a confirmar.":"Operación rechazada. Verifique su contraseña actual y los permisos; la confirmación puede haber vencido.");return Page();}
        if(e is ArgumentException or System.ComponentModel.DataAnnotations.ValidationException){ModelState.AddModelError("","Revise los datos personales.");return Page();}
        return Error(e);
    }
    public async Task<IActionResult> OnGetAsync()
    {
        try{await Cargar();if(Usuario!=null)Datos=new(){Nombre=Usuario.Nombre,PrimerApellido=Usuario.PrimerApellido,SegundoApellido=Usuario.SegundoApellido,Correo=Usuario.Correo,Identificacion=Usuario.Identificacion??"",Telefono=Usuario.Telefono};return Page();}catch(Exception e){return Error(e);}
    }
    public async Task<IActionResult> OnPostGuardarAsync()
    {
        try{
            await Cargar();if(!TryValidateModel(Datos,nameof(Datos)))return Page();
            var op=Usuario==null?"Crear":string.Equals(Usuario.Correo,Datos.Correo.Trim(),StringComparison.OrdinalIgnoreCase)?"Datos":"Correo";
            if(op!="Datos" && string.IsNullOrEmpty(ContrasenaActual)){ModelState.AddModelError(nameof(ContrasenaActual),"Confirme con su contraseña actual.");return Page();}
            var resultado=await Api.GestionarSuper(Token,new(){Operacion=op,IdUsuario=Id,Datos=Datos},ContrasenaActual);
            TempData["Mensaje"]=op=="Crear"?"Superadministrador registrado. Invitación programada.":op=="Correo"?"Correo actualizado. Sesiones revocadas; debe verificar la nueva dirección mediante el enlace programado.":"Datos personales actualizados.";
            return RedirectToPage("Superadministradores");
        }catch(Exception e){return Fallo(e);}finally{Limpiar();}
    }
    public async Task<IActionResult> OnPostAccionAsync(string accion,bool? activo)
    {
        ModelState.Clear();
        try{
            await Cargar();if(Usuario==null)return BadRequest();
            Datos=new(){Nombre=Usuario.Nombre,PrimerApellido=Usuario.PrimerApellido,SegundoApellido=Usuario.SegundoApellido,Correo=Usuario.Correo,Identificacion=Usuario.Identificacion??"",Telefono=Usuario.Telefono};
            if(string.IsNullOrEmpty(ContrasenaActual)){ModelState.AddModelError(nameof(ContrasenaActual),"Confirme con su contraseña actual.");return Page();}
            if(accion is not ("Estado" or "Enlace") || (accion=="Estado"&&!activo.HasValue))return BadRequest();
            await Api.GestionarSuper(Token,new(){Operacion=accion,IdUsuario=Id,Activo=activo},ContrasenaActual);
            TempData["Mensaje"]=accion=="Enlace"?"Enlace programado; no implica entrega confirmada.":"Estado actualizado.";
            return RedirectToPage(new{id=Id});
        }catch(Exception e){return Fallo(e);}finally{Limpiar();}
    }
}