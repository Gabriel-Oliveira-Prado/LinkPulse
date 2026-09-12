using LinkPulse.Server.Configuration;
using Resend;
namespace LinkPulse.Server.Services;

public static class ConfiguracaoEmailAutenticacao
{
    public static IServiceCollection AdicionarEmailAutenticacao(
        this IServiceCollection services,
        IConfiguration configuracao)
    {
        var secao = configuracao.GetSection("Email");
        services.Configure<ConfiguracaoEmail>(secao);
        var configuracaoEmail = secao.Get<ConfiguracaoEmail>() ?? new ConfiguracaoEmail();

        if (!ValidacaoConfiguracaoEmail.EstaCompleta(configuracaoEmail))
        {
            services.AddSingleton<EmissorEmailAutenticacao>();
            return services;
        }

        services.AddHttpClient<ResendClient>();
        services.Configure<ResendClientOptions>(opcoesResend =>
            opcoesResend.ApiToken = configuracaoEmail.TokenApi!);
        services.AddTransient<IResend, ResendClient>();
        services.AddTransient<EmissorEmailAutenticacao>();
        return services;
    }
}
