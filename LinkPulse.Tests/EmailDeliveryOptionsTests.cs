using LinkPulse.Server.Services;
using Xunit;

namespace LinkPulse.Tests;

public sealed class EmailDeliveryOptionsTests
{
    [Theory(DisplayName = "Configuração de e-mail deve exigir uma URL pública segura")]
    [InlineData("https://links.example.com", true)]
    [InlineData("http://localhost:5180", true)]
    [InlineData("http://links.example.com", false)]
    [InlineData("ftp://localhost", false)]
    public void IsConfigured_ValidatesPublicUrl(string publicBaseUrl, bool expected)
    {
        var options = new EmailDeliveryOptions
        {
            ApiToken = "token-de-teste",
            From = "LinkPulse <nao-responda@example.com>",
            PublicBaseUrl = publicBaseUrl
        };

        Assert.Equal(expected, options.IsConfigured);
    }

    [Fact(DisplayName = "Configuração de e-mail deve exigir token e remetente")]
    public void IsConfigured_RequiresTokenAndSender()
    {
        var options = new EmailDeliveryOptions
        {
            PublicBaseUrl = "https://links.example.com"
        };

        Assert.False(options.IsConfigured);
    }
}
