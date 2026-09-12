using LinkPulse.Server.Services;

namespace LinkPulse.Server.Configuration;

/// <summary>
/// Registra as regras de negócio, cache e tarefas executadas em segundo plano.
/// </summary>
public static class ConfiguracaoServicosLinkPulse
{
    public static WebApplicationBuilder AdicionarServicosLinkPulse(this WebApplicationBuilder builder)
    {
        // Nos testes o cache distribuído é substituído pelo comportamento local do LinkCache.
        if (!builder.Environment.IsEnvironment("Testing"))
            builder.AddRedisClient("cache");

        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<LinkCache>();
        builder.Services.AddSingleton<FilaCliques>();

        builder.Services.AddScoped<GerenciadorLinks>();
        builder.Services.AddScoped<AnalisadorLinks>();
        builder.Services.AddScoped<GerenciadorUsuarios>();
        builder.Services.AddScoped<GerenciadorRecuperacaoConta>();

        builder.Services.AddHostedService<ProcessadorCliques>();
        if (!builder.Environment.IsEnvironment("Testing"))
            builder.Services.AddHostedService<LimpadorAnalytics>();

        return builder;
    }
}
