using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

public sealed class ValidarParametrosFiltro(ParametrosServicio servicio) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var solicitud = context.ActionArguments.Values.FirstOrDefault(
            valor => valor is LoginRequest or CrearUsuarioRequest or ProductoRequest or ProveedorRequest);
        // Un ingreso con clave primero comprueba si ya tiene un resultado guardado.
        if (solicitud is null ||
            (solicitud is ProductoRequest && HttpMethods.IsPost(context.HttpContext.Request.Method) &&
                context.HttpContext.Request.Headers.ContainsKey("Idempotency-Key")))
        {
            await next();
            return;
        }

        var p = await servicio.Obtener(context.HttpContext.RequestAborted);
        var error = solicitud switch
        {
            LoginRequest login => ParametrosServicio.ValidarUsuario(p, login.NombreUsuario, login.Password),
            CrearUsuarioRequest usuario => ParametrosServicio.ValidarUsuario(p, usuario.NombreUsuario, usuario.Password),
            ProductoRequest producto => ValidarProducto(p, producto),
            ProveedorRequest proveedor when proveedor.Nombre.Trim().Length > p.LongitudProveedor =>
                $"El nombre del proveedor admite hasta {p.LongitudProveedor} caracteres.",
            _ => null
        };

        if (error is null)
        {
            await next();
            return;
        }

        context.Result = new BadRequestObjectResult(new ProblemDetails { Status = 400, Title = error });
    }

    public static string? ValidarProducto(Parametros p, ProductoRequest producto)
    {
        if (producto.Nombre.Trim().Length > p.LongitudProducto)
            return $"El nombre del producto admite hasta {p.LongitudProducto} caracteres.";
        if (producto.Descripcion?.Trim().Length > p.LongitudDescripcion)
            return $"La descripción admite hasta {p.LongitudDescripcion} caracteres.";

        foreach (var fila in producto.Existencias)
        {
            if (fila is null)
                return "Cada existencia debe ser un objeto.";
            if (fila.ProveedorId is int proveedor && (proveedor < 1 || proveedor > p.ProveedorId))
                return $"El identificador de proveedor debe estar entre 1 y {p.ProveedorId}.";
            if (fila.NumeroLote?.Trim().Length > p.LongitudLote)
                return $"El número de lote admite hasta {p.LongitudLote} caracteres.";
            if (fila.Precio is not decimal precio || precio < 0 || precio > p.Precio)
                return $"El precio debe estar entre 0 y {p.Precio}.";
            if (decimal.Round(precio, p.PrecioDecimales) != precio)
                return $"El precio admite hasta {p.PrecioDecimales} decimales.";
            if (fila.Stock is not int stock || stock < 0 || stock > p.Stock)
                return $"El stock debe estar entre 0 y {p.Stock}.";
        }

        return null;
    }
}
