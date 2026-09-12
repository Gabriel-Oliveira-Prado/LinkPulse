using LinkPulse.Server.Security;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace LinkPulse.Tests;

public sealed class PrivacidadeAnalyticsTests
{
    [Theory]
    [InlineData("https://example.com/private/path?token=secret#fragment", "https://example.com")]
    [InlineData("http://example.com:8080/path", "http://example.com:8080")]
    [InlineData("https://user:password@example.com/path", "https://example.com")]
    [InlineData("javascript:alert(1)", null)]
    [InlineData("not-a-url", null)]
    public void MinimizarReferenciador_MantemSomenteOrigemHttp(string entrada, string? esperado)
    {
        Assert.Equal(esperado, PrivacidadeAnalytics.MinimizarReferenciador(entrada));
    }

    [Theory]
    [InlineData("Sec-GPC")]
    [InlineData("DNT")]
    public void DeveRegistrar_RespeitaSinaisPrivacidade(string cabecalho)
    {
        var cabecalhos = new HeaderDictionary { [cabecalho] = "1" };

        Assert.False(PrivacidadeAnalytics.DeveRegistrar(cabecalhos));
        Assert.True(PrivacidadeAnalytics.DeveRegistrar(cabecalhos, respeitarSinaisPrivacidade: false));
    }

    [Fact]
    public void RetencaoVisitante_NaoUltrapassaCentoEOitentaDias()
    {
        Assert.Equal(180, ConfiguracaoPrivacidade.LimitarDiasRetencaoVisitante(3650));
        Assert.Equal(1, ConfiguracaoPrivacidade.LimitarDiasRetencaoVisitante(0));
    }
}
