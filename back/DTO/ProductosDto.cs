using System.ComponentModel.DataAnnotations;

public sealed record ProductoRequest(
    [Required] string Nombre,
    string? Descripcion,
    [Required] List<ExistenciaRequest> Existencias);

public sealed record ExistenciaRequest(
    int? ProveedorId,
    string? NumeroLote,
    [Required] decimal? Precio,
    [Required] int? Stock);

public sealed record ProductoResponse(int ProductoId, string Nombre, string? Descripcion,
    List<ExistenciaResponse> Existencias);

public sealed record ExistenciaResponse(int InventarioId, int? ProveedorId, string? Proveedor,
    string? NumeroLote, decimal Precio, int Stock);

public sealed record LimitesStockResponse(int Minimo, int Maximo);
