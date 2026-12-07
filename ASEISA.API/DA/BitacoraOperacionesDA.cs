using Abstracciones.Interfaces.DA;
using Abstracciones.Modelos;
using Dapper;
using Microsoft.Data.SqlClient;
using System.Data;
namespace DA;
public sealed class BitacoraOperacionesDA(IRepositorioDapper repositorio):IBitacoraOperacionesDA{
 public async Task<BitacoraResponse> Consultar(int empresa,bool soloFinanzas,BitacoraFiltro filtro,CancellationToken ct){
  using var c=new SqlConnection(repositorio.ObtenerRepositorio().ConnectionString);
  using var m=await c.QueryMultipleAsync(new CommandDefinition("dbo.ObtenerBitacoraOperaciones",new{id_empresa=empresa,solo_finanzas=soloFinanzas,desde=filtro.Desde,hasta=filtro.Hasta,id_usuario=filtro.IdUsuario,modulo=filtro.Modulo,operacion=filtro.Operacion,busqueda=filtro.Busqueda,orden=filtro.Orden,descendente=filtro.Descendente,pagina=filtro.Pagina,tamano_pagina=filtro.TamanoPagina},commandType:CommandType.StoredProcedure,cancellationToken:ct));
  var d=new BitacoraResponse{Empresa=await m.ReadSingleAsync<string>()};d.Usuarios=(await m.ReadAsync<UsuarioBitacora>()).ToList();d.Modulos=(await m.ReadAsync<string>()).ToList();d.Operaciones=(await m.ReadAsync<string>()).ToList();d.Filas=(await m.ReadAsync<OperacionBitacora>()).ToList();d.TotalRegistros=await m.ReadSingleAsync<int>();return d;
 }
}
