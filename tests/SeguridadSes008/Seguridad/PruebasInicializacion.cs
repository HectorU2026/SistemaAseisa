using Abstracciones.DA;
using Abstracciones.Reglas;
using ASEISA.Plataforma;
using Flujo;
using Seguridad.Criptografia;
using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;

public static class PruebasInicializacion
{
    public static async Task<int> Ejecutar()
    {
        int total=0;
        void Caso(bool ok,string nombre){if(!ok)throw new Exception(nombre);total++;}
        async Task Rechaza<T>(Func<Task> accion,string nombre) where T:Exception
        {try{await accion();throw new Exception("No se rechazó: "+nombre);}catch(T){total++;}}
        foreach(var longitud in new[]{0,1,11,12,127,128,129})
            Caso(ContrasenasSeguras.ValidaParaEstablecer(new string('x',longitud))==(longitud>=12&&longitud<=128),"política compartida "+longitud);
        Caso(!ContrasenasSeguras.ValidaParaEstablecer(null)&&!ContrasenasSeguras.ValidaParaEstablecer(new string(' ',15)),"sin nulos/blancos");
        var da=new Datos();var protector=new Protector();var entrega=new Entrega();
        var flujo=new PlataformaCredencialesFlujo(da,null!,protector,entrega);
        var persona=new PersonaPlataforma{Nombre="Prueba",PrimerApellido="Inicial",Correo="prueba@example.invalid",Identificacion="123456789"};
        // Valor aleatorio exclusivo del test, nunca una contraseña de despliegue.
        var contrasena=Convert.ToHexString(RandomNumberGenerator.GetBytes(20));
        var destino="servidor-sintetico/base-sintetica";
        Caso(await flujo.InicializarConContrasena(persona,destino,contrasena,default)==17,"alta local delegada");
        Caso(da.Destino==destino&&da.Persona==persona&&da.Usuario==ASEISA.Usuarios.ReglasRegistroUsuario.Generar(persona.Nombre,persona.PrimerApellido,persona.Identificacion),"conserva identidad y destino exactos");
        Caso(da.HashFinal!=contrasena&&ContrasenasSeguras.Verificar(contrasena,da.HashFinal!,out var migrar)&&!migrar,"PBKDF2 final, no texto plano");
        Caso(!ContrasenasSeguras.Verificar(contrasena,da.HashInicial,out _),"credencial provisional aleatoria distinta");
        var token=CifradoEnlaces.Descifrar(da.Cifrado,protector.Clave,da.Resumen!);
        Caso(token.Length==64&&CryptographicOperations.FixedTimeEquals(da.Resumen!,SHA256.HashData(Encoding.UTF8.GetBytes(token))),"token cifrado y resumen coherentes");
        Caso(entrega.Envios==0&&entrega.Validaciones==0&&protector.Validaciones==1,"sin SMTP ni URL de correo en modo local");
        var primerHash=da.HashInicial;var primerResumen=da.Resumen!;
        await flujo.InicializarConContrasena(persona,destino,contrasena,default);
        Caso(da.HashInicial!=primerHash&&!da.Resumen!.SequenceEqual(primerResumen),"sal y token nuevos en cada intento");
        var previos=da.Llamadas;
        await Rechaza<ArgumentException>(()=>flujo.InicializarConContrasena(persona,destino,"corta",default),"contraseña inválida");
        await Rechaza<ValidationException>(()=>flujo.InicializarConContrasena(new PersonaPlataforma(),destino,contrasena,default),"identidad inválida");
        await Rechaza<ArgumentException>(()=>flujo.InicializarConContrasena(persona,"",contrasena,default),"destino vacío");
        await Rechaza<OperationCanceledException>(()=>flujo.InicializarConContrasena(persona,destino,contrasena,new CancellationToken(true)),"cancelación previa");
        protector.Configurado=false;
        await Rechaza<InvalidOperationException>(()=>flujo.InicializarConContrasena(persona,destino,contrasena,default),"cifrado no configurado");
        Caso(da.Llamadas==previos,"sin DA ante validación fallida");
        protector.Configurado=true;da.Fallar=true;
        await Rechaza<InvalidOperationException>(()=>flujo.InicializarConContrasena(persona,destino,contrasena,default),"propaga rechazo de inicialización SQL sin reintentar");
        da.Fallar=false;
        await flujo.Inicializar(persona,destino,default);
        Caso(da.HashFinal is null&&entrega.Validaciones==1&&entrega.Envios==0,"invitación ordinaria conserva comportamiento");
        var proveedor=new ProveedorProhibido();var salidaAnterior=Console.Error;var codigoAnterior=Environment.ExitCode;
        using var salida=new StringWriter();
        try
        {
            Console.SetError(salida);
            await API.Seguridad.InicializacionInteractiva.Ejecutar(proveedor,new[]{"--inicializar-superadministrador-sin-correo",contrasena});
            Caso(Environment.ExitCode==1,"consola rechaza contraseña por argumentos");
            Caso(proveedor.Llamadas==0,"consola inválida no resuelve servicios ni accede a DA");
            Caso(!salida.ToString().Contains(contrasena),"rechazo de consola no imprime el secreto");
        }
        finally{Console.SetError(salidaAnterior);Environment.ExitCode=codigoAnterior;}
        return total;
    }
    private sealed class ProveedorProhibido:IServiceProvider
    {
        public int Llamadas;
        public object? GetService(Type tipo){Llamadas++;throw new Exception("No debe resolver servicios");}
    }
    private sealed class Datos:IPlataformaCredencialesDA
    {
        public int Llamadas;public bool Fallar;public string? HashFinal;public string HashInicial="",Cifrado="",Destino="",Usuario="";public byte[]? Resumen;public PersonaPlataforma? Persona;
        public Task<(int Rol,int Estado)> Validar(int a,int e,int? u,CancellationToken ct)=>throw new Exception("No debe administrarse una empresa");
        public Task<int> Inicializar(PersonaPlataforma p,string u,string h,byte[] r,string c,string d,CancellationToken ct,string? hashDefinitivo=null)
        {Llamadas++;Persona=p;Usuario=u;HashInicial=h;Resumen=r;Cifrado=c;Destino=d;HashFinal=hashDefinitivo;if(Fallar)throw new InvalidOperationException("Rechazo simulado");return Task.FromResult(17);}
    }
    private sealed class Protector:IProtectorEnlace
    {
        public byte[] Clave=RandomNumberGenerator.GetBytes(32);public bool Configurado=true;public int Validaciones;
        public void ValidarConfiguracion(){Validaciones++;if(!Configurado)throw new InvalidOperationException();}
        public string Cifrar(string t)=>CifradoEnlaces.Cifrar(t,Clave);
        public string Descifrar(string c,byte[] h)=>CifradoEnlaces.Descifrar(c,Clave,h);
    }
    private sealed class Entrega:IEntregaEnlace
    {
        public int Envios,Validaciones;
        public void ValidarConfiguracion(){Validaciones++;}
        public Task<bool> Enviar(Abstracciones.Modelos.DestinatarioContrasena d,string t){Envios++;throw new Exception("Envío prohibido");}
    }
}
