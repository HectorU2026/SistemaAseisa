using Abstracciones.Modelos;
using Abstracciones.Interfaces.DA;
using Dapper;
using Microsoft.Data.SqlClient;
using System.Data;
namespace DA;
public sealed class PanelPrincipalDA(IRepositorioDapper repositorio):IPanelPrincipalDA{
 public async Task<PanelPrincipalResponse> Consultar(int empresa,PermisosPanel permisos,CancellationToken ct){
  using var c=new SqlConnection(repositorio.ObtenerRepositorio().ConnectionString);
  using var m=await c.QueryMultipleAsync(new CommandDefinition("dbo.ObtenerPanelPrincipal",new{id_empresa=empresa,hoy=DateTime.Today,finanzas=permisos.Finanzas,productos=permisos.Productos,inventario=permisos.ActividadInventario,estado_inventario=permisos.Inventario,administrador=permisos.BitacoraCompleta},commandType:CommandType.StoredProcedure,cancellationToken:ct));
  var datos=await m.ReadSingleAsync<PanelPrincipalResponse>();datos.VentasMes=(await m.ReadAsync<ImportePanel>()).ToList();datos.ComprasMes=(await m.ReadAsync<ImportePanel>()).ToList();datos.VentasSemestre=(await m.ReadAsync<MesVentaPanel>()).ToList();datos.Actividad=(await m.ReadAsync<ActividadPanel>()).ToList();datos.ComprasSemestre=(await m.ReadAsync<MesVentaPanel>()).ToList();datos.FacturacionMes=await m.ReadSingleAsync<FacturasMesPanel>();datos.EstadoInventario=await m.ReadSingleAsync<InventarioPanel>();return datos;
 }
}
