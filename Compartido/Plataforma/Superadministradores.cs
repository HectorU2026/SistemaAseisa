using System.ComponentModel.DataAnnotations;
using System.Text.Json;
namespace ASEISA.Plataforma;
public sealed class SuperadministradorDetalle
{
    public int IdUsuario{get;set;}public string Nombre{get;set;}="";public string PrimerApellido{get;set;}="";
    public string? SegundoApellido{get;set;}public string Correo{get;set;}="";public string NombreUsuario{get;set;}="";
    public string? Identificacion{get;set;}public string? Telefono{get;set;}public bool CorreoVerificado{get;set;}
    public string Estado{get;set;}="";public string EstadoAprobacion{get;set;}="";
}
public sealed class OperacionSuper
{
    public string Operacion{get;set;}="";public int? IdUsuario{get;set;}public bool? Activo{get;set;}public PersonaPlataforma? Datos{get;set;}
    // Una representación idéntica se usa al emitir, reservar y consumir la confirmación.
    public string Canonica()
    {
        if(Operacion is not ("Crear" or "Datos" or "Correo" or "Estado" or "Enlace") ||
            (Operacion=="Crear" ? IdUsuario.HasValue : !IdUsuario.HasValue || IdUsuario<=0))throw new ArgumentException("Operacion invalida.");
        if(Operacion=="Estado" && !Activo.HasValue)throw new ArgumentException("Estado requerido.");
        if(Operacion is "Crear" or "Datos" or "Correo")
        {
            if(Datos==null)throw new ArgumentException("Datos requeridos.");
            Datos.Nombre=(Datos.Nombre??"").Trim();Datos.PrimerApellido=(Datos.PrimerApellido??"").Trim();Datos.SegundoApellido=Datos.SegundoApellido?.Trim();
            Datos.Correo=(Datos.Correo??"").Trim();Datos.Identificacion=(Datos.Identificacion??"").Trim();
            Datos.Telefono=Datos.Telefono?.Trim();if(string.IsNullOrWhiteSpace(Datos.Telefono))Datos.Telefono=null;
            if(Datos.Telefono?.Length==8 && Datos.Telefono.All(char.IsAsciiDigit))Datos.Telefono=Datos.Telefono.Insert(4,"-");
            Validator.ValidateObject(Datos,new ValidationContext(Datos),true);
            Datos.Identificacion=ASEISA.Usuarios.ReglasRegistroUsuario.NormalizarIdentificacion(Datos.Identificacion);
        }
        else Datos=null;
        if(Operacion!="Estado")Activo=null;
        return JsonSerializer.Serialize(this);
    }
}
public sealed class ConfirmacionSuper {public string Confirmacion{get;set;}="";}
public sealed class EjecucionSuper
{
    [Required]public OperacionSuper Solicitud{get;set;}=new();
    [Required,StringLength(64,MinimumLength=64)]public string Confirmacion{get;set;}="";
    [Required,StringLength(128)]public string ContrasenaActual{get;set;}="";
}
public sealed class ResultadoSuper {public int IdUsuario{get;set;}public bool EnvioProgramado{get;set;}}