-- PRUEBA PREPARADA, NO EJECUTADA. Exclusivamente en copia aislada autorizada.
-- Requiere instalar los procedimientos actualizados en la copia, mantener FAC-000001
-- emitida por 33900 sin abonos, configuración y período abierto. Nunca contra la base habitual.
USE [ASEISA_Contabilidad_Pruebas];
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))<>N'JACP-DESKTOP130'
    OR DB_NAME()<>N'ASEISA_Contabilidad_Pruebas' OR DB_ID() IN(5,6)
    THROW 51000,'Destino no autorizado para pruebas con escrituras.',1;
IF @@TRANCOUNT<>0 THROW 51000,'La prueba requiere una conexión sin transacciones previas.',1;
DECLARE @actor INT=NULL; -- ID empresarial vigente autorizado en la copia.
IF @actor IS NULL THROW 51000,'Indique el actor sintético autorizado.',1;
IF NOT EXISTS(SELECT 1 FROM dbo.FACTURA WHERE id_factura=1 AND id_empresa=1 AND numero_factura='FAC-000001' AND total=33900 AND saldo_pendiente=33900)
    THROW 51000,'La fixture esperada no está disponible.',1;
BEGIN TRY
 BEGIN TRANSACTION;
 DECLARE @id INT,@repetido INT,@clave UNIQUEIDENTIFIER=NEWID(),@ultimo UNIQUEIDENTIFIER=NEWID(),@asientos INT;
 SELECT @asientos=COUNT(*) FROM dbo.ASIENTO_CONTABLE WHERE id_empresa=1 AND tipo_origen='Factura' AND numero_asiento='AST-FAC-1';
 EXEC dbo.AsegurarCuentaPorCobrarFactura 1,1,@actor,@id OUTPUT;
 EXEC dbo.AsegurarCuentaPorCobrarFactura 1,1,@actor,@repetido OUTPUT;
 IF @id IS NULL OR @id<>@repetido OR (SELECT COUNT(*) FROM dbo.CUENTA_POR_COBRAR WHERE id_venta=1)<>1
     THROW 51000,'Falla creación idempotente de CxC.',1;
 EXEC dbo.RegistrarPagoFactura @id_factura=1,@id_empresa=1,@monto=10000,@metodo_pago='Efectivo',@id_usuario=@actor,@clave_operacion=@clave;
 IF @@TRANCOUNT<>1 THROW 51000,'El procedimiento canceló la transacción de prueba.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.FACTURA f JOIN dbo.CUENTA_POR_COBRAR c ON c.id_venta=f.id_venta
     JOIN dbo.ESTADO_FACTURA e ON e.id_estado_factura=f.id_estado_factura
     WHERE f.id_factura=1 AND f.id_empresa=1 AND f.saldo_pendiente=23900 AND c.saldo_pendiente=23900 AND e.nombre_estado='Emitida')
     THROW 51000,'Falla sincronización del abono parcial.',1;
 EXEC dbo.RegistrarPagoFactura @id_factura=1,@id_empresa=1,@monto=10000,@metodo_pago='Efectivo',@id_usuario=@actor,@clave_operacion=@clave;
 IF (SELECT COUNT(*) FROM dbo.PAGO_CLIENTE WHERE clave_operacion=@clave)<>1
     THROW 51000,'Se duplicó el cobro reintentado.',1;
 IF (SELECT COUNT(*) FROM dbo.ASIENTO_CONTABLE a JOIN dbo.PAGO_CLIENTE p ON p.id_pago_cliente=a.origen_id
     JOIN dbo.ESTADO e ON e.id_estado=a.id_estado WHERE a.id_empresa=1 AND a.tipo_origen='CobroVenta'
     AND p.clave_operacion=@clave AND e.nombre_estado='Borrador' AND a.total_debe=10000 AND a.total_haber=10000)<>1
     THROW 51000,'No existe un único asiento de cobro cuadrado en borrador.',1;
 EXEC dbo.RegistrarPagoFactura @id_factura=1,@id_empresa=1,@monto=23900,@metodo_pago='Efectivo',@id_usuario=@actor,@clave_operacion=@ultimo;
 IF @@TRANCOUNT<>1 THROW 51000,'El procedimiento canceló la transacción de prueba.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.FACTURA f JOIN dbo.CUENTA_POR_COBRAR c ON c.id_venta=f.id_venta
     JOIN dbo.ESTADO_FACTURA e ON e.id_estado_factura=f.id_estado_factura
     WHERE f.id_factura=1 AND f.saldo_pendiente=0 AND c.saldo_pendiente=0 AND e.nombre_estado='Pagada')
     THROW 51000,'Falla cancelación total de la factura.',1;
 IF (SELECT COUNT(*) FROM dbo.ASIENTO_CONTABLE WHERE id_empresa=1 AND tipo_origen='Factura' AND numero_asiento='AST-FAC-1')<>@asientos
     THROW 51000,'Se duplicó el reconocimiento de la venta.',1;
 ROLLBACK TRANSACTION;
 SELECT 'Prueba finalizada; transacción revertida' Resultado;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;
-- Pendientes en conexiones independientes: confirmación original con XML/rowversion,
-- cobros simultáneos por ambas rutas, empresa ajena, período cerrado, catálogo ausente,
-- cobro mayor al saldo, falla del generador (debe revertir pago, banco y ambos saldos),
-- y cobro por Bancos con su cuenta bancaria de prueba. No se ejecutan aquí.

-- Comprobación opcional de la ruta Bancos, siempre revertida.
DECLARE @banco_prueba INT=NULL; -- Seleccione una cuenta activa de empresa 1 EN LA COPIA.
IF @banco_prueba IS NOT NULL
BEGIN
 BEGIN TRY
  BEGIN TRANSACTION;
  DECLARE @cxc_banco INT,@clave_banco UNIQUEIDENTIFIER=NEWID(),@saldo_banco DECIMAL(18,2),@fecha_banco DATETIME2='2026-12-04T15:00:00';
  SELECT @saldo_banco=b.saldo_actual FROM dbo.CUENTA_BANCARIA b
      JOIN dbo.ESTADO e ON e.id_estado=b.id_estado
      WHERE b.id_cuenta_bancaria=@banco_prueba AND b.id_empresa=1 AND e.nombre_estado='Activo';
  IF @saldo_banco IS NULL THROW 51000,'Seleccione una cuenta bancaria activa de prueba.',1;
  EXEC dbo.AsegurarCuentaPorCobrarFactura 1,1,@actor,@cxc_banco OUTPUT;
  EXEC dbo.RegistrarPagoCliente @id_empresa=1,@id_usuario=@actor,@id_cuenta_cobrar=@cxc_banco,
      @id_cuenta_bancaria=@banco_prueba,@fecha_pago=@fecha_banco,@monto=10000,
      @metodo_pago='Transferencia',@referencia='PRUEBA-CXC',@id_estado=0,@clave_operacion=@clave_banco;
  IF @@TRANCOUNT<>1 THROW 51000,'El cobro bancario canceló la transacción de prueba.',1;
  EXEC dbo.RegistrarPagoCliente @id_empresa=1,@id_usuario=@actor,@id_cuenta_cobrar=@cxc_banco,
      @id_cuenta_bancaria=@banco_prueba,@fecha_pago=@fecha_banco,@monto=10000,
      @metodo_pago='Transferencia',@referencia='PRUEBA-CXC',@id_estado=0,@clave_operacion=@clave_banco;
  IF (SELECT COUNT(*) FROM dbo.PAGO_CLIENTE WHERE clave_operacion=@clave_banco)<>1
      THROW 51000,'Se duplicó el cobro bancario.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.FACTURA f JOIN dbo.CUENTA_POR_COBRAR c ON c.id_venta=f.id_venta
      JOIN dbo.ESTADO_FACTURA e ON e.id_estado_factura=f.id_estado_factura
      WHERE f.id_factura=1 AND f.id_empresa=1 AND f.saldo_pendiente=23900 AND c.saldo_pendiente=23900 AND e.nombre_estado='Emitida')
      THROW 51000,'El cobro bancario no sincronizó ambos saldos.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.CUENTA_BANCARIA WHERE id_cuenta_bancaria=@banco_prueba AND saldo_actual=@saldo_banco+10000)
      THROW 51000,'El saldo bancario no refleja un único cobro.',1;
  IF (SELECT COUNT(*) FROM dbo.ASIENTO_CONTABLE a JOIN dbo.PAGO_CLIENTE p ON p.id_pago_cliente=a.origen_id
      JOIN dbo.ESTADO e ON e.id_estado=a.id_estado WHERE a.id_empresa=1 AND a.tipo_origen='CobroVenta'
      AND p.clave_operacion=@clave_banco AND e.nombre_estado='Borrador' AND a.total_debe=10000 AND a.total_haber=10000)<>1
      THROW 51000,'No existe un único asiento del cobro bancario en borrador.',1;
  ROLLBACK TRANSACTION;
  SELECT 'Cobro bancario verificado y revertido' Resultado;
 END TRY
 BEGIN CATCH
  IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
  THROW;
 END CATCH;
END
ELSE SELECT 'Ruta Bancos pendiente: configure la cuenta bancaria de prueba' Resultado;
