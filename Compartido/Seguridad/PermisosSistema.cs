using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
namespace ASEISA.Autorizacion;
// Matriz central SES-008. Se evalúa sobre los roles vigentes reconstruidos en cada solicitud.
public static class PermisosSistema{
 public const string A="Administrador",C="Contador",V="Vendedor",X="Auxiliar",B="Comprador",S="Superadministrador";
 public static readonly IReadOnlyDictionary<string,string[]> Matriz=new Dictionary<string,string[]>(StringComparer.OrdinalIgnoreCase){
 ["usuarios"]=[A],["contactos"]=[A],["configuracion"]=[A,C,X],["pagos.configurar"]=[A],
 ["ventas.consultar"]=[A,V],["ventas.gestionar"]=[A,V],["ventas.facturar"]=[V,C],["ventas.detalle.facturar"]=[A,V,C],
 ["facturas.consultar"]=[V,C],["facturas.gestionar"]=[C],
 ["compras.consultar"]=[A,C,X,B],["compras.gestionar"]=[A,C,B],["compras.anular"]=[A,C],["compras.facturar"]=[A,C,B],
 ["inventario.consultar"]=[A,C,X,B,V],["inventario.gestionar"]=[A,C,B],["inventario.estado"]=[A,C],["inventario.costos"]=[A,C,B],
 ["activos.consultar"]=[A,C,X],["activos.gestionar"]=[A,C],
 ["bancos.consultar"]=[A,C,X],["bancos.gestionar"]=[A,C],["bancos.cobrar"]=[A,C],
 ["cxc.consultar"]=[C],["cxp.consultar"]=[A,C,X],
 ["contabilidad.consultar"]=[A,C,X],["contabilidad.gestionar"]=[A,C,X],["contabilidad.administrar"]=[A,C],
 ["reportes.exportar"]=[A,C],["reportes.consultar"]=[A,C],["reportes.existencias"]=[A,C,X],["bitacora"]=[A,C],["plataforma"]=[S]
 };
 public static bool Tiene(ClaimsPrincipal u,string permiso){
  if(u.Identity?.IsAuthenticated!=true)return false;
  if(permiso=="plataforma")return u.IsInRole(S);
  if(permiso=="sesion")return true;
  if(u.IsInRole(S))return false; // Prohibición explícita, aun con roles empresariales adicionales.
  return permiso=="sesion"||Matriz.TryGetValue(permiso,out var roles)&&roles.Any(u.IsInRole);
 }
 public static string Api(string controlador,string accion,bool seguridad=false){
  var c=controlador.ToLowerInvariant();var a=accion.Replace("Async","",StringComparison.Ordinal).ToLowerInvariant();
  if(c is "plataforma" or "superadministradores")return "plataforma";
  if(c=="sesion")return "sesion";
  if(seguridad)return c=="administracionusuarios"?"usuarios":c=="usuario"&&a=="obtenerusuario"?"sesion":"denegado";
  if(c is "reportes" or "analisisventas" or "ventasvendedor" or "ventascliente" or "analisiscompras" && (a.StartsWith("exportar")||a is "excel" or "pdf"))return "reportes.exportar";
  return c switch{
   "responsablesventa"=>"ventas.gestionar","catalogofacturacion"=>"ventas.detalle.facturar","catalogocobros"=>"bancos.cobrar","catalogoventas"=>"ventas.gestionar","panelprincipal"=>"sesion","bitacoraoperaciones"=>"bitacora","bitacora"=>"denegado",
   "usuario"=>"usuarios","empresa"=>"denegado","contacto"=>a=="catalogoventas"?"ventas.gestionar":"contactos",
   "terminopago" or "metodopago"=>"pagos.configurar",
   "cotizacion"=>a=="facturar"?"ventas.facturar":a is "obtenercotizacionporid" or "obtenercotizaciones"?"ventas.detalle.facturar":a.Contains("obtener")?"ventas.consultar":"ventas.gestionar",
   "factura"=>a is "obtener" or "obtenerestados" or "obtenerdetalle"?"facturas.consultar":"facturas.gestionar",
   "facturaflujo"=>"facturas.consultar","facturapagada" or "facturareporte"=>"facturas.gestionar",
   "compra"=>a is "obtener" or "obtenerdetalle" or "obtenercatalogos"?"compras.consultar":a=="anular"?"compras.anular":a=="facturarordencompra"?"compras.facturar":"compras.gestionar",
   "producto"=>a=="obtenerproductos"?"inventario.consultar":a=="inhabilitarproducto"?"inventario.estado":"inventario.gestionar",
   "bodega" or "ingresoproducto" or "inventariofisico"=>"inventario.gestionar",
   "activofijo"=>a=="obtenerhistorialdepreciacion"?"activos.consultar":"activos.gestionar",
   "banco"=>a=="registrarpagocliente"||a=="catalogocobros"?"bancos.cobrar":a is "obtenercuentasbancarias" or "obtenermovimientosbancarios"?"bancos.consultar":"bancos.gestionar",
   "cuentasporcobrar"=>"cxc.consultar","cuentasporpagar"=>"cxp.consultar",
   "cuentacontable" or "distribucionanalitica"=>a.Contains("habilitar")||a=="agregarraiz"?"contabilidad.administrar":a.StartsWith("obtener")?"contabilidad.consultar":"contabilidad.gestionar",
   "contabilidad"=>a is "configuracion" or "generar" or "periodo"?"contabilidad.administrar":a is "catalogos" or "asientos" or "asiento"?"contabilidad.consultar":"contabilidad.gestionar",
   "existencias"=>a is "excel" or "pdf"?"reportes.exportar":"reportes.existencias",
   "analisisventas" or "ventasvendedor" or "ventascliente" or "analisiscompras" or "reportes"=>"reportes.consultar",
   _=>"denegado"
  };
 }
 public static bool PublicoApi(string c,string a,bool seguridad){
  a=a.Replace("Async","",StringComparison.Ordinal).ToLowerInvariant();
  return seguridad&&(c=="Autenticacion"&&new[]{"post","recuperarcontrasena","cambiarcontrasena"}.Contains(a)||c=="Usuario"&&a=="post")||!seguridad&&c=="Empresa"&&a=="obtenernombreempresa";
 }
 public static string Pagina(string pagina,string verbo="GET",string handler="",string? apartado=null){
  var p=pagina.ToLowerInvariant().TrimEnd('/');var h=handler.ToLowerInvariant().Replace("async","");bool post=verbo.Equals("POST",StringComparison.OrdinalIgnoreCase);
  if(p.StartsWith("/plataforma"))return "plataforma";
  if(p is "" or "/index")return "sesion";
  if(p.StartsWith("/seguridad/")||p=="/error")return "sesion";
  if(p=="/usuarios"||p.StartsWith("/usuarios/"))return "usuarios";
  if(p=="/sistema/bitacora")return "bitacora";
  if(p.StartsWith("/configuracion"))return "configuracion";
  if(p.StartsWith("/contacto/"))return "contactos";
  if(p.StartsWith("/terminopago/")||p.StartsWith("/metodopago/"))return "pagos.configurar";
  if(p=="/ventas/ventas"&&!post||p=="/ventas/detalle")return h.Contains("facturar")?"ventas.facturar":post&&p=="/ventas/ventas"?"ventas.gestionar":"ventas.detalle.facturar";
  if(p.StartsWith("/ventas/"))return h.Contains("facturar")?"ventas.facturar":p.EndsWith("/crear")||p.EndsWith("/editar")||post&&p.EndsWith("/ventas")?"ventas.gestionar":"ventas.consultar";
  if(p.StartsWith("/facturacion/"))return p.Contains("/pagadas")||p.Contains("/reporte")||post?"facturas.gestionar":"facturas.consultar";
  if(p.StartsWith("/compras/"))return h.Contains("anular")?"compras.anular":h.Contains("facturar")?"compras.facturar":p.EndsWith("/crear")||p.EndsWith("/editar")||h.Contains("estado")?"compras.gestionar":"compras.consultar";
  if(p.StartsWith("/inventario/"))return h.Contains("inhabilitar")?"inventario.estado":p.EndsWith("/listado")?"inventario.consultar":"inventario.gestionar";
  if(p.StartsWith("/activosfijos/"))return p.EndsWith("/listado")?"activos.consultar":"activos.gestionar";
  if(p=="/banco/bancos")return "bancos.gestionar";
  if(p.StartsWith("/banco/"))return p.EndsWith("/registrarpago")?"bancos.cobrar":p.EndsWith("/agregarcuentabancaria")?"bancos.gestionar":"bancos.consultar";
  if(p.StartsWith("/cuentasporcobrar/"))return "cxc.consultar";
  if(p.StartsWith("/cuentasporpagar/"))return "cxp.consultar";
  if(p.StartsWith("/contabilidad/"))return h.Contains("habilitar")||h.Contains("cambiarestado")||h.Contains("periodo")||h.Contains("actividad")||h.Contains("correccion")||apartado=="configuracion"?"contabilidad.administrar":post||p.Contains("formulario_")?"contabilidad.gestionar":"contabilidad.consultar";
  if(p.StartsWith("/reportes/")&&h.Contains("exportar"))return "reportes.exportar";
  if(p=="/reportes")return "reportes.existencias";
  if(p.StartsWith("/reportes/"))return p.EndsWith("/existencias")||p.EndsWith("/movimientosinventario")||p.EndsWith("/trazabilidadproducto")||p.EndsWith("/index")?"reportes.existencias":"reportes.consultar";
  return "denegado";
 }
 public static bool Categoria(ClaimsPrincipal u,string categoria)=>categoria switch{
  "comercial"=>new[]{"ventas.consultar","facturas.consultar","contactos"}.Any(p=>Tiene(u,p)),
  "operaciones"=>new[]{"inventario.consultar","compras.consultar","activos.consultar"}.Any(p=>Tiene(u,p)),
  "finanzas"=>new[]{"bancos.consultar","cxc.consultar","cxp.consultar","contabilidad.consultar","reportes.existencias"}.Any(p=>Tiene(u,p)),_=>false};
 public static bool PuedePagina(ClaimsPrincipal u,string pagina,string verbo="GET",string handler="",string? apartado=null)=>Tiene(u,Pagina(pagina,verbo,handler,apartado));
}
