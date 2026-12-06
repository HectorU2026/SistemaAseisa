using Abstracciones.Modelos;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;
namespace Web.Modelos;
public static class ComprasVista
{
    public static string Estado(string? texto)=>new string((texto??"").Normalize(NormalizationForm.FormD).Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark).ToArray()).Trim().ToUpperInvariant();
    public static string EstadoVisible(string? estado)=>Estado(estado) switch {"SOLICITUD DE COTIZACION"=>"Solicitud de cotización","SOLICITUD ENVIADA"=>"Solicitud enviada","ORDEN DE COMPRA"=>"Orden de compra","CANCELADA"=>"Cancelada","FACTURADA"=>"Facturada",_=>estado??""};
    public static string CondicionPago(int dias,string? termino)
    {
        var plazo=dias+" días";
        var nombre=termino?.Trim();
        return string.IsNullOrWhiteSpace(nombre)||Estado(nombre)==Estado(plazo)?plazo:plazo+" · "+nombre;
    }
    public static string Porcentaje(decimal? valor)=>(valor??0).ToString("0.####",CultureInfo.GetCultureInfo("es-CR"))+" %";
    public static bool Cancelada(CompraResponse c)=>Estado(c.Estado)=="CANCELADA";
    public static bool Editable(CompraResponse c)=>!c.TieneRecepciones&&!Cancelada(c)&&c.ConfirmacionLlegada!=true&&c.IdCuentaPagar==null&&Estado(c.Estado) is "SOLICITUD DE COTIZACION" or "SOLICITUD ENVIADA" or "ORDEN DE COMPRA";
    public static bool Transicion(CompraResponse c,string destino)=>Editable(c)&&((Estado(c.Estado)=="SOLICITUD DE COTIZACION"&&Estado(destino) is "SOLICITUD ENVIADA" or "ORDEN DE COMPRA")||(Estado(c.Estado)=="SOLICITUD ENVIADA"&&Estado(destino)=="ORDEN DE COMPRA"));
    public static string Chip(string nombre)=>Estado(nombre) switch{"SOLICITUD ENVIADA"=>"compra-azul","ORDEN DE COMPRA"=>"compra-verde","CANCELADA"=>"compra-rojo",_=>"compra-gris"};
    public static string Moneda(decimal valor,string codigo="CRC")=>(codigo=="CRC"?"₡":codigo=="USD"?"US$":codigo+" ")+valor.ToString("N2",CultureInfo.GetCultureInfo("es-CR"));
    public static DateTime Version(CompraResponse c)=>c.FechaModificacion??c.FechaCreacion??c.FechaRegistro;
    public static ResumenCompra Calcular(CompraRequest datos,CompraCatalogosResponse catalogos,IEnumerable<CompraProductoResponse>? historicos=null)
    {
        if(datos.PorcentajeDescuento<0||datos.PorcentajeDescuento>100||decimal.Round(datos.PorcentajeDescuento,2)!=datos.PorcentajeDescuento)throw new ValidationException("El descuento debe estar entre 0 y 100, con hasta dos decimales.");
        if(datos.Productos==null||datos.Productos.Count==0||datos.Productos.Count>500||datos.Productos.Any(p=>p==null)||datos.Productos.GroupBy(p=>p.IdProducto).Any(g=>g.Count()>1))throw new ValidationException("Ingrese entre 1 y 500 productos sin duplicados.");
        var anteriores=(historicos??[]).ToDictionary(p=>p.IdProducto);
        var lineas=datos.Productos.Select(p=>{
            if(p.Cantidad<=0||p.PrecioUnitario<0||decimal.Round(p.PrecioUnitario,2)!=p.PrecioUnitario)throw new ValidationException("Use cantidades enteras positivas y precios no negativos con dos decimales.");
            var producto=catalogos.Productos.FirstOrDefault(x=>x.IdProducto==p.IdProducto);
            var iva=anteriores.GetValueOrDefault(p.IdProducto)?.PorcentajeIVA??producto?.PorcentajeIVA??throw new ValidationException("Seleccione productos válidos.");
            var subtotal=checked(p.Cantidad*p.PrecioUnitario);
            if(iva<0)throw new ValidationException("El impuesto de compra del producto no es válido.");
            var exacto=subtotal*datos.PorcentajeDescuento;
            return new LineaCalculo{Id=p.IdProducto,Subtotal=subtotal,Tasa=iva,Descuento=decimal.Floor(exacto)/100m,Resto=exacto-decimal.Floor(exacto)};
        }).ToList();
        var descuento=decimal.Round(lineas.Sum(l=>l.Subtotal)*datos.PorcentajeDescuento/100m,2,MidpointRounding.AwayFromZero);
        var centavos=decimal.ToInt32((descuento-lineas.Sum(l=>l.Descuento))*100m);
        foreach(var l in lineas.OrderByDescending(l=>l.Resto).ThenBy(l=>l.Id).Take(centavos))l.Descuento+=0.01m;
        var resumen=new ResumenCompra(lineas.Sum(l=>l.Subtotal),descuento,lineas.Sum(l=>decimal.Round((l.Subtotal-l.Descuento)*l.Tasa/100m,2,MidpointRounding.AwayFromZero)));
        if(resumen.Subtotal>9999999999999999.99m||resumen.Total>9999999999999999.99m)throw new ValidationException("Los importes exceden el límite permitido.");
        return resumen;
    }
    private sealed class LineaCalculo{public int Id;public decimal Subtotal,Tasa,Descuento,Resto;}
}
public sealed record ResumenCompra(decimal Subtotal,decimal Descuento,decimal IVA){public decimal Neto=>Subtotal-Descuento;public decimal Total=>Neto+IVA;}