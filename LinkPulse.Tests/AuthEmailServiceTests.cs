using LinkPulse.Server.Services;
using Xunit;

namespace LinkPulse.Tests;

public sealed class AuthEmailServiceTests
{
    [Fact(DisplayName = "E-mail de redefinição deve conter link seguro, temporário e sem token na consulta")]
    public void CriarMensagemRedefinicao_GeraConteudoSeguro()
    {
        var opcoes = new EmailDeliveryOptions
        {
            ApiToken = "token-usado-apenas-no-teste",
            From = "LinkPulse <nao-responda@example.com>",
            PublicBaseUrl = "https://linkpulse.example/",
            PasswordResetMinutes = 30
        };

        var mensagem = ResendAuthEmailSender.CriarMensagemRedefinicao(
            opcoes,
            "pessoa@example.com",
            "token+com&caracteres<especiais>");

        Assert.Equal(opcoes.From, mensagem.From);
        Assert.Equal("pessoa@example.com", mensagem.To.Single());
        Assert.Equal("Redefina sua senha do LinkPulse", mensagem.Subject);
        Assert.Contains("/#resetToken=token%2Bcom%26caracteres%3Cespeciais%3E", mensagem.HtmlBody);
        Assert.DoesNotContain("?resetToken=", mensagem.HtmlBody);
        Assert.Contains("expira em 30 minutos", mensagem.HtmlBody);
        Assert.Contains("só pode ser usado uma vez", mensagem.HtmlBody);
    }
}
