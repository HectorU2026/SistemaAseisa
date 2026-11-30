using Abstracciones.DA;
using Abstracciones.Flujo;
using ASEISA.Plataforma;
using Seguridad.Criptografia;
using System.Net;
using System.Security.Cryptography;
using System.Text;
namespace Flujo;
public sealed class SuperadministradoresFlujo:ISuperadministradoresFlujo
{
    private readonly ISuperadministradoresDA da;private readonly ICredencialesSuperadministracion credenciales;
    public SuperadministradoresFlujo(ISuperadministradoresDA da,ICredencialesSuperadministracion credenciales){this.da=da;this.credenciales=credenciales;}
    private static byte[] Hash(string valor)=>SHA256.HashData(Encoding.UTF8.GetBytes(valor));
    public Task<IEnumerable<SuperadministradorDetalle>> Consultar(int actor,int? usuario,CancellationToken ct)=>da.Consultar(actor,usuario,ct);
    public async Task<ConfirmacionSuper> Crear(int actor,byte[] sesion,OperacionSuper datos,CancellationToken ct)
    {
        var json=datos.Canonica();if(datos.Operacion=="Datos")throw new ArgumentException("Operacion sin confirmacion.");
        var nonce=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));await da.Crear(actor,sesion,Hash(nonce),json,ct);return new(){Confirmacion=nonce};
    }
    public async Task<ResultadoSuper> Ejecutar(int actor,byte[] sesion,EjecucionSuper datos,CancellationToken ct)
    {
        var json=datos.Solicitud.Canonica();if(datos.Solicitud.Operacion=="Datos" || datos.Confirmacion.Length!=64 || !datos.Confirmacion.All(Uri.IsHexDigit) || string.IsNullOrEmpty(datos.ContrasenaActual) || datos.ContrasenaActual.Length>128)throw new ArgumentException("Confirmacion invalida.");
        var hash=Hash(datos.Confirmacion);var almacenado=await da.Reservar(actor,sesion,hash,json,ct);
        var valida=ContrasenasSeguras.Verificar(datos.ContrasenaActual,almacenado,out _);
        await da.Validar(actor,sesion,hash,valida,ct);
        if(!valida)throw new HttpRequestException("Confirmacion rechazada.",null,HttpStatusCode.Forbidden);
        return await credenciales.Gestionar(actor,sesion,hash,datos.Solicitud,ct);
    }
    public Task<ResultadoSuper> Editar(int actor,byte[] sesion,OperacionSuper datos,CancellationToken ct)
    {if(datos.Operacion!="Datos")throw new ArgumentException("Operacion invalida.");datos.Canonica();return credenciales.Gestionar(actor,sesion,null,datos,ct);}
}