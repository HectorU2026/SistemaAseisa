CREATE TABLE [dbo].[PERFIL_SUPERADMINISTRADOR] (
    [id_usuario]     INT         NOT NULL,
    [identificacion] VARCHAR (9) NOT NULL,
    [telefono]       VARCHAR (9) NULL,
    CONSTRAINT [PK_PERFIL_SUPERADMINISTRADOR] PRIMARY KEY CLUSTERED ([id_usuario] ASC),
    CONSTRAINT [CK_PERFIL_SUPERADMINISTRADOR_Identificacion] CHECK (len([identificacion])=(9) AND NOT [identificacion] like '%[^0-9]%' AND left([identificacion],(1)) like '[1-9]'),
    CONSTRAINT [CK_PERFIL_SUPERADMINISTRADOR_Telefono] CHECK ([telefono] IS NULL OR len([telefono])=(9) AND [telefono] like '[0-9][0-9][0-9][0-9]-[0-9][0-9][0-9][0-9]'),
    CONSTRAINT [FK_PERFIL_SUPERADMINISTRADOR_Usuario] FOREIGN KEY ([id_usuario]) REFERENCES [dbo].[USUARIO] ([id_usuario]),
    CONSTRAINT [UQ_PERFIL_SUPERADMINISTRADOR_Identificacion] UNIQUE NONCLUSTERED ([identificacion] ASC)
);

