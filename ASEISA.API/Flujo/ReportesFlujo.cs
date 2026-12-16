using Abstracciones.Interfaces.DA;
using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using Flujo.Helpers;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace Flujo
{
    public class ReportesFlujo : IReportesFlujo
    {
        private readonly IReportesDA _reportesDA;

        public ReportesFlujo(IReportesDA reportesDA)
        {
            _reportesDA = reportesDA;
        }

        private static void ValidarContextoYPermisosFiltro(int idEmpresa, int? idUsuario = null)
        {
            if (idEmpresa <= 0)
                throw new UnauthorizedAccessException("No se cuenta con una empresa autorizada para consultar los reportes.");

            if (idUsuario.HasValue && idUsuario.Value <= 0)
                throw new UnauthorizedAccessException("El usuario no tiene permisos válidos para aplicar este filtro.");
        }

        public async Task<FlujoEfectivoResponse> ObtenerFlujoEfectivo(int idEmpresa, FlujoEfectivoRequest request)
        {
            ValidarContextoYPermisosFiltro(idEmpresa);
            ValidarRangoFechas(request.FechaInicio, request.FechaFin);

            return await _reportesDA.ObtenerFlujoEfectivo(idEmpresa, request);
        }

        public async Task<BalanceGeneralResponse> ObtenerBalanceGeneral(int idEmpresa, BalanceGeneralFiltro filtro)
        {
            ValidarContextoYPermisosFiltro(idEmpresa);
            ValidarFechas(filtro.FechaCorte1, filtro.FechaCorte2);

            return await _reportesDA.ObtenerBalanceGeneral(idEmpresa, filtro);
        }

        public async Task<LibroMayorResponse> ObtenerLibroMayor(int idEmpresa, LibroMayorRequest request)
        {
            ValidarContextoYPermisosFiltro(idEmpresa);
            ValidarRangoFechas(request.FechaInicio, request.FechaFin);

            return await _reportesDA.ObtenerLibroMayor(idEmpresa, request);
        }

        public async Task<ReporteCuentaPorPagarResponse> ObtenerReporteCuentaPorPagar(int idEmpresa, ReporteCuentaPorPagarRequest request)
        {
            ValidarContextoYPermisosFiltro(idEmpresa);
            ValidarFechaCorte(request.FechaCorte);

            return await _reportesDA.ObtenerReporteCuentaPorPagar(idEmpresa, request);
        }

        public async Task<EstadoResultadosResponse> ObtenerEstadoResultados(int idEmpresa, EstadoResultadosFiltro filtro)
        {
            ValidarContextoYPermisosFiltro(idEmpresa);
            ArgumentNullException.ThrowIfNull(filtro);

            ValidarRangoFechas(filtro.FechaInicio1, filtro.FechaFin1);

            if (filtro.FechaInicio2.HasValue || filtro.FechaFin2.HasValue)
            {
                if (!filtro.FechaInicio2.HasValue || !filtro.FechaFin2.HasValue)
                    throw new ValidationException("Para comparar períodos debe indicar tanto la fecha de inicio como la fecha de fin del período comparativo.");

                ValidarRangoFechas(filtro.FechaInicio2.Value, filtro.FechaFin2.Value);
            }

            return await _reportesDA.ObtenerEstadoResultados(idEmpresa, filtro);
        }

        public async Task<BalanceComprobacionResponse> ObtenerBalanceComprobacion(int idEmpresa, BalanceComprobacionFiltro filtro)
        {
            ValidarContextoYPermisosFiltro(idEmpresa);
            ArgumentNullException.ThrowIfNull(filtro);

            ValidarRangoFechas(filtro.FechaInicio, filtro.FechaFin);

            filtro.CodigoCuentaInicio = Limpiar(filtro.CodigoCuentaInicio);
            filtro.CodigoCuentaFin = Limpiar(filtro.CodigoCuentaFin);

            if (!string.IsNullOrEmpty(filtro.CodigoCuentaInicio) &&
                !string.IsNullOrEmpty(filtro.CodigoCuentaFin) &&
                string.Compare(filtro.CodigoCuentaInicio, filtro.CodigoCuentaFin, StringComparison.OrdinalIgnoreCase) > 0)
            {
                throw new ValidationException("La cuenta inicial no puede ser mayor que la cuenta final.");
            }

            return await _reportesDA.ObtenerBalanceComprobacion(idEmpresa, filtro);
        }

        public async Task<ReporteCuentaPorCobrarResponse> ObtenerReporteCuentaPorCobrar(int idEmpresa, ReporteCuentaPorCobrarRequest request)
        {
            ValidarContextoYPermisosFiltro(idEmpresa);
            ArgumentNullException.ThrowIfNull(request);

            if (request.IdCliente.HasValue && request.IdCliente.Value <= 0)
                throw new ValidationException("El cliente seleccionado no es válido.");

            ValidarFechaCorte(request.FechaCorte);
            return await _reportesDA.ObtenerReporteCuentaPorCobrar(idEmpresa, request);
        }

        public async Task<byte[]> ExportarExcelAsync(
    string tipoReporte,
    int idEmpresa,
    Dictionary<string, string> filtros)
        {
            ValidarContextoYPermisosFiltro(idEmpresa);

            var tipo = tipoReporte.ToLowerInvariant();

            // Lista cerrada de filtros permitidos.
            var permitidos = tipo switch
            {
                "libromayor" => new[]
                {
            "id_cuenta_contable", "fecha_inicio", "fecha_fin",
            "ordenar_por", "ascendente"
        },
                "cuentasporpagar" => new[]
                {
            "id_proveedor", "solo_vencidas", "fecha_corte",
            "ordenar_por", "ascendente"
        },
                "flujoefectivo" => new[]
                {
            "fecha_inicio", "fecha_fin", "incluir_pendientes",
            "ordenar_por", "ascendente"
        },
                "balancegeneral" => new[]
                {
            "fecha_corte_1", "fecha_corte_2", "incluir_sin_mov"
        },
                "estadoresultados" => new[]
                {
            "fecha_inicio_1", "fecha_fin_1",
            "fecha_inicio_2", "fecha_fin_2",
            "incluir_sin_mov"
        },
                "balancecomprobacion" => new[]
                {
            "fecha_inicio", "fecha_fin",
            "codigo_cuenta_inicio", "codigo_cuenta_fin",
            "incluir_sin_mov"
        },
                "cuentasporcobrar" => new[]
                {
            "id_cliente", "solo_vencidas", "fecha_corte"
        },
                _ => throw new ValidationException(
                    "El tipo de reporte no es válido.")
            };

            var f = new Dictionary<string, string>(
                filtros, StringComparer.OrdinalIgnoreCase);

            f.Remove("reporte");

            if (f.Keys.Any(k =>
                !permitidos.Contains(k, StringComparer.OrdinalIgnoreCase)))
            {
                throw new ValidationException(
                    "Los filtros del reporte no son válidos.");
            }

            // Funciones auxiliares para validar los filtros.

            DateTime? Fecha(string clave, bool requerida = false)
            {
                if (clave == "fecha_corte" && f.TryGetValue(clave, out var referencia) && string.IsNullOrWhiteSpace(referencia))
                    throw new ValidationException("Indique una fecha de referencia completa y válida.");
                if (!f.TryGetValue(clave, out var valor) ||
                    string.IsNullOrWhiteSpace(valor))
                {
                    if (requerida)
                        throw new ValidationException(
                            "Indique las fechas requeridas del reporte.");

                    return null;
                }

                if (!DateTime.TryParseExact(
                    valor,
                    "yyyy-MM-dd",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None,
                    out var fecha))
                {
                    throw new ValidationException(
                        "Indique una fecha válida con formato año-mes-día.");
                }

                return fecha;
            }

            int? Id(string clave)
            {
                if (!f.TryGetValue(clave, out var valor) ||
                    string.IsNullOrWhiteSpace(valor))
                    return null;

                if (!int.TryParse(valor, out var id) || id <= 0)
                    throw new ValidationException(
                        "Seleccione un registro válido para el reporte.");

                return id;
            }

            bool Bandera(string clave, bool defecto = false)
            {
                if (!f.TryGetValue(clave, out var valor))
                    return defecto;

                if (!bool.TryParse(valor, out var resultado))
                    throw new ValidationException(
                        "Revise las opciones del reporte.");

                return resultado;
            }

            string? Texto(string clave)
            {
                return f.TryGetValue(clave, out var valor)
                    ? Limpiar(valor)
                    : null;
            }

            List<T> Ordenar<T>(
                IEnumerable<T> datos, params string[] campos)
            {
                if (!f.TryGetValue("ordenar_por", out var campo) ||
                    string.IsNullOrWhiteSpace(campo))
                    return datos.ToList();

                if (!campos.Contains(campo, StringComparer.Ordinal))
                    throw new ValidationException(
                        "Seleccione un orden válido para el reporte.");

                var propiedad = typeof(T).GetProperty(campo)!;

                return (Bandera("ascendente", true)
                    ? datos.OrderBy(x => propiedad.GetValue(x))
                    : datos.OrderByDescending(x => propiedad.GetValue(x)))
                    .ToList();
            }

            List<Dictionary<string, object>> filas;
            List<Dictionary<string, object>> resumen;
            string monedaReporte="";
            string titulo;

            switch (tipo)
            {
                // 1. LIBRO MAYOR
                case "libromayor":
                    {
                        var r = await ObtenerLibroMayor(idEmpresa, new()
                        {
                            IdCuentaContable = Id("id_cuenta_contable")
                                ?? throw new ValidationException(
                                    "Seleccione una cuenta contable."),
                            FechaInicio = Fecha("fecha_inicio", true)!.Value,
                            FechaFin = Fecha("fecha_fin", true)!.Value
                        });

                        monedaReporte=r.Moneda; filas = Ordenar(
                            r.Movimientos,
                            "Fecha", "Referencia", "Debito",
                            "Credito", "SaldoAcumulado")
                            .Select(x => Fila(
                                ("Fecha", x.Fecha),
                                ("Referencia", x.Referencia),
                                ("Descripción", x.Descripcion),
                                ("Débito", x.Debito),
                                ("Crédito", x.Credito),
                                ("Saldo acumulado", x.SaldoAcumulado)))
                            .ToList();

                        resumen =
                        [
                            Fila(("Concepto", "Cuenta"),
                    ("Valor", r.Cuenta.CodigoCuenta +
                    " — " + r.Cuenta.NombreCuenta)),
                Fila(("Concepto", "Naturaleza"),
                    ("Valor", r.Cuenta.Naturaleza)),
                Fila(("Concepto", "Saldo inicial"),
                    ("Valor", r.Cuenta.SaldoInicial)),
                Fila(("Concepto", "Débitos"),
                    ("Valor", r.Cuenta.TotalDebito)),
                Fila(("Concepto", "Créditos"),
                    ("Valor", r.Cuenta.TotalCredito)),
                Fila(("Concepto", "Saldo final"),
                    ("Valor", r.Cuenta.SaldoFinal))
                        ];

                        titulo = "Libro Mayor";
                        break;
                    }

                // 2. CUENTAS POR PAGAR
                case "cuentasporpagar":
                    {
                        var r = await ObtenerReporteCuentaPorPagar(
                            idEmpresa, new()
                            {
                                IdProveedor = Id("id_proveedor"),
                                SoloVencidas = Bandera("solo_vencidas"),
                                FechaCorte = Fecha("fecha_corte")
                                    ?? DateTime.Today
                            });

                        var grupos = r.Proveedores.Select(p => new
                        {
                            p.NombreProveedor,
                            Facturas = Ordenar(
                                p.Facturas,
                                "FechaVencimiento",
                                "MontoTotal",
                                "SaldoPendiente")
                        }).ToList();

                        if (f.TryGetValue("ordenar_por", out var campo) &&
                            !string.IsNullOrWhiteSpace(campo))
                        {
                            if (!new[] {
                    "FechaVencimiento",
                    "MontoTotal",
                    "SaldoPendiente"
                }.Contains(campo, StringComparer.Ordinal))
                            {
                                throw new ValidationException(
                                    "Seleccione un orden válido para el reporte.");
                            }

                            var propiedad =
                                typeof(ReporteCuentaPorPagarDetalle)
                                .GetProperty(campo)!;

                            grupos = (Bandera("ascendente", true)
                                ? grupos.OrderBy(g => g.Facturas.Count > 0
                                    ? propiedad.GetValue(g.Facturas[0])
                                    : null)
                                : grupos.OrderByDescending(g =>
                                    g.Facturas.Count > 0
                                    ? propiedad.GetValue(g.Facturas[0])
                                    : null)).ToList();
                        }

                        monedaReporte=r.Moneda; filas = grupos.SelectMany(p =>
                            p.Facturas.Select(x => Fila(
                                ("Proveedor", p.NombreProveedor),
                                ("Factura", x.NumeroFacturaCompra),
                                ("Vencimiento", x.FechaVencimiento),
                                ("Monto total", x.MontoTotal),
                                ("Pagado", x.PagosAplicados),
                                ("Saldo pendiente", x.SaldoPendiente),
                                ("Estado", x.EstadoVencimiento))))
                            .ToList();

                        resumen =
                        [
                            Fila(("Concepto", "Fecha de corte"),
                    ("Valor", r.Resumen.FechaCorte)),
                Fila(("Concepto", "Total por pagar"),
                    ("Valor", r.Resumen.TotalPorPagar)),
                Fila(("Concepto", "Vencido"),
                    ("Valor", r.Resumen.TotalVencido)),
                Fila(("Concepto", "Por vencer"),
                    ("Valor", r.Resumen.TotalPorVencer))
                        ];

                        titulo = "Cuentas por Pagar";
                        break;
                    }

                // 3. FLUJO DE EFECTIVO
                case "flujoefectivo":
                    {
                        var r = await ObtenerFlujoEfectivo(
                            idEmpresa, new()
                            {
                                FechaInicio = Fecha("fecha_inicio", true)!.Value,
                                FechaFin = Fecha("fecha_fin", true)!.Value,
                                IncluirPendientes =
                                    Bandera("incluir_pendientes", true)
                            });

                        monedaReporte=r.Moneda; filas = Ordenar(
                            r.Categorias,
                            "Categoria", "Entradas", "Salidas", "FlujoNeto")
                            .Select(x => Fila(
                                ("Categoría", x.Categoria),
                                ("Entradas", x.Entradas),
                                ("Salidas", x.Salidas),
                                ("Flujo neto", x.FlujoNeto)))
                            .ToList();

                        resumen =
                        [
                            Fila(("Concepto", "Moneda"),
                    ("Valor", r.Resumen.Moneda)),
                Fila(("Concepto", "Saldo inicial"),
                    ("Valor", r.Resumen.SaldoInicial)),
                Fila(("Concepto", "Variación neta"),
                    ("Valor", r.Resumen.VariacionNeta)),
                Fila(("Concepto", "Saldo final"),
                    ("Valor", r.Resumen.SaldoFinal))
                        ];

                        titulo = "Flujo de Efectivo";
                        break;
                    }

                // 4. BALANCE GENERAL
                case "balancegeneral":
                    {
                        var r = await ObtenerBalanceGeneral(
                            idEmpresa, new()
                            {
                                FechaCorte1 = Fecha("fecha_corte_1", true)!.Value,
                                FechaCorte2 = Fecha("fecha_corte_2"),
                                IncluirSinMovimiento = Bandera("incluir_sin_mov")
                            });

                        monedaReporte=r.Moneda; filas = r.Detalle.Select(x => Fila(
                            ("Código", x.CodigoCuenta),
                            ("Cuenta", x.NombreCuenta),
                            ("Clasificación", x.Clasificacion),
                            ("Saldo actual", x.SaldoActual),
                            ("Saldo anterior", x.SaldoAnterior),
                            ("Variación", x.Variacion)))
                            .ToList();

                        resumen = r.Totales.Select(x => Fila(
                            ("Clasificación", x.Clasificacion),
                            ("Saldo actual", x.SaldoActual),
                            ("Saldo anterior", x.SaldoAnterior),
                            ("Variación", x.Variacion),
                            ("Provisional", x.EsProvisional ? "Sí" : "No")))
                            .ToList();

                        titulo = "Balance General";
                        break;
                    }

                // 5. ESTADO DE RESULTADOS
                case "estadoresultados":
                    {
                        var r = await ObtenerEstadoResultados(
                            idEmpresa, new()
                            {
                                FechaInicio1 = Fecha("fecha_inicio_1", true)!.Value,
                                FechaFin1 = Fecha("fecha_fin_1", true)!.Value,
                                FechaInicio2 = Fecha("fecha_inicio_2"),
                                FechaFin2 = Fecha("fecha_fin_2"),
                                IncluirSinMovimiento = Bandera("incluir_sin_mov")
                            });

                        bool comparativo = r.Resumen.EsComparativo;

                        monedaReporte=r.Moneda; filas = r.Detalle.Select(x =>
                        {
                            var fila = Fila(
                                ("Código", x.CodigoCuenta),
                                ("Cuenta", x.NombreCuenta),
                                ("Clasificación", x.Clasificacion),
                                ("Monto actual", x.MontoActual));

                            if (comparativo)
                            {
                                fila["Monto anterior"] = x.MontoAnterior;
                                fila["Variación"] = x.Variacion;
                                fila["Variación (%)"] = x.PorcentajeVariacion;
                            }

                            return fila;
                        }).ToList();

                        resumen =
                        [
                            Fila(("Concepto", "Ingresos actuales"),
                    ("Valor", r.Resumen.TotalIngresosActual)),
                Fila(("Concepto", "Costos actuales"),
                    ("Valor", r.Resumen.TotalCostosActual)),
                Fila(("Concepto", "Gastos actuales"),
                    ("Valor", r.Resumen.TotalGastosActual)),
                Fila(("Concepto", "Resultado neto actual"),
                    ("Valor", r.Resumen.ResultadoNetoActual)),
                Fila(("Concepto", "Tipo de resultado actual"),
                    ("Valor", r.Resumen.TipoResultadoActual))
                        ];

                        if (comparativo)
                        {
                            resumen.AddRange(
                            [
                                Fila(("Concepto", "Ingresos anteriores"),
                        ("Valor", r.Resumen.TotalIngresosAnterior)),
                    Fila(("Concepto", "Costos anteriores"),
                        ("Valor", r.Resumen.TotalCostosAnterior)),
                    Fila(("Concepto", "Gastos anteriores"),
                        ("Valor", r.Resumen.TotalGastosAnterior)),
                    Fila(("Concepto", "Resultado neto anterior"),
                        ("Valor", r.Resumen.ResultadoNetoAnterior)),
                    Fila(("Concepto", "Tipo de resultado anterior"),
                        ("Valor", r.Resumen.TipoResultadoAnterior)),
                    Fila(("Concepto", "Variación neta"),
                        ("Valor", r.Resumen.VariacionNeta)),
                    Fila(("Concepto", "Variación neta (%)"),
                        ("Valor", r.Resumen.PorcentajeVariacionNeta))
                            ]);
                        }

                        titulo = "Estado de Resultados";
                        break;
                    }

                // 6. BALANCE DE COMPROBACIÓN
                case "balancecomprobacion":
                    {
                        var r = await ObtenerBalanceComprobacion(
                            idEmpresa, new()
                            {
                                FechaInicio = Fecha("fecha_inicio", true)!.Value,
                                FechaFin = Fecha("fecha_fin", true)!.Value,
                                CodigoCuentaInicio = Texto("codigo_cuenta_inicio"),
                                CodigoCuentaFin = Texto("codigo_cuenta_fin"),
                                IncluirSinMovimiento = Bandera("incluir_sin_mov")
                            });

                        monedaReporte=r.Moneda; filas = r.Detalle.Select(x => Fila(
                            ("Código", x.CodigoCuenta),
                            ("Cuenta", x.NombreCuenta),
                            ("Tipo de cuenta", x.TipoCuenta),
                            ("Naturaleza", x.Naturaleza),
                            ("Nivel", x.Nivel),
                            ("Saldo inicial", x.SaldoInicial),
                            ("Débitos", x.Debitos),
                            ("Créditos", x.Creditos),
                            ("Saldo final", x.SaldoFinal)))
                            .ToList();

                        resumen =
                        [
                            Fila(("Concepto", "Saldo inicial"),
                    ("Valor", r.Resumen.TotalSaldoInicial)),
                Fila(("Concepto", "Total débitos"),
                    ("Valor", r.Resumen.TotalDebitos)),
                Fila(("Concepto", "Total créditos"),
                    ("Valor", r.Resumen.TotalCreditos)),
                Fila(("Concepto", "Saldo final"),
                    ("Valor", r.Resumen.TotalSaldoFinal)),
                Fila(("Concepto", "Diferencia"),
                    ("Valor", r.Resumen.Diferencia)),
                Fila(("Concepto", "Balance cuadrado"),
                    ("Valor", r.Resumen.EstaCuadrado ? "Sí" : "No"))
                        ];

                        titulo = "Balance de Comprobación";
                        break;
                    }

                // 7. CUENTAS POR COBRAR
                case "cuentasporcobrar":
                        f["Criterio"]="Saldos actuales; fecha de referencia de vencimiento. No reconstruye saldos históricos.";
                    {
                        var r = await ObtenerReporteCuentaPorCobrar(
                            idEmpresa, new()
                            {
                                IdCliente = Id("id_cliente"),
                                SoloVencidas = Bandera("solo_vencidas"),
                                FechaCorte = Fecha("fecha_corte")
                                    ?? DateTime.Today
                            });

                        filas = r.Clientes
                            .OrderBy(c => c.NombreCliente)
                            .SelectMany(c => c.Facturas.Select(x => Fila(
                                ("Cliente", c.NombreCliente),
                                ("Factura", x.NumeroFactura),
                                ("Moneda", x.Moneda),
                                ("Emisión", x.FechaEmision),
                                ("Vencimiento", x.FechaVencimiento),
                                ("Monto original", x.MontoOriginal),
                                ("Monto pagado", x.MontoPagado),
                                ("Saldo pendiente", x.SaldoPendiente),
                                ("Estado", x.EstadoVencimiento),
                                ("Días de atraso", x.DiasAtraso),
                                ("Porcentaje pagado (%)", x.PorcentajePagado))))
                            .ToList();

                        resumen=r.Resumen.TotalesPorMoneda.SelectMany(t=>new[]{
                            Fila(("Moneda",t.Moneda),("Concepto","Total por cobrar"),("Valor",t.TotalPorCobrar)),
                            Fila(("Moneda",t.Moneda),("Concepto","Total vencido"),("Valor",t.TotalVencido)),
                            Fila(("Moneda",t.Moneda),("Concepto","Total vigente"),("Valor",t.TotalVigente)),
                            Fila(("Moneda",t.Moneda),("Concepto","Cantidad de facturas"),("Valor",t.CantidadFacturas))}).ToList();

                        titulo = "Cuentas por Cobrar";
                        break;
                    }

                default:
                    throw new ValidationException(
                        "El tipo de reporte no es válido.");
            }

            if(!string.IsNullOrWhiteSpace(monedaReporte)){ resumen.Add(Fila(("Concepto","Moneda base verificada"),("Valor",monedaReporte))); f["moneda_base"] = monedaReporte; }
            return ExcelHelper.GenerarExcelContable(
                filas, resumen, f, titulo,tipo=="cuentasporcobrar"?"ASEISA · importes por moneda, sin conversión":"ASEISA · importes en moneda base");
        }

        private static Dictionary<string,object> Fila(params (string Nombre,object? Valor)[] campos)=>campos.ToDictionary(x=>x.Nombre,x=>x.Valor??"");

        public Task<string> EmpresaAdHoc(int empresa) { ValidarContextoYPermisosFiltro(empresa); return _reportesDA.EmpresaAdHoc(empresa); }

        public async Task<List<DiccionarioVista>> ObtenerDiccionarioAsync()
        {
            return await _reportesDA.ObtenerDiccionarioAsync();
        }

        public async Task<List<Dictionary<string, object>>> EjecutarReporteAsync(int idEmpresa, AdHocRequest request)
        {
            ValidarContextoYPermisosFiltro(idEmpresa);

            if(request is null || request.Limite<1 || request.Limite>10000) throw new ValidacionAdHocException("ADHOC_CONFIGURACION", "Revise la configuración y el límite (1 a 10000).");
            if (request.Columnas == null || !request.Columnas.Any() || request.Columnas.Count>64 || request.Columnas.Any(c=>c is null || string.IsNullOrWhiteSpace(c.Vista)||string.IsNullOrWhiteSpace(c.Columna)))
                throw new ValidacionAdHocException("ADHOC_CONFIGURACION", "Debe seleccionar al menos una columna.");

            var diccionario = await _reportesDA.ObtenerDiccionarioAsync();

            foreach (var col in request.Columnas)
            {
                var existe = diccionario.Any(v =>
                    v.Vista.Equals(col.Vista, StringComparison.OrdinalIgnoreCase) &&
                    v.Columnas.Any(c => c.Columna.Equals(col.Columna, StringComparison.OrdinalIgnoreCase)));

                if (!existe)
                    throw new ValidacionAdHocException("ADHOC_CONFIGURACION", $"La columna '{col.Columna}' de la vista '{col.Vista}' no está permitida.");
            }

            if(request.Columnas.Select(c=>c.Vista+"|"+c.Columna).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=request.Columnas.Count)
                throw new ValidacionAdHocException("ADHOC_DUPLICADA", "No seleccione la misma columna más de una vez.");
            var fuentes=request.Columnas.Select(c=>diccionario.Single(v=>v.Vista.Equals(c.Vista,StringComparison.OrdinalIgnoreCase))).ToList();
            if(fuentes.Select(v=>v.Modulo).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=1)
                throw new ValidacionAdHocException("ADHOC_CONFIGURACION", "Seleccione columnas de un mismo módulo con una relación definida.");
            var meta=PresentacionAdHoc.Columnas(request,diccionario);
            if(meta.Select(c=>c.Clave).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=meta.Count)
                throw new ValidacionAdHocException("ADHOC_ALIAS", "Las columnas seleccionadas tienen nombres de salida repetidos. Seleccione una combinación sin ambigüedades.");
            try
            {
                var filas = await _reportesDA.EjecutarAsync(idEmpresa, request);
                return filas; // Orden físico estable definido por ObtenerReporteAdHoc antes de TOP.
            }
            catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number is 50001 or 50002 or 50004)
            {
                throw new ValidacionAdHocException("ADHOC_CONFIGURACION", "Una de las columnas seleccionadas no es válida. Recargue la página e intente de nuevo.");
            }
            catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number == 50003)
            {
                throw new ValidacionAdHocException("ADHOC_RELACION", "No existe una relación configurada y verificable entre estas fuentes. Conserve su selección y consulte cada origen por separado mientras se configura la relación.");
            }
        }

        public async Task<TablaDinamicaResponse> GenerarTablaDinamicaAsync(int idEmpresa, TablaDinamicaRequest request)
        {
            ValidarContextoYPermisosFiltro(idEmpresa);
            ArgumentNullException.ThrowIfNull(request);

            if (string.IsNullOrWhiteSpace(request.Vista))
                throw new ValidationException("Seleccione una fuente de datos para generar la tabla dinámica.");

            if (string.IsNullOrWhiteSpace(request.CampoValor))
                throw new ValidationException("Configuración incompleta: debe seleccionar al menos un campo en Valores.");

            if ((request.Filas == null || !request.Filas.Any()) && (request.Columnas == null || !request.Columnas.Any()))
                throw new ValidationException("Configuración incompleta: asigne al menos un campo en Filas o en Columnas.");

            if(request.Limite<1||request.Limite>10000)throw new ValidationException("El límite debe estar entre 1 y 10000.");
            if(request.Filtros?.Any(f=>f is null||string.IsNullOrWhiteSpace(f.Columna)||!new[]{"=","!=","contiene",">","<",">=","<="}.Contains(f.Operador))==true)
                throw new ValidationException("Revise los campos y operadores de los filtros.");
            var diccionario = await _reportesDA.ObtenerDiccionarioAsync();
            var vistaMeta = diccionario.FirstOrDefault(v =>
                v.Vista.Equals(request.Vista, StringComparison.OrdinalIgnoreCase))
                ?? throw new ValidationException("La fuente de datos seleccionada no es válida.");

            var filasConfig = (request.Filas ?? new()).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var colsConfig = (request.Columnas ?? new()).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var filtrosConfig = (request.Filtros ?? new()).Where(f => !string.IsNullOrWhiteSpace(f.Columna) && !string.IsNullOrWhiteSpace(f.Valor)).ToList();

            var camposSolicitados = filasConfig
                .Concat(colsConfig)
                .Append(request.CampoValor)
                .Concat(filtrosConfig.Select(f => f.Columna))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (var campo in camposSolicitados)
            {
                if (!vistaMeta.Columnas.Any(c => c.Columna.Equals(campo, StringComparison.OrdinalIgnoreCase)))
                    throw new ValidationException($"El campo '{campo}' no pertenece a la fuente seleccionada.");
            }

            var funcionesValidas = new[] { "Suma", "Conteo", "Promedio", "Minimo", "Maximo" };
            var funcion = funcionesValidas.FirstOrDefault(f => f.Equals(request.FuncionResumen, StringComparison.OrdinalIgnoreCase))
                ?? throw new ValidationException("La función de resumen seleccionada no es válida.");

            // Consultar registros crudos desde la vista Ad-Hoc existente
            var adHocReq = new AdHocRequest
            {
                Limite = Math.Clamp(request.Limite, 1, 10000),
                Columnas = camposSolicitados.Select(c => new AdHocColumnaRequest
                {
                    Vista = vistaMeta.Vista,
                    Columna = c
                }).ToList()
            };

            List<Dictionary<string, object>> registros;
            try
            {
                registros = await _reportesDA.EjecutarAsync(idEmpresa, adHocReq);
            }
            catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number is 50001 or 50002 or 50004)
            {
                throw new ValidationException("Uno de los campos seleccionados no es válido. Recargue la página e intente de nuevo.");
            }

            // Diccionario de nombres amigables
            string Etiqueta(string col) =>
                vistaMeta.Columnas.FirstOrDefault(c => c.Columna.Equals(col, StringComparison.OrdinalIgnoreCase))?.NombreAmigable ?? col;

            object? LeerCelda(Dictionary<string, object> fila, string col)
            {
                var kv = fila.FirstOrDefault(k => k.Key.Equals(col, StringComparison.OrdinalIgnoreCase)
                                               || k.Key.Equals(Etiqueta(col), StringComparison.OrdinalIgnoreCase));
                return kv.Value;
            }

            // Aplicar filtros de usuario (Criterio 3)
            var filtrados = registros.Where(reg => CumpleFiltrosTablaDinamica(reg, filtrosConfig, LeerCelda)).ToList();

            var metaValor = vistaMeta.Columnas.First(c => c.Columna.Equals(request.CampoValor, StringComparison.OrdinalIgnoreCase));
            var response = new TablaDinamicaResponse
            {
                Vista = vistaMeta.Vista,
                Modulo = vistaMeta.Modulo,
                CampoValor = metaValor.Columna,
                EtiquetaValor = metaValor.NombreAmigable,
                FuncionResumen = funcion,
                EncabezadosFilas = filasConfig.Select(Etiqueta).ToList(),
                RegistrosProcesados = filtrados.Count,
                FechaGeneracion = DateTime.Now
            };

            if (filtrados.Count == 0)
                return response;

            // Determinar columnas dinámicas (eje X)
            const string ColumnaUnica = "Total";
            List<string> clavesColumna;

            if (colsConfig.Any())
            {
                clavesColumna = filtrados
                    .Select(reg => string.Join(" · ", colsConfig.Select(c => FormatearTextoDimension(LeerCelda(reg, c)))))
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList();
            }
            else
            {
                clavesColumna = [ColumnaUnica];
            }

            response.EncabezadosColumnas = clavesColumna;

            // Agrupar por filas dinámicas (eje Y)
            var gruposFila = filasConfig.Any()
                ? filtrados.GroupBy(reg => string.Join("\u001F", filasConfig.Select(f => FormatearTextoDimension(LeerCelda(reg, f)))))
                : filtrados.GroupBy(_ => "General");

            foreach (var grupo in gruposFila.OrderBy(g => g.Key))
            {
                var etiquetas = filasConfig.Any()
                    ? grupo.Key.Split('\u001F').ToList()
                    : new List<string> { "Todos los registros" };

                var filaSalida = new TablaDinamicaFila { EtiquetasFila = etiquetas };
                var valoresFilaCompleta = new List<decimal>();

                foreach (var colClave in clavesColumna)
                {
                    var subRegistros = colsConfig.Any()
                        ? grupo.Where(reg => string.Join(" · ", colsConfig.Select(c => FormatearTextoDimension(LeerCelda(reg, c)))) == colClave).ToList()
                        : grupo.ToList();

                    if (subRegistros.Count == 0)
                    {
                        filaSalida.Celdas[colClave] = null;
                        continue;
                    }

                    var numeros = subRegistros
                        .Select(reg => ExtraerNumeroTablaDinamica(LeerCelda(reg, request.CampoValor), funcion == "Conteo"))
                        .Where(v => v.HasValue)
                        .Select(v => v!.Value)
                        .ToList();

                    if (numeros.Count == 0)
                    {
                        filaSalida.Celdas[colClave] = null;
                        continue;
                    }

                    valoresFilaCompleta.AddRange(numeros);
                    filaSalida.Celdas[colClave] = CalcularAgregacion(numeros, funcion);
                }

                filaSalida.TotalFila = valoresFilaCompleta.Any() ? CalcularAgregacion(valoresFilaCompleta, funcion) : 0m;
                response.Filas.Add(filaSalida);
            }

            // Totales por columna y total general
            foreach (var colClave in clavesColumna)
            {
                var valoresCol = filtrados
                    .Where(reg => !colsConfig.Any() || string.Join(" · ", colsConfig.Select(c => FormatearTextoDimension(LeerCelda(reg, c)))) == colClave)
                    .Select(reg => ExtraerNumeroTablaDinamica(LeerCelda(reg, request.CampoValor), funcion == "Conteo"))
                    .Where(v => v.HasValue)
                    .Select(v => v!.Value)
                    .ToList();

                response.TotalesPorColumna[colClave] = valoresCol.Any() ? CalcularAgregacion(valoresCol, funcion) : 0m;
            }

            var todosValores = filtrados
                .Select(reg => ExtraerNumeroTablaDinamica(LeerCelda(reg, request.CampoValor), funcion == "Conteo"))
                .Where(v => v.HasValue)
                .Select(v => v!.Value)
                .ToList();

            response.TotalGeneral = todosValores.Any() ? CalcularAgregacion(todosValores, funcion) : 0m;
            return response;
        }

        private static decimal CalcularAgregacion(List<decimal> valores, string funcion) => funcion switch
        {
            "Suma" => Math.Round(valores.Sum(), 2),
            "Conteo" => valores.Count,
            "Promedio" => Math.Round(valores.Average(), 2),
            "Minimo" => Math.Round(valores.Min(), 2),
            "Maximo" => Math.Round(valores.Max(), 2),
            _ => 0m
        };

        private static string FormatearTextoDimension(object? valor)
        {
            if (valor is null || valor == DBNull.Value) return "(Sin asignar)";
            if (valor is DateTime dt) return dt.ToString("dd/MM/yyyy");
            if (valor is bool b) return b ? "Sí" : "No";
            var txt = valor.ToString()?.Trim();
            return string.IsNullOrEmpty(txt) ? "(Sin asignar)" : txt;
        }

        private static decimal? ExtraerNumeroTablaDinamica(object? valor, bool esConteo)
        {
            if (valor is null || valor == DBNull.Value) return esConteo ? null : 0m;
            if (esConteo) return string.IsNullOrWhiteSpace(valor.ToString()) ? null : 1m;
            if (valor is decimal d) return d;
            if (decimal.TryParse(valor.ToString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var parsedInv))
                return parsedInv;
            if (decimal.TryParse(valor.ToString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.GetCultureInfo("es-CR"), out var parsedCr))
                return parsedCr;
            return null;
        }

        private static bool CumpleFiltrosTablaDinamica(
            Dictionary<string, object> registro,
            List<TablaDinamicaFiltro> filtros,
            Func<Dictionary<string, object>, string, object?> leerCelda)
        {
            foreach (var filtro in filtros)
            {
                var crudo = leerCelda(registro, filtro.Columna);
                var textoCelda = FormatearTextoDimension(crudo);
                var criterio = filtro.Valor.Trim();

                bool coincide = filtro.Operador switch
                {
                    "=" => textoCelda.Equals(criterio, StringComparison.OrdinalIgnoreCase),
                    "!=" => !textoCelda.Equals(criterio, StringComparison.OrdinalIgnoreCase),
                    "contiene" => textoCelda.Contains(criterio, StringComparison.OrdinalIgnoreCase),
                    ">" or "<" or ">=" or "<=" => CompararValores(crudo, criterio, filtro.Operador),
                    _ => false
                };

                if (!coincide) return false;
            }
            return true;
        }

        private static bool CompararValores(object? celda, string criterio, string operador)
        {
            if (celda is DateTime dt && DateTime.TryParse(criterio, out var dtCriterio))
            {
                return operador switch
                {
                    ">" => dt.Date > dtCriterio.Date,
                    "<" => dt.Date < dtCriterio.Date,
                    ">=" => dt.Date >= dtCriterio.Date,
                    "<=" => dt.Date <= dtCriterio.Date,
                    _ => false
                };
            }

            var numCelda = ExtraerNumeroTablaDinamica(celda, false);
            var numCriterio = ExtraerNumeroTablaDinamica(criterio, false);
            if (numCelda.HasValue && numCriterio.HasValue)
            {
                return operador switch
                {
                    ">" => numCelda.Value > numCriterio.Value,
                    "<" => numCelda.Value < numCriterio.Value,
                    ">=" => numCelda.Value >= numCriterio.Value,
                    "<=" => numCelda.Value <= numCriterio.Value,
                    _ => false
                };
            }

            return false;
        }

        #region "Helpers"

        private static string? Limpiar(string? valor) =>
            string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

        private static void ValidarFechas(DateTime fecha1, DateTime? fecha2)
        {
            FechasReporte.Validar(fecha1);
            FechasReporte.Validar(fecha2);
            if (fecha1 == default(DateTime))
                throw new ValidationException("La fecha de corte es obligatoria");

            if (fecha1.Date > DateTime.Today)
                throw new ValidationException("La fecha de corte no puede ser posterior a la fecha actual");

            if (fecha2.HasValue)
            {
                if (fecha2.Value == default(DateTime))
                    throw new ValidationException("La fecha del periodo comparativo no es válida");

                if (fecha2.Value.Date > DateTime.Today)
                    throw new ValidationException("La fecha del periodo comparativo no puede ser posterior a la fecha actual");

                if (fecha2.Value.Date >= fecha1.Date)
                    throw new ValidationException("La fecha del periodo comparativo debe ser anterior a la fecha de corte principal");
            }
        }

        // Referencia de vencimiento de CxC/CxP: admite fechas futuras, no reconstruye saldos.
        private static void ValidarFechaCorte(DateTime? fecha) => FechasReporte.Validar(fecha);

        private static void ValidarRangoFechas(DateTime inicio, DateTime fin)
        {
            FechasReporte.Validar(inicio);
            FechasReporte.Validar(fin);
            if (inicio == default(DateTime) || fin == default(DateTime))
                throw new ValidationException("Debe indicar la fecha de inicio y la fecha de fin");

            if (inicio.Date > fin.Date)
                throw new ValidationException("La fecha de inicio no puede ser posterior a la fecha de fin");
        }

        private static object ConvertirValor(string valor)
        {
            if (string.IsNullOrEmpty(valor)) return null!;
            if (bool.TryParse(valor, out var b)) return b;
            if (int.TryParse(valor, out var i)) return i;
            if (decimal.TryParse(valor, out var d)) return d;
            if (DateTime.TryParse(valor, out var dt)) return dt;
            return valor;
        }

        #endregion
    }
}
