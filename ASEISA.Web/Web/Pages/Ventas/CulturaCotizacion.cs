using System.Globalization;
using Microsoft.AspNetCore.Mvc.Filters;
namespace Web.Pages.Ventas;
// HTML number y JSON usan punto decimal, independientemente del idioma del equipo.
public sealed class CulturaCotizacionAttribute:Attribute,IAsyncResourceFilter {
 public async Task OnResourceExecutionAsync(ResourceExecutingContext c,ResourceExecutionDelegate siguiente){var anterior=CultureInfo.CurrentCulture;try{var numerica=(CultureInfo)CultureInfo.InvariantCulture.Clone();numerica.NumberFormat.NumberGroupSeparator=string.Empty;CultureInfo.CurrentCulture=numerica;await siguiente();}finally{CultureInfo.CurrentCulture=anterior;}}
}
