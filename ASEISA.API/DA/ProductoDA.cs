using System.Data;
using Abstracciones.Interfaces.DA;
using Abstracciones.Modelos;
using Dapper;
using Microsoft.Data.SqlClient;

namespace DA
{
    public class ProductoDA : IProductoDA
    {
        IRepositorioDapper _repositorioDapper;
        private SqlConnection _sqlConnection;

        public ProductoDA(IRepositorioDapper repositorioDapper)
        {
            _repositorioDapper = repositorioDapper;
            _sqlConnection = _repositorioDapper.ObtenerRepositorio();
        }

        public async Task<IReadOnlyList<ImpuestoContable>> ObtenerImpuestosProducto(int empresa) {using var c=new SqlConnection(_sqlConnection.ConnectionString);return (await c.QueryAsync<ImpuestoContable>("dbo.ObtenerImpuestosProducto",new{empresa},commandType:CommandType.StoredProcedure)).ToList();}
        public async Task<int> RegistrarProducto(Producto producto, int idEmpresa)
        {
            var sql = @"RegistrarProducto";

            var resultado = await _sqlConnection.QueryAsync<int>(sql,
                new
                {
                    id_empresa = idEmpresa,
                    codigo = producto.Codigo,
                    nombre = producto.Nombre,
                    descripcion = producto.Descripcion,
                    tipo_producto = producto.TipoProducto,
                    costo_promedio = producto.CostoPromedio,
                    precio_venta = producto.PrecioVenta,
                    id_estado = producto.IdEstado,
                    politica_facturacion = producto.PoliticaFacturacion,
                    id_impuesto_venta=producto.IdImpuestoVenta,id_impuesto_compra=producto.IdImpuestoCompra,
                    porcentaje_impuesto_venta = producto.PorcentajeImpuestoVenta,
                    porcentaje_impuesto_compra = producto.PorcentajeImpuestoCompra,
                    peso = producto.Peso,
                    volumen = producto.Volumen,
                    tiempo_entrega = producto.TiempoEntrega,
                    id_cuenta_ingreso = producto.IdCuentaIngreso,
                    id_cuenta_gasto = producto.IdCuentaGasto,
                    id_bodega = producto.IdBodega,
                    cantidad = producto.Cantidad
                });

            return resultado.FirstOrDefault();
        }

        public async Task<int> EditarProducto(Producto producto, int idEmpresa)
        {
            var sql = @"EditarProducto";

            var resultado = await _sqlConnection.QueryAsync<int>(sql,
                new
                {
                    id_producto = producto.IdProducto,
                    id_empresa = idEmpresa,
                    nombre = producto.Nombre,
                    descripcion = producto.Descripcion,
                    tipo_producto = producto.TipoProducto,
                    costo_promedio = producto.CostoPromedio,
                    precio_venta = producto.PrecioVenta,
                    id_estado = producto.IdEstado,
                    politica_facturacion = producto.PoliticaFacturacion,
                    id_impuesto_venta=producto.IdImpuestoVenta,id_impuesto_compra=producto.IdImpuestoCompra,
                    porcentaje_impuesto_venta = producto.PorcentajeImpuestoVenta,
                    porcentaje_impuesto_compra = producto.PorcentajeImpuestoCompra,
                    peso = producto.Peso,
                    volumen = producto.Volumen,
                    tiempo_entrega = producto.TiempoEntrega,
                    id_cuenta_ingreso = producto.IdCuentaIngreso,
                    id_cuenta_gasto = producto.IdCuentaGasto,
                    id_bodega = producto.IdBodega
                });

            return resultado.FirstOrDefault();
        }

        public async Task<int> InhabilitarProducto(int idProducto, int idEmpresa)
        {
            var sql = @"InhabilitarProducto";

            var resultado = await _sqlConnection.QueryAsync<int>(sql,
                new
                {
                    id_producto = idProducto,
                    id_empresa = idEmpresa
                });

            return resultado.FirstOrDefault();
        }

        public async Task<ProductoCatalogoRespuesta> ObtenerProductos(ProductoFiltro filtro)
        {
            var sql = @"ObtenerProductos";

            using var resultado = await _sqlConnection.QueryMultipleAsync(sql,
                new
                {
                    id_empresa = filtro.IdEmpresa,
                    nombre = filtro.Nombre,
                    pagina = filtro.Pagina,
                    tamano_pagina = filtro.TamanoPagina
                });

            var total = await resultado.ReadFirstOrDefaultAsync<int>();
            var items = (await resultado.ReadAsync<ProductoCatalogoItem>()).ToList();

            return new ProductoCatalogoRespuesta
            {
                Pagina = filtro.Pagina ?? 1,
                TamanoPagina = filtro.TamanoPagina ?? 10,
                Total = total,
                Items = items
            };
        }

        public async Task<IReadOnlyList<EstadoProductoItem>> ObtenerEstadosProducto()
        {
            var estados = await _sqlConnection.QueryAsync<EstadoProductoItem>(
                "ObtenerEstadosProducto",
                commandType: CommandType.StoredProcedure);

            return estados.ToList();
        }

        public async Task<IReadOnlyList<CuentaContableResponse>> ObtenerCuentasProducto(int idEmpresa)
        {
            var cuentas = await _sqlConnection.QueryAsync<CuentaContableResponse>(
                "dbo.ObtenerCuentasContables",
                new { id_empresa = idEmpresa },
                commandType: CommandType.StoredProcedure);

            return cuentas.ToList();
        }

        public async Task<ProductoDetalle?> ObtenerProducto(int idProducto, int idEmpresa)
        {
            using var resultado = await _sqlConnection.QueryMultipleAsync(
                "ObtenerProducto",
                new
                {
                    id_producto = idProducto,
                    id_empresa = idEmpresa
                },
                commandType: CommandType.StoredProcedure);

            var producto = await resultado.ReadFirstOrDefaultAsync<ProductoDetalle>();
            var existencias = (await resultado.ReadAsync<ProductoExistenciaDetalle>()).ToList();

            if (producto == null)
            {
                return null;
            }

            producto.Existencias = existencias;
            return producto;
        }
    }
}
