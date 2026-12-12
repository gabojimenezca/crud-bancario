using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

[ApiController]
[AllowAnonymous]
[Route("api/usuarios")]
public sealed class UsuariosController(InventarioDb db, IPasswordHasher<Usuario> hasher) : ControllerBase
{
    [EndpointSummary("Crear usuario")]
    [HttpPost]
    [ProducesResponseType<UsuarioCreado>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UsuarioCreado>> Crear(CrearUsuarioRequest request, CancellationToken ct)
    {
        var usuario = new Usuario { NombreUsuario = request.NombreUsuario.Trim() };
        usuario.PasswordHash = hasher.HashPassword(usuario, request.Password);
        db.Usuarios.Add(usuario);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Problem(statusCode: 409, title: "Ese nombre de usuario ya existe.");
        }
        return StatusCode(201, new UsuarioCreado(usuario.UsuarioId, usuario.NombreUsuario));
    }
}
