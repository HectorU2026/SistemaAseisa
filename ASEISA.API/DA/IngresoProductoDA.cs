using System.Data;
using Abstracciones.Interfaces.DA;
using Abstracciones.Modelos;
using Dapper;
using Microsoft.Data.SqlClient;

namespace DA
{
    public class IngresoProductoDA : IIngresoProductoDA
    {
        IRepositorioDapper _repositorioDapper;
        private SqlConnection _sqlConnection;

        public IngresoProductoDA(IRepositorioDapper repositorioDapper)
        {
            _repositorioDapper = repositorioDapper;
            _sqlConnection = _repositorioDapper.ObtenerRepositorio();
        }

        public async Task<int> RegistrarIngresoProducto(IngresoProducto ingreso)
        {
            var sql = @"RegistrarIngresoProducto";

            var resultado = await _sqlConnection.QueryAsync<int>(sql,
                new
                {
                    id_empresa = ingreso.IdEmpresa,
                    id_producto = ingreso.IdProducto,
                    id_bodega = ingreso.IdBodega,
                    id_usuario = ingreso.IdUsuario,
                    id_contacto = ingreso.IdContacto,
                    fecha_entrega = ingreso.FechaEntrega,
                    tipo_operacion = ingreso.TipoOperacion,
                    cantidad = ingreso.Cantidad,
                    cotizacion_compra = string.IsNullOrWhiteSpace(ingreso.CotizacionCompra)
                        ? null
                        : ingreso.CotizacionCompra.Trim(),
                    id_cotizacion = ingreso.IdCotizacion,
                    id_distribucion_analitica = ingreso.IdDistribucionAnalitica,
                    id_orden_compra=ingreso.IdOrdenCompra,
                    clave_operacion=ingreso.ClaveOperacion,
                    estado = ingreso.Estado
                },
                commandType: CommandType.StoredProcedure);

            var codigos = resultado.ToList();
            if (codigos.Count != 1)
            {
                throw new InvalidOperationException(
                    "El procedimiento RegistrarIngresoProducto no devolvió exactamente un código de resultado.");
            }

            return codigos[0];
        }

        public async Task<IngresoProductoListadoRespuesta> ObtenerIngresosProducto(
            int idEmpresa,
            IngresoProductoFiltro filtro)
        {
            using var resultado = await _sqlConnection.QueryMultipleAsync(
                "ObtenerIngresosProducto",
                new
                {
                    id_empresa = idEmpresa,
                    busqueda = filtro.Busqueda,
                    id_bodega = filtro.IdBodega,
                    tipo_operacion = filtro.TipoOperacion,
                    estado = filtro.Estado,
                    fecha_entrega_desde = filtro.FechaEntregaDesde,
                    fecha_entrega_hasta = filtro.FechaEntregaHasta,
                    pagina = filtro.Pagina,
                    tamano_pagina = filtro.TamanoPagina
                },
                commandType: CommandType.StoredProcedure);

            var total = await resultado.ReadFirstOrDefaultAsync<int>();
            var items = (await resultado.ReadAsync<IngresoProductoListadoItem>()).ToList();

            return new IngresoProductoListadoRespuesta
            {
                Pagina = filtro.Pagina ?? 1,
                TamanoPagina = filtro.TamanoPagina ?? 10,
                Total = total,
                Items = items
            };
        }

        public async Task<IngresoProductoDetalle?> ObtenerIngresoProducto(
            int idIngresoProducto,
            int idEmpresa)
        {
            return await _sqlConnection.QueryFirstOrDefaultAsync<IngresoProductoDetalle>(
                "ObtenerIngresoProducto",
                new
                {
                    id_ingreso_producto = idIngresoProducto,
                    id_empresa = idEmpresa
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<int> ConfirmarIngresoProducto(
            int idIngresoProducto,
            int idEmpresa,
            int idUsuario)
        {
            var resultado = await _sqlConnection.QueryAsync<int>(
                "ConfirmarIngresoProducto",
                new
                {
                    id_ingreso_producto = idIngresoProducto,
                    id_empresa = idEmpresa,
                    id_usuario = idUsuario
                },
                commandType: CommandType.StoredProcedure);

            var codigos = resultado.ToList();
            if (codigos.Count != 1)
            {
                throw new InvalidOperationException(
                    "El procedimiento ConfirmarIngresoProducto no devolvió exactamente un código de resultado.");
            }

            return codigos[0];
        }
    }
}
