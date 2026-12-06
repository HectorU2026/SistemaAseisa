CREATE FUNCTION dbo.CompraRecepcionCompleta(@empresa INT,@orden INT) RETURNS BIT AS
BEGIN
 RETURN CASE WHEN EXISTS(SELECT 1 FROM dbo.VW_RecepcionCompra WHERE id_empresa=@empresa AND id_orden_compra=@orden)
 AND NOT EXISTS(SELECT 1 FROM dbo.VW_RecepcionCompra WHERE id_empresa=@empresa AND id_orden_compra=@orden AND (recibida<>solicitada OR solicitada<=0)) THEN 1 ELSE 0 END;
END;
