using Abstracciones.Modelos;
namespace Web.Modelos;
public sealed record ResponsableVentaVista(IReadOnlyList<ResponsableVentaItem> Opciones,int? Actual,string? NombreActual,bool EsAdministrador,bool EsEdicion);
