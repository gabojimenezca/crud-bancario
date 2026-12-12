using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Authorize]
[Route("api/proveedores")]
public sealed class ProveedoresController(InventarioDb db) : ControllerBase
{
    [EndpointSummary("Listar proveedores")]
    [HttpGet]
    public Task<List<ProveedorResponse>> Listar(CancellationToken ct) =>
        db.Proveedores.AsNoTracking().OrderBy(p => p.Nombre)
            .Select(p => new ProveedorResponse(p.ProveedorId, p.Nombre)).ToListAsync(ct);

    [EndpointSummary("Crear proveedor")]
    [HttpPost]
    public async Task<ActionResult<ProveedorResponse>> Crear(ProveedorRequest request, CancellationToken ct)
    {
        var proveedor = new Proveedor { Nombre = request.Nombre.Trim() };
        db.Proveedores.Add(proveedor);
        await db.SaveChangesAsync(ct);
        return StatusCode(201, new ProveedorResponse(proveedor.ProveedorId, proveedor.Nombre));
    }
}
