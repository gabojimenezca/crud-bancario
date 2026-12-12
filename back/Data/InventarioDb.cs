using Microsoft.EntityFrameworkCore;

public sealed class InventarioDb(DbContextOptions<InventarioDb> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<Proveedor> Proveedores => Set<Proveedor>();
    public DbSet<Existencia> Inventario => Set<Existencia>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<IngresoIdempotente>(entity =>
        {
            entity.ToTable("IngresosIdempotentes");
            entity.HasKey(i => new { i.UsuarioId, i.ClaveHash });
            entity.Property(i => i.ClaveHash).HasColumnType("char(64)");
            entity.Property(i => i.SolicitudHash).HasColumnType("char(64)");
        });
        model.Entity<Parametros>(entity =>
        {
            entity.ToTable("Parametros");
            entity.Property(p => p.Id).ValueGeneratedNever();
            entity.Property(p => p.Precio).HasPrecision(18, 2);
        });
        model.Entity<Usuario>(entity =>
        {
            entity.ToTable("Usuarios");
            entity.HasKey(u => u.UsuarioId);
            entity.Property(u => u.Activo).ValueGeneratedNever();
        });
        model.Entity<Producto>(entity =>
        {
            entity.ToTable("Productos");
            entity.HasKey(p => p.ProductoId);
        });
        model.Entity<Proveedor>(entity =>
        {
            entity.ToTable("Proveedores");
            entity.HasKey(p => p.ProveedorId);
        });
        model.Entity<Existencia>(entity =>
        {
            entity.ToTable("Inventario");
            entity.HasKey(i => i.InventarioId);
            entity.Property(i => i.Precio).HasPrecision(18, 2);
            entity.HasOne(i => i.Producto).WithMany(p => p.Existencias).HasForeignKey(i => i.ProductoId);
            entity.HasOne(i => i.Proveedor).WithMany().HasForeignKey(i => i.ProveedorId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}

public sealed class Usuario
{
    public int UsuarioId { get; set; }
    public string NombreUsuario { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public bool Activo { get; set; } = true;
}

public sealed class Producto
{
    public int ProductoId { get; set; }
    public string Nombre { get; set; } = "";
    public string? Descripcion { get; set; }
    public List<Existencia> Existencias { get; set; } = [];
}

public sealed class Proveedor
{
    public int ProveedorId { get; set; }
    public string Nombre { get; set; } = "";
}

public sealed class Existencia
{
    public int InventarioId { get; set; }
    public int ProductoId { get; set; }
    public Producto Producto { get; set; } = null!;
    public int? ProveedorId { get; set; }
    public Proveedor? Proveedor { get; set; }
    public string? NumeroLote { get; set; }
    public decimal Precio { get; set; }
    public int Stock { get; set; }
}
