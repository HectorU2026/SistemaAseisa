-- Sólo lectura. No llama procedimientos ni corrige datos. Preparado, no ejecutado.
USE [ASEISA_BD];
SET NOCOUNT ON;
IF CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))<>N'JACP-DESKTOP130' OR DB_NAME()<>N'ASEISA_BD' OR DB_ID()<>5
 THROW 51000,'Instancia o base inesperada.',1;
SELECT @@SERVERNAME Instancia,DB_NAME() Base,DB_ID() IdBase;
-- Facturas efectivas de crédito sin obligación: revisar individualmente; no inferir saldos.
SELECT f.id_empresa,f.id_factura,f.numero_factura,f.id_venta,e.nombre_estado,f.moneda,f.total,f.saldo_pendiente
FROM dbo.FACTURA f JOIN dbo.ESTADO_FACTURA e ON e.id_estado_factura=f.id_estado_factura
JOIN dbo.VENTAS v ON v.id_venta=f.id_venta AND v.id_empresa=f.id_empresa
WHERE e.nombre_estado IN('Emitida','Pagada Parcial','Pagada')
AND TRIM(v.condicion_venta) COLLATE Latin1_General_CI_AI IN('Credito','02')
AND NOT EXISTS(SELECT 1 FROM dbo.CUENTA_POR_COBRAR c WHERE c.id_venta=f.id_venta);
-- Inconsistencias de importe/cliente/estado: jamás se sobrescriben al consultar.
SELECT f.id_empresa,f.id_factura,f.numero_factura,e.nombre_estado,c.id_cuenta_cobrar,
 f.total,c.monto_original,f.saldo_pendiente SaldoFactura,c.saldo_pendiente SaldoCxC,c.id_cliente ClienteCxC,v.id_cliente ClienteVenta
FROM dbo.CUENTA_POR_COBRAR c JOIN dbo.VENTAS v ON v.id_venta=c.id_venta
JOIN dbo.FACTURA f ON f.id_venta=v.id_venta JOIN dbo.ESTADO_FACTURA e ON e.id_estado_factura=f.id_estado_factura
WHERE f.id_empresa<>v.id_empresa OR c.id_cliente<>v.id_cliente OR f.total<>c.monto_original
OR f.saldo_pendiente<>c.saldo_pendiente OR c.saldo_pendiente<0
OR (e.nombre_estado IN('Pagada','Borrador','Inactiva','Anulada') AND c.saldo_pendiente>0);
SELECT id_venta,COUNT(*) Cuentas FROM dbo.CUENTA_POR_COBRAR GROUP BY id_venta HAVING COUNT(*)>1;
SELECT id_venta,COUNT(*) Facturas FROM dbo.FACTURA GROUP BY id_venta HAVING COUNT(*)>1;
SELECT c.id_cuenta_cobrar,v.id_empresa EmpresaVenta,cl.id_empresa EmpresaCliente
FROM dbo.CUENTA_POR_COBRAR c JOIN dbo.VENTAS v ON v.id_venta=c.id_venta JOIN dbo.CLIENTE cl ON cl.id_cliente=c.id_cliente
WHERE cl.id_empresa<>v.id_empresa;
-- El catálogo nuevo es sólo descriptivo; no es la FK de CUENTA_POR_COBRAR.
SELECT OBJECT_ID('dbo.ESTADO_CUENTA_POR_COBRAR','U') TablaDescriptivaInstalada;
