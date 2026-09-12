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
}
