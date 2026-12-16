using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace ASEISA.Errores;
public sealed record ErrorSistema(int Estado,string Codigo,string Titulo,string Mensaje);
public static class MensajesErrores
{
    // Exclusivo de registros internos: nunca incluir Message, SQL, parámetros ni valores de la solicitud.
    public static string Ubicacion(Exception error)
    {
        return string.Join(" > ", (new System.Diagnostics.StackTrace(error, true).GetFrames() ?? [])
            .Where(f=>f.GetMethod()?.DeclaringType?.Namespace is string n && !n.StartsWith("System",StringComparison.Ordinal) && !n.StartsWith("Microsoft",StringComparison.Ordinal))
            .Take(4).Select(f=>{
                var metodo=f.GetMethod()!;
                var nombre=metodo.DeclaringType!.FullName+"."+metodo.Name;
                return Regex.Replace(nombre,@"[^A-Za-z0-9_.+<>]","_")+":"+f.GetFileLineNumber();
            }));
    }
    public static ErrorSistema Estado(int estado)=>estado switch
    {
        400=>new(400,"SOLICITUD_INVALIDA","Solicitud no válida","Revise los datos e intente nuevamente."),
        401=>new(401,"SESION_NO_VALIDA","Su sesión no está disponible","Inicie sesión nuevamente para continuar."),
        403=>new(403,"ACCESO_DENEGADO","Acceso denegado","No tiene permisos para realizar esta operación."),
        404=>new(404,"RECURSO_NO_ENCONTRADO","Página o recurso no encontrado","Es posible que la dirección sea incorrecta o que el recurso ya no esté disponible."),
        405=>new(405,"METODO_NO_PERMITIDO","Solicitud no permitida","Utilice las acciones disponibles en la página."),
        409=>new(409,"CONFLICTO","No se pudo completar la operación","Los datos o el estado del registro entran en conflicto con esta operación. Revise el resultado antes de repetirla."),
        429=>new(429,"LIMITE_SOLICITUDES","Demasiadas solicitudes","Espere unos minutos antes de intentarlo nuevamente."),
        503=>new(503,"SERVICIO_NO_DISPONIBLE","Servicio temporalmente no disponible","No fue posible comunicarse con un servicio necesario. Intente nuevamente más tarde."),
        504=>new(504,"TIEMPO_AGOTADO","Se agotó el tiempo de espera","El servicio tardó más de lo esperado. Verifique el resultado antes de repetir una operación."),
        >=400 and <=499=>new(estado,"SOLICITUD_RECHAZADA","No se pudo completar la solicitud","Utilice las acciones disponibles y revise los datos de la solicitud."),
        >=501 and <=599=>new(estado,"ERROR_SERVICIO","No fue posible completar la solicitud","Verifique el resultado antes de repetir una operación e intente nuevamente más tarde."),
        _=>new(500,"ERROR_INTERNO","Ocurrió un error inesperado","No fue posible completar la solicitud. Si realizó una operación, verifique el resultado antes de repetirla.")
    };
    public static ErrorSistema Codigo(string? codigo,int estado=400)
    {
        var baseError=Estado(estado);
        var mensaje=codigo switch {
            "ADHOC_INSTANTANEA_LIMITE"=>"No hay espacio disponible para conservar esta consulta. Espere cinco minutos o reduzca columnas y límite.",
            "ADHOC_INSTANTANEA_CADUCADA"=>"La consulta caducó o no está disponible. Genere nuevamente el reporte antes de exportar.",
            "ADHOC_CONFIGURACION"=>"Revise el módulo y las columnas permitidas. Seleccione entre 1 y 64 columnas y un límite entre 1 y 10000.",
            "ADHOC_DUPLICADA"=>"No seleccione la misma columna más de una vez.",
            "ADHOC_ALIAS"=>"Las columnas seleccionadas tienen nombres de salida repetidos. Seleccione una combinación sin ambigüedades.",
            "ADHOC_RELACION"=>"No existe una relación configurada y verificable entre estas fuentes. Conserve su selección y consulte cada origen por separado mientras se configura la relación.",
            "CATALOGO_COTIZACION_NO_CONFIGURADO"=>"El estado inicial de cotización no está configurado o está duplicado. Contacte a la administración del sistema.",
            "CUENTA_SUBCUENTAS_ACTIVAS"=>"No puede inhabilitar esta cuenta porque tiene subcuentas activas. Inhabilite primero las subcuentas.",
            "CUENTA_PRINCIPAL_INACTIVA"=>"Para habilitar esta cuenta, habilite primero su cuenta principal.",
            "CONTABILIDAD_51502"=>"Revise los datos: cuentas, líneas, importes y campos obligatorios.",
            "CONTABILIDAD_51503"=>"El registro fue modificado. Vuelva a consultarlo antes de guardar.",
            "CONTABILIDAD_51505"=>"No se pueden realizar movimientos sin un período abierto. Revise también si hay borradores pendientes de cierre.",
            "CONTABILIDAD_51506"=>"Ya existe un registro con ese nombre, prefijo o clave de operación.",
            "CONTABILIDAD_51507"=>"El estado o la operación asociada impide este cambio. Los asientos de factura requieren el flujo de Facturación.",
                        "MONEDA_REPORTE_NO_VERIFICABLE"=>"No es posible consolidar: existen asientos sin moneda verificable o distintos de la moneda base. Solicite revisión contable; no se asumieron tipos de cambio.",
 "DIARIO_VENTAS_INCOMPATIBLE"=>"Seleccione un diario activo de Ventas en CUENTA_CXC para las nuevas facturas. CIRCUITO_COBROS conserva su diario de Bancos.",
 "CONFIG_COBROS_INCOMPLETA"=>"Antes de registrar cobros, complete CIRCUITO_COBROS en Contabilidad → Configuración: diario de Bancos y distribución activa.",
            "DIARIO_COBROS_INCOMPATIBLE"=>"Revise CIRCUITO_COBROS en Contabilidad → Configuración. Seleccione un diario activo de tipo Bancos de esta empresa.",
            "DIARIO_COMPRAS_INCOMPATIBLE"=>"Revise CUENTA_CXP en Contabilidad → Configuración. El reconocimiento de compras requiere un diario activo de tipo Compras.",
            "CUENTA_COBRO_NO_DISPONIBLE"=>"Revise la cuenta contable del banco seleccionado o CUENTA_EFECTIVO_COBRO para el cobro sin banco.",
            "FACTURA_NO_RECONOCIDA"=>"La factura no tiene el reconocimiento contable requerido. Revísela en Facturación y Contabilidad antes de registrar el cobro.",
            "MONEDA_COBRO_INCOMPATIBLE"=>"La moneda de la venta debe coincidir con la moneda base empresarial para este cobro. No se aplican conversiones automáticas.",
            "CXC_NO_CONFIGURADA"=>"Configure la cuenta de control CUENTA_CXC en Contabilidad → Configuración antes de registrar cobros.",
            "DISTRIBUCION_COBROS_INCOMPATIBLE"=>"Revise CIRCUITO_COBROS en Contabilidad → Configuración. Seleccione una distribución analítica activa de esta empresa.",
            "CONTABILIDAD_51508"=>"Complete la configuración contable: cuentas, diario y distribución. Los cobros requieren una factura reconocida y datos compatibles de moneda.",
            "CONTABILIDAD_51509"=>"No fue posible completar el bloqueo contable. Verifique el resultado antes de repetir la operación.",
            "CORREO_DUPLICADO"=>"El correo electrónico ya está registrado.",
            "USUARIO_DUPLICADO"=>"El nombre de usuario generado ya está registrado. Consulte con la administración.",
            "IDENTIFICACION_DUPLICADA"=>"La identificación ya está registrada.",
            "ULTIMO_ADMINISTRADOR"=>"La empresa debe conservar al menos un administrador habilitado.",
            "ULTIMO_SUPERADMINISTRADOR"=>"La plataforma debe conservar al menos un superadministrador habilitado.",
            "ULTIMO_ROL"=>"El usuario debe conservar al menos un rol activo.",
            "USUARIO_INMUTABLE"=>"El nombre de usuario no puede modificarse.",
            "AUTOADMINISTRACION_NO_PERMITIDA"=>"No puede administrar su propia cuenta desde este módulo.",
            "ROLES_INVALIDOS"=>"Seleccione roles activos y permitidos, sin duplicados.",
            "IDENTIFICACION_INVALIDA"=>"Revise el formato y el tipo de identificación.",
            "DATOS_INVALIDOS"=>"Revise los datos y la longitud de los campos.",
            "CONFIRMACION_NO_VALIDA"=>"No se pudo confirmar su identidad. Revise su contraseña actual y vuelva a confirmar la operación.",
            "REGISTRO_DUPLICADO"=>"Ya existe un registro con esos datos.",
            "DEPENDENCIAS"=>"El registro tiene operaciones o dependencias asociadas que impiden este cambio.",
            "ESTADO_INCOMPATIBLE"=>"El estado actual del registro no permite esta operación.",
            "SESION_NO_VERIFICADA"=>"No pudimos verificar su sesión. Intente nuevamente o cierre su sesión local.",
            _=>null};
        return mensaje==null?baseError:baseError with {Codigo=codigo!,Mensaje=mensaje};
    }
    public static bool EsTecnico(string? texto)=>string.IsNullOrWhiteSpace(texto)||texto.Length>500||
        Regex.IsMatch(texto,@"(?i)(exception|Login failed|cannot open database|invalid object|invalid column|network-related|syntax error|incorrect syntax|base de datos|restricci[oó]n|Error de conversión|Conversion failed|contrase(?:ñ|n)a\s*[:=]|BytePositionInLine|LineNumber|Unexpected character|JSON value|Cannot deserialize|could not be converted|is an invalid start|internal server error|stack.?trace|\bdbo\.|System\.|Microsoft\.|SqlClient|constraint|\bSQL\b|\bSELECT\b|\bINSERT\b|\bUPDATE\b|\bDELETE\b|\bEXEC\b|https?://|server=|data source=|password=|Bearer\s|eyJ[\w-]+\.|token\s*[=:]|ConnectionString|certificate|SSL|response status code|could not|^The |nombre de (objeto|columna)|procedimiento almacenado|\.cs:\w*|[A-Za-z]:\\|<[^>]+>|^\s*[\[{])");
    public static string Sanear(string? mensaje,int estado=400)=>EsTecnico(mensaje)?Estado(estado).Mensaje:mensaje!;
    public static string ParaEscritura(int estado)=>Estado(estado).Mensaje+" Si no recibió confirmación, verifique el resultado antes de repetir la operación.";
    public static string DesdeExcepcion(Exception ex,bool escritura=false)
    {
        var estado=ex is HttpRequestException http && http.StatusCode.HasValue?(int)http.StatusCode.Value:
            ex is HttpRequestException?503:ex is OperationCanceledException?504:ex is JsonException?503:500;
        var mensaje=ex is HttpRequestException h && h.Message==Codigo(h.Message,estado).Codigo?Codigo(h.Message,estado).Mensaje:Estado(estado).Mensaje;
        if(ex is HttpRequestException funcional && estado<500 && !EsTecnico(funcional.Message))mensaje=Sanear(funcional.Message,estado);
        return escritura&&estado>=500?mensaje+" Verifique el resultado antes de repetir la operación.":mensaje;
    }
    private static bool Propiedad(JsonElement objeto,string nombre,out JsonElement valor)
    {
        if(objeto.TryGetProperty(nombre,out valor))return true;
        foreach(var propiedad in objeto.EnumerateObject())if(propiedad.Name.Equals(nombre,StringComparison.OrdinalIgnoreCase)){valor=propiedad.Value;return true;}
        valor=default;return false;
    }
    public static async Task<string> Leer(HttpResponseMessage respuesta,CancellationToken ct=default)
    {
        var estado=(int)respuesta.StatusCode;var tipo=respuesta.Content.Headers.ContentType?.MediaType??"";
        if(tipo.Contains("html",StringComparison.OrdinalIgnoreCase))return Estado(estado>=400?estado:503).Mensaje;
        var texto=await respuesta.Content.ReadAsStringAsync(ct);
        try {
            using var json=JsonDocument.Parse(texto);var raiz=json.RootElement;
            if(raiz.ValueKind==JsonValueKind.String)return Sanear(raiz.GetString(),estado);
            if(raiz.ValueKind!=JsonValueKind.Object)return Estado(estado).Mensaje;
            if(Propiedad(raiz,"errors",out var errores)&&errores.ValueKind==JsonValueKind.Object)
                foreach(var campo in errores.EnumerateObject())if(campo.Value.ValueKind==JsonValueKind.Array)foreach(var error in campo.Value.EnumerateArray())if(error.ValueKind==JsonValueKind.String)return Sanear(error.GetString(),estado);
            if(Propiedad(raiz,"codigo",out var codigo)&&codigo.ValueKind==JsonValueKind.String){var conocido=Codigo(codigo.GetString(),estado);if(conocido.Codigo==codigo.GetString())return conocido.Mensaje;}
            foreach(var nombre in new[]{"mensaje","detail","title"})if(Propiedad(raiz,nombre,out var propiedad)&&propiedad.ValueKind==JsonValueKind.String)return Sanear(propiedad.GetString(),estado);
        }catch(JsonException){return Sanear(texto.Trim('"'),estado);}
        return Estado(estado).Mensaje;
    }
}
