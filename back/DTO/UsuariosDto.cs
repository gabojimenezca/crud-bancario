using System.ComponentModel.DataAnnotations;

public sealed record LoginRequest(
    [Required] string NombreUsuario,
    [Required] string Password);

public sealed record CrearUsuarioRequest(
    [Required] string NombreUsuario,
    [Required] string Password);

public sealed record UsuarioCreado(int UsuarioId, string NombreUsuario);

public sealed record LoginResponse(string AccessToken, string TokenType, int ExpiresIn);
