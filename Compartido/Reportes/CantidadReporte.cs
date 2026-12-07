namespace Abstracciones.Modelos;
public static class CantidadReporte
{
 public static string Mostrar(int cantidad,string singular,string plural)=>$"{cantidad:N0} {(cantidad==1?singular:plural)}";
}
