using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(InventarioDb db, IPasswordHasher<Usuario> hasher, JwtSettings jwt) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var usuario = await db.Usuarios.AsNoTracking()
            .SingleOrDefaultAsync(u => u.NombreUsuario == request.NombreUsuario.Trim() && u.Activo, ct);
        if (usuario is null ||
            hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
            return Problem(statusCode: 401, title: "Usuario o contraseña incorrectos.");

        const int duracion = 3600;
        var token = new JwtSecurityToken(jwt.Issuer, jwt.Audience,
            [new Claim(JwtRegisteredClaimNames.Sub, usuario.UsuarioId.ToString()),
             new Claim(JwtRegisteredClaimNames.UniqueName, usuario.NombreUsuario)],
            expires: DateTime.UtcNow.AddSeconds(duracion),
            signingCredentials: new SigningCredentials(jwt.Key, SecurityAlgorithms.HmacSha256));
        return new LoginResponse(new JwtSecurityTokenHandler().WriteToken(token), "Bearer", duracion);
    }
}

[ApiController]
[AllowAnonymous]
[Route("api/usuarios")]
public sealed class UsuariosController(InventarioDb db, IPasswordHasher<Usuario> hasher) : ControllerBase
{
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

[ApiController]
[Authorize]
[Route("api/productos")]
public sealed class ProductosController(ProductosService servicio, ILogger<ProductosController> logger) : ControllerBase
{
    [HttpGet]
    public Task<List<ProductoResponse>> Listar(string? buscar, CancellationToken ct,
        [Range(1, 1000000)] int pagina = 1, [Range(1, 100)] int limite = 25) =>
        servicio.Listar(buscar, pagina, limite, ct);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductoResponse>> Obtener(int id, CancellationToken ct)
    {
        var producto = await servicio.Obtener(id, ct);
        return producto is null ? Problem(statusCode: 404, title: "Producto no encontrado.") : producto;
    }

    [HttpPost]
    public Task<ActionResult<ProductoResponse>> Crear(ProductoRequest request, CancellationToken ct) =>
        Guardar(null, request, ct);

    [HttpPut("{id:int}")]
    public Task<ActionResult<ProductoResponse>> Actualizar(int id, ProductoRequest request, CancellationToken ct) =>
        Guardar(id, request, ct);

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct) =>
        await servicio.Eliminar(id, ct) ? NoContent() : Problem(statusCode: 404, title: "Producto no encontrado.");

    private async Task<ActionResult<ProductoResponse>> Guardar(int? id, ProductoRequest request, CancellationToken ct)
    {
        try
        {
            var (producto, error) = await servicio.Guardar(id, request, ct);
            if (error is not null)
                return Problem(statusCode: 400, title: error);
            if (producto is null)
                return Problem(statusCode: 404, title: "Producto no encontrado.");
            if (id is null)
                return CreatedAtAction(nameof(Obtener), new { id = producto.ProductoId }, producto);
            return producto;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 or 547 })
        {
            logger
                .LogWarning(ex, "Conflicto al guardar el producto {ProductoId}", id);
            return Problem(statusCode: 409, title: "El inventario contiene una combinación duplicada o una referencia inválida.");
        }
    }
}

[ApiController]
[Authorize]
[Route("api/proveedores")]
public sealed class ProveedoresController(InventarioDb db) : ControllerBase
{
    [HttpGet]
    public Task<List<ProveedorResponse>> Listar(CancellationToken ct) =>
        db.Proveedores.AsNoTracking().OrderBy(p => p.Nombre)
            .Select(p => new ProveedorResponse(p.ProveedorId, p.Nombre)).ToListAsync(ct);

    [HttpPost]
    public async Task<ActionResult<ProveedorResponse>> Crear(ProveedorRequest request, CancellationToken ct)
    {
        var proveedor = new Proveedor { Nombre = request.Nombre.Trim() };
        db.Proveedores.Add(proveedor);
        await db.SaveChangesAsync(ct);
        return StatusCode(201, new ProveedorResponse(proveedor.ProveedorId, proveedor.Nombre));
    }
}
