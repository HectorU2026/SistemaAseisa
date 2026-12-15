using Abstracciones.Interfaces.DA;
using Abstracciones.Modelos;
using Dapper;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using System.Text.Json;

namespace DA
{
    public class ReportesDA : IReportesDA
    {
        IRepositorioDapper _repositorioDapper;
        private SqlConnection _sqlConnection;

        public ReportesDA(IRepositorioDapper repositorioDapper)
        {
            _repositorioDapper = repositorioDapper;
            _sqlConnection = _repositorioDapper.ObtenerRepositorio();
        }


        // ConnectionString puede ocultar credenciales tras abrirse; no reconstruir la conexión.
        private Task<string> MonedaEmpresa(int empresa) => _sqlConnection.QuerySingleAsync<string>("SELECT moneda_base FROM dbo.EMPRESA WHERE id_empresa=@empresa", new { empresa });
        private static DynamicParameters ParametrosFecha(object valores, params (string Nombre, DateTime? Valor)[] fechas)
        {
            var parametros = new DynamicParameters(valores);
            foreach (var fecha in fechas)
                parametros.Add(fecha.Nombre, fecha.Valor?.Date, DbType.Date);
            return parametros;
        }

        public async Task<FlujoEfectivoResponse> ObtenerFlujoEfectivo(int idEmpresa, FlujoEfectivoRequest request)
        {
            FlujoEfectivoResponse response;
            using (var multi = await _sqlConnection.QueryMultipleAsync(
                "ObtenerFlujoEfectivo",
                ParametrosFecha(new
                {
                    id_empresa = idEmpresa,
                    fecha_inicio = request.FechaInicio,
                    fecha_fin = request.FechaFin,
                    incluir_pendientes = request.IncluirPendientes
                }, ("fecha_inicio", request.FechaInicio), ("fecha_fin", request.FechaFin)),
                    commandType: CommandType.StoredProcedure))
            {

                response = new FlujoEfectivoResponse
                {
                    Categorias = (await multi.ReadAsync<FlujoEfectivoCategoria>()).ToList(),
                    Resumen = await multi.ReadSingleAsync<FlujoEfectivoResumen>(),
                    Conciliacion = (await multi.ReadAsync<FlujoEfectivoConciliacion>()).ToList()
                };
            }
            response.Moneda = await MonedaEmpresa(idEmpresa);
            return response;
        }
        public async Task<BalanceGeneralResponse> ObtenerBalanceGeneral(int idEmpresa, BalanceGeneralFiltro filtro)
        {
            var datosFiltro = ParametrosFecha(new
            {
                id_empresa = idEmpresa,
                fecha_corte_1 = filtro.FechaCorte1,
                fecha_corte_2 = filtro.FechaCorte2,
                incluir_sin_mov = filtro.IncluirSinMovimiento
            }, ("fecha_corte_1", filtro.FechaCorte1), ("fecha_corte_2", filtro.FechaCorte2));

            var detalle = await _sqlConnection.QueryAsync<BalanceGeneralDetalle>(
                "ObtenerBalanceGeneralDetalle",
                datosFiltro,
                commandType: CommandType.StoredProcedure);

            var totales = await _sqlConnection.QueryAsync<BalanceGeneralTotal>(
                "ObtenerBalanceGeneralTotales",
                datosFiltro,
                commandType: CommandType.StoredProcedure);

            return new BalanceGeneralResponse
            {
                Moneda = await MonedaEmpresa(idEmpresa),
                Detalle = detalle.ToList(),
                Totales = totales.ToList()
            };
        }

        public async Task<LibroMayorResponse> ObtenerLibroMayor(int idEmpresa, LibroMayorRequest request)
        {
            var sql = "ObtenerLibroMayor";

            LibroMayorResponse response;
            using (var multi = await _sqlConnection.QueryMultipleAsync(
                sql,
                ParametrosFecha(new
                {
                    id_empresa = idEmpresa,
                    id_cuenta_contable = request.IdCuentaContable,
                    fecha_inicio = request.FechaInicio,
                    fecha_fin = request.FechaFin
                }, ("fecha_inicio", request.FechaInicio), ("fecha_fin", request.FechaFin)),
                    commandType: CommandType.StoredProcedure))
            {

                response = new LibroMayorResponse
                {
                    Cuenta = await multi.ReadSingleAsync<LibroMayorEncabezado>(),
                    Movimientos = (await multi.ReadAsync<LibroMayorMovimiento>()).ToList()
                };
            }
            response.Moneda = await MonedaEmpresa(idEmpresa);
            return response;
        }


        public async Task<ReporteCuentaPorPagarResponse> ObtenerReporteCuentaPorPagar(int idEmpresa, ReporteCuentaPorPagarRequest request)
        {
            var sql = "ObtenerReporteCuentasPorPagar";

            var parametros = ParametrosFecha(new
            {
                id_empresa = idEmpresa,
                id_proveedor = request.IdProveedor,
                solo_vencidas = request.SoloVencidas,
                fecha_corte = request.FechaCorte ?? DateTime.Today
            }, ("fecha_corte", request.FechaCorte ?? DateTime.Today));

            var listaPlana = (await _sqlConnection.QueryAsync<ReporteCuentaPorPagarDetalle>(
                sql,
                parametros, commandType: CommandType.StoredProcedure)).ToList();

            var monedaBase = await MonedaEmpresa(idEmpresa);
            if (listaPlana.Any(x => string.IsNullOrWhiteSpace(x.Moneda) || x.Moneda != monedaBase)) throw new System.ComponentModel.DataAnnotations.ValidationException("No es posible consolidar Cuentas por Pagar: existen facturas sin moneda documentada o distintas de la base. Solicite revisión contable.");
            var proveedoresAgrupados = listaPlana
                .GroupBy(x => new { x.IdProveedor, x.Proveedor })
                .Select(g => new ReporteCuentaPorPagarProveedor
                {
                    IdProveedor = g.Key.IdProveedor,
                    NombreProveedor = g.Key.Proveedor,
                    TotalAdeudado = g.Sum(x => x.SaldoPendiente),
                    TotalVencido = g.Where(x => x.EstadoVencimiento == "Vencida").Sum(x => x.SaldoPendiente),
                    Facturas = g.ToList()
                })
                .OrderBy(x => x.NombreProveedor)
                .ToList();

            var response = new ReporteCuentaPorPagarResponse
            {
                Moneda = monedaBase,
                Proveedores = proveedoresAgrupados,
                Resumen = new ReporteCuentaPorPagarResumen
                {
                    FechaCorte = parametros.Get<DateTime>("fecha_corte"),
                    CantidadFacturas = listaPlana.Count,
                    TotalPorPagar = listaPlana.Sum(x => x.SaldoPendiente),
                    TotalVencido = listaPlana.Where(x => x.EstadoVencimiento == "Vencida").Sum(x => x.SaldoPendiente),
                    TotalPorVencer = listaPlana.Where(x => x.EstadoVencimiento == "Por Vencer").Sum(x => x.SaldoPendiente)
                }
            };

            if (!listaPlana.Any())
            {
                response.Resumen.Mensaje = "No hay cuentas por pagar registradas para los filtros seleccionados.";
            }

            return response;
        }

        public async Task<List<Dictionary<string, object>>> EjecutarSP(string nombreSP, Dictionary<string, object> parametros)
        {
            try
            {
                var dp = new DynamicParameters();
                foreach (var kvp in parametros)
                {
                    dp.Add(kvp.Key, kvp.Value);
                }

                var resultado = await _sqlConnection.QueryAsync(
                    nombreSP,
                    dp,
                    commandType: CommandType.StoredProcedure);

                var listaDiccionarios = new List<Dictionary<string, object>>();
                foreach (var fila in resultado)
                {
                    var diccionario = (IDictionary<string, object>)fila;
                    listaDiccionarios.Add(new Dictionary<string, object>(diccionario));
                }

                return listaDiccionarios;
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al ejecutar el SP {nombreSP}: {ex.Message}", ex);
            }
        }

        public Task<string> EmpresaAdHoc(int empresa) => _sqlConnection.QuerySingleAsync<string>("SELECT razon_social FROM dbo.EMPRESA WHERE id_empresa=@empresa", new { empresa });

        public async Task<List<DiccionarioVista>> ObtenerDiccionarioAsync()
        {
            var filas = await _sqlConnection.QueryAsync<dynamic>(
                "ObtenerDiccionarioDatos",
                commandType: CommandType.StoredProcedure);

            var listaPlanos = filas.Select(f => new
            {
                Modulo = (string)f.Modulo,
                Vista = (string)f.Vista,
                Columna = (string)f.Columna,
                NombreAmigable = (string)f.NombreAmigable,
                TipoDato = (string)f.TipoDato,
                EsMedida = (bool)f.EsMedida
            }).ToList();

            var agrupado = listaPlanos
                .GroupBy(x => new { x.Modulo, x.Vista })
                .Select(g => new DiccionarioVista
                {
                    Modulo = g.Key.Modulo,
                    Vista = g.Key.Vista,
                    Columnas = g.Select(c => new DiccionarioColumna
                    {
                        Columna = c.Columna,
                        NombreAmigable = c.NombreAmigable,
                        TipoDato = c.TipoDato,
                        EsMedida = c.EsMedida
                    }).ToList()
                })
                .OrderBy(x => x.Modulo)
                .ThenBy(x => x.Vista)
                .ToList();

            return agrupado;
        }

        public async Task<List<Dictionary<string, object>>> EjecutarAsync(int idEmpresa, AdHocRequest request)
        {
            var columnasParaSp = request.Columnas.Select(c => new
            {
                vista = c.Vista,
                columna = c.Columna
            }).ToList();

            var columnasJson = System.Text.Json.JsonSerializer.Serialize(columnasParaSp);

            var parametros = new
            {
                columnas = columnasJson,
                id_empresa = idEmpresa,
                limite = request.Limite
            };

            var resultado = await _sqlConnection.QueryAsync(
                "ObtenerReporteAdHoc",
                parametros,
                commandType: CommandType.StoredProcedure);

            var lista = new List<Dictionary<string, object>>();
            foreach (var fila in resultado)
            {
                var diccionario = (IDictionary<string, object>)fila;
                lista.Add(new Dictionary<string, object>(diccionario));
            }
            request.Truncado=lista.Count>request.Limite;
            if(request.Truncado)lista.RemoveRange(request.Limite,lista.Count-request.Limite);
            return lista;
        }

        public async Task<EstadoResultadosResponse> ObtenerEstadoResultados(int idEmpresa, EstadoResultadosFiltro filtro)
        {
            var parametros = ParametrosFecha(new
            {
                id_empresa = idEmpresa,
                fecha_inicio_1 = filtro.FechaInicio1.Date,
                fecha_fin_1 = filtro.FechaFin1.Date,
                fecha_inicio_2 = filtro.FechaInicio2?.Date,
                fecha_fin_2 = filtro.FechaFin2?.Date,
                incluir_sin_mov = filtro.IncluirSinMovimiento
            }, ("fecha_inicio_1", filtro.FechaInicio1.Date), ("fecha_fin_1", filtro.FechaFin1.Date), ("fecha_inicio_2", filtro.FechaInicio2?.Date), ("fecha_fin_2", filtro.FechaFin2?.Date));

            EstadoResultadosResponse response;
            using (var multi = await _sqlConnection.QueryMultipleAsync(
                "dbo.ObtenerEstadoResultados",
                parametros,
                commandType: CommandType.StoredProcedure))
            {
                var detalle = (await multi.ReadAsync<EstadoResultadosDetalle>()).ToList();
                var resumen = await multi.ReadSingleOrDefaultAsync<EstadoResultadosResumen>() ?? new EstadoResultadosResumen();

                response = new EstadoResultadosResponse
                {
                    Detalle = detalle,
                    Resumen = resumen
                };
            }
            response.Moneda = await MonedaEmpresa(idEmpresa);
            return response;
        }

        public async Task<BalanceComprobacionResponse> ObtenerBalanceComprobacion(int idEmpresa, BalanceComprobacionFiltro filtro)
        {
            var parametros = ParametrosFecha(new
            {
                id_empresa = idEmpresa,
                fecha_inicio = filtro.FechaInicio.Date,
                fecha_fin = filtro.FechaFin.Date,
                codigo_cuenta_inicio = string.IsNullOrWhiteSpace(filtro.CodigoCuentaInicio) ? null : filtro.CodigoCuentaInicio.Trim(),
                codigo_cuenta_fin = string.IsNullOrWhiteSpace(filtro.CodigoCuentaFin) ? null : filtro.CodigoCuentaFin.Trim(),
                incluir_sin_mov = filtro.IncluirSinMovimiento
            }, ("fecha_inicio", filtro.FechaInicio.Date), ("fecha_fin", filtro.FechaFin.Date));

            BalanceComprobacionResponse response;
            using (var multi = await _sqlConnection.QueryMultipleAsync(
                "dbo.ObtenerBalanceComprobacion",
                parametros,
                commandType: CommandType.StoredProcedure))
            {
                var detalle = (await multi.ReadAsync<BalanceComprobacionDetalle>()).ToList();
                var resumen = await multi.ReadSingleOrDefaultAsync<BalanceComprobacionResumen>() ?? new BalanceComprobacionResumen();

                response = new BalanceComprobacionResponse
                {
                    Detalle = detalle,
                    Resumen = resumen
                };
            }
            response.Moneda = await MonedaEmpresa(idEmpresa);
            return response;
        }


        public async Task<ReporteCuentaPorCobrarResponse> ObtenerReporteCuentaPorCobrar(int idEmpresa, ReporteCuentaPorCobrarRequest request)
        {
            var fechaCorte = (request.FechaCorte ?? DateTime.Today).Date;

            var parametros = ParametrosFecha(new
            {
                id_empresa = idEmpresa,
                id_cliente = request.IdCliente,
                solo_vencidas = request.SoloVencidas,
                fecha_corte = fechaCorte
            }, ("fecha_corte", fechaCorte));

            var listaPlana = (await _sqlConnection.QueryAsync<ReporteCuentaPorCobrarDetalle>(
                "dbo.ObtenerReporteCuentasPorCobrar",
                parametros,
                commandType: CommandType.StoredProcedure)).ToList();

            var resultado = ConsolidacionCuentasPorCobrar.Crear(listaPlana, fechaCorte);
            if (listaPlana.Count == 0)
                resultado.Resumen.MonedaBase = await MonedaEmpresa(idEmpresa);
            return resultado;
        }
    }
}
