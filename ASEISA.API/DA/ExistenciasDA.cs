using Abstracciones.Interfaces.DA;
using Abstracciones.Modelos;
using Dapper;
using Microsoft.Data.SqlClient;
using System.Data;
namespace DA;
public sealed class ExistenciasDA(IRepositorioDapper repositorio):IExistenciasDA{
 public async Task<ExistenciasResponse> Consultar(int empresa,ExistenciasFiltro filtro,bool exportar,bool soloCatalogos,CancellationToken ct){
  using var c=new SqlConnection(repositorio.ObtenerRepositorio().ConnectionString);
  using var multi=await c.QueryMultipleAsync(new CommandDefinition("dbo.ObtenerReporteExistencias",new{id_empresa=empresa,id_producto=filtro.IdProducto,id_bodega=filtro.IdBodega,tipo=filtro.Tipo,sin_existencias=filtro.SinExistencias,busqueda=filtro.Busqueda?.Trim(),orden=filtro.Orden,descendente=filtro.Descendente,pagina=filtro.Pagina,tamano_pagina=filtro.TamanoPagina,exportar,solo_catalogos=soloCatalogos},commandType:CommandType.StoredProcedure,cancellationToken:ct));
  var datos=new ExistenciasResponse();datos.Catalogos.Productos=(await multi.ReadAsync<ProductoExistenciasItem>()).ToList();datos.Catalogos.Bodegas=(await multi.ReadAsync<BodegaExistenciasItem>()).ToList();datos.Catalogos.Tipos=(await multi.ReadAsync<string>()).ToList();if(soloCatalogos)return datos;
  datos.Empresa=await multi.ReadSingleAsync<string>();datos.Filas=(await multi.ReadAsync<FilaExistencias>()).ToList();datos.Resumen=await multi.ReadSingleAsync<ResumenExistencias>();return datos;
 }
}
