using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

public sealed class IngresosService(InventarioDb db, ProductosService productos, ParametrosServicio parametros)
{
    public async Task<(ProductoResponse? Producto, string? Error, bool Conflicto)> Crear(
        int usuarioId, string clave, ProductoRequest solicitud, CancellationToken ct)
    {
        var claveHash = Hash(clave);
        var solicitudHash = Hash(JsonSerializer.Serialize(solicitud));
        var recurso = $"IngresarProducto:{usuarioId}:{claveHash}";

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @resultado int;
            EXEC @resultado = sys.sp_getapplock @Resource = {recurso}, @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 10000;
            IF @resultado < 0 THROW 50011, 'La solicitud de ingreso sigue en proceso.', 1;
            """, ct);

        var anterior = await db.Set<IngresoIdempotente>().FindAsync([usuarioId, claveHash], ct);
        if (anterior is not null)
        {
            if (anterior.SolicitudHash != solicitudHash)
                return (null, "La clave de idempotencia ya se usó con otros datos.", true);

            var registrado = JsonSerializer.Deserialize<ProductoResponse>(anterior.RespuestaJson)
                ?? throw new InvalidOperationException("El resultado del ingreso no se pudo leer.");
            await transaction.CommitAsync(ct);
            return (registrado, null, false);
        }

        var limites = await parametros.Obtener(ct);
        var error = ValidarParametrosFiltro.ValidarProducto(limites, solicitud);
        if (error is not null)
            return (null, error, false);

        var (producto, errorGuardado) = await productos.Guardar(null, solicitud, ct);
        if (producto is null)
            return (null, errorGuardado, false);

        db.Add(new IngresoIdempotente
        {
            UsuarioId = usuarioId,
            ClaveHash = claveHash,
            SolicitudHash = solicitudHash,
            RespuestaJson = JsonSerializer.Serialize(producto),
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return (producto, null, false);
    }

    private static string Hash(string valor) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(valor)));
}
