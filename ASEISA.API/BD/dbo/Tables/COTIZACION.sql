CREATE TABLE [dbo].[COTIZACION] (
    [id_cotizacion]        INT             IDENTITY (1, 1) NOT NULL,
    [id_empresa]           INT             NOT NULL,
    [id_cliente]           INT             NOT NULL,
    [numero_cotizacion]    VARCHAR (50)    NOT NULL,
    [fecha_emision]        DATETIME2 (7)   NOT NULL,
    [fecha_vencimiento]    DATETIME2 (7)   NULL,
    [moneda]               VARCHAR (10)    NULL,
    [tipo_cambio]          DECIMAL (18, 6) NULL,
    [subtotal]             DECIMAL (18, 2) NOT NULL,
    [impuesto]             DECIMAL (18, 2) NOT NULL,
    [descuento]            DECIMAL (18, 2) NOT NULL,
    [total]                DECIMAL (18, 2) NOT NULL,
    [id_estado_cotizacion] INT             NOT NULL,
    [id_vendedor_responsable] INT NULL,
    CONSTRAINT [FK_COTIZACION_RESPONSABLE_EMPRESA] FOREIGN KEY ([id_vendedor_responsable],[id_empresa]) REFERENCES [dbo].[USUARIO]([id_usuario],[id_empresa]),
    CONSTRAINT [PK_COTIZACION] PRIMARY KEY CLUSTERED ([id_cotizacion] ASC),
    CONSTRAINT [FK_COTIZACION_CLIENTE] FOREIGN KEY ([id_cliente]) REFERENCES [dbo].[CLIENTE] ([id_cliente]),
    CONSTRAINT [FK_COTIZACION_EMPRESA] FOREIGN KEY ([id_empresa]) REFERENCES [dbo].[EMPRESA] ([id_empresa]),
    CONSTRAINT [FK_COTIZACION_ESTADO_COTIZACION] FOREIGN KEY ([id_estado_cotizacion]) REFERENCES [dbo].[ESTADO_COTIZACION] ([id_estado_cotizacion])
);


GO
CREATE NONCLUSTERED INDEX [IX_COTIZACION_Empresa_Fecha]
    ON [dbo].[COTIZACION]([id_empresa] ASC, [fecha_emision] DESC);

