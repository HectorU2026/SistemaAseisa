using Abstracciones.Interfaces.DA;
using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using System.ComponentModel.DataAnnotations;
namespace Flujo;
public sealed class AnalisisComprasFlujo(IAnalisisComprasDA da):IAnalisisComprasFlujo
{
 private static void ValidarEmpresa(int empresa)
 {
  if(empresa<=0)throw new UnauthorizedAccessException("No se cuenta con una empresa autorizada.");
 }
 public Task<AnalisisComprasResponse> Consultar(int empresa,AnalisisComprasFiltro filtro,bool exportar,CancellationToken ct)
 {
  ValidarEmpresa(empresa);Validator.ValidateObject(filtro,new ValidationContext(filtro),true);
  return da.Consultar(empresa,filtro,exportar,false,ct);
 }
 public async Task<CatalogosComprasReporte> Catalogos(int empresa,CancellationToken ct)
 {
  ValidarEmpresa(empresa);var datos=await da.Consultar(empresa,new(),false,true,ct);return new(){Estados=datos.Estados,Proveedores=datos.Proveedores};
 }
}
