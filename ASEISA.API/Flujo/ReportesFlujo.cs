using Abstracciones.Interfaces.DA;
using Abstracciones.Interfaces.Flujo;
using Abstracciones.Modelos;
using Flujo.Helpers;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Flujo
{
    public class ReportesFlujo : IReportesFlujo
    {
        private IReportesDA _reportesDA;

        public ReportesFlujo(IReportesDA reportesDA)
        {
            _reportesDA = reportesDA;
        }


        public async Task<FlujoEfectivoResponse> ObtenerFlujoEfectivo(int idEmpresa, FlujoEfectivoRequest request)
        {
            ValidarId(idEmpresa, nameof(idEmpresa));
            ValidarRangoFechas(request.FechaInicio, request.FechaFin);

            return await _reportesDA.ObtenerFlujoEfectivo(idEmpresa, request);
        }


        public async Task<BalanceGeneralResponse> ObtenerBalanceGeneral(int idEmpresa, BalanceGeneralFiltro filtro)
        {
            ValidarId(idEmpresa, nameof(idEmpresa));
            ValidarFechas(filtro.FechaCorte1, filtro.FechaCorte2);
            
            return await _reportesDA.ObtenerBalanceGeneral(idEmpresa, filtro);
        }

        public async Task<LibroMayorResponse> ObtenerLibroMayor(int idEmpresa, LibroMayorRequest request)
        {
            ValidarId(idEmpresa, nameof(idEmpresa));
            ValidarRangoFechas(request.FechaInicio, request.FechaFin);

            return await _reportesDA.ObtenerLibroMayor(idEmpresa, request);
        }

        public async Task<ReporteCuentaPorPagarResponse> ObtenerReporteCuentaPorPagar(int idEmpresa, ReporteCuentaPorPagarRequest request)
        {
            ValidarId(idEmpresa, nameof(idEmpresa));    
            ValidarFechaCorte(request.FechaCorte);
            return await _reportesDA.ObtenerReporteCuentaPorPagar(idEmpresa, request);
        }


        public async Task<byte[]> ExportarExcelAsync(string tipoReporte, int idEmpresa, Dictionary<string, string> filtros)
        {
            ValidarId(idEmpresa, nameof(idEmpresa));
            // Lista cerrada: nunca aceptar empresa, SQL o parámetros arbitrarios del navegador.
            var tipo=tipoReporte.ToLowerInvariant();
            var permitidos=tipo switch {
                "libromayor" => new[]{"id_cuenta_contable","fecha_inicio","fecha_fin","ordenar_por","ascendente"},
                "cuentasporpagar" => new[]{"id_proveedor","solo_vencidas","fecha_corte","ordenar_por","ascendente"},
                "flujoefectivo" => new[]{"fecha_inicio","fecha_fin","incluir_pendientes","ordenar_por","ascendente"},
                "balancegeneral" => new[]{"fecha_corte_1","fecha_corte_2","incluir_sin_mov"},
                _ => throw new ValidationException("El tipo de reporte no es válido.")
            };
            var f=new Dictionary<string,string>(filtros,StringComparer.OrdinalIgnoreCase);
            f.Remove("reporte");
            if(f.Keys.Any(k=>!permitidos.Contains(k,StringComparer.OrdinalIgnoreCase)))throw new ValidationException("Los filtros del reporte no son válidos.");
            DateTime? Fecha(string clave,bool requerida=false){
                if(!f.TryGetValue(clave,out var valor)||string.IsNullOrWhiteSpace(valor)){
                    if(requerida)throw new ValidationException("Indique las fechas requeridas del reporte.");return null;
                }
                if(!DateTime.TryParseExact(valor,"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out var fecha))throw new ValidationException("Indique una fecha válida con formato año-mes-día.");
                return fecha;
            }
            int? Id(string clave){if(!f.TryGetValue(clave,out var valor)||string.IsNullOrWhiteSpace(valor))return null;if(!int.TryParse(valor,out var id)||id<=0)throw new ValidationException("Seleccione un registro válido para el reporte.");return id;}
            bool Bandera(string clave,bool defecto=false){if(!f.TryGetValue(clave,out var valor))return defecto;if(!bool.TryParse(valor,out var resultado))throw new ValidationException("Revise las opciones del reporte.");return resultado;}
            List<T> Ordenar<T>(IEnumerable<T> datos,params string[] campos){
                if(!f.TryGetValue("ordenar_por",out var campo)||string.IsNullOrWhiteSpace(campo))return datos.ToList();
                if(!campos.Contains(campo,StringComparer.Ordinal))throw new ValidationException("Seleccione un orden válido para el reporte.");
                var propiedad=typeof(T).GetProperty(campo)!;
                return (Bandera("ascendente",true)?datos.OrderBy(x=>propiedad.GetValue(x)):datos.OrderByDescending(x=>propiedad.GetValue(x))).ToList();
            }
            List<Dictionary<string,object>> filas;
            List<Dictionary<string,object>> resumen;
            string titulo;
            switch(tipo){
                case "libromayor": {
                    var r=await ObtenerLibroMayor(idEmpresa,new(){IdCuentaContable=Id("id_cuenta_contable")??throw new ValidationException("Seleccione una cuenta contable."),FechaInicio=Fecha("fecha_inicio",true)!.Value,FechaFin=Fecha("fecha_fin",true)!.Value});
                    filas=Ordenar(r.Movimientos,"Fecha","Referencia","Debito","Credito","SaldoAcumulado").Select(x=>Fila(("Fecha",x.Fecha),("Referencia",x.Referencia),("Descripción",x.Descripcion),("Débito",x.Debito),("Crédito",x.Credito),("Saldo acumulado",x.SaldoAcumulado))).ToList();
                    resumen=[Fila(("Concepto","Cuenta"),("Valor",r.Cuenta.CodigoCuenta+" — "+r.Cuenta.NombreCuenta)),Fila(("Concepto","Naturaleza"),("Valor",r.Cuenta.Naturaleza)),Fila(("Concepto","Saldo inicial"),("Valor",r.Cuenta.SaldoInicial)),Fila(("Concepto","Débitos"),("Valor",r.Cuenta.TotalDebito)),Fila(("Concepto","Créditos"),("Valor",r.Cuenta.TotalCredito)),Fila(("Concepto","Saldo final"),("Valor",r.Cuenta.SaldoFinal))];
                    titulo="Libro Mayor";break;
                }
                case "cuentasporpagar": {
                    var r=await ObtenerReporteCuentaPorPagar(idEmpresa,new(){IdProveedor=Id("id_proveedor"),SoloVencidas=Bandera("solo_vencidas"),FechaCorte=Fecha("fecha_corte")??DateTime.Today});
                    var grupos=r.Proveedores.Select(p=>new{p.NombreProveedor,Facturas=Ordenar(p.Facturas,"FechaVencimiento","MontoTotal","SaldoPendiente")}).ToList();
                    if(f.TryGetValue("ordenar_por",out var campo)&&!string.IsNullOrWhiteSpace(campo)){
                        var propiedad=typeof(ReporteCuentaPorPagarDetalle).GetProperty(campo)!;
                        grupos=(Bandera("ascendente",true)?grupos.OrderBy(g=>g.Facturas.Count>0?propiedad.GetValue(g.Facturas[0]):null):grupos.OrderByDescending(g=>g.Facturas.Count>0?propiedad.GetValue(g.Facturas[0]):null)).ToList();
                    }
                    filas=grupos.SelectMany(p=>p.Facturas.Select(x=>Fila(("Proveedor",p.NombreProveedor),("Factura",x.NumeroFacturaCompra),("Vencimiento",x.FechaVencimiento),("Monto total",x.MontoTotal),("Pagado",x.PagosAplicados),("Saldo pendiente",x.SaldoPendiente),("Estado",x.EstadoVencimiento)))).ToList();
                    resumen=[Fila(("Concepto","Fecha de corte"),("Valor",r.Resumen.FechaCorte)),Fila(("Concepto","Total por pagar"),("Valor",r.Resumen.TotalPorPagar)),Fila(("Concepto","Vencido"),("Valor",r.Resumen.TotalVencido)),Fila(("Concepto","Por vencer"),("Valor",r.Resumen.TotalPorVencer))];titulo="Cuentas por Pagar";break;
                }
                case "flujoefectivo": {
                    var r=await ObtenerFlujoEfectivo(idEmpresa,new(){FechaInicio=Fecha("fecha_inicio",true)!.Value,FechaFin=Fecha("fecha_fin",true)!.Value,IncluirPendientes=Bandera("incluir_pendientes",true)});
                    filas=Ordenar(r.Categorias,"Categoria","Entradas","Salidas","FlujoNeto").Select(x=>Fila(("Categoría",x.Categoria),("Entradas",x.Entradas),("Salidas",x.Salidas),("Flujo neto",x.FlujoNeto))).ToList();
                    resumen=[Fila(("Concepto","Moneda"),("Valor",r.Resumen.Moneda)),Fila(("Concepto","Saldo inicial"),("Valor",r.Resumen.SaldoInicial)),Fila(("Concepto","Variación neta"),("Valor",r.Resumen.VariacionNeta)),Fila(("Concepto","Saldo final"),("Valor",r.Resumen.SaldoFinal))];titulo="Flujo de Efectivo";break;
                }
                default: {
                    var r=await ObtenerBalanceGeneral(idEmpresa,new(){FechaCorte1=Fecha("fecha_corte_1",true)!.Value,FechaCorte2=Fecha("fecha_corte_2"),IncluirSinMovimiento=Bandera("incluir_sin_mov")});
                    filas=r.Detalle.Select(x=>Fila(("Código",x.CodigoCuenta),("Cuenta",x.NombreCuenta),("Clasificación",x.Clasificacion),("Saldo actual",x.SaldoActual),("Saldo anterior",x.SaldoAnterior),("Variación",x.Variacion))).ToList();
                    resumen=r.Totales.Select(x=>Fila(("Clasificación",x.Clasificacion),("Saldo actual",x.SaldoActual),("Saldo anterior",x.SaldoAnterior),("Variación",x.Variacion),("Provisional",x.EsProvisional?"Sí":"No"))).ToList();titulo="Balance General";break;
                }
            }
            if(filas.Count==0)throw new ValidationException("No existen datos para exportar con los filtros seleccionados.");
            return ExcelHelper.GenerarExcelContable(filas,resumen,f,titulo);
        }

        private static Dictionary<string,object> Fila(params (string Nombre,object? Valor)[] campos)=>campos.ToDictionary(x=>x.Nombre,x=>x.Valor??"");

        public async Task<List<DiccionarioVista>> ObtenerDiccionarioAsync()
        {
            return await _reportesDA.ObtenerDiccionarioAsync();
        }

        public async Task<List<Dictionary<string, object>>> EjecutarReporteAsync(int idEmpresa, AdHocRequest request)
        {
            if (idEmpresa <= 0) throw new ValidationException("El id de la empresa es inválido.");
            if (request.Columnas == null || !request.Columnas.Any())
                throw new ValidationException("Debe seleccionar al menos una columna.");

            var diccionario = await _reportesDA.ObtenerDiccionarioAsync();

            foreach (var col in request.Columnas)
            {
                var existe = diccionario.Any(v =>
                    v.Vista.Equals(col.Vista, StringComparison.OrdinalIgnoreCase) &&
                    v.Columnas.Any(c => c.Columna.Equals(col.Columna, StringComparison.OrdinalIgnoreCase)));

                if (!existe)
                    throw new ValidationException($"La columna '{col.Columna}' de la vista '{col.Vista}' no está permitida.");
            }

            try
            {
                return await _reportesDA.EjecutarAsync(idEmpresa, request);
            }
            catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number == 50001)
            {
                throw new ValidationException("Una de las columnas seleccionadas no es válida. Recargue la página e intente de nuevo.");
            }
            catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number == 50003)
            {
                throw new ValidationException("Las tablas seleccionadas no tienen relación entre sí. Por favor, seleccione columnas de tablas que compartan datos (Ej: Facturas y Clientes).");
            }
        }



        #region "Helpers"

        private static string? Limpiar(string? valor) =>
            string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

        private static void ValidarId(int valor, string nombre)
        {
            if (valor <= 0)
                throw new ValidationException($"{nombre} debe ser mayor que cero.");
        }


        private static void ValidarFechas(DateTime fecha1, DateTime? fecha2)
        {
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

        private static void ValidarFechaCorte(DateTime? fecha)
        {
            if (fecha.HasValue)
            {
                if (fecha.Value == default(DateTime))
                    throw new ValidationException("La fecha de corte no es válida.");

                if (fecha.Value.Date > DateTime.Today)
                    throw new ValidationException("La fecha de corte no puede ser posterior a la fecha actual.");
            }
        }

        private static void ValidarRangoFechas(DateTime inicio, DateTime fin)
        {
            if (inicio == default(DateTime) || fin == default(DateTime))
                throw new ValidationException("Debe indicar la fecha de inicio y la fecha de fin");

            if (inicio.Date > fin.Date)
                throw new ValidationException("La fecha de inicio no puede ser posterior a la fecha de fin");
        }

        private static object ConvertirValor(string valor)
        {
            if (string.IsNullOrEmpty(valor)) return null;
            if (bool.TryParse(valor, out var b)) return b;
            if (int.TryParse(valor, out var i)) return i;
            if (decimal.TryParse(valor, out var d)) return d;
            if (DateTime.TryParse(valor, out var dt)) return dt;
            return valor; 
        }

        #endregion
    }
}
