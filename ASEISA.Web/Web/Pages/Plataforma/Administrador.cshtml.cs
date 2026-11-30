using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using ASEISA.Plataforma;
using Web.Servicios;
namespace Web.Pages.Plataforma;
[Authorize(Roles="Superadministrador")]
public sealed class AdministradorModel:PlataformaPageModel
{
    public AdministradorModel(PlataformaApiService api):base(api){}
    [BindProperty,ValidateNever]public PersonaPlataforma Alta{get;set;}=new();
    [BindProperty,ValidateNever]public EdicionAdministradorPlataforma Edicion{get;set;}=new();
    [BindProperty]public int? IdEmpresaSeleccionada{get;set;}
    public VistaPlataforma Vista{get;set;}=new();
    public AdministradorPlataforma? Usuario{get;set;}
    // La ruta determina si la empresa es fija; un campo POST no puede cambiar ese contexto.
    private int? EmpresaRuta=>int.TryParse(RouteData.Values["empresa"]?.ToString(),out var id)&&id>0?id:null;
    public bool EmpresaFija=>EmpresaRuta.HasValue;
    public EmpresaPlataforma Empresa=>Vista.Empresas.FirstOrDefault(e=>e.IdEmpresa==(EmpresaRuta??IdEmpresaSeleccionada))??new();
    public IEnumerable<EmpresaPlataforma> EmpresasActivas=>Vista.Empresas.Where(e=>e.Estado=="Activo").OrderBy(e=>e.RazonSocial);
    private async Task Cargar(int? id)
    {
        if(RouteData.Values["empresa"]!=null && !EmpresaFija)throw new UsuariosApiException(System.Net.HttpStatusCode.NotFound);
        if(id.HasValue && !EmpresaFija)throw new UsuariosApiException(System.Net.HttpStatusCode.NotFound);
        Vista=await Api.Consultar(Token,EmpresaRuta);
        if(id.HasValue)Usuario=Vista.Administradores.FirstOrDefault(u=>u.IdUsuario==id)??throw new UsuariosApiException(System.Net.HttpStatusCode.NotFound);
    }
    public async Task<IActionResult> OnGetAsync(int? id)
    {try{await Cargar(id);if(Usuario!=null)Edicion=new(){Nombre=Usuario.Nombre,PrimerApellido=Usuario.PrimerApellido,SegundoApellido=Usuario.SegundoApellido,Correo=Usuario.Correo};return Page();}catch(Exception e){return Error(e);}}
    public async Task<IActionResult> OnPostGuardarAsync(int? id)
    {
        try{
            await Cargar(id);
            if(id.HasValue){if(!TryValidateModel(Edicion,nameof(Edicion)))return Page();await Api.Editar(Token,EmpresaRuta!.Value,id.Value,Edicion);TempData["Mensaje"]="Datos personales del administrador actualizados.";}
            else{
                var datosValidos=TryValidateModel(Alta,nameof(Alta));
                var empresa=EmpresaRuta??IdEmpresaSeleccionada;
                if(!empresa.HasValue || !Vista.Empresas.Any(e=>e.IdEmpresa==empresa && e.Estado=="Activo"))
                {ModelState.AddModelError(nameof(IdEmpresaSeleccionada),"Seleccione una empresa activa y disponible.");return Page();}
                if(!datosValidos || !ModelState.IsValid)return Page();
                await Api.Registrar(Token,empresa.Value,Alta);TempData["Mensaje"]="Administrador registrado. Invitación programada; no implica entrega confirmada.";
                return RedirectToPage("Empresa",new{id=empresa.Value});
            }
            return RedirectToPage("Empresa",new{id=EmpresaRuta});
        }catch(Exception e){return Error(e);}
    }
    public async Task<IActionResult> OnPostAccionAsync(int id,string accion,bool? activo)
    {
        ModelState.Clear();try{
            if(!EmpresaRuta.HasValue)return BadRequest();
            await Cargar(id);Edicion=new(){Nombre=Usuario!.Nombre,PrimerApellido=Usuario.PrimerApellido,SegundoApellido=Usuario.SegundoApellido,Correo=Usuario.Correo};
            if(accion=="enlace"){await Api.Enlace(Token,EmpresaRuta.Value,id);TempData["Mensaje"]="Enlace de contraseña programado; no implica entrega confirmada.";}
            else if(accion=="estado" && activo.HasValue){await Api.Estado(Token,EmpresaRuta.Value,id,activo.Value);TempData["Mensaje"]=activo.Value?"Administrador activado.":"Administrador desactivado.";}
            else return BadRequest();
            return RedirectToPage(new{empresa=EmpresaRuta.Value,id});
        }catch(Exception e){return Error(e);}
    }
}