USE ChallengeInventario;
GO
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH(N'dbo.Parametros', N'StockMax') IS NOT NULL
BEGIN
    ALTER TABLE dbo.Parametros DROP CONSTRAINT CK_Parametros_Longitudes, CK_Parametros_Rangos;
    EXEC sys.sp_rename N'dbo.Parametros.UsuarioNombreMax', N'LongitudUsuario', N'COLUMN';
    EXEC sys.sp_rename N'dbo.Parametros.PasswordMax', N'LongitudPassword', N'COLUMN';
    EXEC sys.sp_rename N'dbo.Parametros.ProductoNombreMax', N'LongitudProducto', N'COLUMN';
    EXEC sys.sp_rename N'dbo.Parametros.DescripcionMax', N'LongitudDescripcion', N'COLUMN';
    EXEC sys.sp_rename N'dbo.Parametros.ProveedorNombreMax', N'LongitudProveedor', N'COLUMN';
    EXEC sys.sp_rename N'dbo.Parametros.LoteMax', N'LongitudLote', N'COLUMN';
    EXEC sys.sp_rename N'dbo.Parametros.ProveedorIdMax', N'ProveedorId', N'COLUMN';
    EXEC sys.sp_rename N'dbo.Parametros.PrecioMax', N'Precio', N'COLUMN';
    EXEC sys.sp_rename N'dbo.Parametros.StockMax', N'Stock', N'COLUMN';
    ALTER TABLE dbo.Parametros DROP COLUMN PasswordMin, ProveedorIdMin, PrecioMin, StockMin;
    EXEC sys.sp_executesql N'
        ALTER TABLE dbo.Parametros ADD
            CONSTRAINT CK_Parametros_Longitudes CHECK (LongitudUsuario BETWEEN 1 AND 100 AND LongitudPassword BETWEEN 1 AND 512
            AND LongitudProducto BETWEEN 1 AND 150 AND LongitudDescripcion BETWEEN 0 AND 500
            AND LongitudProveedor BETWEEN 1 AND 150 AND LongitudLote BETWEEN 1 AND 80),
            CONSTRAINT CK_Parametros_Rangos CHECK (ProveedorId >= 1 AND Precio >= 0 AND PrecioDecimales BETWEEN 0 AND 2 AND Stock >= 0);';
END;

IF OBJECT_ID(N'dbo.Parametros', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Parametros (
        Id int NOT NULL CONSTRAINT PK_Parametros PRIMARY KEY,
        LongitudUsuario int NOT NULL,
        LongitudPassword int NOT NULL,
        LongitudProducto int NOT NULL,
        LongitudDescripcion int NOT NULL,
        LongitudProveedor int NOT NULL,
        LongitudLote int NOT NULL,
        ProveedorId int NOT NULL,
        Precio decimal(18,2) NOT NULL,
        PrecioDecimales int NOT NULL,
        Stock int NOT NULL,
        CONSTRAINT CK_Parametros_Id CHECK (Id = 1),
        CONSTRAINT CK_Parametros_Longitudes CHECK (
            LongitudUsuario BETWEEN 1 AND 100 AND LongitudPassword BETWEEN 1 AND 512
            AND LongitudProducto BETWEEN 1 AND 150 AND LongitudDescripcion BETWEEN 0 AND 500
            AND LongitudProveedor BETWEEN 1 AND 150 AND LongitudLote BETWEEN 1 AND 80
        ),
        CONSTRAINT CK_Parametros_Rangos CHECK (ProveedorId >= 1 AND Precio >= 0 AND PrecioDecimales BETWEEN 0 AND 2 AND Stock >= 0)
    );
END;

EXEC sys.sp_executesql N'
IF NOT EXISTS (SELECT 1 FROM dbo.Parametros WITH (UPDLOCK, HOLDLOCK) WHERE Id = 1)
    INSERT dbo.Parametros (
        Id, LongitudUsuario, LongitudPassword, LongitudProducto, LongitudDescripcion,
        LongitudProveedor, LongitudLote, ProveedorId, Precio, PrecioDecimales, Stock
    )
    VALUES (1, 100, 512, 150, 500, 150, 80, 2147483647, 9999999999999999.99, 2, 2147483647);';

COMMIT TRANSACTION;
GO
