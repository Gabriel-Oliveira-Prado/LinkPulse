using LinkPulse.Server.Configuration;
using Xunit;

namespace LinkPulse.Tests;

public sealed class ConfiguracaoEmailTests
{
    [Theory(DisplayName = "Configuração de e-mail deve exigir uma URL pública segura")]
    [InlineData("https://links.example.com", true)]
    [InlineData("http://localhost:5180", true)]
    [InlineData("http://links.example.com", false)]
    [InlineData("ftp://localhost", false)]
    public void EstaCompleta_ValidaUrlPublica(string urlPublica, bool esperado)
    {
        var configuracao = new ConfiguracaoEmail
        {
            TokenApi = "token-de-teste",
            Remetente = "LinkPulse <nao-responda@example.com>",
            UrlPublica = urlPublica,
            AssuntoRedefinicaoSenha = "Redefina sua senha do LinkPulse"
        };

        Assert.Equal(esperado, ValidacaoConfiguracaoEmail.EstaCompleta(configuracao));
    }

    [Fact(DisplayName = "Configuração de e-mail deve exigir token e remetente")]
    public void EstaCompleta_ExigeTokenERemetente()
    {
        var configuracao = new ConfiguracaoEmail
        {
            UrlPublica = "https://links.example.com"
        };

        Assert.False(ValidacaoConfiguracaoEmail.EstaCompleta(configuracao));
    }
}
