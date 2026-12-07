using System.Security.Claims;
namespace Abstracciones.Modelos;
public sealed class PermisosPanel{
 public bool Inventario{get;set;}public bool Bitacora{get;set;}public bool BitacoraCompleta{get;set;}public bool Finanzas{get;set;}public bool Productos{get;set;}public bool ActividadInventario{get;set;}
 public static PermisosPanel Desde(ClaimsPrincipal usuario)=>new(){Inventario=new[]{"Administrador","Contador","Auxiliar"}.Any(usuario.IsInRole),Bitacora=usuario.IsInRole("Administrador")||usuario.IsInRole("Contador"),BitacoraCompleta=usuario.IsInRole("Administrador"),Finanzas=usuario.IsInRole("Administrador")||usuario.IsInRole("Contador"),Productos=new[]{"Administrador","Contador","Auxiliar","Comprador","Vendedor"}.Any(usuario.IsInRole),ActividadInventario=new[]{"Administrador","Contador","Comprador"}.Any(usuario.IsInRole)};
}
public sealed class ImportePanel{public string Moneda{get;set;}="";public decimal? Total{get;set;}public int Documentos{get;set;}}
public sealed class MesVentaPanel{public DateTime Mes{get;set;}public string Moneda{get;set;}="";public decimal? Total{get;set;}public int Documentos{get;set;}}
public sealed class ActividadPanel{public string Modulo{get;set;}="";public string Accion{get;set;}="";public string? Referencia{get;set;}public DateTime Fecha{get;set;}}
public sealed class FacturasMesPanel{public int Pagadas{get;set;}public int Pendientes{get;set;}public int PorRevisar{get;set;}}
public sealed class InventarioPanel{public int ConExistencias{get;set;}public int SinExistencias{get;set;}public int NoInventariables{get;set;}}
public sealed class PanelPrincipalResponse{
 public string Empresa{get;set;}="";public DateTime MesActual{get;set;}public PermisosPanel Permisos{get;set;}=new();
 public List<ImportePanel> VentasMes{get;set;}=[];public List<ImportePanel> ComprasMes{get;set;}=[];public List<MesVentaPanel> VentasSemestre{get;set;}=[];public List<MesVentaPanel> ComprasSemestre{get;set;}=[];public FacturasMesPanel? FacturacionMes{get;set;}public InventarioPanel? EstadoInventario{get;set;}
 public int? FacturasPendientes{get;set;}public int? ProductosActivos{get;set;}public List<ActividadPanel> Actividad{get;set;}=[];
}
