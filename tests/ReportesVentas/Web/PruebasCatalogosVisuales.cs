using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

internal static class PruebasCatalogosVisuales
{
    public static async Task Ejecutar(HttpClient cliente, FixtureCatalogosVisuales fixture, Action<bool,string> caso)
    {
        string Decodificar(string s)=>WebUtility.HtmlDecode(s).Replace('\u00a0',' ').Replace('\u202f',' ');
        async Task<string> Html(string ruta){using var r=await cliente.GetAsync(ruta);caso(r.StatusCode==HttpStatusCode.OK,"catálogo GET "+ruta);return await r.Content.ReadAsStringAsync();}
        Dictionary<string,string> Ocultos(string html)=>Regex.Matches(html,"<input\\b[^>]*>").Cast<Match>().Where(m=>Regex.IsMatch(m.Value,"type=\"hidden\"",RegexOptions.IgnoreCase)).Select(m=>(Nombre:Regex.Match(m.Value,"name=\"([^\"]+)\"").Groups[1].Value,Valor:Regex.Match(m.Value,"value=\"([^\"]*)\"").Groups[1].Value)).Where(p=>p.Nombre.Length>0).GroupBy(p=>p.Nombre).ToDictionary(g=>g.Key,g=>WebUtility.HtmlDecode(g.First().Valor));
        foreach(var rol in new[]{"Administrador","Contador","Auxiliar"})
        {
            cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol",rol);
            foreach(var apartado in new[]{"impuestos","diarios"})
            {
                var html=await Html("/Contabilidad/Catalogos/"+apartado);
                caso(html.Contains("conta-catalogo")&&html.Contains("contactos-table")&&html.Contains("bi-eye")&&html.Contains("bi-pencil"),"componentes de catálogo estandarizados "+apartado+" "+rol);
                caso(html.Contains("handler=Actividad")== (rol!="Auxiliar"),"actividad mantiene autorización "+apartado+" "+rol);
                caso(html.Contains("contacto-estado activo")&&html.Contains("contacto-estado inactivo"),"estados distinguibles con texto "+apartado);
                var detalle=await Html("/Contabilidad/Catalogos/"+apartado+"?id=1");
                caso(Regex.IsMatch(detalle,"<fieldset[^>]*disabled")&&Decodificar(detalle).Contains(apartado=="impuestos"?"Detalle del impuesto":"Detalle del diario contable"),"detalle es sólo lectura "+apartado);
                var editar=await Html("/Contabilidad/Catalogos/"+apartado+"?id=1&editar=true");
                caso(!Regex.IsMatch(editar,"<fieldset[^>]*disabled")&&editar.Contains("name=\""+(apartado=="impuestos"?"Impuesto.Version":"Diario.Version")+"\""),"edición conserva versión "+apartado);
                var crear=await Html("/Contabilidad/Catalogos/"+apartado+"?nuevo=true");
                caso(crear.Contains("__RequestVerificationToken")&&crear.Contains("data-conta-guardar"),"alta conserva antiforgery y doble envío "+apartado);
                if(apartado=="diarios")foreach(var campo in new[]{"Efectivo","Ganancia","Perdida"})caso(crear.Contains("for=\"Diario_"+campo+"\"")&&crear.Contains("id=\"Diario_"+campo+"\"")&&crear.Contains("name=\"Diario."+campo+"\""),"cuenta conserva nombre y asociación de etiqueta "+campo);
                var form=Regex.Matches(html,"<form\\b[^>]*>[\\s\\S]*?</form>").Cast<Match>().FirstOrDefault(m=>m.Value.Contains("handler=Actividad")&&m.Value.Contains("name=\"registro\" value=\"1\""));
                if(rol!="Auxiliar")
                {
                    var ruta="/Contabilidad/Catalogos/"+apartado+"?handler=Actividad&Busqueda=prueba&Activo=true&Pagina=1";
                    var valores=Ocultos(form!.Value);var antes=fixture.Escrituras;
                    using(var r=await cliente.PostAsync(ruta,new FormUrlEncodedContent(valores))){caso(r.StatusCode==HttpStatusCode.Redirect,"inhabilitar conserva PRG "+apartado);var q=Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(r.Headers.Location!.OriginalString.Split('?',2).Last());caso(q["Busqueda"]=="prueba"&&q["Activo"].ToString().Equals("True",StringComparison.OrdinalIgnoreCase)&&q["Pagina"]=="1","actividad conserva filtros y página "+apartado);}
                    caso(fixture.Escrituras==antes+1&&JsonDocument.Parse(fixture.UltimoCuerpo!).RootElement.GetProperty("activo").GetBoolean()==false,"inhabilitar transmite valor y versión "+apartado);
                    html=await Html("/Contabilidad/Catalogos/"+apartado);form=Regex.Matches(html,"<form\\b[^>]*>[\\s\\S]*?</form>").Cast<Match>().First(m=>m.Value.Contains("handler=Actividad")&&m.Value.Contains("name=\"registro\" value=\"1\""));
                    using(var r=await cliente.PostAsync(ruta,new FormUrlEncodedContent(Ocultos(form.Value))))caso(r.StatusCode==HttpStatusCode.Redirect,"habilitar conserva PRG "+apartado);
                    caso(JsonDocument.Parse(fixture.UltimoCuerpo!).RootElement.GetProperty("activo").GetBoolean(),"habilitar transmite booleano correcto "+apartado);
                    fixture.Rechazo=HttpStatusCode.Conflict;
                    using(var r=await cliente.PostAsync(ruta,new FormUrlEncodedContent(Ocultos(form.Value))))caso(r.StatusCode==HttpStatusCode.Conflict&&(await r.Content.ReadAsStringAsync()).Contains("Vuelva a consultarlo"),"conflicto conserva mensaje específico "+apartado);
                    fixture.Rechazo=null;
                }
                else
                {
                    var antes=fixture.Escrituras;var datos=Ocultos(crear);datos["registro"]="1";datos["habilitar"]="false";datos["version"]=Convert.ToBase64String(new byte[8]);
                    using var r=await cliente.PostAsync("/Contabilidad/Catalogos/"+apartado+"?handler=Actividad",new FormUrlEncodedContent(datos));caso(r.StatusCode==HttpStatusCode.Forbidden&&fixture.Escrituras==antes,"Auxiliar no puede manipular actividad "+apartado);
                }
                var datosAlta=Ocultos(crear);
                if(apartado=="impuestos"){datosAlta["Impuesto.Nombre"]="IVA sintético";datosAlta["Impuesto.Porcentaje"]="13.1234";}else{datosAlta["Diario.Nombre"]="Diario sintético";datosAlta["Diario.Tipo"]="Compras";datosAlta["Diario.Prefijo"]="SIN";datosAlta["Diario.Efectivo"]="1";datosAlta["Diario.Ganancia"]="2";datosAlta["Diario.Perdida"]="3";}
                using(var r=await cliente.PostAsync("/Contabilidad/Catalogos/"+apartado,new FormUrlEncodedContent(datosAlta)))caso(r.StatusCode==HttpStatusCode.Redirect,"alta válida mantiene contrato "+apartado+" "+rol);
                var datosEditar=Ocultos(editar);foreach(var p in datosAlta.Where(x=>!new[]{"Id","Nuevo","Editar","__RequestVerificationToken"}.Contains(x.Key)))datosEditar[p.Key]=p.Value;
                using(var r=await cliente.PostAsync("/Contabilidad/Catalogos/"+apartado+"?id=1&editar=true",new FormUrlEncodedContent(datosEditar)))caso(r.StatusCode==HttpStatusCode.Redirect,"edición válida mantiene contrato "+apartado+" "+rol);
                var nombre=apartado=="impuestos"?"Impuesto.Nombre":"Diario.Nombre";datosAlta[nombre]="";var llamadas=fixture.Escrituras;
                using(var r=await cliente.PostAsync("/Contabilidad/Catalogos/"+apartado,new FormUrlEncodedContent(datosAlta)))caso(r.StatusCode==HttpStatusCode.BadRequest&&Decodificar(await r.Content.ReadAsStringAsync()).Contains("Ingrese el nombre.")&&fixture.Escrituras==llamadas,"validación por campo impide escritura "+apartado);
            }
        }
        cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Administrador");
        var pagina=await Html("/Contabilidad/Catalogos/impuestos?pagina=2&Busqueda=Impuesto&Activo=true");caso(pagina.Contains("Impuesto de prueba 25")&&!pagina.Contains("Impuesto de prueba 03</strong>")&&pagina.Contains("Busqueda=Impuesto",StringComparison.OrdinalIgnoreCase),"filtro y paginación originales conservados");
        using(var r=await cliente.PostAsync("/Contabilidad/Catalogos/impuestos?handler=Actividad",new FormUrlEncodedContent(new Dictionary<string,string>{{"registro","1"},{"habilitar","false"},{"version",Convert.ToBase64String(new byte[8])}})))caso(r.StatusCode==HttpStatusCode.BadRequest,"antiforgery rechaza actividad sin token");
        foreach(var rol in new[]{"Vendedor","Cliente","Comprador"}){cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol",rol);foreach(var apartado in new[]{"impuestos","diarios"}){using var r=await cliente.GetAsync("/Contabilidad/Catalogos/"+apartado);caso(r.StatusCode==HttpStatusCode.Forbidden,"rol ajeno conserva 403 "+rol+" "+apartado);}}
        cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Contador");
        foreach(var cultura in new[]{"es-CR","en-US"})foreach(var moneda in new[]{"CRC","USD","EUR"})
        {
            fixture.Moneda=moneda;cliente.DefaultRequestHeaders.Remove("X-Cultura");cliente.DefaultRequestHeaders.Add("X-Cultura",cultura);
            var html=Decodificar(await Html("/Reportes/ReporteLibroMayor?IdCuentaContable=1&FechaInicio=2026-12-01&FechaFin=2026-12-15"));
            var debe=Decodificar(12345.67m.ToString("N2",CultureInfo.GetCultureInfo("es-CR")));var haber=Decodificar(8765.43m.ToString("N2",CultureInfo.GetCultureInfo("es-CR")));
            caso(html.Contains(">"+debe+"</td>")&&html.Contains(">"+haber+"</td>")&&html.Contains(moneda),"Mayor conserva dos decimales y moneda bajo "+cultura+" "+moneda);
        }
        // A-05: sólo cambia la salida visible; los formularios y el JSON conservan decimales numéricos.
        var impuestoBase=fixture.Datos.Impuestos[0];var porcentajeOriginal=impuestoBase.Porcentaje;
        foreach(var cultura in new[]{"es-CR","en-US"})foreach(var porcentaje in new[]{0m,13m,13.125m,0.0001m,100m})
        {
            cliente.DefaultRequestHeaders.Remove("X-Cultura");cliente.DefaultRequestHeaders.Add("X-Cultura",cultura);impuestoBase.Porcentaje=porcentaje;
            var visible=porcentaje.ToString("0.####",CultureInfo.GetCultureInfo("es-CR"));
            var html=Decodificar(await Html("/Contabilidad/Catalogos/impuestos?Busqueda=IVA"));
            caso(html.Contains(visible+" %"),"porcentaje visible es-CR "+porcentaje+" bajo "+cultura);
            html=Decodificar(await Html("/Contabilidad/Catalogos/impuestos?id=1"));
            var entrada=Regex.Match(html,"<input(?=[^>]*id=\"Impuesto_Porcentaje\")[^>]*>").Value;
            caso(entrada.Contains("value=\""+visible+"\"")&&entrada.Contains("disabled"),"detalle presenta porcentaje es-CR sin editar "+cultura);
            html=await Html("/Contabilidad/Catalogos/impuestos?id=1&editar=true");
            entrada=Regex.Match(html,"<input(?=[^>]*id=\"Impuesto_Porcentaje\")[^>]*>").Value;
            var valor=Regex.Match(entrada,"value=\"([^\"]*)\"").Groups[1].Value;
            caso(entrada.Contains("type=\"number\"")&&entrada.Contains("step=\"0.0001\"")&&decimal.Parse(valor,CultureInfo.InvariantCulture)==porcentaje,"captura numérica y precisión intactas "+cultura);
            var crear=await Html("/Contabilidad/Catalogos/impuestos?nuevo=true");var envio=Ocultos(crear);envio["Impuesto.Nombre"]="Impuesto decimal sintético";envio["Impuesto.Porcentaje"]=porcentaje.ToString(CultureInfo.InvariantCulture);
            using(var r=await cliente.PostAsync("/Contabilidad/Catalogos/impuestos",new FormUrlEncodedContent(envio)))caso(r.StatusCode==HttpStatusCode.Redirect&&JsonDocument.Parse(fixture.UltimoCuerpo!).RootElement.GetProperty("porcentaje").GetDecimal()==porcentaje,"serialización conserva valor original "+cultura);
        }
        impuestoBase.Porcentaje=porcentajeOriginal;cliente.DefaultRequestHeaders.Remove("X-Cultura");
        // A-06: colección realmente vacía y filtro sin coincidencias son casos distintos, sin ajustar páginas.
        foreach(var rol in new[]{"Administrador","Contador","Auxiliar"})foreach(var apartado in new[]{"impuestos","diarios"})
        {
            cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol",rol);
            var plural=apartado=="impuestos"?"impuestos":"diarios contables";
            var html=Decodificar(await Html("/Contabilidad/Catalogos/"+apartado+"?Busqueda=Sin-coincidencias-zxy&Activo=false"));
            caso(html.Contains("No hay "+plural+" que coincidan con los filtros.")&&!html.Contains("Todavía no hay"),"vacío por filtro diferenciado "+apartado+" "+rol);
            caso(html.Contains("value=\"Sin-coincidencias-zxy\"")&&html.Contains("name=\"Activo\""),"vacío no borra filtros "+apartado);
            fixture.SinRegistros=true;html=Decodificar(await Html("/Contabilidad/Catalogos/"+apartado));
            caso(html.Contains("Todavía no hay "+plural+" registrados.")&&!html.Contains("que coincidan con los filtros"),"vacío inicial diferenciado "+apartado+" "+rol);
            caso(html.Contains("Nuevo ")&&html.Contains("Buscar")&&html.Contains("Página 1"),"vacío conserva acciones y paginación "+apartado);
            fixture.SinRegistros=false;
        }
        cliente.DefaultRequestHeaders.Remove("X-Rol");cliente.DefaultRequestHeaders.Add("X-Rol","Contador");
        var fuera=Decodificar(await Html("/Contabilidad/Catalogos/impuestos?pagina=999"));
        caso(fuera.Contains("Página 999")&&!fuera.Contains("que coincidan con los filtros"),"no se implementa corrección de página B-04");
        foreach(var apartado in new[]{"impuestos","diarios"})
        {
            var html=await Html("/Contabilidad/Catalogos/"+apartado);
            caso(html.Contains("data-conta-actividad=\"inhabilitar\"")&&html.Contains("data-conta-actividad=\"habilitar\"")&&html.Contains("aria-describedby=\"descripcionConfirmacionContable\""),"modal recibe sólo metadatos de presentación "+apartado);
            var form=Regex.Matches(html,"<form\\b[^>]*>[\\s\\S]*?</form>").Cast<Match>().First(m=>m.Value.Contains("handler=Actividad")&&m.Value.Contains("name=\"registro\" value=\"1\""));
            var activo=apartado=="impuestos"?fixture.Datos.Impuestos[0].Activo:fixture.Datos.Diarios[0].Activo;
            fixture.Rechazo=apartado=="diarios"?HttpStatusCode.BadRequest:HttpStatusCode.Conflict;fixture.MensajeRechazo=apartado=="diarios"?"Seleccione cuentas activas de su empresa que permitan movimientos.":"Ya existe un impuesto con ese nombre.";
            using(var r=await cliente.PostAsync("/Contabilidad/Catalogos/"+apartado+"?handler=Actividad",new FormUrlEncodedContent(Ocultos(form.Value))))caso(r.StatusCode==fixture.Rechazo&&Decodificar(await r.Content.ReadAsStringAsync()).Contains(fixture.MensajeRechazo),"rechazo funcional conserva explicación del servidor "+apartado);
            caso((apartado=="impuestos"?fixture.Datos.Impuestos[0].Activo:fixture.Datos.Diarios[0].Activo)==activo,"rechazo no modifica actividad sintética "+apartado);
            fixture.Rechazo=null;fixture.MensajeRechazo="El registro cambió. Vuelva a consultarlo.";
        }
        fixture.FalloCatalogos=true;
        foreach(var apartado in new[]{"impuestos","diarios"})
        {
            using var r=await cliente.GetAsync("/Contabilidad/Catalogos/"+apartado);var html=Decodificar(await r.Content.ReadAsStringAsync());
            caso(r.StatusCode==HttpStatusCode.ServiceUnavailable&&!html.Contains("Todavía no hay")&&!html.Contains("que coincidan con los filtros"),"fallo de carga conserva error y no aparenta vacío "+apartado);
        }
        fixture.FalloCatalogos=false;
        cliente.DefaultRequestHeaders.Remove("X-Cultura");fixture.Moneda="CRC";
    }
}