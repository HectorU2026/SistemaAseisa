using Abstracciones.DA;
using Abstracciones.Flujo;
using ASEISA.Plataforma;
using Flujo;
using Seguridad.Criptografia;
using System.Net;
internal static class PruebasConfirmacionSuper
{
    // Compilar solamente en este equipo: no reintentar el ejecutor bloqueado por Code Integrity.
    public static async Task<int> Ejecutar()
    {
        int total=0;void Caso(bool ok,string nombre){if(!ok)throw new Exception(nombre);Console.WriteLine("OK "+nombre);total++;}
        var da=new DatosFake();var credenciales=new CredencialesFake();var flujo=new SuperadministradoresFlujo(da,credenciales);
        var sesion=new byte[32];var op=new OperacionSuper{Operacion="Enlace",IdUsuario=2};
        var intencion=await flujo.Crear(1,sesion,op,default);
        Caso(intencion.Confirmacion.Length==64&&da.Creaciones==1,"Confirmación aleatoria emitida mediante DA");
        bool rechazada=false;try{await flujo.Ejecutar(1,sesion,new(){Solicitud=op,Confirmacion=intencion.Confirmacion,ContrasenaActual="incorrecta"},default);}catch(HttpRequestException e)when(e.StatusCode==HttpStatusCode.Forbidden){rechazada=true;}
        Caso(rechazada&&!da.Valida&&credenciales.Operaciones==0,"Contraseña incorrecta registra rechazo sin ejecutar mutación");
        da=new();credenciales=new();flujo=new(da,credenciales);intencion=await flujo.Crear(1,sesion,op,default);
        await flujo.Ejecutar(1,sesion,new(){Solicitud=op,Confirmacion=intencion.Confirmacion,ContrasenaActual="Clave-sintetica-2026"},default);
        Caso(da.Valida&&credenciales.Operaciones==1,"Contraseña correcta delega operación al flujo de credenciales");
        da=new(){ReservaRechazada=true};credenciales=new();flujo=new(da,credenciales);rechazada=false;
        try{await flujo.Ejecutar(1,sesion,new(){Solicitud=op,Confirmacion=new string('A',64),ContrasenaActual="Clave-sintetica-2026"},default);}catch(InvalidOperationException){rechazada=true;}
        Caso(rechazada&&credenciales.Operaciones==0,"Rechazo de reserva por DA impide ejecutar la operación (simulado)");
        da=new();credenciales=new();flujo=new(da,credenciales);rechazada=false;
        try{await flujo.Editar(1,sesion,op,default);}catch(ArgumentException){rechazada=true;}
        Caso(rechazada&&credenciales.Operaciones==0,"Ruta sin contraseña no acepta operación sensible");
        return total;
    }
    private sealed class DatosFake:ISuperadministradoresDA
    {
        public int Creaciones;public bool Valida,ReservaRechazada;
        public Task<IEnumerable<SuperadministradorDetalle>> Consultar(int a,int? u,CancellationToken ct)=>Task.FromResult(Enumerable.Empty<SuperadministradorDetalle>());
        public Task Crear(int a,byte[] s,byte[] h,string d,CancellationToken ct){Creaciones++;return Task.CompletedTask;}
        public Task<string> Reservar(int a,byte[] s,byte[] h,string d,CancellationToken ct)=>ReservaRechazada?throw new InvalidOperationException():Task.FromResult(ContrasenasSeguras.Crear("Clave-sintetica-2026"));
        public Task Validar(int a,byte[] s,byte[] h,bool v,CancellationToken ct){Valida=v;return Task.CompletedTask;}
        public Task<ResultadoSuper> Gestionar(int a,byte[] s,byte[]? h,string d,string? u,string? i,byte[]? e,string? sobre,CancellationToken ct)=>throw new NotSupportedException();
    }
    private sealed class CredencialesFake:ICredencialesSuperadministracion
    {
        public int Operaciones;public Task<ResultadoSuper> Gestionar(int a,byte[] s,byte[]? h,OperacionSuper d,CancellationToken ct){Operaciones++;return Task.FromResult(new ResultadoSuper{IdUsuario=2});}
    }
}