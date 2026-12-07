using Abstracciones.Interfaces.Reglas;
using Abstracciones.Modelos;
using System.Net.Http.Json;
namespace Web.Servicios;
public static class CatalogoResponsablesVenta
{
 public static async Task<List<ResponsableVentaItem>> Cargar(HttpClient cliente,IConfiguracion configuracion,CancellationToken ct=default)
 {
  var ruta=new Uri(new Uri(configuracion.ObtenerMetodo("ApiEndPoints","RegistrarCotizacionFlujo")),"Responsables");
  using var respuesta=await cliente.GetAsync(ruta,ct);respuesta.EnsureSuccessStatusCode();
  return await respuesta.Content.ReadFromJsonAsync<List<ResponsableVentaItem>>(cancellationToken:ct)??[];
 }
}
