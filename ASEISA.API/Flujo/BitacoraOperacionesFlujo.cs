using Abstracciones.Interfaces.DA;
using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using System.ComponentModel.DataAnnotations;
namespace Flujo;
public sealed class BitacoraOperacionesFlujo(IBitacoraOperacionesDA da):IBitacoraOperacionesFlujo{
 public async Task<BitacoraResponse> Consultar(int empresa,bool soloFinanzas,BitacoraFiltro filtro,CancellationToken ct){
  if(empresa<=0)throw new UnauthorizedAccessException();Validator.ValidateObject(filtro,new ValidationContext(filtro),true);
  return await da.Consultar(empresa,soloFinanzas,filtro,ct);
 }
}
