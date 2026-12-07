using Abstracciones.Interfaces.DA;
using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using System.ComponentModel.DataAnnotations;
namespace Flujo;
public sealed class ExistenciasFlujo(IExistenciasDA da):IExistenciasFlujo
{
 private static void ValidarEmpresa(int empresa)
 {
  if(empresa<=0)throw new UnauthorizedAccessException("No se cuenta con una empresa autorizada.");
 }
 public Task<ExistenciasResponse> Consultar(int empresa,ExistenciasFiltro filtro,bool exportar,CancellationToken ct)
 {
  ValidarEmpresa(empresa);Validator.ValidateObject(filtro,new ValidationContext(filtro),true);
  return da.Consultar(empresa,filtro,exportar,false,ct);
 }
 public async Task<CatalogosExistencias> Catalogos(int empresa,CancellationToken ct)
 {
  ValidarEmpresa(empresa);var datos=await da.Consultar(empresa,new(),false,true,ct);return datos.Catalogos;
 }
}
