
CREATE   PROCEDURE dbo.RegistrarCuentaBancaria
    @id_empresa         INT,
    @numero_cuenta      VARCHAR(100),
    @id_tipo_cuenta     INT,
    @moneda             VARCHAR(10),
    @saldo_actual       DECIMAL(18,2),
    @id_cuenta_contable INT,
    @id_estado          INT,
    @actor              INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        EXEC dbo.ValidarActorContable @empresa=@id_empresa,@actor=@actor,@administrar=1;
        IF NOT EXISTS(SELECT 1 FROM dbo.CUENTA_CONTABLE c JOIN dbo.ESTADO e ON e.id_estado=c.id_estado
                      WHERE c.id_cuenta_contable=@id_cuenta_contable AND c.id_empresa=@id_empresa
                        AND e.nombre_estado='Activo' AND c.permite_movimientos=1)
            THROW 51502,'Seleccione una cuenta contable activa de su empresa que permita movimientos.',1;

        IF @saldo_actual < 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS IdCuentaBancaria, 'El saldo inicial no puede ser negativo.' AS Mensaje;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM CUENTA_BANCARIA WHERE numero_cuenta = @numero_cuenta AND id_empresa = @id_empresa)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS IdCuentaBancaria, 'Ya existe una cuenta bancaria con este número en la empresa.' AS Mensaje;
            RETURN;
        END

        INSERT INTO CUENTA_BANCARIA (
            id_empresa, 
            numero_cuenta, 
            id_tipo_cuenta, 
            moneda, 
            saldo_actual, 
            id_cuenta_contable, 
            id_estado
        )
        VALUES (
            @id_empresa, 
            @numero_cuenta, 
            @id_tipo_cuenta, 
            @moneda, 
            @saldo_actual, 
            @id_cuenta_contable, 
            @id_estado
        );

        DECLARE @nueva_cuenta_id INT = CAST(SCOPE_IDENTITY() AS INT);

        COMMIT TRANSACTION;

        SELECT @nueva_cuenta_id AS IdCuentaBancaria, 'Cuenta bancaria registrada correctamente.' AS Mensaje;

    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;