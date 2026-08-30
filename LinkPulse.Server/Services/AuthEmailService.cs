using Microsoft.Extensions.Options;
using Resend;
using System.Net;
using System.Net.Mail;

namespace LinkPulse.Server.Services;

public sealed class EmailDeliveryOptions
{
    public string ApiToken { get; set; } = string.Empty;
    public string From { get; set; } = string.Empty;
    public string PublicBaseUrl { get; set; } = string.Empty;
    public int PasswordResetMinutes { get; set; } = 30;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ApiToken) &&
        MailAddress.TryCreate(From, out _) &&
        Uri.TryCreate(PublicBaseUrl, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttps ||
         (uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback));
}

public interface IAuthEmailSender
{
    bool IsConfigured { get; }
    Task SendPasswordResetAsync(string email, string token, CancellationToken cancellationToken);
}

public sealed class DisabledAuthEmailSender : IAuthEmailSender
{
    public bool IsConfigured => false;

    public Task SendPasswordResetAsync(string email, string token, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("O envio de e-mail não está configurado.");
}

public sealed class ResendAuthEmailSender(
    IResend resend,
    IOptions<EmailDeliveryOptions> options) : IAuthEmailSender
{
    private readonly EmailDeliveryOptions _options = options.Value;

    public bool IsConfigured => _options.IsConfigured;

    public async Task SendPasswordResetAsync(
        string email,
        string token,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var message = CriarMensagemRedefinicao(_options, email, token);

        await resend.EmailSendAsync(message);
        cancellationToken.ThrowIfCancellationRequested();
    }

    internal static EmailMessage CriarMensagemRedefinicao(
        EmailDeliveryOptions opcoes,
        string email,
        string token)
    {
        int minutosRedefinicao = Math.Clamp(opcoes.PasswordResetMinutes, 10, 120);
        string urlRedefinicao = $"{opcoes.PublicBaseUrl.TrimEnd('/')}/#resetToken={Uri.EscapeDataString(token)}";
        string urlRedefinicaoSegura = WebUtility.HtmlEncode(urlRedefinicao);
        var mensagem = new EmailMessage
        {
            From = opcoes.From,
            Subject = "Redefina sua senha do LinkPulse",
            HtmlBody = $"""
                <p>Recebemos uma solicitação para redefinir sua senha do LinkPulse.</p>
                <p><a href="{urlRedefinicaoSegura}">Redefinir minha senha</a></p>
                <p>O link expira em {minutosRedefinicao} minutos e só pode ser usado uma vez.</p>
                <p>Se você não fez esta solicitação, ignore este e-mail.</p>
                """
        };
        mensagem.To.Add(email);

        return mensagem;
    }
}

public static class AuthEmailServiceExtensions
{
    public static IServiceCollection AddAuthEmailDelivery(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var section = configuration.GetSection("Email");
        services.Configure<EmailDeliveryOptions>(section);
        var options = section.Get<EmailDeliveryOptions>() ?? new EmailDeliveryOptions();

        if (!options.IsConfigured)
        {
            services.AddSingleton<IAuthEmailSender, DisabledAuthEmailSender>();
            return services;
        }

        services.AddHttpClient<ResendClient>();
        services.Configure<ResendClientOptions>(resendOptions =>
            resendOptions.ApiToken = options.ApiToken);
        services.AddTransient<IResend, ResendClient>();
        services.AddTransient<IAuthEmailSender, ResendAuthEmailSender>();
        return services;
    }
}
