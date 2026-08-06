using Microsoft.OpenApi.Models;

namespace LinkPulse.Server.OpenApi;

/// <summary>
/// Configura o Swagger / OpenAPI com:
/// - Documento versionado (v1)
/// - Esquema de segurança X-Api-Key
/// - Informações de contato e licença
/// - Servers para cada ambiente (dev, staging, prod)
/// 
/// Acesse em desenvolvimento: http://localhost:{porta}/swagger
/// </summary>
public static class OpenApiExtensions
{
    public static IServiceCollection AddOpenApiDocumentation(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddEndpointsApiExplorer();

        services.AddSwaggerGen(options =>
        {
            // ── Informações do documento ──────────────────────────────────────
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "LinkPulse API",
                Version = "v1",
                Description = """
                    API de encurtamento de links com análise de cliques em tempo real.
                    
                    **Autenticação:** todas as rotas `/api/v1/*` exigem o header `X-Api-Key`.  
                    Rotas públicas (redirecionamento `/r/{slug}`, `/health`, `/alive`) não requerem chave.
                    
                    **Rate Limiting:**
                    - `POST /api/v1/links` → 10 req/min por IP
                    - Demais rotas `/api/v1/*` → 30 req/min por IP
                    """,
                Contact = new OpenApiContact
                {
                    Name = "Gabriel Oliveira",
                    Url = new Uri("https://github.com/Gabriel-Oliveira-Prado/LinkPulse")
                },
                License = new OpenApiLicense
                {
                    Name = "MIT",
                    Url = new Uri("https://opensource.org/licenses/MIT")
                }
            });

            // ── Esquema de segurança: X-Api-Key header ────────────────────────
            const string securityScheme = "ApiKey";

            options.AddSecurityDefinition(securityScheme, new OpenApiSecurityScheme
            {
                Name = "X-Api-Key",
                Type = SecuritySchemeType.ApiKey,
                In = ParameterLocation.Header,
                Description = "Insira sua API Key no campo abaixo. Exemplo: `minha-chave-secreta`"
            });

            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = securityScheme
                        }
                    },
                    []
                }
            });

            // ── Servers por ambiente ──────────────────────────────────────────
            // Em produção, preencha via appsettings.{Environment}.json ou env vars.
            var baseUrl = configuration["OpenApi:BaseUrl"];
            if (!string.IsNullOrWhiteSpace(baseUrl))
            {
                options.AddServer(new OpenApiServer { Url = baseUrl });
            }
        });

        return services;
    }

    public static WebApplication UseOpenApiDocumentation(this WebApplication app)
    {
        // Expõe o Swagger UI apenas em Development e Staging
        if (app.Environment.IsDevelopment() || app.Environment.IsStaging())
        {
            app.UseSwagger();
            app.UseSwaggerUI(ui =>
            {
                ui.SwaggerEndpoint("/swagger/v1/swagger.json", "LinkPulse API v1");
                ui.RoutePrefix = "swagger";
                ui.DocumentTitle = "LinkPulse — API Docs";

                // Tema escuro para combinar com o visual do projeto
                ui.InjectStylesheet("/swagger-ui/custom.css");
            });
        }

        return app;
    }
}
