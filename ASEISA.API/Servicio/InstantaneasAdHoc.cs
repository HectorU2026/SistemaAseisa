using Abstracciones.Modelos;
using System.Security.Cryptography;
using System.Text.Json;
namespace Servicio;
// Caché privada sólo de Ad-Hoc. No depende de IMemoryCache compartida ni de infraestructura externa.
public sealed class InstantaneasAdHoc(TimeProvider? reloj=null)
{
 readonly TimeProvider reloj=reloj??TimeProvider.System;
 readonly SemaphoreSlim exportaciones=new(2);
 public IDisposable Exportar(){if(!exportaciones.Wait(0))throw new ValidacionAdHocException("ADHOC_INSTANTANEA_LIMITE","Hay exportaciones en curso. Intente nuevamente en unos segundos.");return new Reserva(exportaciones);}
 sealed class Reserva(SemaphoreSlim sem):IDisposable{public void Dispose()=>sem.Release();}
 readonly object cerrojo=new();readonly Dictionary<string,Entrada> entradas=new();
 public const int MaximoBytes=8*1024*1024, MaximoEntrada=2*1024*1024;
 sealed class Limitado:MemoryStream{
  public override void Write(byte[] b,int o,int n){if(Position+n>MaximoEntrada)throw new ValidacionAdHocException("ADHOC_INSTANTANEA_LIMITE","Consulta demasiado grande.");base.Write(b,o,n);}
  public override void Write(ReadOnlySpan<byte> b){if(Position+b.Length>MaximoEntrada)throw new ValidacionAdHocException("ADHOC_INSTANTANEA_LIMITE","Consulta demasiado grande.");base.Write(b);}
 }
 sealed record Entrada(int Empresa,int Usuario,DateTimeOffset Hasta,byte[] Contenido,string Firma);
 public sealed record Datos(List<Dictionary<string,object>> Filas,List<DiccionarioVista> Diccionario,string Empresa,bool Truncado);
 static string Firma(AdHocRequest r)=>Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new{r.Limite,Columnas=r.Columnas.Select(c=>new{c.Vista,c.Columna})})));
 void Limpiar(){foreach(var id in entradas.Where(e=>e.Value.Hasta<=reloj.GetUtcNow()).Select(e=>e.Key).ToList())entradas.Remove(id);}
 public string Guardar(int empresa,int usuario,AdHocRequest r,Datos datos){
  if(empresa<=0||usuario<=0)throw new ValidacionAdHocException("ADHOC_INSTANTANEA_CADUCADA","Contexto no válido.");
  using var salida=new Limitado();JsonSerializer.Serialize(salida,datos);var bytes=salida.ToArray();
  if(bytes.Length>MaximoEntrada)throw new ValidacionAdHocException("ADHOC_INSTANTANEA_LIMITE","La consulta supera el tamaño permitido para exportación. Reduzca las columnas o el límite.");
  lock(cerrojo){Limpiar();if(entradas.Values.Count(e=>e.Empresa==empresa&&e.Usuario==usuario)>=4||entradas.Values.Sum(e=>e.Contenido.Length)+bytes.Length>MaximoBytes)throw new ValidacionAdHocException("ADHOC_INSTANTANEA_LIMITE","Espere a que caduquen consultas anteriores o reduzca su selección.");
   var id=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));entradas.Add(id,new(empresa,usuario,reloj.GetUtcNow().AddMinutes(5),bytes,Firma(r)));return id;
  }
 }
 public Datos Leer(int empresa,int usuario,AdHocRequest r){
  byte[] bytes;
  lock(cerrojo){Limpiar();if(r.ConsultaId is null||!entradas.TryGetValue(r.ConsultaId,out var e)||e.Empresa!=empresa||e.Usuario!=usuario||e.Firma!=Firma(r))throw new ValidacionAdHocException("ADHOC_INSTANTANEA_CADUCADA","La consulta no está disponible. Genere nuevamente el reporte antes de exportar.");bytes=e.Contenido;}
  return JsonSerializer.Deserialize<Datos>(bytes)!;
 }
}
