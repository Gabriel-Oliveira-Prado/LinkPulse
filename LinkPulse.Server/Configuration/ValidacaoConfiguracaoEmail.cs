using System.Net.Mail;
namespace LinkPulse.Server.Configuration;

public static class ValidacaoConfiguracaoEmail
{
    public static bool EstaCompleta(ConfiguracaoEmail configuracao) =>
        !string.IsNullOrWhiteSpace(configuracao.TokenApi) &&
        !string.IsNullOrWhiteSpace(configuracao.AssuntoRedefinicaoSenha) &&
        MailAddress.TryCreate(configuracao.Remetente, out _) &&
        Uri.TryCreate(configuracao.UrlPublica, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttps ||
         (uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback));
}