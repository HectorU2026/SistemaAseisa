using System.Globalization;
using Microsoft.AspNetCore.Mvc.Filters;
namespace Web.Pages.Compras;
// HTML number y date utilizan formatos invariantes al enviar; sólo afecta este módulo.
public sealed class CulturaComprasAttribute:Attribute,IAsyncResourceFilter
{
    public async Task OnResourceExecutionAsync(ResourceExecutingContext context,ResourceExecutionDelegate next)
    {
        var anterior=CultureInfo.CurrentCulture;
        try{CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;await next();}
        finally{CultureInfo.CurrentCulture=anterior;}
    }
}