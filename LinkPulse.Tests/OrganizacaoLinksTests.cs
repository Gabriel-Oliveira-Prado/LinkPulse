using LinkPulse.Server.Services;
using Xunit;

namespace LinkPulse.Tests;

public sealed class OrganizacaoLinksTests
{
    [Theory]
    [InlineData("=2+2")]
    [InlineData("+SOMA(A1:A2)")]
    [InlineData("-10+20")]
    [InlineData("@comando")]
    [InlineData("\t=2+2")]
    [InlineData("\r=2+2")]
    public void EscaparCsv_NeutralizaFormula(string valor)
    {
        string resultado = OrganizacaoLinks.EscaparCsv(valor);

        Assert.StartsWith("\"'", resultado, StringComparison.Ordinal);
    }

    [Fact]
    public void EscaparCsv_DuplicaAspas()
    {
        string resultado = OrganizacaoLinks.EscaparCsv("texto \"citado\"");

        Assert.Equal("\"texto \"\"citado\"\"\"", resultado);
    }

    [Theory]
    [InlineData("GO.Example.Test.", "go.example.test")]
    [InlineData(" links.exemplo.com ", "links.exemplo.com")]
    public void TentarNormalizarDominio_AceitaSomenteHost(string entrada, string esperado)
    {
        bool valido = OrganizacaoLinks.TentarNormalizarDominio(entrada, out string? resultado);

        Assert.True(valido);
        Assert.Equal(esperado, resultado);
    }

    [Theory]
    [InlineData("https://www.youtube.com/")]
    [InlineData("exemplo.com/caminho")]
    [InlineData("localhost")]
    [InlineData("127.0.0.1")]
    public void TentarNormalizarDominio_RejeitaUrlOuHostInadequado(string entrada)
    {
        Assert.False(OrganizacaoLinks.TentarNormalizarDominio(entrada, out _));
    }
}
