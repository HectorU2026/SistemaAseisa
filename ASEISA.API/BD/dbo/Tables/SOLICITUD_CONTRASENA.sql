CREATE TABLE [dbo].[SOLICITUD_CONTRASENA] (
    [id_solicitud]       BIGINT        IDENTITY (1, 1) NOT NULL,
    [id_usuario]         INT           NOT NULL,
    [id_empresa]         INT           NULL,
    [correo]             VARCHAR (150) NOT NULL,
    [hash_token]         BINARY (32)   NOT NULL,
    [version_credencial] BIGINT        CONSTRAINT [DF_SOLICITUD_CONTRASENA_Version] DEFAULT ((0)) NOT NULL,
    [proposito]          VARCHAR (20)  NOT NULL,
    [fecha_creacion]     DATETIME2 (7) CONSTRAINT [DF_SOLICITUD_CONTRASENA_Creacion] DEFAULT (sysutcdatetime()) NOT NULL,
    [fecha_expiracion]   DATETIME2 (7) NOT NULL,
    [fecha_consumo]      DATETIME2 (7) NULL,
    CONSTRAINT [PK_SOLICITUD_CONTRASENA] PRIMARY KEY CLUSTERED ([id_solicitud] ASC),
    CONSTRAINT [CK_SOLICITUD_CONTRASENA_Proposito] CHECK ([proposito]='VerificarCorreo' OR [proposito]='Recuperacion' OR [proposito]='Administrativo' OR [proposito]='Invitacion'),
    CONSTRAINT [CK_SOLICITUD_CONTRASENA_Vigencia] CHECK ([fecha_expiracion]>[fecha_creacion]),
    CONSTRAINT [FK_SOLICITUD_CONTRASENA_Empresa] FOREIGN KEY ([id_empresa]) REFERENCES [dbo].[EMPRESA] ([id_empresa]),
    CONSTRAINT [FK_SOLICITUD_CONTRASENA_Usuario] FOREIGN KEY ([id_usuario]) REFERENCES [dbo].[USUARIO] ([id_usuario]),
    CONSTRAINT [UQ_SOLICITUD_CONTRASENA_Token] UNIQUE NONCLUSTERED ([hash_token] ASC)
);


GO
CREATE INDEX IX_SOLICITUD_CONTRASENA_Usuario ON dbo.SOLICITUD_CONTRASENA(id_usuario,fecha_creacion);