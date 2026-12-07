using Abstracciones.Modelos;
using Abstracciones.Interfaces.DA;
using Abstracciones.Interfaces.Flujo;
namespace Flujo;
public sealed class PanelPrincipalFlujo(IPanelPrincipalDA da):IPanelPrincipalFlujo{
 public async Task<PanelPrincipalResponse> Consultar(int empresa,PermisosPanel permisos,CancellationToken ct){
  if(empresa<=0)throw new UnauthorizedAccessException();var datos=await da.Consultar(empresa,permisos,ct);datos.Permisos=permisos;
  if(!permisos.Finanzas){datos.VentasMes=[];datos.ComprasMes=[];datos.VentasSemestre=[];datos.ComprasSemestre=[];datos.FacturacionMes=null;datos.FacturasPendientes=null;datos.Actividad.RemoveAll(a=>a.Modulo!="Inventario");}
  if(permisos.Finanzas&&!permisos.BitacoraCompleta)datos.Actividad.RemoveAll(a=>a.Modulo=="Inventario");
  if(!permisos.Inventario)datos.EstadoInventario=null;datos.Actividad=datos.Actividad.Take(5).ToList();
  if(!permisos.Productos)datos.ProductosActivos=null;if(!permisos.ActividadInventario&&!permisos.BitacoraCompleta)datos.Actividad.RemoveAll(a=>a.Modulo=="Inventario");return datos;
 }
}
