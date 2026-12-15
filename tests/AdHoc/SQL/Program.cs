using Dapper;using Microsoft.Data.SqlClient;using Abstracciones.Modelos;using Abstracciones.Interfaces.DA;using System.Text.RegularExpressions;
var sb=new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("ASEISA_ADHOC_SQL"));
if(!sb.IntegratedSecurity||!Regex.IsMatch(sb.DataSource,@"^\(localdb\)\\ASEISA_AdHoc_Test_\d{14}$")||!Regex.IsMatch(sb.InitialCatalog,@"^ASEISA_AdHoc_Pruebas_\d{14}$")||sb.PersistSecurityInfo)throw new Exception("Destino sintético rechazado");
using var c=new SqlConnection(sb.ConnectionString);await c.OpenAsync();if(await c.ExecuteScalarAsync<int>("SELECT CONVERT(int,SERVERPROPERTY('IsLocalDB'))")!=1)throw new Exception("Sólo LocalDB");
if(args.Contains("--scripts")){
 int checks=0;void Caso(bool v,string m){if(!v)throw new Exception(m);checks++;Console.WriteLine("OK script "+m);}
 string Adaptar(string texto,bool aprobar){
  texto=Regex.Replace(texto,@"IF DB_NAME\(\)[\s\S]*?THROW 51920,'Destino inesperado[^;]*;","IF DB_NAME()<>N'"+sb.InitialCatalog+"' OR CONVERT(int,SERVERPROPERTY('IsLocalDB'))<>1 THROW 51920,'Destino sintético inesperado.',1;",RegexOptions.None,TimeSpan.FromSeconds(1));
  return aprobar?texto.Replace("DECLARE @aprobar bit=0;","DECLARE @aprobar bit=1;"):texto;
 }
 async Task<string> Huella()=>await c.ExecuteScalarAsync<string>("SELECT CONCAT((SELECT COUNT(*) FROM dbo.FACTURA),'/',(SELECT SUM(total) FROM dbo.FACTURA),'/',(SELECT COUNT(*) FROM dbo.DETALLE_FACTURA),'/',(SELECT COUNT(*) FROM dbo.DICCIONARIO_DATOS))");
 var original=await File.ReadAllTextAsync("scripts/AdHoc-ActualizarRelaciones.sql");var revertir=await File.ReadAllTextAsync("scripts/AdHoc-RevertirRelaciones.sql");var huella=await Huella();
 try{await c.ExecuteAsync(original);throw new Exception("guardia");}catch(SqlException e)when(e.Number==51920){Caso(true,"destino real bloqueado en LocalDB");}
 await c.ExecuteAsync(Adaptar(original,false));Caso(await Huella()==huella,"aprobación desactivada no cambia datos");
 await c.ExecuteAsync(Adaptar(original,true));await c.ExecuteAsync(Adaptar(original,true));Caso(await Huella()==huella,"actualización idempotente conserva datos");
 var definicion=await c.ExecuteScalarAsync<string>("SELECT OBJECT_DEFINITION(OBJECT_ID('dbo.ObtenerReporteAdHoc'))");
 try{await c.ExecuteAsync(Adaptar(revertir,true).Replace(" COMMIT TRANSACTION;"," THROW 51921,'Fallo sintético',1; COMMIT TRANSACTION;"));throw new Exception("rollback");}catch(SqlException e)when(e.Number==51921){Caso(await c.ExecuteScalarAsync<string>("SELECT OBJECT_DEFINITION(OBJECT_ID('dbo.ObtenerReporteAdHoc'))")==definicion,"fallo DDL revierte toda la transacción");}
 await c.ExecuteAsync(Adaptar(revertir,true));Caso(await c.ExecuteScalarAsync<int>("SELECT CASE WHEN COL_LENGTH('dbo.VW_AdHoc_Facturas','AdHocId1') IS NULL THEN 1 ELSE 0 END")==1,"reversión restaura esquema anterior");
 await c.ExecuteAsync(Adaptar(original,true));Caso(await Huella()==huella,"reaplicación conserva factura, líneas y diccionario");
 Caso(await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.DICCIONARIO_DATOS WHERE columna LIKE 'AdHoc%'")==0,"claves ocultas no se incorporan al catálogo");
 Console.WriteLine("TOTAL="+checks);return;
}
if(await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.EMPRESA")!=0)throw new Exception("Se exige base LocalDB nueva y vacía");
var fixture=(await File.ReadAllTextAsync("tests/CircuitoCobros/Fixture.sql")).Replace("ASEISA[_]Cobros[_]Pruebas[_]%","ASEISA[_]AdHoc[_]Pruebas[_]%");await c.ExecuteAsync(fixture);
await c.ExecuteAsync("""
DECLARE @a int=(SELECT id_estado FROM dbo.ESTADO WHERE nombre_estado='Activo');
UPDATE dbo.FACTURA SET saldo_pendiente=0,id_estado_factura=(SELECT id_estado_factura FROM dbo.ESTADO_FACTURA WHERE nombre_estado='Pagada');
UPDATE dbo.CUENTA_POR_COBRAR SET saldo_pendiente=0;
INSERT dbo.PRODUCTO(id_empresa,codigo,nombre,tipo_producto,precio_venta,inventariable,id_estado,politica_facturacion,porcentaje_impuesto_venta,porcentaje_impuesto_compra,tiempo_entrega,id_cuenta_ingreso,id_cuenta_gasto)
VALUES(1,'MOUSE','Mouse sintético','bienes',15000,1,@a,'cantidad ordenada',13,13,1,4,7);
UPDATE dbo.PRODUCTO SET nombre='Teclado sintético' WHERE id_producto=1;
INSERT dbo.DETALLE_FACTURA(id_factura,id_producto,cantidad,precio_unitario,porcentaje_descuento,porcentaje_impuesto,subtotal)VALUES(1,1,2,25000,0,13,50000),(1,2,3,15000,NULL,13,45000);
INSERT dbo.ORDEN_COMPRA(id_empresa,id_proveedor,id_usuario_solicitante,numero_orden,fecha_emision,subtotal,impuesto,total,id_estado)VALUES(1,1,1,'OC-SINT','20261208',75000,9750,84750,@a);
INSERT dbo.CUENTA_POR_PAGAR(id_orden_compra,id_proveedor,fecha_emision,fecha_vencimiento,monto_original,saldo_pendiente,id_estado)VALUES(1,1,'20261208','20270107',84750,84750,@a);
INSERT dbo.BODEGA(id_empresa,codigo,nombre,id_estado)VALUES(1,'B1','Bodega sintética',@a);
INSERT dbo.EXISTENCIA(id_producto,id_bodega,cantidad_disponible,cantidad_reservada,costo_promedio)VALUES(1,1,23,0,15000),(2,1,27,0,8000);
INSERT dbo.MOVIMIENTO_INVENTARIO(id_producto,id_bodega,id_usuario,fecha_movimiento,tipo_movimiento,cantidad,costo_unitario,id_estado)VALUES(1,1,1,'20261208','Ingreso',5,15000,@a);
DECLARE @fuentes TABLE(vista sysname,modulo varchar(50));
INSERT @fuentes VALUES('VW_AdHoc_Asientos','Contabilidad'),('VW_AdHoc_Compras','Compras'),('VW_AdHoc_CuentasPorCobrar','Finanzas'),('VW_AdHoc_CuentasPorPagar','Finanzas'),('VW_AdHoc_DetalleFacturas','Ventas'),('VW_AdHoc_Facturas','Ventas'),('VW_AdHoc_Inventario','Inventario'),('VW_AdHoc_MovimientosInventario','Inventario'),('VW_AdHoc_Ventas','Ventas');
INSERT dbo.DICCIONARIO_DATOS(vista,columna,nombre_amigable,tipo_dato,es_medida,modulo,llave)
SELECT v.vista,col.name,col.name,t.name,0,v.modulo,NULL FROM @fuentes v JOIN sys.columns col ON col.object_id=OBJECT_ID('dbo.'+v.vista) JOIN sys.types t ON t.user_type_id=col.user_type_id WHERE col.name NOT IN('IdEmpresa','id_empresa') AND col.name NOT LIKE 'AdHoc%';
""");
int n=0;void Check(bool ok,string m){if(!ok)throw new Exception(m);Console.WriteLine("OK SQL "+m);n++;}
var repo=new Repo(c);var da=new DA.ReportesDA(repo);var flujo=new Flujo.ReportesFlujo(da);var dic=await da.ObtenerDiccionarioAsync();Check(dic.Sum(v=>v.Columnas.Count)==106,"106 columnas públicas, sin claves técnicas");
AdHocRequest Req(params (string vista,string campo)[] cols)=>new(){Columnas=cols.Select(x=>new AdHocColumnaRequest{Vista="VW_AdHoc_"+x.vista,Columna=x.campo}).ToList()};
foreach(var v in dic){var q=Req((v.Vista.Replace("VW_AdHoc_",""),v.Columnas[0].Columna));Check((await flujo.EjecutarReporteAsync(1,q)).Count>0,"origen individual "+v.Vista);}
var a=Req(("Facturas","NumeroFactura"),("Facturas","Cliente"),("Facturas","Total"),("DetalleFacturas","Producto"),("DetalleFacturas","Cantidad"),("DetalleFacturas","PrecioUnitario"));var rows=await flujo.EjecutarReporteAsync(1,a);Check(rows.Count==2,"caso A: dos líneas");Check(rows.Sum(x=>Convert.ToDecimal(x["Cantidad"])*Convert.ToDecimal(x["PrecioUnitario"]))==95000,"subtotal de líneas 95000");Check(rows.All(x=>Convert.ToDecimal(x["Total"])==107350),"encabezado repetido sin alteración");
var b=Req(("Facturas","NumeroFactura"),("Facturas","SaldoPendiente"),("Facturas","Estado"),("Ventas","Vendedor"),("Ventas","Subtotal"),("Ventas","Total"));var rb=await flujo.EjecutarReporteAsync(1,b);Check(rb.Count==1&&Convert.ToDecimal(rb[0]["SaldoPendiente"])==0&&rb[0]["Estado"].ToString()=="Pagada"&&Convert.ToDecimal(rb[0]["Total"])==107350,"caso B: factura pagada, saldo cero y total 107350");
Check((await flujo.EjecutarReporteAsync(2,a)).Count==0,"aislamiento del caso A");Check((await flujo.EjecutarReporteAsync(2,b)).Count==0,"aislamiento del caso B");
var antes=await flujo.EjecutarReporteAsync(1,a);var despues=await flujo.EjecutarReporteAsync(1,a);Check(System.Text.Json.JsonSerializer.Serialize(antes)==System.Text.Json.JsonSerializer.Serialize(despues),"orden reproducible");
a.Limite=1;var limitado=await flujo.EjecutarReporteAsync(1,a);Check(limitado.Count==1&&a.Truncado,"límite y truncamiento por fila adicional");a.Limite=2;Check((await flujo.EjecutarReporteAsync(1,a)).Count==2&&!a.Truncado,"límite exacto sin falso truncamiento");a.Limite=1000;
await c.ExecuteAsync("""
INSERT dbo.FACTURA(id_venta,id_empresa,id_usuario,id_estado_factura,numero_factura,fecha_emision,moneda,tipo_cambio,subtotal,impuesto,descuento,total,saldo_pendiente,fecha_vencimiento)
SELECT id_venta,id_empresa,id_usuario,id_estado_factura,'FAC-SINT-2',fecha_emision,moneda,tipo_cambio,subtotal,impuesto,descuento,total,0,fecha_vencimiento FROM dbo.FACTURA WHERE id_factura=1;
INSERT dbo.DETALLE_FACTURA(id_factura,id_producto,cantidad,precio_unitario,porcentaje_impuesto,subtotal)VALUES(2,1,2,25000,13,50000);
""");
Check((await flujo.EjecutarReporteAsync(1,b)).Count==2,"varias facturas por venta sin producto cartesiano");Check((await flujo.EjecutarReporteAsync(1,a)).Count==3,"producto repetido en facturas distintas conserva cada línea");
try{await c.ExecuteAsync("INSERT dbo.DETALLE_FACTURA(id_factura,id_producto,cantidad,precio_unitario,subtotal)VALUES(1,1,1,1,1)");throw new Exception("PK omitida");}catch(SqlException e)when(e.Number is 2627 or 2601){Check(true,"PK actual no permite mismo producto dos veces en una factura");}
foreach(var q in new[]{Req(("Facturas","Total"),("Ventas","Total"),("DetalleFacturas","Cantidad")),Req(("Inventario","Producto"),("MovimientosInventario","Cantidad"))}){try{await flujo.EjecutarReporteAsync(1,q);throw new Exception("join");}catch(ValidacionAdHocException e){Check(e.Codigo=="ADHOC_RELACION","combinación no aprobada rechazada");}}
Check((await flujo.EjecutarReporteAsync(1,Req(("DetalleFacturas","PorcentajeDescuento")))).Any(x=>x["PorcentajeDescuento"] is null),"nulos permitidos conservados");
Check((await flujo.EjecutarReporteAsync(1,Req(("Facturas","Estado"),("Ventas","Estado"))))[0].Count==2,"colisiones desambiguadas por fuente");
Console.WriteLine("AUTENTICACION=LocalDB integrada; no acredita autenticación SQL de Azure");Console.WriteLine("TOTAL="+n);
sealed class Repo(SqlConnection c):IRepositorioDapper{public SqlConnection ObtenerRepositorio()=>c;}
