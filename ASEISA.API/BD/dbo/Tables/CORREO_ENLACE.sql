CREATE TABLE [dbo].[CORREO_ENLACE] (
    [id_correo]       BIGINT           IDENTITY (1, 1) NOT NULL,
    [id_solicitud]    BIGINT           NOT NULL,
    [token_cifrado]   VARCHAR (500)    NULL,
    [estado]          VARCHAR (12)     CONSTRAINT [DF_CORREO_ENLACE_Estado] DEFAULT ('Pendiente') NOT NULL,
    [intentos]        INT              CONSTRAINT [DF_CORREO_ENLACE_Intentos] DEFAULT ((0)) NOT NULL,
    [proximo_intento] DATETIME2 (7)    CONSTRAINT [DF_CORREO_ENLACE_Proximo] DEFAULT (sysutcdatetime()) NOT NULL,
    [reserva]         UNIQUEIDENTIFIER NULL,
    [reserva_hasta]   DATETIME2 (7)    NULL,
    [fecha_envio]     DATETIME2 (7)    NULL,
    CONSTRAINT [PK_CORREO_ENLACE] PRIMARY KEY CLUSTERED ([id_correo] ASC),
    CONSTRAINT [CK_CORREO_ENLACE_Estado] CHECK ([estado]='Anulado' OR [estado]='Fallido' OR [estado]='Enviado' OR [estado]='Procesando' OR [estado]='Pendiente'),
    CONSTRAINT [CK_CORREO_ENLACE_Intentos] CHECK ([intentos]>=(0) AND [intentos]<=(5)),
    CONSTRAINT [FK_CORREO_ENLACE_Solicitud] FOREIGN KEY ([id_solicitud]) REFERENCES [dbo].[SOLICITUD_CONTRASENA] ([id_solicitud]),
    CONSTRAINT [UQ_CORREO_ENLACE_Solicitud] UNIQUE NONCLUSTERED ([id_solicitud] ASC)
);


GO
CREATE INDEX IX_CORREO_ENLACE_Despacho ON dbo.CORREO_ENLACE(estado,proximo_intento,reserva_hasta);