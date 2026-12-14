-- PREPARADO, NO EJECUTADO. Corrección exclusiva de tres naturalezas; no cambia asientos/importes.
DECLARE @aprobar BIT=0,@empresa INT=1,@actor INT=NULL;
DECLARE @cedula_empresa_esperada NVARCHAR(50)=NULL; -- Completar a partir de una consulta de lectura aprobada.
SET NOCOUNT ON; SET XACT_ABORT ON;
IF DB_NAME()<>'ASEISA_BD' OR CONVERT(INT,SERVERPROPERTY('EngineEdition'))<>5 OR CONVERT(nvarchar(128),SERVERPROPERTY('ServerName')) NOT IN('aseisa-sql-server','aseisa-sql-server.database.windows.net') THROW 51000,'Destino no autorizado.',1;
IF @@TRANCOUNT<>0 THROW 51000,'Cierre otras transacciones.',1;
SELECT id_empresa,razon_social,cedula_juridica,moneda_base FROM dbo.EMPRESA WHERE id_empresa=@empresa;
SELECT id_cuenta_contable,codigo,nombre,tipo_cuenta,naturaleza,id_cuenta_principal FROM dbo.CUENTA_CONTABLE WHERE id_empresa=@empresa AND id_cuenta_contable IN(2,11,12);
IF @aprobar<>1 BEGIN SELECT 'NO EJECUTADO: revise empresa, actor, cuentas y respaldo; aprobación desactivada.' Resultado; RETURN; END;
IF NULLIF(TRIM(@cedula_empresa_esperada),'') IS NULL OR NOT EXISTS(SELECT 1 FROM dbo.EMPRESA WHERE id_empresa=@empresa AND cedula_juridica=@cedula_empresa_esperada AND moneda_base='CRC') THROW 51000,'Identidad empresarial no confirmada.',1;
EXEC dbo.ValidarActorContable @empresa=@empresa,@actor=@actor,@administrar=1;
BEGIN TRY
 BEGIN TRANSACTION;
 IF (SELECT COUNT(*) FROM dbo.CUENTA_CONTABLE WITH(UPDLOCK,HOLDLOCK) WHERE id_empresa=@empresa AND tipo_cuenta='Pasivo' AND naturaleza IN('Deudora','Acreedora') AND
 ((id_cuenta_contable=2 AND codigo='2' AND nombre='Pasivos' AND id_cuenta_principal IS NULL)
 OR(id_cuenta_contable=11 AND codigo='2.01' AND nombre='Cuentas por pagar' AND id_cuenta_principal=2)
 OR(id_cuenta_contable=12 AND codigo='2.02' AND nombre='IVA repercutido' AND id_cuenta_principal=2)))<>3
 THROW 51000,'Las cuentas no coinciden exactamente con la evidencia aprobada. No se modificó nada.',1;
 DECLARE @id INT,@antes NVARCHAR(MAX),@despues NVARCHAR(MAX);
 DECLARE cuentas CURSOR LOCAL FAST_FORWARD FOR SELECT id_cuenta_contable FROM dbo.CUENTA_CONTABLE WHERE id_empresa=@empresa AND id_cuenta_contable IN(2,11,12) AND naturaleza='Deudora';
 OPEN cuentas;FETCH NEXT FROM cuentas INTO @id;
 WHILE @@FETCH_STATUS=0 BEGIN
  SELECT @antes=(SELECT * FROM dbo.CUENTA_CONTABLE WHERE id_empresa=@empresa AND id_cuenta_contable=@id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  UPDATE dbo.CUENTA_CONTABLE SET naturaleza='Acreedora' WHERE id_empresa=@empresa AND id_cuenta_contable=@id AND naturaleza='Deudora';
  IF @@ROWCOUNT<>1 THROW 51000,'Conflicto concurrente; reparación revertida.',1;
  SELECT @despues=(SELECT * FROM dbo.CUENTA_CONTABLE WHERE id_empresa=@empresa AND id_cuenta_contable=@id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  INSERT dbo.BITACORA(id_empresa,id_usuario,tabla_afectada,registro_id,accion,valor_anterior,valor_nuevo) VALUES(@empresa,@actor,'CUENTA_CONTABLE',CONVERT(VARCHAR(100),@id),'CORREGIR_NATURALEZA',@antes,@despues);
  FETCH NEXT FROM cuentas INTO @id;
 END;
 CLOSE cuentas;DEALLOCATE cuentas;
 IF (SELECT COUNT(*) FROM dbo.CUENTA_CONTABLE WHERE id_empresa=@empresa AND id_cuenta_contable IN(2,11,12) AND naturaleza='Acreedora')<>3 THROW 51000,'La comprobación posterior falló.',1;
 COMMIT;
 SELECT id_cuenta_contable,codigo,nombre,naturaleza FROM dbo.CUENTA_CONTABLE WHERE id_empresa=@empresa AND id_cuenta_contable IN(2,11,12);
END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
