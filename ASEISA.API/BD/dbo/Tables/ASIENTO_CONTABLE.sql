CREATE TABLE [dbo].[ASIENTO_CONTABLE] (
    [id_asiento]     INT             IDENTITY (1, 1) NOT NULL,
    [id_empresa]     INT             NOT NULL,
    [numero_asiento] VARCHAR (50)    NOT NULL,
    [fecha_asiento]  DATE            NOT NULL,
    [descripcion]    VARCHAR (500)   NULL,
    [tipo_origen]    VARCHAR (50)    NULL,
    [total_debe]     DECIMAL (18, 2) NOT NULL,
    [total_haber]    DECIMAL (18, 2) NOT NULL,
    [id_estado]      INT             NOT NULL,
    [id_usuario]     INT             NOT NULL,
    [fecha_creacion] DATETIME2 (7)   DEFAULT (sysdatetime()) NOT NULL,
    [id_diario] INT NULL,
    [referencia] NVARCHAR(150) NULL,
    [contacto] NVARCHAR(200) NULL,
    [origen_id] INT NULL,
    [id_asiento_revertido] INT NULL,
    [moneda_documento] VARCHAR(10) NULL,
    [tipo_cambio_historico] DECIMAL(18,6) NULL,
    [fecha_modificacion] DATETIME2(7) NULL,
    [version_fila] ROWVERSION NOT NULL,
    [es_vigente] BIT NOT NULL CONSTRAINT DF_ASIENTO_VIGENTE DEFAULT(1),
    [id_asiento_anterior] INT NULL,
    [conciliacion_origen] NVARCHAR(MAX) NULL,
    CONSTRAINT FK_ASIENTO_ANTERIOR FOREIGN KEY(id_asiento_anterior) REFERENCES dbo.ASIENTO_CONTABLE(id_asiento),
    CONSTRAINT CK_ASIENTO_CONCILIACION CHECK(conciliacion_origen IS NULL OR ISJSON(conciliacion_origen)=1),
    CONSTRAINT FK_ASIENTO_DIARIO FOREIGN KEY(id_diario) REFERENCES dbo.DIARIO_CONTABLE(id_diario),
    CONSTRAINT FK_ASIENTO_REVERSION FOREIGN KEY(id_asiento_revertido) REFERENCES dbo.ASIENTO_CONTABLE(id_asiento),
    CONSTRAINT [PK_ASIENTO_CONTABLE] PRIMARY KEY CLUSTERED ([id_asiento] ASC),
    CONSTRAINT [FK_ASIENTO_CONTABLE_EMPRESA] FOREIGN KEY ([id_empresa]) REFERENCES [dbo].[EMPRESA] ([id_empresa]),
    CONSTRAINT [FK_ASIENTO_CONTABLE_ESTADO] FOREIGN KEY ([id_estado]) REFERENCES [dbo].[ESTADO] ([id_estado]),
    CONSTRAINT [FK_ASIENTO_CONTABLE_USUARIO] FOREIGN KEY ([id_usuario]) REFERENCES [dbo].[USUARIO] ([id_usuario])
);


GO
CREATE UNIQUE INDEX UX_ASIENTO_ORIGEN ON dbo.ASIENTO_CONTABLE(id_empresa,tipo_origen,origen_id) WHERE origen_id IS NOT NULL AND es_vigente=1;
GO
CREATE UNIQUE INDEX UX_ASIENTO_REVERSION ON dbo.ASIENTO_CONTABLE(id_asiento_revertido) WHERE id_asiento_revertido IS NOT NULL;

GO
CREATE UNIQUE INDEX UX_ASIENTO_DIARIO_NUMERO ON dbo.ASIENTO_CONTABLE(id_empresa,numero_asiento) WHERE id_diario IS NOT NULL;

GO
CREATE UNIQUE INDEX UX_ASIENTO_ANTERIOR ON dbo.ASIENTO_CONTABLE(id_asiento_anterior) WHERE id_asiento_anterior IS NOT NULL;
