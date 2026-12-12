using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

public sealed class ResumenSwaggerFiltro : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var resumen = context.ApiDescription.ActionDescriptor.EndpointMetadata
            .OfType<IEndpointSummaryMetadata>()
            .LastOrDefault();
        if (resumen is not null)
            operation.Summary = resumen.Summary;
    }
}
