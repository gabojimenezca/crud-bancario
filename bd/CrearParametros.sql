USE ChallengeInventario;
GO
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.Parametros', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Parametros (
        Id int NOT NULL CONSTRAINT PK_Parametros PRIMARY KEY,
        UsuarioNombreMax int NOT NULL,
        PasswordMin int NOT NULL,
        PasswordMax int NOT NULL,
        ProductoNombreMax int NOT NULL,
        DescripcionMax int NOT NULL,
        ProveedorNombreMax int NOT NULL,
        LoteMax int NOT NULL,
        ProveedorIdMin int NOT NULL,
        ProveedorIdMax int NOT NULL,
        PrecioMin decimal(18,2) NOT NULL,
        PrecioMax decimal(18,2) NOT NULL,
        PrecioDecimales int NOT NULL,
        StockMin int NOT NULL,
        StockMax int NOT NULL,
        CONSTRAINT CK_Parametros_Id CHECK (Id = 1),
        CONSTRAINT CK_Parametros_Longitudes CHECK (
            UsuarioNombreMax BETWEEN 1 AND 100
            AND PasswordMax BETWEEN 1 AND 512 AND PasswordMin BETWEEN 1 AND PasswordMax
            AND ProductoNombreMax BETWEEN 1 AND 150 AND DescripcionMax BETWEEN 0 AND 500
            AND ProveedorNombreMax BETWEEN 1 AND 150 AND LoteMax BETWEEN 1 AND 80
        ),
        CONSTRAINT CK_Parametros_Rangos CHECK (
            ProveedorIdMin >= 1 AND ProveedorIdMax >= ProveedorIdMin
            AND PrecioMin >= 0 AND PrecioMax >= PrecioMin AND PrecioDecimales BETWEEN 0 AND 2
            AND StockMin >= 0 AND StockMax >= StockMin
        )
    );
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Parametros WITH (UPDLOCK, HOLDLOCK) WHERE Id = 1)
    INSERT dbo.Parametros (
        Id, UsuarioNombreMax, PasswordMin, PasswordMax, ProductoNombreMax, DescripcionMax,
        ProveedorNombreMax, LoteMax, ProveedorIdMin, ProveedorIdMax,
        PrecioMin, PrecioMax, PrecioDecimales, StockMin, StockMax
    )
    VALUES (1, 100, 12, 512, 150, 500, 150, 80, 1, 2147483647, 0, 9999999999999999.99, 2, 0, 2147483647);

COMMIT TRANSACTION;
GO
