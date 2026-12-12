USE master;
GO
IF DB_ID(N'ChallengeInventario') IS NULL
    CREATE DATABASE ChallengeInventario;
GO
USE ChallengeInventario;
GO
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

CREATE TABLE dbo.Usuarios (
    UsuarioId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Usuarios PRIMARY KEY,
    NombreUsuario nvarchar(100) NOT NULL,
    PasswordHash nvarchar(512) NOT NULL,
    Activo bit NOT NULL CONSTRAINT DF_Usuarios_Activo DEFAULT (1),
    CONSTRAINT UQ_Usuarios_NombreUsuario UNIQUE (NombreUsuario),
    CONSTRAINT CK_Usuarios_Nombre CHECK (LEN(TRIM(NombreUsuario)) > 0)
);

CREATE TABLE dbo.Productos (
    ProductoId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Productos PRIMARY KEY,
    Nombre nvarchar(150) NOT NULL,
    Descripcion nvarchar(500) NULL,
    CONSTRAINT CK_Productos_Nombre CHECK (LEN(TRIM(Nombre)) > 0)
);

CREATE TABLE dbo.Proveedores (
    ProveedorId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Proveedores PRIMARY KEY,
    Nombre nvarchar(150) NOT NULL,
    CONSTRAINT CK_Proveedores_Nombre CHECK (LEN(TRIM(Nombre)) > 0)
);

CREATE TABLE dbo.Inventario (
    InventarioId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Inventario PRIMARY KEY,
    ProductoId int NOT NULL,
    ProveedorId int NULL,
    NumeroLote nvarchar(80) NULL,
    Precio decimal(18,2) NOT NULL,
    Stock int NOT NULL CONSTRAINT DF_Inventario_Stock DEFAULT (0),
    CONSTRAINT FK_Inventario_Producto FOREIGN KEY (ProductoId)
        REFERENCES dbo.Productos (ProductoId) ON DELETE CASCADE,
    CONSTRAINT FK_Inventario_Proveedor FOREIGN KEY (ProveedorId)
        REFERENCES dbo.Proveedores (ProveedorId),
    CONSTRAINT UQ_Inventario_ProductoProveedorLote UNIQUE (ProductoId, ProveedorId, NumeroLote),
    CONSTRAINT CK_Inventario_Origen CHECK (ProveedorId IS NOT NULL OR NumeroLote IS NOT NULL),
    CONSTRAINT CK_Inventario_NumeroLote CHECK (NumeroLote IS NULL OR LEN(TRIM(NumeroLote)) > 0),
    CONSTRAINT CK_Inventario_Precio CHECK (Precio >= 0),
    CONSTRAINT CK_Inventario_Stock CHECK (Stock >= 0)
);

CREATE INDEX IX_Inventario_ProveedorId ON dbo.Inventario (ProveedorId);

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
