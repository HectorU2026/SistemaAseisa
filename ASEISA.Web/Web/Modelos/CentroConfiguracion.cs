using System.Security.Claims;
namespace Web.Modelos;
public sealed record AccesoConfiguracion(string Categoria,string Nombre,string Descripcion,string Icono,string? Pagina,string? Apartado,string[] Roles);
public static class CentroConfiguracion{
 public static readonly AccesoConfiguracion[] Accesos=[
  new("Configuración empresarial","Datos de la empresa","Gestionados exclusivamente por la Superadministración de plataforma.","bi-building",null,null,["Administrador","Contador","Auxiliar"]),
  new("Configuración empresarial","Términos de pago","Plazos y condiciones comerciales.","bi-calendar-check","/TerminoPago/Listado_TerminoPago",null,["Administrador"]),
  new("Configuración financiera y contable","Métodos de pago","Medios de pago disponibles.","bi-credit-card","/MetodoPago/Listado_MetodoPago",null,["Administrador"]),
  new("Configuración financiera y contable","Impuestos","Tarifas y vigencia de impuestos.","bi-percent","/Contabilidad/Catalogos","impuestos",["Administrador","Contador","Auxiliar"]),
  new("Configuración financiera y contable","Diarios contables","Diarios y cuentas asociadas.","bi-journal","/Contabilidad/Catalogos","diarios",["Administrador","Contador","Auxiliar"]),
  new("Configuración financiera y contable","Períodos contables","Consulta y gestión de períodos según sus permisos.","bi-calendar-range","/Contabilidad/Catalogos","periodos",["Administrador","Contador","Auxiliar"]),
  new("Configuración financiera y contable","Parámetros contables","Cuentas por defecto de las integraciones.","bi-sliders","/Contabilidad/Catalogos","configuracion",["Administrador","Contador"]),
  new("Configuración financiera y contable","Cuentas contables","Catálogo de cuentas de la empresa.","bi-list-columns","/Contabilidad/Listado_CuentaContable",null,["Administrador","Contador","Auxiliar"]),
  new("Configuración financiera y contable","Distribuciones analíticas","Distribuciones para los movimientos contables.","bi-diagram-3","/Contabilidad/Listado_DistribucionAnalitica",null,["Administrador","Contador","Auxiliar"])
 ];
 public static IEnumerable<AccesoConfiguracion> Para(ClaimsPrincipal usuario)=>Accesos.Where(a=>a.Roles.Any(usuario.IsInRole));
 public static bool Visible(ClaimsPrincipal usuario)=>!usuario.IsInRole("Superadministrador")&&Para(usuario).Any(a=>a.Pagina!=null);
}
