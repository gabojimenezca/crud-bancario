using System.ComponentModel.DataAnnotations;

public sealed record LoginRequest(
    [Required, StringLength(100)] string NombreUsuario,
    [Required, StringLength(512)] string Password);

public sealed record CrearUsuarioRequest(
    [Required, StringLength(100)] string NombreUsuario,
    [Required, StringLength(512, MinimumLength = 12)] string Password);

public sealed record UsuarioCreado(int UsuarioId, string NombreUsuario);

public sealed record LoginResponse(string AccessToken, string TokenType, int ExpiresIn);

public sealed record ProductoRequest(
    [Required, StringLength(150)] string Nombre,
    [StringLength(500)] string? Descripcion,
    [Required] List<ExistenciaRequest> Existencias);

public sealed record ExistenciaRequest(
    [Range(1, int.MaxValue)] int? ProveedorId,
    [StringLength(80)] string? NumeroLote,
    [Required, Range(typeof(decimal), "0", "9999999999999999.99", ParseLimitsInInvariantCulture = true)] decimal? Precio,
    [Required, Range(0, int.MaxValue)] int? Stock);

public sealed record ProductoResponse(int ProductoId, string Nombre, string? Descripcion,
    List<ExistenciaResponse> Existencias);

public sealed record ExistenciaResponse(int InventarioId, int? ProveedorId, string? Proveedor,
    string? NumeroLote, decimal Precio, int Stock);

public sealed record ProveedorRequest([Required, StringLength(150)] string Nombre);
public sealed record ProveedorResponse(int ProveedorId, string Nombre);
