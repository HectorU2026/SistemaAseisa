CREATE TABLE [dbo].[CONFIRMACION_PLATAFORMA] (
    [hash_confirmacion]  BINARY (32)   NOT NULL,
    [id_actor]           INT           NOT NULL,
    [version_credencial] BIGINT        NOT NULL,
    [hash_sesion]        BINARY (32)   NOT NULL,
    [hash_datos]         BINARY (32)   NOT NULL,
    [operacion]          VARCHAR (12)  NOT NULL,
    [id_objetivo]        INT           NULL,
    [creada]             DATETIME2 (7) CONSTRAINT [DF_CONFIRMACION_PLATAFORMA_Creada] DEFAULT (sysutcdatetime()) NOT NULL,
    [vence]              DATETIME2 (7) NOT NULL,
    [intentada]          DATETIME2 (7) NULL,
    [verificada]         BIT           CONSTRAINT [DF_CONFIRMACION_PLATAFORMA_Verificada] DEFAULT ((0)) NOT NULL,
    [consumida]          DATETIME2 (7) NULL,
    [solicitud_emitida]  BIT           CONSTRAINT [DF_CONFIRMACION_PLATAFORMA_Solicitud] DEFAULT ((0)) NOT NULL,
    CONSTRAINT [PK_CONFIRMACION_PLATAFORMA] PRIMARY KEY CLUSTERED ([hash_confirmacion] ASC),
    CONSTRAINT [CK_CONFIRMACION_PLATAFORMA_Consumo] CHECK ([consumida] IS NULL OR [verificada]=(1)),
    CONSTRAINT [CK_CONFIRMACION_PLATAFORMA_Operacion] CHECK ([operacion]='Correo' OR [operacion]='Enlace' OR [operacion]='Estado' OR [operacion]='Crear'),
    CONSTRAINT [CK_CONFIRMACION_PLATAFORMA_Vigencia] CHECK ([vence]>[creada]),
    CONSTRAINT [FK_CONFIRMACION_PLATAFORMA_Actor] FOREIGN KEY ([id_actor]) REFERENCES [dbo].[USUARIO] ([id_usuario]),
    CONSTRAINT [FK_CONFIRMACION_PLATAFORMA_Objetivo] FOREIGN KEY ([id_objetivo]) REFERENCES [dbo].[USUARIO] ([id_usuario])
);


GO
CREATE INDEX IX_CONFIRMACION_PLATAFORMA_Actor ON dbo.CONFIRMACION_PLATAFORMA(id_actor,creada) INCLUDE(intentada,verificada);