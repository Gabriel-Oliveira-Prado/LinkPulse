using LinkPulse.Server.Configuration;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Services;
using Xunit;

namespace LinkPulse.Tests;

public sealed class EmissorEmailAutenticacaoTests
{
    [Fact(DisplayName = "E-mail de redefinição deve conter link seguro, temporário e sem token na consulta")]
    public void CriarMensagemRedefinicao_GeraConteudoSeguro()
    {
        var configuracao = new ConfiguracaoEmail
        {
            TokenApi = "token-usado-apenas-no-teste",
            Remetente = "LinkPulse <nao-responda@example.com>",
            UrlPublica = "https://linkpulse.example/",
            AssuntoRedefinicaoSenha = "Redefina sua senha do LinkPulse",
            MinutosValidadeRedefinicaoSenha = 30
        };

        var dados = new EmailRedefinicaoSenhaDTO(
            "pessoa@example.com",
            "token+com&caracteres<especiais>");
        var mensagem = EmissorEmailAutenticacao.CriarMensagemRedefinicao(
            configuracao,
            dados);

        Assert.Equal(configuracao.Remetente, mensagem.From);
        Assert.Equal("pessoa@example.com", mensagem.To.Single());
        Assert.Equal("Redefina sua senha do LinkPulse", mensagem.Subject);
        Assert.Contains("/#resetToken=token%2Bcom%26caracteres%3Cespeciais%3E", mensagem.HtmlBody);
        Assert.DoesNotContain("?resetToken=", mensagem.HtmlBody);
        Assert.Contains("expira em 30 minutos", mensagem.HtmlBody);
        Assert.Contains("só pode ser usado uma vez", mensagem.HtmlBody);
        Assert.DoesNotContain("{{", mensagem.HtmlBody);
    }
}
