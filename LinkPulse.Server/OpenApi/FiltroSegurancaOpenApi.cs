using LinkPulse.Server.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace LinkPulse.Server.OpenApi;

public sealed class FiltroSegurancaOpenApi : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var metadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;
        var autorizacoes = metadata.OfType<IAuthorizeData>().ToArray();
        if (autorizacoes.Length > 0 && !metadata.OfType<IAllowAnonymous>().Any())
        {
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = DefinicoesSessaoAnonima.EsquemaAutenticacao
                    }
                }] = Array.Empty<string>()
            });
            operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Sessão ausente ou inválida." });
            if (autorizacoes.Any(a => a.Policy == DefinicoesSessaoAnonima.PoliticaAutorizacaoConta))
                operation.Responses.TryAdd("403", new OpenApiResponse { Description = "É necessário entrar em uma conta." });
        }

        if (context.ApiDescription.RelativePath?.StartsWith("api/", StringComparison.Ordinal) == true &&
            context.ApiDescription.HttpMethod is not ("GET" or "HEAD" or "OPTIONS"))
        {
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "X-CSRF-TOKEN",
                In = ParameterLocation.Header,
                Required = true,
                Schema = new OpenApiSchema { Type = "string" },
                Description = "Token retornado por GET /api/v1/auth/csrf, usando os mesmos cookies. " +
                    "Obtenha outro token após criar ou trocar a sessão."
            });
        }
    }
}
