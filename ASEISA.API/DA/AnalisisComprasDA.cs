using Abstracciones.Interfaces.DA;
using Abstracciones.Modelos;
using Dapper;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Text.Json;
namespace DA;
public sealed class AnalisisComprasDA(IRepositorioDapper repositorio):IAnalisisComprasDA
{
 public async Task<AnalisisComprasResponse> Consultar(int empresa,AnalisisComprasFiltro filtro,bool exportar,bool soloCatalogos,CancellationToken ct)
 {
  try {
  using var conexion=new SqlConnection(repositorio.ObtenerRepositorio().ConnectionString);
  using var resultados=await conexion.QueryMultipleAsync(new CommandDefinition("dbo.ObtenerAnalisisCompras",new {
   id_empresa=empresa,desde=filtro.Desde.Date,hasta=filtro.Hasta.Date,estados=JsonSerializer.Serialize(filtro.Estados),id_proveedor=filtro.IdProveedor,
   busqueda=filtro.Busqueda?.Trim(),orden=filtro.Orden,descendente=filtro.Descendente,pagina=filtro.Pagina,
   tamano_pagina=filtro.TamanoPagina,exportar,solo_catalogos=soloCatalogos
  },commandType:CommandType.StoredProcedure,cancellationToken:ct));
  var respuesta=new AnalisisComprasResponse {Estados=(await resultados.ReadAsync<EstadoReporteCompras>()).ToList()};
  respuesta.Proveedores=(await resultados.ReadAsync<ProveedorReporteItem>()).ToList();
  if(soloCatalogos)return respuesta;
  respuesta.Empresa=await resultados.ReadSingleAsync<string>();
  respuesta.Operaciones=(await resultados.ReadAsync<OperacionReporteCompras>()).ToList();
  respuesta.Resumen=(await resultados.ReadAsync<ResumenComprasMoneda>()).ToList();
  var conteo=await resultados.ReadSingleAsync<Conteo>();
  respuesta.TotalRegistros=conteo.TotalRegistros;respuesta.TotalOrdenes=conteo.TotalOrdenes;respuesta.SinMoneda=conteo.SinMoneda;
  return respuesta;
  } catch(SqlException e) when(e.Number==51801){throw new System.ComponentModel.DataAnnotations.ValidationException("Revise las fechas, la página y los estados seleccionados.");}
 }
 private sealed class Conteo {public int TotalRegistros {get;set;} public int TotalOrdenes {get;set;}public int SinMoneda {get;set;}}
}
