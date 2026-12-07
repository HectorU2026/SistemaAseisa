using Abstracciones.Interfaces.DA;
using Abstracciones.Modelos;
using Dapper;
using Microsoft.Data.SqlClient;
using System.Data;
namespace DA;
public sealed class VentasVendedorDA(IRepositorioDapper repositorio):IVentasVendedorDA
{
 private SqlConnection Conexion()=>new(repositorio.ObtenerRepositorio().ConnectionString);
 public async Task<VentasVendedorResponse> Consultar(int empresa,VentasVendedorFiltro filtro,bool exportar,bool soloCatalogo,CancellationToken ct)
 {
  using var conexion=Conexion();
  using var multi=await conexion.QueryMultipleAsync(new CommandDefinition("dbo.ObtenerVentasPorVendedor",new {
   empresa,desde=filtro.Desde.Date,hasta=filtro.Hasta.Date,id_vendedor=filtro.IdVendedor,sin_vendedor=filtro.SinVendedor,
   incluir_inactivos=filtro.IncluirInactivos,busqueda=filtro.Busqueda?.Trim(),orden=filtro.Orden,descendente=filtro.Descendente,
   pagina=filtro.Pagina,tamano_pagina=filtro.TamanoPagina,exportar,solo_catalogo=soloCatalogo
  },commandType:CommandType.StoredProcedure,cancellationToken:ct));
  var datos=new VentasVendedorResponse{Vendedores=(await multi.ReadAsync<ResponsableVentaItem>()).ToList()};
  if(soloCatalogo)return datos;
  datos.Empresa=await multi.ReadSingleAsync<string>();datos.Grupos=(await multi.ReadAsync<GrupoVentasVendedor>()).ToList();
  datos.Resumen=(await multi.ReadAsync<ResumenVentasVendedor>()).ToList();
  var conteo=await multi.ReadSingleAsync<Conteo>();datos.TotalGrupos=conteo.TotalGrupos;datos.TotalVendedores=conteo.TotalVendedores;datos.TotalOperaciones=conteo.TotalOperaciones;datos.SinVendedor=conteo.SinVendedor;
  return datos;
 }
 public async Task<List<ResponsableVentaItem>> Asignables(int empresa,int actor,CancellationToken ct)
 {
  using var conexion=Conexion();return (await conexion.QueryAsync<ResponsableVentaItem>(new CommandDefinition("dbo.ObtenerResponsablesVenta",new {empresa,actor},commandType:CommandType.StoredProcedure,cancellationToken:ct))).ToList();
 }
 private sealed class Conteo {public int TotalGrupos{get;set;}public int TotalVendedores{get;set;}public int TotalOperaciones{get;set;}public int SinVendedor{get;set;}}
}
