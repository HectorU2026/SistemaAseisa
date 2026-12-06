namespace Web.Modelos;
public static class ContabilidadVista
{
    public static string[] Errores(Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary estado)
    {
        const string generico="Revise los datos e intente nuevamente.";
        var errores=estado.Values.SelectMany(v=>v.Errors).Select(e=>e.ErrorMessage).Where(m=>!string.IsNullOrWhiteSpace(m)).Distinct().ToArray();
        return errores.Any(e=>e!=generico)?errores.Where(e=>e!=generico).ToArray():errores;
    }
    public static string Estado(string? estado) => estado switch
    {
        "Borrador" => "conta-estado-borrador",
        "Contabilizado" or "Activo" or "Emitida" => "conta-estado-activo",
        "Cancelado" => "conta-estado-cancelado",
        _ => ""
    };
}
