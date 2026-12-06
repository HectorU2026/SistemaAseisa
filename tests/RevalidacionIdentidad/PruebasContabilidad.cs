using Abstracciones.Modelos;
using Abstracciones.Interfaces.DA;
using Flujo;
using System.ComponentModel.DataAnnotations;
internal static class PruebasContabilidad {
 public static async Task<int> Ejecutar(){int n=0;void Caso(bool ok,string nombre){if(!ok)throw new Exception(nombre);Console.WriteLine("OK Contabilidad: "+nombre);n++;}
 bool Valido(object d)=>Validator.TryValidateObject(d,new(d),[],true);
 Caso(Valido(new ImpuestoContable{Nombre="Exento",Porcentaje=0}),"impuesto cero permitido");
 Caso(!Valido(new ImpuestoContable{Nombre="IVA"}),"porcentaje omitido no equivale a cero");
 Caso(!Valido(new ImpuestoContable{Nombre="IVA",Porcentaje=100.0001m}),"porcentaje máximo");
 Caso(!Valido(new ImpuestoContable{Nombre="",Porcentaje=13}),"nombre obligatorio");
 var diario=new DiarioContable{Tipo="Compras",Nombre="Diario de compras",Prefijo="COM",Efectivo=1,Ganancia=2,Perdida=3};
 Caso(Valido(diario),"contrato de diario válido con tres cuentas");
 diario.Efectivo=0;var erroresDiario=new List<ValidationResult>();Validator.TryValidateObject(diario,new(diario),erroresDiario,true);
 Caso(erroresDiario.Any(e=>e.MemberNames.Contains("Efectivo")&&e.ErrorMessage=="Seleccione la cuenta de efectivo."),"contrato informa la cuenta de efectivo requerida");
 diario.Efectivo=1;diario.Prefijo="COM!";Caso(!Valido(diario),"backend rechaza prefijo inválido");
 Caso(!Valido(new ConfiguracionContable{Clave="CUENTA_CXP",Cuenta=0,Diario=1,Distribucion=1}),"backend exige cuenta en configuración");
 AsientoContable Datos()=>new(){Fecha=new DateTime(2026,12,1),Diario=1,Version=new byte[8],Lineas=[new(){Cuenta=1,Debe=.1m},new(){Cuenta=1,Debe=.2m,Distribucion=2},new(){Cuenta=2,Haber=.3m}]};
 Caso(Valido(Datos()),"cuentas repetidas y balance decimal exacto");
 var d=Datos();d.Lineas[0].Haber=.1m;Caso(!Valido(d),"no se admiten ambos lados por línea");
 d=Datos();d.Lineas[0].Debe=.1001m;Caso(!Valido(d),"precisión monetaria");
 d=Datos();d.Lineas[2].Haber=.31m;Caso(!Valido(d),"descuadre por centavo");
 var da=new DAFalso();var flujo=new ContabilidadFlujo(da);d=Datos();d.Version=null;bool rechazo=false;try{await flujo.Asiento(1,1,1,d);}catch(ValidationException){rechazo=true;}Caso(rechazo&&da.Escrituras==0,"versión ausente impide llamar al DA");
 await flujo.Asiento(1,1,1,Datos());Caso(da.Escrituras==1,"flujo válido delega una sola escritura");

 async Task RechazoAccion(AccionContable accion,string nombre){var antes=da.Acciones;var rechazada=false;try{await flujo.Accion(1,1,1,accion);}catch(ValidationException){rechazada=true;}Caso(rechazada&&da.Acciones==antes,nombre);}
 AccionContable Accion()=>new(){Accion="corregir",Version=new byte[8],Fecha=new DateTime(2026,12,1),ClaveOperacion=Guid.NewGuid(),Correccion=Datos()};
 var accion=Accion();accion.ClaveOperacion=null;await RechazoAccion(accion,"acción sin clave no toca DA");
 accion=Accion();accion.ClaveOperacion=Guid.Empty;await RechazoAccion(accion,"clave vacía no toca DA");
 accion=Accion();accion.Version=null;await RechazoAccion(accion,"acción sin versión no toca DA");
 accion=Accion();accion.Fecha=null;await RechazoAccion(accion,"corrección sin fecha no toca DA");
 accion=Accion();accion.Correccion=null;await RechazoAccion(accion,"corrección sin propuesta no toca DA");
 accion=Accion();accion.Correccion!.Fecha=new DateTime(2026,12,2);await RechazoAccion(accion,"fecha correctiva inconsistente no toca DA");
 accion=Accion();accion.Correccion!.Lineas[2].Haber=.31m;await RechazoAccion(accion,"corrección descuadrada no toca DA");
 accion=Accion();accion.Accion="borrar";await RechazoAccion(accion,"acción destructiva desconocida no toca DA");
 accion=Accion();await flujo.Accion(1,1,1,accion);Caso(da.Acciones==1&&ReferenceEquals(da.Ultima,accion)&&da.Ultima.Correccion!.Lineas.Count==3,"propuesta y clave pasan intactas al DA");
 foreach(var tipo in new[]{"cancelar","contabilizar","revertir"}){accion=Accion();accion.Accion=tipo;accion.Correccion=null;await flujo.Accion(1,1,1,accion);}Caso(da.Acciones==4,"acciones existentes conservan contrato con clave y versión");
 return n;}
 private sealed class DAFalso:IContabilidadDA {
 public int Escrituras;public int Acciones;public AccionContable? Ultima;
 public Task<CatalogosContabilidad> Catalogos(int e,int a)=>Task.FromResult(new CatalogosContabilidad());
 public Task<PaginaAsientos> Asientos(int e,int a,FiltroAsientos f,int? id=null)=>Task.FromResult(new PaginaAsientos());
 public Task<int> Impuesto(int e,int a,int? id,ImpuestoContable d)=>Task.FromResult(1);
 public Task<int> Diario(int e,int a,int? id,DiarioContable d)=>Task.FromResult(1);
 public Task<int> Periodo(int e,int a,int? id,int? anio,bool? cerrar,byte[]? v)=>Task.FromResult(1);
 public Task<int> Configuracion(int e,int a,ConfiguracionContable d)=>Task.FromResult(1);
 public Task<int> Asiento(int e,int a,int id,AsientoContable d){Escrituras++;return Task.FromResult(1);}
 public Task<int> Accion(int e,int a,int id,AccionContable d){Acciones++;Ultima=d;return Task.FromResult(1);}
 }
}