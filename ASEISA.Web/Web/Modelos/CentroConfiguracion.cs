using System.Security.Claims;
namespace Web.Modelos;
public sealed record AccesoConfiguracion(string Categoria,string Nombre,string Descripcion,string Icono,string? Pagina,string? Apartado,string[] Roles);
public static class CentroConfiguracion{
 public static readonly AccesoConfiguracion[] Accesos=[
  new("Catálogos comerciales","Términos de pago","Plazos y condiciones comerciales.","bi-calendar-check","/TerminoPago/Listado_TerminoPago",null,["Administrador"]),
  new("Catálogos comerciales","Métodos de pago","Medios de pago disponibles.","bi-credit-card","/MetodoPago/Listado_MetodoPago",null,["Administrador"])
 ];
 public static IEnumerable<AccesoConfiguracion> Para(ClaimsPrincipal usuario)=>Accesos.Where(a=>a.Roles.Any(usuario.IsInRole));
 public static bool Visible(ClaimsPrincipal usuario)=>!usuario.IsInRole("Superadministrador")&&Para(usuario).Any(a=>a.Pagina!=null);
}
