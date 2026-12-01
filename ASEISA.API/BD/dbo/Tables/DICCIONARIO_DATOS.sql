CREATE TABLE [dbo].[DICCIONARIO_DATOS] (
    [id_diccionario]  INT           IDENTITY (1, 1) NOT NULL,
    [vista]           VARCHAR (100) NOT NULL,
    [columna]         VARCHAR (100) NOT NULL,
    [nombre_amigable] VARCHAR (150) NOT NULL,
    [tipo_dato]       VARCHAR (50)  NOT NULL,
    [es_medida]       BIT           DEFAULT ((0)) NOT NULL,
    [modulo]          VARCHAR (50)  NOT NULL,
    [llave]           VARCHAR (50)  NULL,
    PRIMARY KEY CLUSTERED ([id_diccionario] ASC)
);

