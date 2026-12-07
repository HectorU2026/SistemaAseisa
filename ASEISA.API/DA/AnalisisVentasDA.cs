using Abstracciones.Interfaces.DA;
using Abstracciones.Modelos;
using Dapper;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Text.Json;
namespace DA;
public sealed class AnalisisVentasDA(IRepositorioDapper repositorio):IAnalisisVentasDA
{
 public async Task<AnalisisVentasResponse> Consultar(int empresa,AnalisisVentasFiltro filtro,bool exportar,bool soloCatalogos,CancellationToken ct)
 {
  try {
  using var conexion=new SqlConnection(repositorio.ObtenerRepositorio().ConnectionString);
  using var resultados=await conexion.QueryMultipleAsync(new CommandDefinition("dbo.ObtenerAnalisisVentas",new {
   id_empresa=empresa,desde=filtro.Desde.Date,hasta=filtro.Hasta.Date,estados=JsonSerializer.Serialize(filtro.Estados),
   busqueda=filtro.Busqueda?.Trim(),orden=filtro.Orden,descendente=filtro.Descendente,pagina=filtro.Pagina,
   tamano_pagina=filtro.TamanoPagina,exportar,solo_catalogos=soloCatalogos
  },commandType:CommandType.StoredProcedure,cancellationToken:ct));
  var respuesta=new AnalisisVentasResponse {Estados=(await resultados.ReadAsync<EstadoReporteVentas>()).ToList()};
  if(soloCatalogos)return respuesta;
  respuesta.Empresa=await resultados.ReadSingleAsync<string>();
  respuesta.Operaciones=(await resultados.ReadAsync<OperacionReporteVentas>()).ToList();
  respuesta.Resumen=(await resultados.ReadAsync<ResumenVentasMoneda>()).ToList();
  var conteo=await resultados.ReadSingleAsync<Conteo>();
  respuesta.TotalRegistros=conteo.TotalRegistros;respuesta.TotalOrdenes=conteo.TotalOrdenes;
  return respuesta;
  } catch(SqlException e) when(e.Number==51601){throw new System.ComponentModel.DataAnnotations.ValidationException("Revise las fechas, la página y los estados seleccionados.");}
 }
 private sealed class Conteo {public int TotalRegistros {get;set;} public int TotalOrdenes {get;set;}}
}
