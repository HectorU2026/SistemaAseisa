CREATE TABLE [dbo].[IMPUESTO] (
    [id_impuesto]        INT            IDENTITY (1, 1) NOT NULL,
    [id_empresa]         INT            NOT NULL,
    [nombre]             NVARCHAR (150) NOT NULL,
    [porcentaje]         DECIMAL (8, 4) NOT NULL,
    [activo]             BIT            DEFAULT ((1)) NOT NULL,
    [fecha_creacion]     DATETIME2 (7)  DEFAULT (sysdatetime()) NOT NULL,
    [fecha_modificacion] DATETIME2 (7)  NULL,
    [version_fila]       ROWVERSION     NOT NULL,
    PRIMARY KEY CLUSTERED ([id_impuesto] ASC),
    CONSTRAINT [CK_IMPUESTO_NOMBRE] CHECK (len(Trim([nombre]))>(0)),
    CONSTRAINT [CK_IMPUESTO_PORCENTAJE] CHECK ([porcentaje]>=(0) AND [porcentaje]<=(100)),
    CONSTRAINT [FK_IMPUESTO_EMPRESA] FOREIGN KEY ([id_empresa]) REFERENCES [dbo].[EMPRESA] ([id_empresa]),
    CONSTRAINT [UQ_IMPUESTO_EMPRESA_NOMBRE] UNIQUE NONCLUSTERED ([id_empresa] ASC, [nombre] ASC),
    CONSTRAINT [UQ_IMPUESTO_ID_EMPRESA] UNIQUE NONCLUSTERED ([id_impuesto] ASC, [id_empresa] ASC)
);

