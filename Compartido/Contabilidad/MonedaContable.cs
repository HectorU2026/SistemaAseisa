using System.Globalization;
namespace Abstracciones.Modelos;
public static class MonedaContable {
 public static string ComoMoneda(this decimal valor,string? moneda)=>$"{valor.ToString("N2",CultureInfo.GetCultureInfo("es-CR"))} {(!string.IsNullOrWhiteSpace(moneda)?moneda:"Sin documentar")}";
 public static string? NaturalezaEsperada(string tipo)=>tipo switch{"Activo" or "Gasto"=>"Deudora","Pasivo" or "Patrimonio" or "Ingreso"=>"Acreedora",_=>null};
 public static bool NaturalezaValida(string tipo,string naturaleza)=>NaturalezaEsperada(tipo) is string esperada&&naturaleza==esperada;
}
