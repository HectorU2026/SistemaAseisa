using System.ComponentModel.DataAnnotations;
namespace Abstracciones.Modelos;

public static class FechasReporte
{
    public static readonly DateTime Minima = new(1753, 1, 1);
    public static void Validar(DateTime? fecha)
    {
        if (fecha.HasValue && fecha.Value.Date < Minima)
            throw new ValidationException("Indique una fecha válida igual o posterior al 01/01/1753.");
    }
}
