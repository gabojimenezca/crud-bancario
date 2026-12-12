using Microsoft.EntityFrameworkCore;

public sealed class ParametrosServicio(InventarioDb db)
{
    public async Task<Parametros> Obtener(CancellationToken ct = default) =>
        await db.Set<Parametros>().AsNoTracking().SingleOrDefaultAsync(p => p.Id == 1, ct)
            ?? throw new InvalidOperationException("Falta la configuración de validación en dbo.Parametros.");

    public static string? ValidarUsuario(Parametros p, string? nombre, string? password)
    {
        if (string.IsNullOrWhiteSpace(nombre) || nombre.Trim().Length > p.LongitudUsuario)
            return $"El nombre de usuario debe tener entre 1 y {p.LongitudUsuario} caracteres.";
        if (string.IsNullOrWhiteSpace(password) || password.Length > p.LongitudPassword)
            return $"Escribe una contraseña de hasta {p.LongitudPassword} caracteres.";
        return null;
    }
}
