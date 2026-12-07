/* PREPARADO, NO EJECUTADO. Solo catálogos requeridos por la integración.
   La copia aislada debe existir y su uso debe autorizarse previamente. */
SET NOCOUNT ON;SET XACT_ABORT ON;
IF @@SERVERNAME<>N'JACP-DESKTOP130' OR DB_NAME()<>N'ASEISA_Contabilidad_Pruebas' OR DB_ID() IN(5,6)
 THROW 51000,'Destino aislado inesperado.',1;
BEGIN TRY
 BEGIN TRAN;
 DECLARE @filas BIGINT;SELECT @filas=COUNT_BIG(*) FROM dbo.ESTADO WITH(TABLOCKX,HOLDLOCK);
 IF EXISTS(SELECT nombre_estado FROM dbo.ESTADO WHERE nombre_estado IN('Facturada','Pendiente','Listo') GROUP BY nombre_estado HAVING COUNT_BIG(*)>1)
 THROW 51000,'Revise los estados duplicados sin modificarlos automáticamente.',1;
 INSERT dbo.ESTADO(nombre_estado) SELECT n.nombre FROM(VALUES('Facturada'),('Pendiente'),('Listo')) n(nombre)
 WHERE NOT EXISTS(SELECT 1 FROM dbo.ESTADO e WHERE e.nombre_estado=n.nombre);
 COMMIT;
END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
