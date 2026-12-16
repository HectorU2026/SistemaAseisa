using Abstracciones.Modelos;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

// Datos exclusivamente sintéticos para renderizar las vistas Web; no usa SQL ni servicios remotos.
public sealed class FixtureCatalogosVisuales
{
    public string Moneda { get; set; } = "CRC";
    public bool SinRegistros { get; set; }
    public bool FalloCatalogos { get; set; }
    public string MensajeRechazo { get; set; } = "El registro cambió. Vuelva a consultarlo.";
    public int Escrituras { get; private set; }
    public string? UltimoCuerpo { get; private set; }
    public HttpStatusCode? Rechazo { get; set; }
    public CatalogosContabilidad Datos { get; } = new()
    {
        Impuestos = Enumerable.Range(1, 25).Select(i => new ImpuestoContable { Id=i, Nombre=i==1?"IVA general":$"Impuesto de prueba {i:00}", Porcentaje=i==1?13m:4m, Activo=i!=2, Version=new byte[8] }).ToList(),
        Diarios = [new() {Id=1,Tipo="Compras",Nombre="Diario de compras",Prefijo="COM",Efectivo=1,Ganancia=2,Perdida=3,Version=new byte[8]},new() {Id=2,Tipo="Ventas",Nombre="Diario de ventas",Prefijo="VEN",Efectivo=1,Ganancia=2,Perdida=3,Version=new byte[8]},new() {Id=3,Tipo="Bancos",Nombre="Diario de bancos",Prefijo="BAN",Efectivo=1,Ganancia=2,Perdida=3,Activo=false,Version=new byte[8]}],
        Cuentas = [new(){Id=1,Nombre="1101 — Caja General",Activo=true,Movimientos=true},new(){Id=2,Nombre="4102 — Otros ingresos",Activo=true,Movimientos=true},new(){Id=3,Nombre="5102 — Otros gastos",Activo=true,Movimientos=true}]
    };
    public HttpResponseMessage? Responder(HttpRequestMessage request)
    {
        var path=request.RequestUri!.AbsolutePath;
        if(path=="/api/Contabilidad/catalogos")return new(FalloCatalogos?HttpStatusCode.ServiceUnavailable:HttpStatusCode.OK){Content=FalloCatalogos?JsonContent.Create(new{codigo="DEPENDENCIA_NO_DISPONIBLE"}):JsonContent.Create(SinRegistros ? new CatalogosContabilidad {Cuentas=Datos.Cuentas} : Datos)};
        if(path.StartsWith("/api/Contabilidad/impuestos")||path.StartsWith("/api/Contabilidad/diarios"))
        {
            Escrituras++;UltimoCuerpo=request.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
            if(Rechazo.HasValue)return new(Rechazo.Value){Content=JsonContent.Create(new{codigo="CONTABILIDAD_CONFLICTO",mensaje=MensajeRechazo})};
            var id=int.TryParse(path.Split('/').Last(),out var numero)?numero:0;
            if(path.Contains("impuestos")){var d=JsonSerializer.Deserialize<ImpuestoContable>(UltimoCuerpo,new JsonSerializerOptions(JsonSerializerDefaults.Web))!;if(id>0)Datos.Impuestos.Single(x=>x.Id==id).Activo=d.Activo;}
            else {var d=JsonSerializer.Deserialize<DiarioContable>(UltimoCuerpo,new JsonSerializerOptions(JsonSerializerDefaults.Web))!;if(id>0)Datos.Diarios.Single(x=>x.Id==id).Activo=d.Activo;}
            return new(HttpStatusCode.OK){Content=JsonContent.Create(id>0?id:26)};
        }
        if(path=="/api/Reportes/ObtenerLibroMayor")return new(HttpStatusCode.OK){Content=JsonContent.Create(new LibroMayorResponse{Moneda=Moneda,Cuenta=new(){CodigoCuenta="1102",NombreCuenta="Bancos",Naturaleza="Deudora",SaldoInicial=1000m,TotalDebito=12345.67m,TotalCredito=8765.43m,SaldoFinal=4580.24m},Movimientos=[new(){Fecha=new(2026,12,1),Referencia="BAN-SINTETICO-1",Descripcion="Ingreso sintético",Debito=12345.67m,SaldoAcumulado=13345.67m},new(){Fecha=new(2026,12,2),Referencia="BAN-SINTETICO-2",Descripcion="Salida sintética",Credito=8765.43m,SaldoAcumulado=4580.24m}]})};
        return null;
    }
}