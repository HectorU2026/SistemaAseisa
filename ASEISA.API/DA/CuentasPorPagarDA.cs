using Abstracciones.Interfaces.DA;
using Abstracciones.Modelos;
using Dapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Text;
using System.Data;

namespace DA
{
    public class CuentasPorPagarDA : ICuentasPorPagarDA
    {
        IRepositorioDapper _repositorioDapper;
        private SqlConnection _sqlConnection;

        public CuentasPorPagarDA(IRepositorioDapper repositorioDapper)
        {
            _repositorioDapper = repositorioDapper;
            _sqlConnection = _repositorioDapper.ObtenerRepositorio();
        }
        public Task<IEnumerable<EstadoCuentaPorPagar>> ObtenerEstados() => _sqlConnection.QueryAsync<EstadoCuentaPorPagar>("dbo.ObtenerEstadosCuentasPorPagar",commandType:CommandType.StoredProcedure);

        public async Task<IEnumerable<CuentaPorPagar>> ObtenerCuentasPorPagar()
        {
            var sql = @"ObtenerCuentasPorPagas";
            return await _sqlConnection.QueryAsync<CuentaPorPagar>(sql);
        }

        public async Task<IEnumerable<CuentaPorPagar>> ObtenerCuentasPorPagar(int idEmpresa, string? busqueda, int? idEstado, DateTime? fechaVencimiento)
        {
            var sql = "ObtenerCuentasPorPagar";

            var resultado = await _sqlConnection.QueryAsync<CuentaPorPagar>(
                sql,
                new
                {
                    id_empresa = idEmpresa,
                    busqueda = string.IsNullOrWhiteSpace(busqueda) ? null : busqueda,
                    id_estado = idEstado,
                    fecha_vencimiento = fechaVencimiento
                },commandType:CommandType.StoredProcedure);

            return resultado;
        }
    }
}
