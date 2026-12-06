using System.ComponentModel.DataAnnotations;
namespace Abstracciones.Modelos;
public sealed class ImpuestoContable {
 public int Id{get;set;} [Required(ErrorMessage="Ingrese el nombre."),StringLength(150,ErrorMessage="El nombre admite hasta 150 caracteres.")]public string Nombre{get;set;}="";
 [Required(ErrorMessage="Ingrese el porcentaje."),Range(typeof(decimal),"0","100",ParseLimitsInInvariantCulture=true,ErrorMessage="Ingrese un porcentaje entre 0 y 100.")]public decimal? Porcentaje{get;set;}
 public bool Activo{get;set;}=true;public byte[]? Version{get;set;}
}
public sealed class DiarioContable {
 public int Id{get;set;} [Required(ErrorMessage="Seleccione el tipo de diario."),RegularExpression("Compras|Ventas|Bancos|General",ErrorMessage="Seleccione Compras, Ventas, Bancos o General.")]public string Tipo{get;set;}="";
 [Required(ErrorMessage="Ingrese el nombre."),StringLength(150,ErrorMessage="El nombre admite hasta 150 caracteres.")]public string Nombre{get;set;}="";
 [Required(ErrorMessage="Ingrese el prefijo."),StringLength(15,ErrorMessage="El prefijo admite hasta 15 caracteres."),RegularExpression("[A-Za-z0-9-]+",ErrorMessage="Utilice únicamente letras, números o guiones en el prefijo.")]public string Prefijo{get;set;}="";
 [Range(1,int.MaxValue,ErrorMessage="Seleccione la cuenta de efectivo.")]public int Efectivo{get;set;}[Range(1,int.MaxValue,ErrorMessage="Seleccione la cuenta de ganancias.")]public int Ganancia{get;set;}[Range(1,int.MaxValue,ErrorMessage="Seleccione la cuenta de pérdidas.")]public int Perdida{get;set;}
 public bool Activo{get;set;}=true;public byte[]? Version{get;set;}
}
public sealed class PeriodoContable {public int Id{get;set;}public int Anio{get;set;}public int Mes{get;set;}public DateTime Inicio{get;set;}public DateTime Fin{get;set;}public string Estado{get;set;}="";public DateTime? Cierre{get;set;}public byte[]? Version{get;set;}}
public sealed class ConfiguracionContable {public int Id{get;set;}[Required(ErrorMessage="Seleccione la operación contable.")]public string Clave{get;set;}="";[Range(1,int.MaxValue,ErrorMessage="Seleccione la cuenta contable.")]public int Cuenta{get;set;}[Range(1,int.MaxValue,ErrorMessage="Seleccione el diario contable.")]public int Diario{get;set;}[Range(1,int.MaxValue,ErrorMessage="Seleccione la distribución analítica.")]public int Distribucion{get;set;}public byte[]? Version{get;set;}}
public sealed class OpcionContable {public int Id{get;set;}public string Nombre{get;set;}="";public bool Activo{get;set;}public bool Movimientos{get;set;}}
public sealed class CatalogosContabilidad {
 public List<ImpuestoContable> Impuestos{get;set;}=[];public List<DiarioContable> Diarios{get;set;}=[];public List<PeriodoContable> Periodos{get;set;}=[];
 public List<ConfiguracionContable> Configuraciones{get;set;}=[];public List<OpcionContable>Cuentas{get;set;}=[];public List<OpcionContable>Distribuciones{get;set;}=[];public List<OpcionContable>Estados{get;set;}=[];
}
public sealed class LineaAsiento {
 [Range(1,int.MaxValue,ErrorMessage="Seleccione la cuenta contable.")]public int Cuenta{get;set;}public int? Distribucion{get;set;}[StringLength(500)]public string? Descripcion{get;set;}
 public decimal Debe{get;set;}public decimal Haber{get;set;}
}
public sealed class AsientoContable:IValidatableObject {
 public bool EsVigente{get;set;}public int? IdAsientoAnterior{get;set;}public int? IdReversion{get;set;}public int? IdSustituto{get;set;}
 public bool PuedeEditar{get;set;}public bool PuedeCancelar{get;set;}public bool PuedeContabilizar{get;set;}
 public bool PuedeRevertir{get;set;}public bool PuedeCorregir{get;set;}public string? ConciliacionJson{get;set;}
 public string? Moneda{get;set;}public decimal? TipoCambio{get;set;}
 public string Usuario{get;set;}="";public DateTime Creacion{get;set;}public DateTime? Modificacion{get;set;}public List<EventoContable> Historial{get;set;}=[];
 public int Id{get;set;}public string Numero{get;set;}="";public DateTime Fecha{get;set;}
 [Range(1,int.MaxValue,ErrorMessage="Seleccione el diario contable.")]public int Diario{get;set;}[StringLength(150)]public string? Referencia{get;set;}[StringLength(200)]public string? Contacto{get;set;}[StringLength(500)]public string? Descripcion{get;set;}
 public string Estado{get;set;}="";public string? Origen{get;set;}public int? OrigenId{get;set;}public int? Revertido{get;set;}public decimal TotalDebe{get;set;}public decimal TotalHaber{get;set;}public byte[]? Version{get;set;}
 [Required(ErrorMessage="Ingrese las líneas del asiento."),MinLength(2,ErrorMessage="Ingrese al menos dos líneas para el asiento."),MaxLength(500,ErrorMessage="El asiento admite hasta 500 líneas.")]public List<LineaAsiento> Lineas{get;set;}=[];
 public IEnumerable<ValidationResult> Validate(ValidationContext context){
 if(Fecha==default)yield return new("Indique la fecha contable.",[nameof(Fecha)]);
 if(Lineas is null)yield break;
 if(Lineas.Any(l=>l is null||l.Cuenta<=0||l.Debe<0||l.Haber<0||l.Debe>9999999999999999.99m||l.Haber>9999999999999999.99m||decimal.Round(l.Debe,2)!=l.Debe||decimal.Round(l.Haber,2)!=l.Haber||(l.Debe==0)==(l.Haber==0)))yield return new("Cada línea requiere una cuenta y un débito o crédito positivo con dos decimales.",[nameof(Lineas)]);
 else if(Lineas.Sum(l=>l.Debe)!=Lineas.Sum(l=>l.Haber)||Lineas.Sum(l=>l.Debe)<=0||Lineas.Sum(l=>l.Debe)>9999999999999999.99m)yield return new("Los débitos y créditos deben coincidir dentro del límite permitido.",[nameof(Lineas)]);
 }
}
public sealed class FiltroAsientos {public int Pagina{get;set;}=1;public string? Busqueda{get;set;}public int? Diario{get;set;}public string? Estado{get;set;}public string? Origen{get;set;}public DateTime? Desde{get;set;}public DateTime? Hasta{get;set;}}
public sealed class PaginaAsientos {public int Total{get;set;}public List<AsientoContable> Elementos{get;set;}=[];}
public sealed class AccionContable {
 public byte[]? Version{get;set;}public string Accion{get;set;}="";public DateTime? Fecha{get;set;}
 public Guid? ClaveOperacion{get;set;}public AsientoContable? Correccion{get;set;}
}
public sealed class EventoContable {public DateTime Fecha{get;set;}public string Actor{get;set;}="";public string Accion{get;set;}="";}
