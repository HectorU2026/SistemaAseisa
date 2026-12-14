CREATE PROCEDURE dbo.ValidarMonedaReporteContable @empresa INT,@hasta DATE AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @base VARCHAR(10)=(SELECT NULLIF(TRIM(moneda_base),'') FROM dbo.EMPRESA WHERE id_empresa=@empresa);
 IF @base IS NULL THROW 51528,'Configure la moneda base empresarial antes de consultar reportes contables.',1;
 -- Los importes existentes son nominales: no convertir ni atribuir moneda por defecto.
 IF EXISTS(SELECT 1 FROM dbo.VW_AsientosReconocidos WHERE id_empresa=@empresa AND fecha_asiento<=@hasta
 AND (moneda_reporte IS NULL OR moneda_reporte<>@base OR cambio_reporte IS NULL OR cambio_reporte<=0))
 THROW 51528,'Existen asientos reconocidos sin moneda verificable o en una moneda distinta de la base. Solicite revisión contable antes de consolidar.',1;
END;
