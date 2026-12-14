using Abstracciones.Flujo;
using ASEISA.Plataforma;
namespace API.Seguridad;

public static class InicializacionInteractiva
{
    public static async Task Ejecutar(IServiceProvider servicios,string[] args)
    {
        // No recibir contraseñas por argumentos, variables, pipes ni archivos de automatización.
        if(Console.IsInputRedirected || Console.IsOutputRedirected || args.Length!=1
            || args[0] is not ("--inicializar-superadministrador" or "--inicializar-superadministrador-sin-correo"))
        {
            Console.Error.WriteLine("Ejecute desde una terminal privada interactiva, con una única opción y sin redirecciones.");
            Environment.ExitCode=1;return;
        }
        string Pedir(string etiqueta){Console.Write(etiqueta+": ");return Console.ReadLine()?.Trim()??"";}
        try
        {
            var local=args[0]=="--inicializar-superadministrador-sin-correo";
            var destino=Pedir("Destino exacto confirmado (instancia/base)");
            var persona=new PersonaPlataforma {
                Nombre=Pedir("Nombre"),PrimerApellido=Pedir("Primer apellido"),SegundoApellido=Pedir("Segundo apellido (opcional)"),
                Correo=Pedir("Correo de la cuenta"),Identificacion=Pedir("Cédula física (9 dígitos)")};
            string? contrasena=null;
            if(local)
            {
                contrasena=LeerSecreto("Contraseña (12 a 128 caracteres)");
                var confirmacion=LeerSecreto("Confirme la contraseña");
                if(!string.Equals(contrasena,confirmacion,StringComparison.Ordinal))
                    throw new ArgumentException("Las contraseñas no coinciden.");
            }
            if(Pedir("Escriba INICIALIZAR para confirmar")!="INICIALIZAR"){Console.WriteLine("Cancelado.");return;}
            using var scope=servicios.CreateScope();
            var flujo=scope.ServiceProvider.GetRequiredService<IPlataformaCredencialesFlujo>();
            var id=local ? await flujo.InicializarConContrasena(persona,destino,contrasena!,CancellationToken.None)
                : await flujo.Inicializar(persona,destino,CancellationToken.None);
            var usuario=ASEISA.Usuarios.ReglasRegistroUsuario.Generar(persona.Nombre,persona.PrimerApellido,persona.Identificacion);
            Console.WriteLine(local ? $"Cuenta {id} creada. Usuario: {usuario}. Contraseña establecida; invitación consumida y correo pendiente anulado."
                : $"Cuenta {id} creada. Usuario: {usuario}. Invitación persistida.");
            Console.WriteLine("No se inició HTTP ni se envió correo. Cierre esta terminal al finalizar.");
        }
        catch(Exception ex)
        {
            Console.Error.WriteLine($"No se completó la inicialización ({ex.GetType().Name}). Revise datos, destino, catálogos y existencia previa. No se muestran secretos ni detalles SQL.");
            Environment.ExitCode=1;
        }
    }
    private static string LeerSecreto(string etiqueta)
    {
        Console.Write(etiqueta+": ");
        var caracteres=new List<char>();
        try
        {
            while(true)
            {
                var tecla=Console.ReadKey(intercept:true);
                if(tecla.Key==ConsoleKey.Enter){Console.WriteLine();return new string(caracteres.ToArray());}
                if(tecla.Key==ConsoleKey.Escape)throw new OperationCanceledException();
                if(tecla.Key==ConsoleKey.Backspace){if(caracteres.Count>0)caracteres.RemoveAt(caracteres.Count-1);continue;}
                if(char.IsControl(tecla.KeyChar))continue;
                if(caracteres.Count==128)throw new ArgumentException("La contraseña excede el límite permitido.");
                caracteres.Add(tecla.KeyChar);
            }
        }
        finally{for(var i=0;i<caracteres.Count;i++)caracteres[i]='\0';caracteres.Clear();}
    }
}
