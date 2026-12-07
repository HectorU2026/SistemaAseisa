using Abstracciones.Interfaces.DA;
using Abstracciones.Modelos;
using Dapper;
using Microsoft.Data.SqlClient;
using System.Data;
namespace DA;
public sealed class VentasClienteDA(IRepositorioDapper repositorio):IVentasClienteDA
{
 private SqlConnection Conexion()=>new(repositorio.ObtenerRepositorio().ConnectionString);
 public async Task<VentasClienteResponse> Consultar(int empresa,VentasClienteFiltro filtro,bool exportar,bool soloCatalogo,CancellationToken ct)
 {
  using var conexion=Conexion();
  using var multi=await conexion.QueryMultipleAsync(new CommandDefinition("dbo.ObtenerVentasPorCliente",new {
   empresa,desde=filtro.Desde.Date,hasta=filtro.Hasta.Date,id_cliente=filtro.IdCliente,
   incluir_inactivos=filtro.IncluirInactivos,busqueda=filtro.Busqueda?.Trim(),orden=filtro.Orden,descendente=filtro.Descendente,
   pagina=filtro.Pagina,tamano_pagina=filtro.TamanoPagina,exportar,solo_catalogo=soloCatalogo
  },commandType:CommandType.StoredProcedure,cancellationToken:ct));
  var datos=new VentasClienteResponse{Clientes=(await multi.ReadAsync<ClienteReporteItem>()).ToList()};
  if(soloCatalogo)return datos;
  datos.Empresa=await multi.ReadSingleAsync<string>();datos.Grupos=(await multi.ReadAsync<GrupoVentasCliente>()).ToList();
  datos.Resumen=(await multi.ReadAsync<ResumenVentasCliente>()).ToList();
  var conteo=await multi.ReadSingleAsync<Conteo>();datos.TotalGrupos=conteo.TotalGrupos;datos.TotalClientes=conteo.TotalClientes;datos.TotalOperaciones=conteo.TotalOperaciones;
  return datos;
 }
 private sealed class Conteo {public int TotalGrupos{get;set;}public int TotalClientes{get;set;}public int TotalOperaciones{get;set;}}
}
