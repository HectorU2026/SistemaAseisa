using ASEISA.Plataforma;
using Abstracciones.Interfaces.Servicio;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
namespace Servicio;
public sealed class SuperadministracionServicio:ISuperadministracionServicio
{
    private readonly IHttpClientFactory clientes;private readonly IHttpContextAccessor contexto;private readonly IConfiguration configuracion;
    public SuperadministracionServicio(IHttpClientFactory clientes,IHttpContextAccessor contexto,IConfiguration configuracion){this.clientes=clientes;this.contexto=contexto;this.configuracion=configuracion;}
    private async Task<T> Enviar<T>(HttpMethod metodo,string ruta,object? datos,CancellationToken ct)
    {
        if(!Uri.TryCreate(configuracion["Servicios:SeguridadUrl"],UriKind.Absolute,out var uri)||uri.Scheme!="https"||!string.IsNullOrEmpty(uri.UserInfo)||!string.IsNullOrEmpty(uri.Query)||!string.IsNullOrEmpty(uri.Fragment))throw new HttpRequestException("Servicio no disponible.",null,HttpStatusCode.ServiceUnavailable);
        if(!AuthenticationHeaderValue.TryParse(contexto.HttpContext?.Request.Headers.Authorization.ToString(),out var auth)||!string.Equals(auth.Scheme,"Bearer",StringComparison.OrdinalIgnoreCase))throw new HttpRequestException("Sesion no disponible.",null,HttpStatusCode.Unauthorized);
        using var request=new HttpRequestMessage(metodo,uri.AbsoluteUri.TrimEnd('/')+"/Plataforma/superadministradores"+ruta);
        request.Headers.Authorization=auth;if(datos!=null)request.Content=JsonContent.Create(datos);
        using var response=await clientes.CreateClient("CredencialesSeguridad").SendAsync(request,ct);
        if(!response.IsSuccessStatusCode)throw new HttpRequestException("Operacion rechazada.",null,response.StatusCode);
        return await response.Content.ReadFromJsonAsync<T>(cancellationToken:ct)??throw new HttpRequestException("Servicio no disponible.",null,HttpStatusCode.ServiceUnavailable);
    }
    public Task<List<SuperadministradorDetalle>> Consultar(int? usuario,CancellationToken ct)=>Enviar<List<SuperadministradorDetalle>>(HttpMethod.Get,usuario.HasValue?"?usuario="+usuario.Value:"",null,ct);
    public Task<ConfirmacionSuper> Confirmar(OperacionSuper datos,CancellationToken ct)=>Enviar<ConfirmacionSuper>(HttpMethod.Post,"/confirmacion",datos,ct);
    public Task<ResultadoSuper> Ejecutar(EjecucionSuper datos,CancellationToken ct)=>Enviar<ResultadoSuper>(HttpMethod.Post,"/ejecutar",datos,ct);
    public Task<ResultadoSuper> Editar(OperacionSuper datos,CancellationToken ct)=>Enviar<ResultadoSuper>(HttpMethod.Put,"/datos",datos,ct);
}