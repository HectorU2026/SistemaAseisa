using System;
using System.Collections.Generic;
using System.Linq;
using System.ComponentModel.DataAnnotations;
namespace Abstracciones.Modelos;
public sealed class ReporteCuentaPorCobrarTotalMoneda{
 public string Moneda{get;set;}="SIN DOCUMENTAR";
 public decimal TotalPorCobrar{get;set;}
 public decimal TotalVencido{get;set;}
 public decimal TotalVigente{get;set;}
 public int CantidadFacturas{get;set;}
}
public static class ConsolidacionCuentasPorCobrar{
 public const string Criterio="Saldos actuales; la fecha seleccionada sólo calcula vencimientos y días de atraso. No reconstruye saldos históricos.";
 public static string Moneda(string? valor)=>string.IsNullOrWhiteSpace(valor)?"SIN DOCUMENTAR":valor.Trim().ToUpperInvariant();
 public static string Importe(decimal valor,string? moneda){var m=Moneda(moneda);return m=="SIN DOCUMENTAR"?valor.ToString("N2",System.Globalization.CultureInfo.GetCultureInfo("es-CR")):PresentacionReportes.Importe(valor,m);}
 public static ReporteCuentaPorCobrarResponse Crear(IEnumerable<ReporteCuentaPorCobrarDetalle> fuente,DateTime referencia){
  var filas=fuente.ToList();
  if(filas.GroupBy(f=>f.IdCuentaCobrar).Any(g=>g.Count()>1))throw new ValidationException("Hay obligaciones duplicadas; solicite una revisión antes de generar el reporte.");
  foreach(var f in filas)f.Moneda=Moneda(f.Moneda);
  var totales=filas.GroupBy(f=>f.Moneda).OrderBy(g=>g.Key).Select(g=>new ReporteCuentaPorCobrarTotalMoneda{Moneda=g.Key,TotalPorCobrar=g.Sum(f=>f.SaldoPendiente),TotalVencido=g.Where(f=>f.EstadoVencimiento=="Vencida").Sum(f=>f.SaldoPendiente),TotalVigente=g.Where(f=>f.EstadoVencimiento=="Vigente").Sum(f=>f.SaldoPendiente),CantidadFacturas=g.Count()}).ToList();
  var unico=totales.Count==1?totales[0]:null;
  return new(){Resumen=new(){FechaCorte=referencia.Date,CantidadFacturas=filas.Count,TotalesPorMoneda=totales,TotalPorCobrar=filas.Count==0?0:unico?.TotalPorCobrar,TotalVencido=filas.Count==0?0:unico?.TotalVencido,TotalVigente=filas.Count==0?0:unico?.TotalVigente,Mensaje=filas.Count==0?"La empresa no tiene cuentas por cobrar para los filtros seleccionados.":null},Clientes=filas.GroupBy(f=>new{f.IdCliente,f.Cliente,f.Moneda}).OrderBy(g=>g.Key.Cliente).ThenBy(g=>g.Key.Moneda).Select(g=>new ReporteCuentaPorCobrarCliente{IdCliente=g.Key.IdCliente,NombreCliente=g.Key.Cliente,Moneda=g.Key.Moneda,TotalAdeudado=g.Sum(f=>f.SaldoPendiente),TotalVencido=g.Where(f=>f.EstadoVencimiento=="Vencida").Sum(f=>f.SaldoPendiente),TotalVigente=g.Where(f=>f.EstadoVencimiento=="Vigente").Sum(f=>f.SaldoPendiente),Facturas=g.ToList()}).ToList()};
 }
}
