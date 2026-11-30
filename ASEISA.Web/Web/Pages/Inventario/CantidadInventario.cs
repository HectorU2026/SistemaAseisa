using System.Globalization;
using System.Text.RegularExpressions;

namespace Web.Pages.Inventario;

public static class CantidadInventario
{
    public static bool TryLeer(string? texto, out decimal valor, out string? error)
    {
        valor = 0;
        error = null;
        if (string.IsNullOrWhiteSpace(texto))
        {
            error = "Complete todos los campos primero";
            return false;
        }

        var limpio = texto.Trim();
        if (limpio.Contains('-'))
        {
            error = "Debe escribir un número positivo";
            return false;
        }

        if (!Regex.IsMatch(limpio, @"^\d{1,14}(\.\d{1,4})?$")
            || !decimal.TryParse(limpio, NumberStyles.Number, CultureInfo.InvariantCulture, out valor))
        {
            error = "Debe escribir un número";
            return false;
        }

        return true;
    }

    public static string Texto(decimal valor) =>
        valor.ToString("0.0000", CultureInfo.InvariantCulture);
}
