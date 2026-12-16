
using Abstracciones.Interfaces.DA;
using Abstracciones.Modelos;
using Abstracciones.Modelos.Servicios;
using DA;
using Dapper;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using System.Text.Json;
using static Abstracciones.Modelos.CotizacionResponse;
using static Abstracciones.Modelos.CotizacionResponseDetallada;
using static Abstracciones.Modelos.Facturacion;

namespace DA
{
    public class CotizacionDA : ICotizacionDA
    {
        IRepositorioDapper _repositorioDapper;
        private SqlConnection _sqlConnection;

        public CotizacionDA(IRepositorioDapper repositorioDapper)
        {
            _repositorioDapper = repositorioDapper;
            _sqlConnection = _repositorioDapper.ObtenerRepositorio();
        }

        public async Task<int> RegistrarCotizacion(int idEmpresa, int idUsuario, CotizacionRequest cotizacion)
        {
            var detallesJson = JsonSerializer.Serialize(cotizacion.Detalles);

            using var conexion = new SqlConnection(_sqlConnection.ConnectionString);
            var estados=(await conexion.QueryAsync<int>("SELECT id_estado_cotizacion FROM dbo.ESTADO_COTIZACION WHERE LTRIM(RTRIM(nombre_estado))=N'Cotización';")).ToArray();
            if(estados.Length!=1)throw new CatalogoCotizacionException();
            return await conexion.QuerySingleAsync<int>(
                @"RegistrarCotizacion", new
                {
                    id_empresa = idEmpresa,
                    id_cliente = cotizacion.IdCliente,
                    numero_cotizacion = cotizacion.NumeroCotizacion,
                    fecha_emision = cotizacion.FechaEmision,
                    fecha_vencimiento = cotizacion.FechaVencimiento,
                    moneda = cotizacion.Moneda,
                    tipo_cambio = cotizacion.TipoCambio,
                    subtotal = cotizacion.Subtotal,
                    impuesto = cotizacion.Impuesto,
                    descuento = cotizacion.Descuento,
                    total = cotizacion.Total,
                    id_estado = estados[0],
                    id_usuario = idUsuario,
                    detalles_json = detallesJson,
                    id_vendedor_responsable=cotizacion.IdVendedorResponsable
                }, commandType: System.Data.CommandType.StoredProcedure);
        }

        public async Task<int> AvanzarCotizacionEnviada(int idEmpresa, int idUsuario, int idCotizacion)
        {
            using var conexion = new SqlConnection(_sqlConnection.ConnectionString);
            return await conexion.QuerySingleAsync<int>(
                @"AvanzarCotizacionEnviada", new
                {
                    id_empresa = idEmpresa,
                    id_usuario = idUsuario,
                    id_cotizacion = idCotizacion
                }, commandType: System.Data.CommandType.StoredProcedure);
        }

        public async Task<CotizacionResponseDetallada?> ObtenerCotizacionPorId(int idCotizacion)
        {
            var sql = @"ObtenerCotizacionPorId";

            using var conexion = new SqlConnection(_sqlConnection.ConnectionString);
            await conexion.OpenAsync();

            using var multi = await conexion.QueryMultipleAsync(sql,
                new
                {
                    id_cotizacion = idCotizacion
                },
        commandType: CommandType.StoredProcedure);

            var cotizacion = await multi.ReadFirstOrDefaultAsync<CotizacionResponseDetallada>();

            // Si la cotización no existe, devolvemos null.
            if (cotizacion == null)
            {
                return null;
            }

            var empresa = await multi.ReadFirstOrDefaultAsync<CotizacionResponseDetallada.EmpresaCotizacion>();
            var cliente = await multi.ReadFirstOrDefaultAsync<CotizacionResponseDetallada.ClienteCotizacion>();

            cotizacion.Empresa = empresa;
            cotizacion.Cliente = cliente;
            cotizacion.Detalles = (await multi.ReadAsync<CotizacionResponseDetallada.DetalleCotizacion>()).ToList();

            return cotizacion;
        }

        public async Task<int> RetrocederCotizacionEnviada(int idCotizacion)
        {
            var sql = @"RetrocederCotizacionEnviada";

            return await _sqlConnection.QuerySingleAsync<int>(sql,
                new
                {
                    id_cotizacion = idCotizacion
                }); ;
        }

        public async Task<int> AvanzarCotizacionAOrdenDeVenta(int idCotizacion)
        {
            var sql = @"AvanzarCotizacionAOrdenDeVenta";

            return await _sqlConnection.QuerySingleAsync<int>(sql,
                new
                {
                    id_cotizacion = idCotizacion
                });
        }

        public async Task<FacturacionResponse?> FacturarOrdenDeVenta(FacturarCotizacion factura)
        {
            var sql = "FacturarOrdenDeVenta";

            var parametros = new
            {
                id_cotizacion = factura.IdCotizacion,
                id_empresa = factura.IdEmpresa,
                id_cliente = factura.IdCliente,
                id_usuario = factura.IdUsuario,
                numero_venta = factura.NumeroVenta,
                numero_factura = (string?)null,
                tipo_factura = factura.TipoFactura,
                condicion_venta = factura.CondicionVenta,
                moneda = factura.Moneda,
                tipo_cambio = factura.TipoCambio,
                subtotal = factura.Subtotal,
                impuesto = factura.Impuesto,
                descuento = factura.Descuento,
                total = factura.Total,
                fecha_factura = factura.FechaFactura,
                id_termino_pago = factura.IdTerminoPago
            };

            using var conexion = new SqlConnection(_sqlConnection.ConnectionString);

            var resultado = await conexion.QueryFirstOrDefaultAsync<FacturacionResponse>(
                sql, parametros);

            return resultado;
        }

        public async Task<IEnumerable<CotizacionResponseDetallada>> ObtenerCanceladasRechazadas(int idEmpresa, string? busqueda, DateTime? fecha)
        {
            var sql = "ObtenerCotizacionesCanceladasRechazadas";

            using var multi = await _sqlConnection.QueryMultipleAsync(sql, new
            {
                id_empresa = idEmpresa,
                busqueda = string.IsNullOrWhiteSpace(busqueda) ? null : busqueda,
                fecha_cancelacion = fecha
            }, commandType: CommandType.StoredProcedure);

            var cotizaciones = (await multi.ReadAsync<CotizacionResponseDetallada>()).ToList();
            var detalles = (await multi.ReadAsync<CotizacionResponseDetallada.DetalleCotizacion>()).ToList();

            foreach (var cot in cotizaciones)
            {
                cot.Detalles = detalles.Where(d => d.IdCotizacion == cot.IdCotizacion).ToList();
            }

            return cotizaciones;
        }

        public async Task<IEnumerable<FaltanteInventarioResponse>> ValidarInventarioCotizacion(int idCotizacion)
        {
            var sql = "ValidarInventarioCotizacion";

            var resultado = await _sqlConnection.QueryAsync<FaltanteInventarioResponse>(
                sql,
                new { id_cotizacion = idCotizacion });
            return resultado;
        }

        public async Task<CotizacionCatalogoRespuesta> ObtenerCotizaciones(CotizacionFiltro filtro)
        {
            var sql = @"ObtenerCotizaciones";

            using var resultado = await _sqlConnection.QueryMultipleAsync(sql,
                new
                {
                    id_empresa = filtro.IdEmpresa,
                    pagina = filtro.Pagina,
                    tamano_pagina = filtro.TamanoPagina,
                    busqueda = filtro.Busqueda,
                    id_estado_cotizacion = filtro.IdEstado,
                    solo_ordenes_facturables = filtro.SoloOrdenesFacturables
                }, commandType: System.Data.CommandType.StoredProcedure);

            var total = await resultado.ReadFirstOrDefaultAsync<int>();
            var items = (await resultado.ReadAsync<CotizacionResponse>()).ToList();

            return new CotizacionCatalogoRespuesta
            {
                Pagina = filtro.Pagina ?? 1,
                TamanoPagina = filtro.TamanoPagina ?? 10,
                Total = total,
                Items = items
            };
        }

        public async Task<int> EditarCotizacion(int idEmpresa, int idUsuario, CotizacionRequest cotizacion)
        {
            var detallesJson = JsonSerializer.Serialize(cotizacion.Detalles);

            using var conexion = new SqlConnection(_sqlConnection.ConnectionString);
            return await conexion.QuerySingleAsync<int>(
                @"EditarCotizacion", new
                {
                    id_cotizacion = cotizacion.IdCotizacion,
                    cambiar_vendedor=cotizacion.CambiarVendedor,
                    id_empresa = idEmpresa,
                    id_cliente = cotizacion.IdCliente,
                    fecha_vencimiento = cotizacion.FechaVencimiento,
                    moneda = cotizacion.Moneda,
                    tipo_cambio = cotizacion.TipoCambio,
                    subtotal = cotizacion.Subtotal,
                    impuesto = cotizacion.Impuesto,
                    descuento = cotizacion.Descuento,
                    total = cotizacion.Total,
                    id_usuario = idUsuario,
                    detalles_json = detallesJson,
                    id_vendedor_responsable=cotizacion.IdVendedorResponsable
                }, commandType: System.Data.CommandType.StoredProcedure);
        }

        public async Task<int> CancelarCotizacion(int idEmpresa, int idUsuario, int idCotizacion)
        {
            using var conexion = new SqlConnection(_sqlConnection.ConnectionString);
            return await conexion.QuerySingleAsync<int>(
                @"CancelarCotizacion", new
                {
                    id_empresa = idEmpresa,
                    id_usuario = idUsuario,
                    id_cotizacion = idCotizacion
                }, commandType: System.Data.CommandType.StoredProcedure);
        }

        public async Task<int> RetrocederCotizacionAEnviada(int idCotizacion)
        {
            var sql = @"RetrocederCotizacionAEnviada";

            var resultado = await _sqlConnection.ExecuteScalarAsync<int>(
                sql,
                new { 
                    id_cotizacion = idCotizacion
                });

            return resultado;
        }
    }
}
