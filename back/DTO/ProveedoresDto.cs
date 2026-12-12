using System.ComponentModel.DataAnnotations;

public sealed record ProveedorRequest([Required] string Nombre);
public sealed record ProveedorResponse(int ProveedorId, string Nombre);
