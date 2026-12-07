CREATE TABLE [dbo].[ESTADO_CUENTA_POR_COBRAR] (
    [id_estado_cxc]     INT          IDENTITY (1, 1) NOT NULL,
    [nombre_estado]     VARCHAR (50) NOT NULL,
    [id_estado_general] INT          NULL,
    PRIMARY KEY CLUSTERED ([id_estado_cxc] ASC),
    UNIQUE NONCLUSTERED ([nombre_estado] ASC)
);

