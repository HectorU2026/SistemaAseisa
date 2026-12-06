namespace Web.Pages.Banco;
public static class MonedaBanco
{
    public static string Simbolo(string? moneda) => moneda?.Trim().ToUpperInvariant() switch
    {
        "CRC" => "₡",
        "USD" => "$",
        _ => moneda?.Trim() ?? string.Empty
    };
}
