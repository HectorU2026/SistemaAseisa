using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using ASEISA.Plataforma;
using Web.Servicios;
namespace Web.Pages.Plataforma;
[Authorize(Roles="Superadministrador")]
public sealed class AdministradorModel:PlataformaPageModel
{
    private readonly ILogger<AdministradorModel>? logger;
    public AdministradorModel(PlataformaApiService api,ILogger<AdministradorModel>? logger=null):base(api){this.logger=logger;}
    // El modelo inactivo nunca participa en el binding automático de Razor.
    [BindNever]public PersonaPlataforma Alta{get;set;}=new();
    [BindNever]public EdicionAdministradorPlataforma Edicion{get;set;}=new();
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
        var handler=id.HasValue?"Guardar.Edicion":"Guardar.Alta";
        try{
            await Cargar(id);
            if(id.HasValue){
                var valido=await TryUpdateModelAsync(Edicion,nameof(Edicion),
                    x=>x.Nombre,x=>x.PrimerApellido,x=>x.SegundoApellido,x=>x.Correo);
                if(!valido || !ModelState.IsValid)return FormularioInvalido(handler);
                await Api.Editar(Token,EmpresaRuta!.Value,id.Value,Edicion);
                TempData["Mensaje"]="Datos personales del administrador actualizados.";
                return RedirectToPage("Empresa",new{id=EmpresaRuta});
            }
            var datosValidos=await TryUpdateModelAsync(Alta,nameof(Alta),
                x=>x.Nombre,x=>x.PrimerApellido,x=>x.SegundoApellido,x=>x.Correo,
                x=>x.TipoCliente,x=>x.Identificacion,x=>x.Telefono,x=>x.Direccion);
            var empresa=EmpresaRuta??IdEmpresaSeleccionada;
            if(!empresa.HasValue || !Vista.Empresas.Any(e=>e.IdEmpresa==empresa && e.Estado=="Activo"))
                ModelState.AddModelError(nameof(IdEmpresaSeleccionada),"Seleccione una empresa activa y disponible.");
            if(!datosValidos || !ModelState.IsValid)return FormularioInvalido(handler);
            await Api.Registrar(Token,empresa!.Value,Alta);
            TempData["Mensaje"]="Administrador registrado. Invitación programada; no implica entrega confirmada.";
            return RedirectToPage("Empresa",new{id=empresa.Value});
        }catch(Exception e){
            if(e is UsuariosApiException api && api.Codigo=="CORREO_DUPLICADO"){
                ModelState.AddModelError((id.HasValue?nameof(Edicion):nameof(Alta))+".Correo","El correo electrónico ya está registrado.");
                return FormularioInvalido(handler);
            }
            var resultado=Error(e);
            if(resultado is PageResult)PrepararValidaciones(handler);
            return resultado;
        }
    }
    public async Task<IActionResult> OnPostAccionAsync(int id,string accion,bool? activo)
    {
        try{
            if(!EmpresaRuta.HasValue)return BadRequest();
            await Cargar(id);Edicion=new(){Nombre=Usuario!.Nombre,PrimerApellido=Usuario.PrimerApellido,SegundoApellido=Usuario.SegundoApellido,Correo=Usuario.Correo};
            if(!ModelState.IsValid)return FormularioInvalido("Accion");
            if(accion=="enlace"){await Api.Enlace(Token,EmpresaRuta.Value,id);TempData["Mensaje"]="Enlace de contraseña programado; no implica entrega confirmada.";}
            else if(accion=="estado" && activo.HasValue){await Api.Estado(Token,EmpresaRuta.Value,id,activo.Value);TempData["Mensaje"]=activo.Value?"Administrador activado.":"Administrador desactivado.";}
            else return BadRequest();
            return RedirectToPage(new{empresa=EmpresaRuta.Value,id});
        }catch(Exception e){var resultado=Error(e);if(resultado is PageResult)PrepararValidaciones("Accion");return resultado;}
    }
    private IActionResult FormularioInvalido(string handler)
    {
        PrepararValidaciones(handler);
        return Page();
    }
    private void PrepararValidaciones(string handler)
    {
        // Sólo mensajes de campos conocidos del formulario. Nunca copiar valores o excepciones.
        foreach(var entrada in ModelState.Where(x=>x.Value?.Errors.Count>0).ToArray()){
            var campo=entrada.Key;
            string? mensaje=campo switch{
                "Alta.Nombre" or "Edicion.Nombre"=>MensajesFormularioAdministrador.Nombre,
                "Alta.PrimerApellido" or "Edicion.PrimerApellido"=>MensajesFormularioAdministrador.PrimerApellido,
                "Alta.SegundoApellido" or "Edicion.SegundoApellido"=>MensajesFormularioAdministrador.SegundoApellido,
                "Alta.Correo" or "Edicion.Correo"=>entrada.Value!.Errors.Any(e=>e.ErrorMessage=="El correo electrónico ya está registrado.")
                    ?"El correo electrónico ya está registrado.":MensajesFormularioAdministrador.Correo,
                "Alta.TipoCliente"=>MensajesFormularioAdministrador.TipoCliente,
                "Alta.Identificacion"=>MensajesFormularioAdministrador.Identificacion,
                "Alta.Telefono"=>MensajesFormularioAdministrador.Telefono,
                "Alta.Direccion"=>MensajesFormularioAdministrador.Direccion,
                nameof(IdEmpresaSeleccionada)=>"Seleccione una empresa activa y disponible.",
                "accion"=>"Seleccione una acción válida.",
                "activo"=>"Seleccione un estado válido.",
                _=>null
            };
            if(mensaje!=null){entrada.Value!.Errors.Clear();entrada.Value.Errors.Add(mensaje);}
        }
        var claves=ModelState.Where(x=>x.Value?.Errors.Count>0).Select(x=>x.Key).OrderBy(x=>x,StringComparer.Ordinal).ToArray();
        if(claves.Length==0)return;
        // Las claves se originan en el binding explícito de propiedades conocidas, no en valores del POST.
        logger?.LogWarning(new EventId(1201,"ValidacionAdministrador"),
            "Validación de formulario. Handler {Handler}; claves {Claves}; cantidad {Cantidad}; referencia {Referencia}.",
            handler,string.Join(",",claves.Select(k=>string.IsNullOrEmpty(k)?"(general)":k)),
            ModelState.Values.Sum(x=>x.Errors.Count),HttpContext.TraceIdentifier);
    }
}

public static class MensajesFormularioAdministrador
{
    public const string Nombre="Ingrese el nombre; debe contener como máximo 80 caracteres.";
    public const string PrimerApellido="Ingrese el primer apellido; debe contener como máximo 80 caracteres.";
    public const string SegundoApellido="El segundo apellido debe contener como máximo 80 caracteres.";
    public const string Correo="Ingrese un correo electrónico válido de hasta 150 caracteres.";
    public const string TipoCliente="La cuenta administradora requiere identificación de persona física.";
    public const string Identificacion="Ingrese una cédula física de 9 dígitos, comenzando del 1 al 9 (1-2345-6789).";
    public const string Telefono="Ingrese un teléfono completo de 8 dígitos (1234-5678) o deje el campo vacío.";
    public const string Direccion="La dirección debe contener como máximo 250 caracteres.";
}
