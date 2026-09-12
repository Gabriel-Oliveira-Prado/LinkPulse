using Microsoft.OpenApi.Models;
namespace LinkPulse.Server.OpenApi;

public static class ConfiguracaoOpenApi
{
    public static IServiceCollection AdicionarDocumentacaoOpenApi(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddEndpointsApiExplorer();

        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "LinkPulse API",
                Version = "v1",
                Description = """
                    API de encurtamento de links com análise de cliques em tempo real.
                    
                    O navegador recebe automaticamente uma sessão visitante em cookie HttpOnly, sem cadastro obrigatório.
                    Visitantes podem manter até 3 links e consultar seus analytics, retidos por até 180 dias.
                    Contas locais removem esse limite, preservam o histórico e permitem recuperar links em outros navegadores.
                    Cada proprietário gerencia e analisa somente seus links.
                    Redirecionamentos e health checks permanecem públicos.
                    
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

            var baseUrl = configuration["OpenApi:BaseUrl"];
            if (!string.IsNullOrWhiteSpace(baseUrl))
            {
                options.AddServer(new OpenApiServer { Url = baseUrl });
            }
        });

        return services;
    }

    public static WebApplication UsarDocumentacaoOpenApi(this WebApplication app)
    {
        if (app.Environment.IsDevelopment() || app.Environment.IsStaging())
        {
            app.UseSwagger();
            app.UseSwaggerUI(ui =>
            {
                ui.SwaggerEndpoint("/swagger/v1/swagger.json", "LinkPulse API v1");
                ui.RoutePrefix = "swagger";
                ui.DocumentTitle = "LinkPulse — API Docs";
            });
        }

        return app;
    }
}
