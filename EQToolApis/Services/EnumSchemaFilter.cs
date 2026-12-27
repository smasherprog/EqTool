using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Text.Json.Nodes;

namespace EQToolApis.Services
{
    public class EnumSchemaFilter : ISchemaFilter
    {
        public void Apply(IOpenApiSchema model, SchemaFilterContext context)
        {
            if (context.Type.IsEnum && model is OpenApiSchema schema)
            {
                schema.Enum = Enum.GetNames(context.Type)
                    .Select(name => (JsonNode)JsonValue.Create($"{Convert.ToInt64(Enum.Parse(context.Type, name))} = {name}"))
                    .ToList();
            }
        }
    }
}
