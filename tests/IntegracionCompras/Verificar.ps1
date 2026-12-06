param(
 [Parameter(Mandatory)][string]$Manifiesto,
 [switch]$AutorizarEscriturasAisladas,
 [switch]$ProbarConcurrencia
)
# NO EJECUTADO durante la implementación. Requiere fixture ficticia previamente autorizada.
# Casos normales revierten su transacción. Concurrencia conserva SOLO su fixture reservada.
$ErrorActionPreference='Stop'
if(-not $AutorizarEscriturasAisladas){throw 'Falta autorización explícita para la base aislada.'}
$m=Get-Content -LiteralPath $Manifiesto -Raw|ConvertFrom-Json
if($m.Base -cne 'ASEISA_Contabilidad_Pruebas' -or $m.Instancia -cne 'JACP-DESKTOP130' -or -not $m.Ejecucion){throw 'Destino o manifiesto inválido.'}
$cadena='Server=localhost;Database=ASEISA_Contabilidad_Pruebas;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Application Name=ASEISA Integracion Compras Aislada'
$script:conexion=[System.Data.SqlClient.SqlConnection]::new($cadena);$script:conexion.Open();$script:tx=$null
function Comando($sql,$parametros=@{}){
 $q=$script:conexion.CreateCommand();$q.CommandText=$sql;$q.CommandTimeout=45
 if($script:tx -and $script:tx.Connection){$q.Transaction=$script:tx}
 foreach($k in $parametros.Keys){[void]$q.Parameters.AddWithValue('@'+$k,$parametros[$k])};return $q
}
function Escalar($sql,$p=@{}){$q=Comando $sql $p;try{return $q.ExecuteScalar()}finally{$q.Dispose()}}
function Afirmar($ok,$nombre){if(-not $ok){throw "Falló: $nombre"};Write-Output "OK $nombre"}
function Parametros($f){return @{empresa=[int]$f.Empresa;actor=[int]$f.Actor;orden=[int]$f.Orden;producto=[int]$f.Producto;bodega=[int]$f.Bodega;contacto=[int]$f.Contacto;proveedor=[int]$f.Proveedor;termino=[int]$f.Termino;fecha=[datetime]$f.Fecha;numero=[string]$f.Numero}}
function Recibir($f,[decimal]$cantidad,[guid]$clave,[string]$estado='Listo'){$p=Parametros $f;$p.cantidad=$cantidad;$p.clave=$clave;$p.estado=$estado;return Escalar "EXEC dbo.RegistrarIngresoProducto @id_empresa=@empresa,@id_producto=@producto,@id_bodega=@bodega,@id_usuario=@actor,@id_contacto=@contacto,@fecha_entrega=@fecha,@tipo_operacion='recepcion',@cantidad=@cantidad,@estado=@estado,@id_orden_compra=@orden,@clave_operacion=@clave" $p}
$sqlFactura='EXEC dbo.RegistrarFacturaCompraManual @id_orden_compra=@orden,@id_empresa=@empresa,@id_proveedor=@proveedor,@id_usuario=@actor,@fecha_factura=@fecha,@id_termino_pago=@termino,@numero_factura_proveedor=@numero'
function Facturar($f){$q=Comando $sqlFactura (Parametros $f);try{$d=[System.Data.DataTable]::new();$rd=$q.ExecuteReader();try{$d.Load($rd)}finally{$rd.Dispose()};return ,$d}finally{$q.Dispose()}}
function Cantidad($f){return [decimal](Escalar 'SELECT cantidad FROM dbo.DETALLE_ORDEN_COMPRA WHERE id_orden_compra=@orden AND id_producto=@producto' (Parametros $f))}
function Completar($f){Afirmar ((Recibir $f (Cantidad $f) ([guid]::NewGuid())) -eq 1) 'Recepción efectiva de fixture'}
function EsperarError([int]$numero,[scriptblock]$accion){$real=0;try{& $accion|Out-Null}catch{$e=$_.Exception;while($e){if($e -is [System.Data.SqlClient.SqlException]){$real=$e.Number;break};$e=$e.InnerException};if($real -eq 0){throw}};Afirmar ($real -eq $numero) "Error controlado $numero"}
function Caso($nombre,[scriptblock]$accion){$script:tx=$script:conexion.BeginTransaction();try{& $accion;Write-Output "APROBADO $nombre"}finally{try{if($script:tx.Connection){$script:tx.Rollback()}}finally{$script:tx.Dispose();$script:tx=$null}}}
try{
 Afirmar ((Escalar "SELECT CASE WHEN @@SERVERNAME='JACP-DESKTOP130' AND DB_NAME()='ASEISA_Contabilidad_Pruebas' AND DB_ID() NOT IN(5,6) THEN 1 ELSE 0 END") -eq 1) 'Instancia y base aislada'
 foreach($f in @($m.Credito,$m.Contado,$m.Cerrado,$m.SinConfiguracion,$m.Concurrente)){
  if(-not $f){throw 'Falta fixture requerida'};$p=Parametros $f
  Afirmar ((Escalar "SELECT COUNT(*) FROM dbo.ORDEN_COMPRA o JOIN dbo.USUARIO u ON u.id_usuario=@actor AND u.id_empresa=o.id_empresa JOIN dbo.PROVEEDOR pr ON pr.id_proveedor=o.id_proveedor WHERE o.id_orden_compra=@orden AND o.id_empresa=@empresa AND o.id_proveedor=@proveedor AND u.correo LIKE '%@example.invalid' AND pr.correo LIKE '%@example.invalid' AND (SELECT COUNT(*) FROM dbo.DETALLE_ORDEN_COMPRA WHERE id_orden_compra=@orden)=1 AND NOT EXISTS(SELECT 1 FROM dbo.INGRESO_PRODUCTO WHERE id_orden_compra=@orden) AND NOT EXISTS(SELECT 1 FROM dbo.CUENTA_POR_PAGAR WHERE id_orden_compra=@orden)" $p) -eq 1) 'Fixture sintética nueva sin obligaciones ni recepciones'
 }
 Afirmar ($m.Credito.Empresa -ne $m.SinConfiguracion.Empresa) 'Empresas de fixture diferentes'
 Afirmar ((Cantidad $m.Credito) -ge 2) 'Fixture con cantidad suficiente para recepción parcial'
 Caso 'Recepción parcial y completa' {
  $f=$m.Credito;$n=Cantidad $f;$mitad=[decimal]::Floor($n/2);Afirmar ((Recibir $f $mitad ([guid]::NewGuid())) -eq 1) 'Recepción parcial'
  Afirmar ((Escalar 'SELECT CONVERT(INT,dbo.CompraRecepcionCompleta(@empresa,@orden))' (Parametros $f)) -eq 0) 'Aún incompleta'
  Afirmar ((Recibir $f ($n-$mitad) ([guid]::NewGuid())) -eq 1) 'Recepción restante'
  Afirmar ((Escalar 'SELECT CONVERT(INT,dbo.CompraRecepcionCompleta(@empresa,@orden))' (Parametros $f)) -eq 1) 'Completa verificada'
 }
 Caso 'Borrador no acredita recepción' {
  $f=$m.Credito;Afirmar ((Recibir $f 1 ([guid]::NewGuid()) 'Borrador') -eq 1) 'Borrador vinculado'
  Afirmar ((Escalar 'SELECT CONVERT(INT,dbo.CompraRecepcionCompleta(@empresa,@orden))' (Parametros $f)) -eq 0) 'Borrador no completa la orden'
  Afirmar ((Escalar 'SELECT COUNT(*) FROM dbo.MOVIMIENTO_INVENTARIO WHERE documento_origen IN(SELECT CONVERT(VARCHAR(100),id_ingreso_producto) FROM dbo.INGRESO_PRODUCTO WHERE id_orden_compra=@orden)' (Parametros $f)) -eq 0) 'Borrador no genera movimiento'
 }
 Caso 'Recepción duplicada e intento alterado' {
  $f=$m.Credito;$k=[guid]::NewGuid();Afirmar ((Recibir $f 1 $k) -eq 1) 'Primer registro';Afirmar ((Recibir $f 1 $k) -eq 1) 'Reintento idempotente'
  Afirmar ((Escalar 'SELECT COUNT(*) FROM dbo.INGRESO_PRODUCTO WHERE id_orden_compra=@orden' (Parametros $f)) -eq 1) 'Una recepción'
  Afirmar ((Recibir $f 2 $k) -eq 15) 'Clave reutilizada con otros datos rechazada'
 }
 Caso 'Cantidad superior' {$f=$m.Credito;Afirmar ((Recibir $f ((Cantidad $f)+1) ([guid]::NewGuid())) -eq 16) 'Cantidad superior rechazada'}
 Caso 'Factura sin recepción completa' {EsperarError 51225 {Facturar $m.Credito}}
 Caso 'Contado bloqueado' {Completar $m.Contado;EsperarError 51224 {Facturar $m.Contado}}
 Caso 'Crédito, documento, obligación, asiento y duplicados' {
  $f=$m.Credito;Completar $f;$d=Facturar $f;$otra=Facturar $f
  Afirmar ($d.Rows.Count -eq 1 -and $d.Rows[0].IdFacturaProveedor -eq $otra.Rows[0].IdFacturaProveedor) 'Misma factura en reintento'
  Afirmar ((Escalar "SELECT COUNT(*) FROM dbo.FACTURA_PROVEEDOR f JOIN dbo.CUENTA_POR_PAGAR cp ON cp.id_cuenta_pagar=f.id_cuenta_pagar JOIN dbo.ASIENTO_CONTABLE a ON a.id_asiento=f.id_asiento JOIN dbo.ESTADO e ON e.id_estado=a.id_estado WHERE f.id_orden_compra=@orden AND f.id_empresa=@empresa AND e.nombre_estado='Borrador' AND a.total_debe=a.total_haber AND a.total_haber=f.total AND cp.monto_original=f.total AND f.fecha_vencimiento=DATEADD(DAY,f.dias_credito,f.fecha_factura)" (Parametros $f)) -eq 1) 'Consulta coherente de los tres registros'
  Afirmar ((Escalar 'SELECT COUNT(*) FROM dbo.DETALLE_FACTURA_PROVEEDOR d JOIN dbo.FACTURA_PROVEEDOR f ON f.id_factura_proveedor=d.id_factura_proveedor JOIN dbo.DETALLE_ORDEN_COMPRA oc ON oc.id_orden_compra=f.id_orden_compra AND oc.id_producto=d.id_producto WHERE f.id_orden_compra=@orden AND d.costo_unitario=oc.precio_unitario AND ISNULL(d.impuesto,0)=ISNULL(oc.impuesto,0)' (Parametros $f)) -eq 1) 'Valores históricos conservados'
 }
 Caso 'Período cerrado y rollback' {$f=$m.Cerrado;Completar $f;EsperarError 51505 {Facturar $f};Afirmar ((Escalar 'SELECT COUNT(*) FROM dbo.CUENTA_POR_PAGAR WHERE id_orden_compra=@orden' (Parametros $f)) -eq 0) 'Sin obligación parcial'}
 Caso 'Configuración incompleta y fallo contable atómico' {
  $f=$m.SinConfiguracion;Completar $f;EsperarError 51508 {Facturar $f}
  Afirmar ((Escalar 'SELECT COUNT(*) FROM dbo.CUENTA_POR_PAGAR WHERE id_orden_compra=@orden' (Parametros $f)) -eq 0) 'Obligación revertida'
  Afirmar ((Escalar 'SELECT COUNT(*) FROM dbo.ASIENTO_CONTABLE WHERE id_empresa=@empresa AND tipo_origen=''Compra'' AND origen_id=@orden' (Parametros $f)) -eq 0) 'Sin asiento parcial'
 }
 Caso 'Aislamiento empresarial' {
  $f=$m.Credito.PSObject.Copy();$f.Empresa=$m.SinConfiguracion.Empresa;$f.Actor=$m.SinConfiguracion.Actor
  Afirmar ((Recibir $f 1 ([guid]::NewGuid())) -eq 14) 'Recepción ajena rechazada';EsperarError 51209 {Facturar $f}
 }
 if($ProbarConcurrencia){
  # Este caso sí confirma escrituras en la fixture Concurrente dedicada. No utiliza datos ajenos.
  $f=$m.Concurrente;Completar $f;$c2=[System.Data.SqlClient.SqlConnection]::new($cadena);$c2.Open();$q1=Comando $sqlFactura (Parametros $f);$q2=$c2.CreateCommand();$q2.CommandText=$sqlFactura;$q2.CommandTimeout=45
  foreach($k in (Parametros $f).Keys){[void]$q2.Parameters.AddWithValue('@'+$k,(Parametros $f)[$k])}
  try{$t1=$q1.ExecuteReaderAsync();$t2=$q2.ExecuteReaderAsync();$r1=$t1.GetAwaiter().GetResult();$r2=$t2.GetAwaiter().GetResult();[void]$r1.Read();[void]$r2.Read();Afirmar ($r1['IdFacturaProveedor'] -eq $r2['IdFacturaProveedor']) 'Facturación concurrente idempotente';$r1.Dispose();$r2.Dispose();Afirmar ((Escalar 'SELECT COUNT(*) FROM dbo.FACTURA_PROVEEDOR WHERE id_orden_compra=@orden' (Parametros $f)) -eq 1) 'Un documento tras concurrencia';Afirmar ((Escalar 'SELECT COUNT(*) FROM dbo.CUENTA_POR_PAGAR WHERE id_orden_compra=@orden' (Parametros $f)) -eq 1) 'Una obligación tras concurrencia';Afirmar ((Escalar "SELECT COUNT(*) FROM dbo.ASIENTO_CONTABLE WHERE id_empresa=@empresa AND tipo_origen='Compra' AND origen_id=@orden" (Parametros $f)) -eq 1) 'Un asiento tras concurrencia'}finally{$q1.Dispose();$q2.Dispose();$c2.Dispose()}
  Write-Output "Fixture concurrente conservada: ejecución $($m.Ejecucion), orden $($f.Orden). No se eliminaron registros."
 }else{Write-Output 'PENDIENTE: caso concurrente; requiere -ProbarConcurrencia y autorización para conservar su fixture.'}
}finally{$script:conexion.Dispose()}
