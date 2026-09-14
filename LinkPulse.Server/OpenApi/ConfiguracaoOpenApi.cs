using LinkPulse.Server.Security;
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
                    
                    A autenticação usa uma sessão visitante ou de conta em cookie HttpOnly, sem API key ou Bearer token.
                    Visitantes podem manter até 3 links e consultar seus analytics, retidos por até 180 dias.
                    Contas locais removem esse limite, preservam o histórico e permitem recuperar links em outros navegadores.
                    Cada proprietário gerencia e analisa somente seus links.
                    Redirecionamentos e health checks permanecem públicos.
                    
                    **Como testar no Swagger (Try it out):**
                    1. Execute `GET /api/v1/auth/csrf` e copie o campo `token` da resposta.
                    2. Execute `POST /api/v1/auth/session`, preenchendo `X-CSRF-TOKEN` com esse token.
                    3. Execute novamente `GET /api/v1/auth/csrf`, pois a identidade da sessão mudou.
                    4. Use o novo token no campo `X-CSRF-TOKEN` das operações de escrita.

                    O navegador armazena e envia os cookies automaticamente na mesma origem.
                    Não preencha o cookie no botão Authorize: o Swagger não consegue definir cookies HttpOnly manualmente.
                    Clientes externos devem preservar os cookies de todas as respostas (cookie jar).
                    Busque outro token CSRF após login, cadastro ou qualquer troca de identidade/sessão.
                    Sessão ausente/inválida retorna 401; operação exclusiva de conta retorna 403 para visitantes;
                    token CSRF ausente/inválido retorna 400.

                    **Rate limiting em produção (por IP, em janelas de 1 minuto, compartilhado por política):**
                    - Criação de sessão: 10 requisições.
                    - Cadastro, login, recuperação/redefinição/alteração de senha e exclusão de conta: 5 requisições.
                    - Criação de links: 10 requisições; demais operações de links: 30 requisições.
                    - Logout, revogação de sessões, consulta da sessão, CSRF e rotas públicas: sem política de rate limiting.
                    Em Development, os limites são 30 para sessão/conta e 1000 para criação/gerenciamento de links.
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

            options.AddSecurityDefinition(DefinicoesSessaoAnonima.EsquemaAutenticacao, new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.ApiKey,
                In = ParameterLocation.Cookie,
                Name = DefinicoesSessaoAnonima.NomeCookie,
                Description = "Cookie HttpOnly emitido por POST /api/v1/auth/session ou login. " +
                    "O navegador o envia automaticamente; clientes externos devem manter um cookie jar."
            });
            options.OperationFilter<FiltroSegurancaOpenApi>();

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
        if (app.Environment.IsDevelopment())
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
