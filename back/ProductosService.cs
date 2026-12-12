using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

public sealed class ProductosService(InventarioDb db)
{
    private static readonly Expression<Func<Producto, ProductoResponse>> Proyeccion = p =>
        new ProductoResponse(p.ProductoId, p.Nombre, p.Descripcion, p.Existencias
            .OrderBy(i => i.InventarioId)
            .Select(i => new ExistenciaResponse(i.InventarioId, i.ProveedorId,
                i.Proveedor == null ? null : i.Proveedor.Nombre, i.NumeroLote, i.Precio, i.Stock))
            .ToList());

    public Task<List<ProductoResponse>> Listar(string? buscar, int pagina, int limite, CancellationToken ct)
    {
        var consulta = db.Productos.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(buscar))
            consulta = consulta.Where(p => p.Nombre.Contains(buscar.Trim()));
        return consulta.OrderBy(p => p.ProductoId).Skip((pagina - 1) * limite).Take(limite)
            .Select(Proyeccion).ToListAsync(ct);
    }

    public Task<ProductoResponse?> Obtener(int id, CancellationToken ct) =>
        db.Productos.AsNoTracking().Where(p => p.ProductoId == id).Select(Proyeccion)
            .SingleOrDefaultAsync(ct);

    public async Task<(ProductoResponse? Producto, string? Error)> Guardar(
        int? id, ProductoRequest request, CancellationToken ct)
    {
        var filas = request.Existencias;
        if (filas.Any(i => i is null))
            return (null, "Cada existencia debe ser un objeto.");
        if (filas.Any(i => i.ProveedorId is null && string.IsNullOrWhiteSpace(i.NumeroLote)))
            return (null, "Cada existencia requiere un proveedor o un número de lote.");
        if (filas.Any(i => i.Precio.HasValue && decimal.Round(i.Precio.Value, 2) != i.Precio.Value))
            return (null, "El precio admite hasta dos decimales.");

        var nuevas = filas.Select(i => new Existencia
        {
            ProveedorId = i.ProveedorId,
            NumeroLote = Limpiar(i.NumeroLote),
            Precio = i.Precio!.Value,
            Stock = i.Stock!.Value
        }).ToList();
        if (nuevas.GroupBy(i => (i.ProveedorId, i.NumeroLote?.ToUpperInvariant())).Any(g => g.Count() > 1))
            return (null, "La combinación de proveedor y lote debe ser única por producto.");

        var proveedores = nuevas.Where(i => i.ProveedorId.HasValue)
            .Select(i => i.ProveedorId!.Value).Distinct().ToArray();
        if (proveedores.Length > 0 &&
            await db.Proveedores.CountAsync(p => proveedores.Contains(p.ProveedorId), ct) != proveedores.Length)
            return (null, "Uno o más proveedores no existen.");

        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, ct);
        var producto = id.HasValue
            ? await db.Productos.Include(p => p.Existencias).SingleOrDefaultAsync(p => p.ProductoId == id, ct)
            : new Producto();
        if (producto is null)
            return (null, null);
        if (!id.HasValue)
            db.Productos.Add(producto);
        producto.Nombre = request.Nombre.Trim();
        producto.Descripcion = Limpiar(request.Descripcion);

        foreach (var anterior in producto.Existencias.ToArray())
        {
            var actual = nuevas.Find(i => i.ProveedorId == anterior.ProveedorId &&
                string.Equals(i.NumeroLote, anterior.NumeroLote, StringComparison.OrdinalIgnoreCase));
            if (actual is null)
            {
                db.Inventario.Remove(anterior);
                continue;
            }
            anterior.NumeroLote = actual.NumeroLote;
            anterior.Precio = actual.Precio;
            anterior.Stock = actual.Stock;
            nuevas.Remove(actual);
        }
        producto.Existencias.AddRange(nuevas);
        await db.SaveChangesAsync(ct);
        var resultado = await Obtener(producto.ProductoId, ct);
        await transaction.CommitAsync(ct);
        return (resultado, null);
    }

    public async Task<bool> Eliminar(int id, CancellationToken ct) =>
        await db.Productos.Where(p => p.ProductoId == id).ExecuteDeleteAsync(ct) > 0;

    private static string? Limpiar(string? texto) =>
        string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
}
