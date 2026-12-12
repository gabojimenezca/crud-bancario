using Microsoft.EntityFrameworkCore;

public sealed class ParametrosServicio(InventarioDb db)
{
    public async Task<Parametros> Obtener(CancellationToken ct = default) =>
        await db.Set<Parametros>().AsNoTracking().SingleOrDefaultAsync(p => p.Id == 1, ct)
            ?? throw new InvalidOperationException("Falta la configuración de validación en dbo.Parametros.");

    public static string? ValidarUsuario(Parametros p, string? nombre, string? password, bool registro)
    {
        if (string.IsNullOrWhiteSpace(nombre) || nombre.Trim().Length > p.UsuarioNombreMax)
            return $"El nombre de usuario debe tener entre 1 y {p.UsuarioNombreMax} caracteres.";
        if (string.IsNullOrWhiteSpace(password) || password.Length > p.PasswordMax ||
            (registro && password.Length < p.PasswordMin))
            return registro
                ? $"La contraseña debe tener entre {p.PasswordMin} y {p.PasswordMax} caracteres."
                : $"La contraseña debe tener entre 1 y {p.PasswordMax} caracteres.";
        return null;
    }
}
