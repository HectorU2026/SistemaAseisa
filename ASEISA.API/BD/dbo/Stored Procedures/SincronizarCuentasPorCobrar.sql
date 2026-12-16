-- Reparación histórica EXPLÍCITA. Nunca invocar desde una consulta, reporte o exportación.
CREATE PROCEDURE dbo.SincronizarCuentasPorCobrar
 @id_empresa INT,
 @id_usuario INT=NULL,
 @id_factura INT=NULL,
 @aprobar BIT=0
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 EXEC dbo.ValidarActorContable @empresa=@id_empresa,@actor=@id_usuario,@administrar=1;
 IF @@TRANCOUNT<>0 THROW 51500,'Ejecute la reparación sin otra transacción.',1;
 IF @aprobar=0
 BEGIN
  -- Previsualización sin escrituras, sin valores inferidos ni modificación de cuentas existentes.
  SELECT f.id_factura,f.numero_factura,f.id_venta,f.moneda,f.total,f.saldo_pendiente,e.nombre_estado,
         (SELECT COUNT(*) FROM dbo.CUENTA_POR_COBRAR c WHERE c.id_venta=f.id_venta) AS CuentasExistentes
  FROM dbo.FACTURA f JOIN dbo.ESTADO_FACTURA e ON e.id_estado_factura=f.id_estado_factura
  WHERE f.id_empresa=@id_empresa AND (@id_factura IS NULL OR f.id_factura=@id_factura);
  RETURN;
 END;
 IF @aprobar IS NULL OR @aprobar<>1 OR @id_factura IS NULL OR @id_factura<=0
  THROW 51502,'Indique una única factura revisada y apruebe expresamente la reparación.',1;
 BEGIN TRY
  BEGIN TRANSACTION;
  DECLARE @cuenta INT;
  -- Reutiliza conciliación, unicidad, orden de bloqueos, crédito, fechas y reconocimiento contable.
  -- Ante abonos/ajustes o diferencias existentes falla; nunca sobrescribe saldos ni vencimientos.
  EXEC dbo.AsegurarCuentaPorCobrarFactura @id_factura=@id_factura,@id_empresa=@id_empresa,
       @id_usuario=@id_usuario,@id_cuenta_cobrar=@cuenta OUTPUT;
  IF @cuenta IS NULL THROW 51502,'La factura no requiere una cuenta por cobrar a crédito.',1;
  COMMIT TRANSACTION;
  SELECT @cuenta AS IdCuentaCobrar;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
  THROW;
 END CATCH;
END;
