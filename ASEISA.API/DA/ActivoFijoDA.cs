using Abstracciones.Interfaces.DA;
using Abstracciones.Modelos;
using Dapper;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Text;

namespace DA
{
    public class ActivoFijoDA : IActivoFijoDA
    {
        IRepositorioDapper _repositorioDapper;
        private SqlConnection _sqlConnection;

        public ActivoFijoDA(IRepositorioDapper repositorioDapper)
        {
            _repositorioDapper = repositorioDapper;
            _sqlConnection = _repositorioDapper.ObtenerRepositorio();
        }
        public async Task<int> RegistrarActivoFijo(ActivoFijoRequest activo)
        {
            var sql = @"RegistrarActivoFijo";

            var resultado = await _sqlConnection.QueryAsync<int>(sql,
                new
                {
                    id_empresa = activo.IdEmpresa,
                    codigo = activo.Codigo,
                    nombre = activo.Nombre,
                    descripcion = activo.Descripcion,
                    fecha_adquisicion = activo.FechaAdquisicion,
                    costo_adquisicion = activo.CostoAdquisicion,
                    valor_residual = activo.ValorResidual,
                    vida_util_meses = activo.VidaUtilMeses,
                    metodo_depreciacion = activo.MetodoDepreciacion,
                    id_cuenta_activo = activo.IdCuentaActivo,
                    id_cuenta_depreciacion = activo.IdCuentaDepreciacion,
                    id_estado = activo.IdEstado,
                    id_usuario = activo.IdUsuario
                }, commandType: System.Data.CommandType.StoredProcedure);

            return resultado.FirstOrDefault();
        }

        public async Task<int> CalcularDepreciacionActivo(CalcularDepreciacionRequest request)
        {
            var sql = @"CalcularDepreciacionActivo";

            var resultado = await _sqlConnection.QueryAsync<int>(sql,
                new
                {
                    id_empresa = request.IdEmpresa,
                    id_activo_fijo = request.IdActivoFijo,
                    periodo = request.Periodo,
                    id_estado = request.IdEstado,
                    id_usuario = request.IdUsuario
                }, commandType: System.Data.CommandType.StoredProcedure);

            return resultado.FirstOrDefault();
        }

        public async Task<IEnumerable<DepreciacionHistorialResponse>> ObtenerHistorialDepreciacion(int idEmpresa, int idActivoFijo)
        {
            var sql = @"ObtenerHistorialDepreciacion";

            var filas = await _sqlConnection.QueryAsync(sql,
                new
                {
                    id_empresa = idEmpresa,
                    id_activo_fijo = idActivoFijo
                }, commandType: System.Data.CommandType.StoredProcedure);

            var lista = new List<DepreciacionHistorialResponse>();

            foreach (var row in filas)
            {
                var dict = (IDictionary<string, object>)row;
                lista.Add(new DepreciacionHistorialResponse
                {
                    IdDepreciacion = dict.TryGetValue("id_depreciacion", out var vIdDep) && vIdDep != null ? Convert.ToInt32(vIdDep) : 0,
                    IdActivoFijo = dict.TryGetValue("id_activo_fijo", out var vIdAct) && vIdAct != null ? Convert.ToInt32(vIdAct) : 0,
                    NombreActivo = dict.TryGetValue("nombre_activo", out var vNom) ? vNom?.ToString() : null,
                    CostoAdquisicion = dict.TryGetValue("costo_adquisicion", out var vCosto) && vCosto != null ? Convert.ToDecimal(vCosto) : 0m,
                    Periodo = dict.TryGetValue("periodo", out var vPer) ? vPer?.ToString() ?? string.Empty : string.Empty,
                    MontoDespreciacion = dict.TryGetValue("monto_despreciacion", out var vMonto) && vMonto != null ? Convert.ToDecimal(vMonto) : 0m,
                    DepreciacionAcumulada = dict.TryGetValue("depreciacion_acumulada", out var vAcum) && vAcum != null ? Convert.ToDecimal(vAcum) : 0m,
                    ValorEnLibros = dict.TryGetValue("valor_en_libros", out var vLibros) && vLibros != null ? Convert.ToDecimal(vLibros) : 0m,
                    FechaCalculo = dict.TryGetValue("fecha_calculo", out var vFecha) && vFecha != null ? Convert.ToDateTime(vFecha) : DateTime.MinValue,
                    Estado = dict.TryGetValue("estado", out var vEst) ? vEst?.ToString() : null
                });
            }

            return lista;
        }
    
    }
}
