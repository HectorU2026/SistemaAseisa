CREATE TABLE [dbo].[DIARIO_CONTABLE] (
    [id_diario]          INT            IDENTITY (1, 1) NOT NULL,
    [id_empresa]         INT            NOT NULL,
    [tipo]               VARCHAR (20)   NOT NULL,
    [nombre]             NVARCHAR (150) NOT NULL,
    [prefijo]            VARCHAR (15)   NOT NULL,
    [id_cuenta_efectivo] INT            NOT NULL,
    [id_cuenta_ganancia] INT            NOT NULL,
    [id_cuenta_perdida]  INT            NOT NULL,
    [ultimo_numero]      BIGINT         DEFAULT ((0)) NOT NULL,
    [activo]             BIT            DEFAULT ((1)) NOT NULL,
    [version_fila]       ROWVERSION     NOT NULL,
    PRIMARY KEY CLUSTERED ([id_diario] ASC),
    CONSTRAINT [CK_DIARIO_PREFIJO] CHECK (len(Trim([prefijo]))>(0) AND NOT [prefijo] like '%[^A-Za-z0-9-]%'),
    CONSTRAINT [CK_DIARIO_TIPO] CHECK ([tipo]='General' OR [tipo]='Bancos' OR [tipo]='Ventas' OR [tipo]='Compras'),
    CONSTRAINT [FK_DIARIO_EFECTIVO] FOREIGN KEY ([id_cuenta_efectivo], [id_empresa]) REFERENCES [dbo].[CUENTA_CONTABLE] ([id_cuenta_contable], [id_empresa]),
    CONSTRAINT [FK_DIARIO_EMPRESA] FOREIGN KEY ([id_empresa]) REFERENCES [dbo].[EMPRESA] ([id_empresa]),
    CONSTRAINT [FK_DIARIO_GANANCIA] FOREIGN KEY ([id_cuenta_ganancia], [id_empresa]) REFERENCES [dbo].[CUENTA_CONTABLE] ([id_cuenta_contable], [id_empresa]),
    CONSTRAINT [FK_DIARIO_PERDIDA] FOREIGN KEY ([id_cuenta_perdida], [id_empresa]) REFERENCES [dbo].[CUENTA_CONTABLE] ([id_cuenta_contable], [id_empresa]),
    CONSTRAINT [UQ_DIARIO_NOMBRE] UNIQUE NONCLUSTERED ([id_empresa] ASC, [nombre] ASC),
    CONSTRAINT [UQ_DIARIO_PREFIJO] UNIQUE NONCLUSTERED ([id_empresa] ASC, [prefijo] ASC)
);

