using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

public sealed class ValidarParametrosFiltro(ParametrosServicio servicio) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var solicitud = context.ActionArguments.Values.FirstOrDefault(
            valor => valor is LoginRequest or CrearUsuarioRequest or ProductoRequest or ProveedorRequest);
        if (solicitud is null)
        {
            await next();
            return;
        }

        var p = await servicio.Obtener(context.HttpContext.RequestAborted);
        var error = solicitud switch
        {
            LoginRequest login => ParametrosServicio.ValidarUsuario(p, login.NombreUsuario, login.Password, false),
            CrearUsuarioRequest usuario => ParametrosServicio.ValidarUsuario(p, usuario.NombreUsuario, usuario.Password, true),
            ProductoRequest producto => ValidarProducto(p, producto),
            ProveedorRequest proveedor when proveedor.Nombre.Trim().Length > p.ProveedorNombreMax =>
                $"El nombre del proveedor admite hasta {p.ProveedorNombreMax} caracteres.",
            _ => null
        };

        if (error is null)
        {
            await next();
            return;
        }

        context.Result = new BadRequestObjectResult(new ProblemDetails { Status = 400, Title = error });
    }

    private static string? ValidarProducto(Parametros p, ProductoRequest producto)
    {
        if (producto.Nombre.Trim().Length > p.ProductoNombreMax)
            return $"El nombre del producto admite hasta {p.ProductoNombreMax} caracteres.";
        if (producto.Descripcion?.Trim().Length > p.DescripcionMax)
            return $"La descripción admite hasta {p.DescripcionMax} caracteres.";

        foreach (var fila in producto.Existencias)
        {
            if (fila is null)
                return "Cada existencia debe ser un objeto.";
            if (fila.ProveedorId is int proveedor && (proveedor < p.ProveedorIdMin || proveedor > p.ProveedorIdMax))
                return $"El identificador de proveedor debe estar entre {p.ProveedorIdMin} y {p.ProveedorIdMax}.";
            if (fila.NumeroLote?.Trim().Length > p.LoteMax)
                return $"El número de lote admite hasta {p.LoteMax} caracteres.";
            if (fila.Precio is not decimal precio || precio < p.PrecioMin || precio > p.PrecioMax)
                return $"El precio debe estar entre {p.PrecioMin} y {p.PrecioMax}.";
            if (decimal.Round(precio, p.PrecioDecimales) != precio)
                return $"El precio admite hasta {p.PrecioDecimales} decimales.";
            if (fila.Stock is not int stock || stock < p.StockMin || stock > p.StockMax)
                return $"El stock debe estar entre {p.StockMin} y {p.StockMax}.";
        }

        return null;
    }
}
