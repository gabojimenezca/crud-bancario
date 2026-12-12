USE ChallengeInventario;
GO
IF OBJECT_ID(N'dbo.IngresosIdempotentes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IngresosIdempotentes (
        UsuarioId int NOT NULL,
        ClaveHash char(64) NOT NULL,
        SolicitudHash char(64) NOT NULL,
        RespuestaJson nvarchar(max) NOT NULL,
        CONSTRAINT PK_IngresosIdempotentes PRIMARY KEY (UsuarioId, ClaveHash),
        CONSTRAINT CK_IngresosIdempotentes_Respuesta CHECK (ISJSON(RespuestaJson) = 1)
    );
END;
GO
