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
public sealed class ConfiguracionContable:IValidatableObject {
 public int Id{get;set;}[Required(ErrorMessage="Seleccione la operación contable.")]public string Clave{get;set;}="";
 [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
 [Range(1,int.MaxValue,ErrorMessage="Seleccione la cuenta contable.")]public int? Cuenta{get;set;}
 [Range(1,int.MaxValue,ErrorMessage="Seleccione el diario contable.")]public int Diario{get;set;}
 [Range(1,int.MaxValue,ErrorMessage="Seleccione la distribución analítica.")]public int Distribucion{get;set;}
 public byte[]? Version{get;set;}
 public IEnumerable<ValidationResult> Validate(ValidationContext context){
 if(!ReglasConfiguracionContable.Claves.Contains(Clave,StringComparer.Ordinal))yield return new("Seleccione una operación contable válida.",[nameof(Clave)]);
 if(Clave==ReglasConfiguracionContable.CircuitoCobros){if(Cuenta.HasValue)yield return new("El circuito de cobros sólo configura diario y distribución; no admite una cuenta contable.",[nameof(Cuenta)]);}
 else if(!Cuenta.HasValue||Cuenta<=0)yield return new("Seleccione la cuenta contable.",[nameof(Cuenta)]);
 }
}
public sealed class DiagnosticoConfiguracion {public string Clave{get;set;}="";public bool Compatible{get;set;}public List<string> Errores{get;set;}=[];}
public static class ReglasConfiguracionContable {
 public const string CircuitoCobros="CIRCUITO_COBROS";
 public static readonly string[] Claves=["CUENTA_CXP","CUENTA_IVA_COMPRAS","CUENTA_GASTO_COMPRAS","CUENTA_CXC","CUENTA_IVA_VENTAS","CUENTA_INGRESO_DEFECTO","CUENTA_EFECTIVO_COBRO",CircuitoCobros];
 public static string? TipoDiario(string clave)=>clave switch{"CUENTA_CXP"=>"Compras","CUENTA_CXC"=>"Ventas",CircuitoCobros=>"Bancos",_=>null};
 public static string Ayuda(string clave)=>clave switch{
 CircuitoCobros=>"Define el diario de Bancos y la distribución para cobros bancarios y cobros sin banco desde Facturación. No define cuentas: se utilizan el banco real o la cuenta de efectivo y la cuenta CxC. No modifica el reconocimiento de ventas.",
 "CUENTA_CXC"=>"Cuenta de control para reconocer ventas y cancelar saldos al cobrar. El diario y la distribución de los cobros se configuran exclusivamente en CIRCUITO_COBROS. Para nuevas facturas seleccione diario de Ventas y distribución activa; el circuito de cobros sigue independiente.",
 "CUENTA_CXP"=>"Cuenta de obligaciones por compras a crédito recibidas y facturadas. Seleccione un diario activo de Compras y una distribución activa. No configura pagos a proveedores.",
 "CUENTA_EFECTIVO_COBRO"=>"Cuenta de débito para el recorrido de cobro sin banco desde Facturación. No sustituye la cuenta del banco seleccionado. Su diario y distribución no determinan el circuito de cobros.",
 "CUENTA_IVA_COMPRAS"=>"Cuenta del IVA de compras; no recalcula impuestos históricos. El asiento utiliza el diario y distribución del reconocimiento de compras.",
 "CUENTA_GASTO_COMPRAS"=>"Cuenta de adquisición por defecto cuando el producto no define una cuenta de gasto. El diario se determina en CUENTA_CXP.",
 "CUENTA_IVA_VENTAS"=>"Cuenta del IVA al facturar ventas. El generador heredado utiliza la cuenta, no el diario o distribución de esta fila.",
 "CUENTA_INGRESO_DEFECTO"=>"Cuenta de ingreso por defecto cuando el producto no define una. El generador heredado utiliza la cuenta, no el diario o distribución de esta fila.",
 _=>"Seleccione una configuración para consultar su finalidad."
 };
 public static IReadOnlyList<ValidationResult> Revisar(ConfiguracionContable d,CatalogosContabilidad datos){
 var errores=new List<ValidationResult>();
 if(!Claves.Contains(d.Clave,StringComparer.Ordinal))errores.Add(new("Seleccione una operación contable válida.",[nameof(d.Clave)]));
 if(d.Clave==CircuitoCobros){if(d.Cuenta.HasValue)errores.Add(new("El circuito de cobros no admite cuenta contable.",[nameof(d.Cuenta)]));}
 else if(!datos.Cuentas.Any(c=>c.Id==d.Cuenta&&c.Activo&&c.Movimientos))errores.Add(new("Seleccione una cuenta activa de su empresa que permita movimientos.",[nameof(d.Cuenta)]));
 var diario=datos.Diarios.SingleOrDefault(x=>x.Id==d.Diario);var tipo=TipoDiario(d.Clave);
 if(diario is null||!diario.Activo||tipo is not null&&diario.Tipo!=tipo)errores.Add(new(tipo is null?"Seleccione un diario activo de su empresa.":$"Esta configuración requiere un diario activo de tipo {tipo} de su empresa.",[nameof(d.Diario)]));
 if(!datos.Distribuciones.Any(x=>x.Id==d.Distribucion&&x.Activo))errores.Add(new("Seleccione una distribución analítica activa de su empresa.",[nameof(d.Distribucion)]));
 return errores;
 }
 public static List<DiagnosticoConfiguracion> Diagnosticar(CatalogosContabilidad datos)=>Claves.Select(clave=>{
 var filas=datos.Configuraciones.Where(x=>x.Clave==clave).ToArray();
 var errores=filas.Length==0?new List<string>{"No configurada. Complete esta operación en Contabilidad → Configuración."}:filas.Length>1?new List<string>{"Existen configuraciones duplicadas. Solicite revisión antes de operar."}:Revisar(filas[0],datos).Select(x=>x.ErrorMessage!).ToList();
 return new DiagnosticoConfiguracion{Clave=clave,Compatible=errores.Count==0,Errores=errores};
 }).ToList();
}
public sealed class OpcionContable {public int Id{get;set;}public string Nombre{get;set;}="";public bool Activo{get;set;}public bool Movimientos{get;set;}}
public sealed class CatalogosContabilidad {
 public List<ImpuestoContable> Impuestos{get;set;}=[];public List<DiarioContable> Diarios{get;set;}=[];public List<PeriodoContable> Periodos{get;set;}=[];
 public List<DiagnosticoConfiguracion> Diagnosticos{get;set;}=[];public List<ConfiguracionContable> Configuraciones{get;set;}=[];public List<OpcionContable>Cuentas{get;set;}=[];public List<OpcionContable>Distribuciones{get;set;}=[];public List<OpcionContable>Estados{get;set;}=[];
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
 [Required(ErrorMessage="Seleccione el diario contable.")][Range(1,int.MaxValue,ErrorMessage="Seleccione el diario contable.")]public int? Diario{get;set;}[StringLength(150)]public string? Referencia{get;set;}[StringLength(200)]public string? Contacto{get;set;}[StringLength(500)]public string? Descripcion{get;set;}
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
