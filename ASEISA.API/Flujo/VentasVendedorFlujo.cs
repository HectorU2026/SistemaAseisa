using Abstracciones.Interfaces.DA;
using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using System.ComponentModel.DataAnnotations;
namespace Flujo;
public sealed class VentasVendedorFlujo(IVentasVendedorDA da):IVentasVendedorFlujo
{
 private static void Empresa(int empresa){if(empresa<=0)throw new UnauthorizedAccessException("No se cuenta con una empresa autorizada.");}
 public Task<VentasVendedorResponse> Consultar(int empresa,VentasVendedorFiltro filtro,bool exportar,CancellationToken ct)
 {
  Empresa(empresa);Validator.ValidateObject(filtro,new ValidationContext(filtro),true);return da.Consultar(empresa,filtro,exportar,false,ct);
 }
 public async Task<List<ResponsableVentaItem>> Catalogo(int empresa,bool inactivos,CancellationToken ct)
 {
  Empresa(empresa);return (await da.Consultar(empresa,new(){IncluirInactivos=inactivos},false,true,ct)).Vendedores;
 }
 public Task<List<ResponsableVentaItem>> Asignables(int empresa,int actor,CancellationToken ct)
 {
  Empresa(empresa);if(actor<=0)throw new UnauthorizedAccessException();return da.Asignables(empresa,actor,ct);
 }
}
