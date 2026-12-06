using Abstracciones.Interfaces.DA;
using Abstracciones.Modelos;
using ClosedXML.Excel;
using Flujo;
using System.ComponentModel.DataAnnotations;
using Web.Modelos;
internal static class PruebasCierreContabilidad
{
 public static async Task<int> Ejecutar(){
    int n=0;void Caso(bool ok,string nombre){if(!ok)throw new Exception(nombre);Console.WriteLine("OK Cierre contable: "+nombre);n++;}
    Caso(ComprasVista.CondicionPago(30,"30 días")=="30 días","plazo duplicado se presenta una sola vez");
    Caso(ComprasVista.CondicionPago(30,"Crédito negociado")=="30 días · Crédito negociado","conserva descripción distinta del plazo");
    Caso(ComprasVista.CondicionPago(15,null)=="15 días","plazo histórico sin nombre");
    Caso(ContabilidadVista.Estado("Borrador")!=ContabilidadVista.Estado("Contabilizado")&&ContabilidadVista.Estado("Cancelado")!="","estados diferenciados");
    var estado=new Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary();estado.AddModelError("","Revise los datos e intente nuevamente.");estado.AddModelError("Diario","Seleccione el diario contable.");estado.AddModelError("otro","Seleccione el diario contable.");
    Caso(ContabilidadVista.Errores(estado).SequenceEqual(new[]{"Seleccione el diario contable."}),"resumen conserva explicación específica sin repetición");
    foreach(var accion in new[]{"ObtenerFlujoEfectivo","ObtenerBalanceGeneral","ObtenerLibroMayor","ObtenerReporteCuentaPorPagar"}){
      var permiso=Attribute.GetCustomAttribute(typeof(API.Controllers.ReportesController).GetMethod(accion)!,typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute)) as Microsoft.AspNetCore.Authorization.AuthorizeAttribute;
      Caso(permiso?.Roles=="Administrador,Contador,Auxiliar","permiso empresarial explícito en "+accion);
    }
    var da=new Datos();var flujo=new ReportesFlujo(da);
    var filtros=new Dictionary<string,string>{{"id_cuenta_contable","4"},{"fecha_inicio","2026-12-01"},{"fecha_fin","2026-12-05"},{"ordenar_por","Debito"},{"ascendente","false"}};
    using(var libro=new XLWorkbook(new MemoryStream(await flujo.ExportarExcelAsync("libromayor",8,filtros)))){
      var hoja=libro.Worksheet("Reporte");
      Caso(da.Empresa==8&&da.Mayor?.IdCuentaContable==4&&da.Mayor.FechaInicio==new DateTime(2026,12,1),"exportación usa contexto empresarial y filtros tipados");
      Caso(hoja.Cell(5,2).GetString()=="BAN-B"&&hoja.Cell(6,2).GetString()=="BAN-A","exporta movimientos ordenados, no solo encabezado SQL");
      Caso(hoja.Cell(5,4).GetValue<decimal>()==75m&&hoja.Cell(5,4).Style.NumberFormat.Format.Contains("0.00"),"importe Excel es numérico con dos decimales");
      Caso(libro.Worksheet("Resumen").Cell(10,2).GetValue<decimal>()==100m&&libro.Worksheet("Filtros").Cell(5,2).GetString()=="4","incluye saldo final y filtros en hojas separadas");
    }
    using(var libro=new XLWorkbook(new MemoryStream(await flujo.ExportarExcelAsync("cuentasporpagar",8,new(){{"solo_vencidas","true"}})))){
      Caso(da.Cxp?.SoloVencidas==true&&libro.Worksheet("Reporte").Cell(5,2).GetString()=="FP-PRUEBA","CxP conserva factura y filtro vencidas");
      Caso(libro.Worksheet("Resumen").Cell(6,2).GetValue<decimal>()==113m,"CxP incluye total por pagar");
    }
    using(var libro=new XLWorkbook(new MemoryStream(await flujo.ExportarExcelAsync("flujoefectivo",8,new(){{"fecha_inicio","2026-12-01"},{"fecha_fin","2026-12-05"},{"incluir_pendientes","false"}})))){
      Caso(da.Flujo?.IncluirPendientes==false&&libro.Worksheet("Resumen").Cell(8,2).GetValue<decimal>()==100m,"flujo exporta opción y saldo final");
    }
    using(var libro=new XLWorkbook(new MemoryStream(await flujo.ExportarExcelAsync("balancegeneral",8,new(){{"fecha_corte_1","2026-12-05"},{"fecha_corte_2","2026-11-30"},{"incluir_sin_mov","true"}})))){
      Caso(da.Balance?.IncluirSinMovimiento==true&&da.Balance.FechaCorte2==new DateTime(2026,11,30)&&libro.Worksheet("Resumen").Cell(5,2).GetValue<decimal>()==100m,"balance exporta comparación, filtro y totales");
    }
    foreach(var invalido in new[]{new Dictionary<string,string>(filtros){{"id_empresa","999"}},new Dictionary<string,string>(filtros){{"sql","select"}}}){
      int antes=da.Consultas;bool rechazo=false;try{await flujo.ExportarExcelAsync("libromayor",8,invalido);}catch(ValidationException){rechazo=true;}
      Caso(rechazo&&da.Consultas==antes,"filtro no autorizado no consulta SQL");
    }
    var fechas=new Dictionary<string,string>(filtros);fechas["fecha_inicio"]="2026-12-06";int previas=da.Consultas;bool rechazada=false;try{await flujo.ExportarExcelAsync("libromayor",8,fechas);}catch(ValidationException){rechazada=true;}Caso(rechazada&&da.Consultas==previas,"exportación valida rango antes del DA");
    foreach(var accion in new[]{"ObtenerEstadoResultados","ObtenerBalanceComprobacion","ObtenerReporteCuentaPorCobrar"}){
      var permiso=Attribute.GetCustomAttribute(typeof(API.Controllers.ReportesController).GetMethod(accion)!,typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute)) as Microsoft.AspNetCore.Authorization.AuthorizeAttribute;
      Caso(permiso?.Roles=="Administrador,Contador,Auxiliar","permiso contable en reporte integrado "+accion);
    }
    using(var libro=new XLWorkbook(new MemoryStream(await flujo.ExportarExcelAsync("estadoresultados",8,new(){{"fecha_inicio_1","2026-12-01"},{"fecha_fin_1","2026-12-05"},{"fecha_inicio_2","2026-11-01"},{"fecha_fin_2","2026-11-30"},{"incluir_sin_mov","true"}})))){
      Caso(da.Empresa==8&&da.Resultados?.FechaFin2==new DateTime(2026,11,30)&&da.Resultados.IncluirSinMovimiento,"Resultados exporta comparación y empresa vigente");
      Caso(libro.Worksheet("Resumen").RowsUsed().Any(r=>r.Cell(1).GetString()=="Resultado neto actual"&&r.Cell(2).GetValue<decimal>()==70m),"Resultados exporta neto numérico del resumen");
    }
    using(var libro=new XLWorkbook(new MemoryStream(await flujo.ExportarExcelAsync("balancecomprobacion",8,new(){{"fecha_inicio","2026-12-01"},{"fecha_fin","2026-12-05"},{"codigo_cuenta_inicio"," 1101 "},{"codigo_cuenta_fin"," 5102 "},{"incluir_sin_mov","true"}})))){
      Caso(da.Empresa==8&&da.Comprobacion?.CodigoCuentaInicio=="1101"&&da.Comprobacion.CodigoCuentaFin=="5102"&&da.Comprobacion.IncluirSinMovimiento,"Comprobación conserva rango de cuentas normalizado y empresa");
      Caso(libro.Worksheet("Resumen").RowsUsed().Any(r=>r.Cell(1).GetString()=="Diferencia"&&r.Cell(2).GetValue<decimal>()==0m),"Comprobación exporta diferencia cero como número");
    }
    using(var libro=new XLWorkbook(new MemoryStream(await flujo.ExportarExcelAsync("cuentasporcobrar",8,new(){{"id_cliente","4"},{"solo_vencidas","true"},{"fecha_corte","2026-12-05"}})))){
      Caso(da.Empresa==8&&da.Cobrar?.IdCliente==4&&da.Cobrar.SoloVencidas&&libro.Worksheet("Reporte").Cell(5,2).GetString()=="FAC-TEST","CxC exporta factura, cliente y filtro de vencidas");
    }
    async Task Rechazo(Func<Task> intento,string nombre){int antes=da.Consultas;bool rechazado=false;try{await intento();}catch(ValidationException){rechazado=true;}Caso(rechazado&&da.Consultas==antes,nombre);}
    await Rechazo(()=>flujo.ObtenerEstadoResultados(8,new(){FechaInicio1=new(2026,12,1),FechaFin1=new(2026,12,5),FechaInicio2=new(2026,11,1)}),"comparativo incompleto no consulta DA");
    await Rechazo(()=>flujo.ObtenerBalanceComprobacion(8,new(){FechaInicio=new(2026,12,1),FechaFin=new(2026,12,5),CodigoCuentaInicio="5102",CodigoCuentaFin="1101"}),"rango de cuentas invertido no consulta DA");
    await Rechazo(()=>flujo.ObtenerReporteCuentaPorCobrar(8,new(){IdCliente=0}),"cliente inválido no consulta DA");
    int consultas=da.Consultas;bool sinEmpresa=false;try{await flujo.ObtenerEstadoResultados(0,new());}catch(UnauthorizedAccessException){sinEmpresa=true;}Caso(sinEmpresa&&da.Consultas==consultas,"reporte sin empresa no consulta DA");
    return n;
 }
 private sealed class Datos:IReportesDA{
   public int Empresa,Consultas;public LibroMayorRequest? Mayor;public ReporteCuentaPorPagarRequest? Cxp;public FlujoEfectivoRequest? Flujo;public BalanceGeneralFiltro? Balance;public EstadoResultadosFiltro? Resultados;public BalanceComprobacionFiltro? Comprobacion;public ReporteCuentaPorCobrarRequest? Cobrar;
   public Task<LibroMayorResponse> ObtenerLibroMayor(int e,LibroMayorRequest f){Empresa=e;Consultas++;Mayor=f;return Task.FromResult(new LibroMayorResponse{Cuenta=new(){CodigoCuenta="TEST",NombreCuenta="Prueba",SaldoInicial=0,TotalDebito=100,SaldoFinal=100},Movimientos=[new(){Fecha=new(2026,12,1),Referencia="BAN-A",Debito=25,SaldoAcumulado=25},new(){Fecha=new(2026,12,2),Referencia="BAN-B",Debito=75,SaldoAcumulado=100}]});}
   public Task<ReporteCuentaPorPagarResponse> ObtenerReporteCuentaPorPagar(int e,ReporteCuentaPorPagarRequest f){Empresa=e;Consultas++;Cxp=f;return Task.FromResult(new ReporteCuentaPorPagarResponse{Resumen=new(){FechaCorte=new(2026,12,5),TotalPorPagar=113,TotalVencido=113},Proveedores=[new(){NombreProveedor="Ficticio",Facturas=[new(){NumeroFacturaCompra="FP-PRUEBA",MontoTotal=113,SaldoPendiente=113,FechaVencimiento=new(2026,12,4)}]}]});}
   public Task<FlujoEfectivoResponse> ObtenerFlujoEfectivo(int e,FlujoEfectivoRequest f){Empresa=e;Consultas++;Flujo=f;return Task.FromResult(new FlujoEfectivoResponse{Categorias=[new(){Categoria="Operacion",Entradas=100,FlujoNeto=100}],Resumen=new(){Moneda="CRC",SaldoFinal=100,VariacionNeta=100}});}
   public Task<BalanceGeneralResponse> ObtenerBalanceGeneral(int e,BalanceGeneralFiltro f){Empresa=e;Consultas++;Balance=f;return Task.FromResult(new BalanceGeneralResponse{Detalle=[new(){CodigoCuenta="TEST",SaldoActual=100}],Totales=[new(){Clasificacion="Activo",SaldoActual=100}]});}
   public Task<EstadoResultadosResponse> ObtenerEstadoResultados(int e,EstadoResultadosFiltro f){Empresa=e;Consultas++;Resultados=f;return Task.FromResult(new EstadoResultadosResponse{Detalle=[new(){CodigoCuenta="4101",MontoActual=100}],Resumen=new(){ResultadoNetoActual=70,TotalIngresosActual=100,TotalGastosActual=30,EsComparativo=true}});}
   public Task<BalanceComprobacionResponse> ObtenerBalanceComprobacion(int e,BalanceComprobacionFiltro f){Empresa=e;Consultas++;Comprobacion=f;return Task.FromResult(new BalanceComprobacionResponse{Detalle=[new(){CodigoCuenta="1101",Debitos=100,SaldoFinal=100}],Resumen=new(){TotalDebitos=100,TotalCreditos=100,Diferencia=0,EstaCuadrado=true}});}
   public Task<ReporteCuentaPorCobrarResponse> ObtenerReporteCuentaPorCobrar(int e,ReporteCuentaPorCobrarRequest f){Empresa=e;Consultas++;Cobrar=f;return Task.FromResult(new ReporteCuentaPorCobrarResponse{Clientes=[new(){NombreCliente="Ficticio",Facturas=[new(){NumeroFactura="FAC-TEST",MontoOriginal=100,SaldoPendiente=70}]}],Resumen=new(){TotalPorCobrar=70}});}
   public Task<List<Dictionary<string,object>>> EjecutarSP(string sp,Dictionary<string,object> p)=>throw new Exception("La exportación no debe usar consultas genéricas de un solo resultset.");
   public Task<List<DiccionarioVista>> ObtenerDiccionarioAsync()=>throw new NotSupportedException();
   public Task<List<Dictionary<string,object>>> EjecutarAsync(int e,AdHocRequest r)=>throw new NotSupportedException();
 }
}
