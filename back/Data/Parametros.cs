public sealed class Parametros
{
    public int Id { get; set; }
    public int UsuarioNombreMax { get; set; }
    public int PasswordMin { get; set; }
    public int PasswordMax { get; set; }
    public int ProductoNombreMax { get; set; }
    public int DescripcionMax { get; set; }
    public int ProveedorNombreMax { get; set; }
    public int LoteMax { get; set; }
    public int ProveedorIdMin { get; set; }
    public int ProveedorIdMax { get; set; }
    public decimal PrecioMin { get; set; }
    public decimal PrecioMax { get; set; }
    public int PrecioDecimales { get; set; }
    public int StockMin { get; set; }
    public int StockMax { get; set; }
}
