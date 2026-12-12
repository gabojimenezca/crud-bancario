using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Authorize]
[Route("api/productos")]
public sealed class ProductosController(ProductosService servicio, ILogger<ProductosController> logger) : ControllerBase
{
    [EndpointSummary("Consultar límites de stock")]
    [HttpGet("limites-stock")]
    public async Task<LimitesStockResponse> LimitesStock([FromServices] ParametrosServicio parametros, CancellationToken ct)
    {
        var limites = await parametros.Obtener(ct);
        return new LimitesStockResponse(limites.StockMin, limites.StockMax);
    }

    [EndpointSummary("Listar y buscar productos")]
    [HttpGet]
    public Task<List<ProductoResponse>> Listar(string? buscar, CancellationToken ct,
        [Range(1, 1000000)] int pagina = 1, [Range(1, 100)] int limite = 25) =>
        servicio.Listar(buscar, pagina, limite, ct);

    [EndpointSummary("Buscar producto por ID")]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductoResponse>> Obtener(int id, CancellationToken ct)
    {
        var producto = await servicio.Obtener(id, ct);
        return producto is null ? Problem(statusCode: 404, title: "Producto no encontrado.") : producto;
    }

    [EndpointSummary("Ingresar producto")]
    [HttpPost]
    public Task<ActionResult<ProductoResponse>> Crear(ProductoRequest request, CancellationToken ct) =>
        Guardar(null, request, ct);

    [EndpointSummary("Editar producto")]
    [HttpPut("{id:int}")]
    public Task<ActionResult<ProductoResponse>> Actualizar(int id, ProductoRequest request, CancellationToken ct) =>
        Guardar(id, request, ct);

    [EndpointSummary("Eliminar producto")]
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
