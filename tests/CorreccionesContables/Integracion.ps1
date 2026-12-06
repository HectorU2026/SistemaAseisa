# NO se ejecuta automáticamente. Requiere una base aislada ya preparada y autorizada.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Base,[Parameter(Mandatory)][int]$Actor,
 [int]$Empresa=1,[Alias('Orden')][int]$Operacion=14,[ValidateSet('Compra','CobroVenta')][string]$Tipo='Compra',[int]$ActorAuxiliar=0,[int]$Diario=1,[datetime]$Fecha='2026-12-05',
 [string]$Lineas='[{"cuenta":2,"distribucion":1004,"debe":100000,"haber":0},{"cuenta":1009,"distribucion":1004,"debe":13000,"haber":0},{"cuenta":1010,"distribucion":1004,"debe":0,"haber":113000}]')
$ErrorActionPreference='Stop'
if($Base -notmatch '^ASEISA_Test_Correcciones_[A-Za-z0-9_]+$'){throw 'Utilice exclusivamente una base dedicada ASEISA_Test_Correcciones_*. No se creará ni publicará ninguna base.'}
Add-Type -AssemblyName System.Data
$cadena='Server=localhost;Database='+$Base+';Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Application Name=ASEISA-Pruebas-Correcciones'
function Conexion { $c=[System.Data.SqlClient.SqlConnection]::new($cadena);$c.Open();$c }
function Comando($c,[string]$sql,[hashtable]$datos){$cmd=$c.CreateCommand();$cmd.CommandTimeout=30;$cmd.CommandText=$sql;foreach($k in $datos.Keys){$v=$datos[$k];if($null -eq $v){$v=[DBNull]::Value};[void]$cmd.Parameters.AddWithValue('@'+$k,$v)};$cmd}
function Leer([string]$sql,[hashtable]$datos=@{}){$c=Conexion;try{$cmd=Comando $c $sql $datos;$cmd.ExecuteScalar()}finally{$c.Dispose()}}
$destino=Leer "SELECT CASE WHEN @@SERVERNAME='JACP-DESKTOP130' AND DB_NAME()=@base AND DB_ID() NOT IN(5,6) THEN 1 ELSE 0 END" @{base=$Base}
if($destino -ne 1){throw 'Destino no autorizado'}
if((Leer "SELECT COUNT(*) FROM dbo.ASIENTO_CONTABLE WHERE id_empresa=@e AND tipo_origen=@tipo AND origen_id=@o AND es_vigente=1" @{e=$Empresa;o=$Operacion;tipo=$Tipo}) -ne 0){throw 'La fixture debe tener una compra verificada sin asiento vigente. No se alterará un asiento previo.'}
$script:total=0
function Afirmar($ok,[string]$texto){if(!$ok){throw $texto}}
function Version($id){$v=Leer 'SELECT version_fila FROM dbo.ASIENTO_CONTABLE WHERE id_asiento=@id AND id_empresa=@e' @{id=$id;e=$Empresa};return ,([byte[]]$v)}
function CrearFixture {
 $sql="DECLARE @id INT; EXEC dbo.GuardarAsientoContable @empresa=@e,@actor=@a,@diario=@d,@fecha=@f,@lineas=@l,@origen=@tipo,@origen_id=@o,@id_resultado=@id OUTPUT,@devolver=0; UPDATE dbo.ASIENTO_CONTABLE SET moneda_documento='CRC',tipo_cambio_historico=1 WHERE id_asiento=@id AND id_empresa=@e; SELECT @id;"
 [int](Leer $sql @{e=$Empresa;a=$Actor;d=$Diario;f=$Fecha;l=$Lineas;o=$Operacion;tipo=$Tipo})
}
function Accion($id,$accion,$version,$clave,[string]$lineas=$Lineas,[int]$diario=$Diario,[int]$actorActual=$Actor,[int]$empresaActual=$Empresa){
 Leer 'EXEC dbo.CambiarEstadoAsientoContable @empresa=@e,@actor=@a,@id=@id,@accion=@accion,@version=@v,@fecha_reversion=@f,@clave_operacion=@clave,@lineas_correccion=@l,@diario_correccion=@d' @{e=$empresaActual;a=$actorActual;id=$id;accion=$accion;v=$version;f=$Fecha;clave=$clave;l=$lineas;d=$diario}
}
function Limpiar($raiz){
 # Solo filas creadas por esta prueba y sus descendientes. Nunca altera el documento comercial.
 $sql=";WITH r AS(SELECT id_asiento FROM dbo.ASIENTO_CONTABLE WHERE id_asiento=@id AND id_empresa=@e UNION ALL SELECT a.id_asiento FROM dbo.ASIENTO_CONTABLE a JOIN r ON a.id_asiento_anterior=r.id_asiento OR a.id_asiento_revertido=r.id_asiento WHERE a.id_empresa=@e) SELECT DISTINCT id_asiento INTO #ids FROM r; BEGIN TRAN; DELETE FROM dbo.OPERACION_ASIENTO_CONTABLE WHERE id_asiento IN(SELECT id_asiento FROM #ids) OR id_resultado IN(SELECT id_asiento FROM #ids); DELETE FROM dbo.BITACORA WHERE id_empresa=@e AND tabla_afectada='ASIENTO_CONTABLE' AND registro_id IN(SELECT CONVERT(VARCHAR(100),id_asiento) FROM #ids); DELETE FROM dbo.DETALLE_ASIENTO WHERE id_asiento IN(SELECT id_asiento FROM #ids); UPDATE dbo.ASIENTO_CONTABLE SET id_asiento_anterior=NULL,id_asiento_revertido=NULL WHERE id_asiento IN(SELECT id_asiento FROM #ids); DELETE FROM dbo.ASIENTO_CONTABLE WHERE id_asiento IN(SELECT id_asiento FROM #ids); COMMIT;"
 [void](Leer $sql @{e=$Empresa;id=$raiz})
}
function Caso([string]$nombre,[scriptblock]$prueba){$id=CrearFixture;try{& $prueba $id;$script:total++;Write-Output ('OK '+$nombre)}finally{Limpiar $id}}
function Rechaza([int]$numero,[scriptblock]$operacion){$rechazo=$false;try{& $operacion|Out-Null}catch{if($_.Exception.GetBaseException().Number -ne $numero){throw};$rechazo=$true};Afirmar $rechazo ('Se esperaba SQL '+$numero)}
Caso 'duplicado efectivo de origen bloqueado' {param($id)
 Rechaza 51506 {CrearFixture}
}
Caso 'cancelación y reemplazo idempotente' {param($id)
 $v=Version $id;$clave=[guid]::NewGuid();$nuevo=Accion $id 'cancelar' $v $clave
 Afirmar ($nuevo -ne $id) 'No se generó reemplazo'
 Afirmar ((Accion $id 'cancelar' $v $clave) -eq $nuevo) 'El reintento no devolvió el mismo reemplazo'
 Afirmar ((Leer "SELECT COUNT(*) FROM dbo.ASIENTO_CONTABLE WHERE id_asiento=@id AND es_vigente=0 AND id_estado=(SELECT id_estado FROM dbo.ESTADO WHERE nombre_estado='Cancelado')" @{id=$id}) -eq 1) 'El original no quedó histórico y cancelado'
 Afirmar ((Leer "SELECT COUNT(*) FROM dbo.ASIENTO_CONTABLE WHERE id_asiento=@n AND id_asiento_anterior=@id AND es_vigente=1 AND moneda_documento='CRC' AND tipo_cambio_historico=1 AND id_estado=(SELECT id_estado FROM dbo.ESTADO WHERE nombre_estado='Borrador')" @{n=$nuevo;id=$id}) -eq 1) 'Reemplazo inválido'
}
Caso 'corrección atómica y moneda histórica' {param($id)
 [void](Accion $id 'contabilizar' (Version $id) ([guid]::NewGuid()))
 $nuevo=Accion $id 'corregir' (Version $id) ([guid]::NewGuid())
 Afirmar ((Leer "SELECT COUNT(*) FROM dbo.ASIENTO_CONTABLE WHERE (id_asiento=@n OR id_asiento_revertido=@id) AND moneda_documento='CRC' AND tipo_cambio_historico=1 AND id_estado=(SELECT id_estado FROM dbo.ESTADO WHERE nombre_estado='Contabilizado')" @{n=$nuevo;id=$id}) -eq 2) 'Reversión/corrección no son contabilizadas o pierden moneda'
 $control=Leer "SELECT TRY_CONVERT(INT,JSON_VALUE(conciliacion_origen,'$.cuentaControl')) FROM dbo.ASIENTO_CONTABLE WHERE id_asiento=@id" @{id=$nuevo}
 $esperado=($Lineas|ConvertFrom-Json|Measure-Object -Property haber -Sum).Sum
 Afirmar ((Leer 'SELECT SUM(l.haber-l.debe) FROM dbo.DETALLE_ASIENTO l JOIN dbo.ASIENTO_CONTABLE a ON a.id_asiento=l.id_asiento WHERE (a.id_asiento=@id OR a.id_asiento_anterior=@id OR a.id_asiento_revertido=@id) AND l.id_cuenta_contable=@control' @{id=$id;control=$control}) -eq $esperado) 'El neto no conserva la obligación'
 Rechaza 51507 {Accion $id 'corregir' (Version $id) ([guid]::NewGuid())}
 $reversion=Leer 'SELECT id_asiento FROM dbo.ASIENTO_CONTABLE WHERE id_asiento_revertido=@id' @{id=$id}
 Rechaza 51507 {Accion $reversion 'revertir' (Version $reversion) ([guid]::NewGuid())}
}
Caso 'balance válido pero total ajeno al origen' {param($id)
 $malObjeto=@($Lineas|ConvertFrom-Json);$malObjeto[0].debe=[decimal]$malObjeto[0].debe-1;$malObjeto[-1].haber=[decimal]$malObjeto[-1].haber-1;$mal=ConvertTo-Json -InputObject $malObjeto -Compress
 # Validar también el guardado del borrador, sin depender del estado de la acción.
 Rechaza 51502 {Leer 'EXEC dbo.GuardarAsientoContable @empresa=@e,@actor=@a,@id=@id,@diario=@d,@fecha=@f,@lineas=@l,@version=@v' @{e=$Empresa;a=$Actor;id=$id;d=$Diario;f=$Fecha;l=$mal;v=(Version $id)}}
}
Caso 'período cerrado impide contabilización y restaura la fixture' {param($id)
 $sql="BEGIN TRAN; UPDATE p SET id_estado=(SELECT id_estado FROM dbo.ESTADO WHERE nombre_estado='Cerrado') FROM dbo.PERIODO_CONTABLE p WHERE p.id_empresa=@e AND @f BETWEEN p.fecha_inicio AND p.fecha_fin; EXEC dbo.CambiarEstadoAsientoContable @empresa=@e,@actor=@a,@id=@id,@accion='contabilizar',@version=@v,@clave_operacion=@clave; ROLLBACK;"
 Rechaza 51505 {Leer $sql @{e=$Empresa;a=$Actor;id=$id;f=$Fecha;v=(Version $id);clave=[guid]::NewGuid()}}
 Afirmar ((Leer "SELECT COUNT(*) FROM dbo.PERIODO_CONTABLE p JOIN dbo.ESTADO e ON e.id_estado=p.id_estado WHERE p.id_empresa=@e AND @f BETWEEN p.fecha_inicio AND p.fecha_fin AND e.nombre_estado='Abierto'" @{e=$Empresa;f=$Fecha}) -eq 1) 'El rollback no restauró el período'
}
if($Tipo -eq 'Compra'){
Caso 'impuesto incorrecto pese a balance correcto' {param($id)
 $mal=$Lineas.Replace('100000','100001').Replace('13000','12999')
 Rechaza 51502 {Leer 'EXEC dbo.GuardarAsientoContable @empresa=@e,@actor=@a,@id=@id,@diario=@d,@fecha=@f,@lineas=@l,@version=@v' @{e=$Empresa;a=$Actor;id=$id;d=$Diario;f=$Fecha;l=$mal;v=(Version $id)}}
}
}
Caso 'actor inválido y empresa ajena' {param($id)
 Rechaza 51501 {Accion $id 'cancelar' (Version $id) ([guid]::NewGuid()) $Lineas $Diario -1}
 Rechaza 51501 {Accion $id 'cancelar' (Version $id) ([guid]::NewGuid()) $Lineas $Diario $Actor ($Empresa+100000)}
}
Caso 'versión obsoleta y clave repetida con otra acción' {param($id)
 Rechaza 51503 {Accion $id 'cancelar' ([byte[]]::new(8)) ([guid]::NewGuid())}
 $clave=[guid]::NewGuid();$v=Version $id;[void](Accion $id 'cancelar' $v $clave)
 Rechaza 51506 {Accion $id 'contabilizar' $v $clave}
}
Caso 'rollback si falla el reemplazo después de crear la reversión' {param($id)
 [void](Accion $id 'contabilizar' (Version $id) ([guid]::NewGuid()))
 Rechaza 51508 {Accion $id 'corregir' (Version $id) ([guid]::NewGuid()) $Lineas 2147483647}
 Afirmar ((Leer 'SELECT COUNT(*) FROM dbo.ASIENTO_CONTABLE WHERE id_asiento=@id AND es_vigente=1' @{id=$id}) -eq 1) 'Se alteró la vigencia pese al rollback'
 Afirmar ((Leer 'SELECT COUNT(*) FROM dbo.ASIENTO_CONTABLE WHERE id_asiento_revertido=@id OR id_asiento_anterior=@id' @{id=$id}) -eq 0) 'Quedó una corrección parcial'
}
Caso 'concurrencia del mismo reintento' {param($id)
 $v=Version $id;$clave=[guid]::NewGuid();$conexiones=@();$tareas=@()
 try{foreach($i in 1..2){$c=Conexion;$conexiones+=$c;$cmd=Comando $c 'EXEC dbo.CambiarEstadoAsientoContable @empresa=@e,@actor=@a,@id=@id,@accion=''cancelar'',@version=@v,@clave_operacion=@clave' @{e=$Empresa;a=$Actor;id=$id;v=$v;clave=$clave};$tareas+=,$cmd.ExecuteScalarAsync()}
 [Threading.Tasks.Task]::WhenAll([Threading.Tasks.Task[]]$tareas).GetAwaiter().GetResult()
 Afirmar ($tareas[0].Result -eq $tareas[1].Result) 'Los reintentos generaron resultados distintos'
 Afirmar ((Leer 'SELECT COUNT(*) FROM dbo.ASIENTO_CONTABLE WHERE id_asiento_anterior=@id' @{id=$id}) -eq 1) 'Se duplicó el reemplazo concurrente'
 }finally{foreach($c in $conexiones){$c.Dispose()}}
}

if($ActorAuxiliar -gt 0){
 Caso 'auxiliar no puede corregir contabilizados' {param($id)
  [void](Accion $id 'contabilizar' (Version $id) ([guid]::NewGuid()))
  Rechaza 51501 {Accion $id 'corregir' (Version $id) ([guid]::NewGuid()) $Lineas $Diario $ActorAuxiliar}
 }
}else{Write-Output 'PENDIENTE rol Auxiliar: indique ActorAuxiliar de la fixture aislada.'}
Write-Output ('TOTAL='+$script:total+'; base aislada '+$Base+'. Contadores de diario conservan los consecutivos consumidos; documentos comerciales intactos.')
