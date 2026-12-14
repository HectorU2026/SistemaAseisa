namespace Web.Servicios;

/// <summary>Comprueba rutas funcionales sin registrar valores de configuración.</summary>
public static class ValidacionEndpoints
{
    private static readonly IReadOnlyDictionary<string,string[]> Obligatorios = new Dictionary<string,string[]>
    {
        ["ApiEndPointsSeguridad"] = ["RecuperarContrasena","CambiarContrasena","Login","Registro"],
        ["ApiEndPoints"] = ["ObtenerNombreEmpresa","RegistrarBitacora","ActualizarUltimoAcceso","ObtenerInfoUsuario","ObtenerCuentasPorPagar","ObtenerCotizacionesFlujo","ObtenerCotizacionPorId","RegistrarCotizacionFlujo","EditarCotizacionFlujo","CancelarCotizacionFlujo","AvanzarCotizacionEnviadaFlujo","EnviarCotizacionPorCorreo","RetrocederCotizacionEnviada","AvanzarCotizacionAOrdenDeVenta","ObtenerCanceladasRechazadas","FacturarOrdenDeVenta","RetrocederAEnviada","ObtenerContactos","ObtenerCatalogosPagoContacto","ObtenerCuentasBancarias","RegistrarCuentaBancaria","ObtenerTiposCuenta","ObtenerCuentasContables","ObtenerMovimientos","RegistrarPagoCliente","ObtenerCuentasPorCobrar","RegistrarActivoFijo","CalcularDepreciacion","ObtenerHistorialDepreciacion","ObtenerTerminosPago","ObtenerMetodosPago","FacturarOrdenCompra","ReporteCuentaPorPagar","ObtenerFacturas","ObtenerEstadosFactura","ObtenerFlujoFacturas","ObtenerFacturasPagadas","ObtenerReporteFacturacion","ObtenerProductos","RegistrarProducto","EditarProducto","InhabilitarProducto","ObtenerBodegas","ObtenerEstadosProducto","ObtenerCuentasProducto","ObtenerProducto","RegistrarBodega","ObtenerExistencia","RegistrarInventarioFisico","RegistrarIngresoProducto","ObtenerContactosIngreso","ObtenerIngresosProducto","ObtenerIngresoProducto","ConfirmarIngresoProducto","ObtenerEstadoResultados","ObtenerBalanceComprobacion","ObtenerReporteCuentaPorCobrar"]
    };
    public static IReadOnlyList<string> Revisar(IConfiguration configuracion)
    {
        var errores=new List<string>();
        foreach(var (seccion,nombres) in Obligatorios){
            var metodos=configuracion.GetSection(seccion+":Metodos").GetChildren().ToArray();
            if(metodos.Length==0){errores.Add(seccion+".Metodos: catálogo ausente");continue;}
            var vistos=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(var metodo in metodos){
                var nombre=metodo["Nombre"];var ruta=metodo["Valor"];
                // Los logs sólo contienen claves constantes, nunca nombres/rutas recibidos de configuración.
                if(string.IsNullOrWhiteSpace(nombre))errores.Add(seccion+".Metodos.Nombre: obligatorio");
                else if(!vistos.Add(nombre))errores.Add(seccion+".Metodos.Nombre: duplicado");
                if(string.IsNullOrWhiteSpace(ruta)||!Uri.IsWellFormedUriString(ruta,UriKind.Relative)||ruta.StartsWith('/')||ruta.Contains("..")||ruta.Contains('?')||ruta.Contains('#'))
                    errores.Add(seccion+".Metodos.Valor: ruta relativa inválida");
            }
            foreach(var nombre in nombres)if(!vistos.Contains(nombre))errores.Add(seccion+".Metodos."+nombre+": obligatorio");
        }
        return errores.Distinct(StringComparer.Ordinal).ToArray();
    }
    public static void Validar(IConfiguration configuracion,ILogger logger)
    {
        var errores=Revisar(configuracion);
        if(errores.Count==0)return;
        logger.LogCritical(new EventId(1202,"ConfiguracionEndpointsInvalida"),
            "Configuración de métodos incompleta. Claves {Claves}; cantidad {Cantidad}.",string.Join("; ",errores),errores.Count);
        throw new InvalidOperationException("La configuración de métodos de las API es inválida. Revise el evento 1202.");
    }
}
