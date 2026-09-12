using LinkPulse.Server.Services;
using Xunit;

namespace LinkPulse.Tests;

public class DeviceDetectorTests
{
    [Theory]
    [InlineData("Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)")]
    [InlineData("Mozilla/5.0 (compatible; Bingbot/2.0; +http://www.bing.com/bingbot.htm)")]
    [InlineData("Twitterbot/1.0")]
    [InlineData("curl/7.68.0 spider")]
    [InlineData("Yahoo! Slurp")]
    public void DetectDeviceType_IdentifiesBotUserAgents(string userAgent)
    {
        var result = DetectorDispositivo.DetectarTipo(userAgent);
        Assert.Equal("Bot", result);
    }

    [Theory]
    [InlineData("Mozilla/5.0 (iPhone; CPU iPhone OS 14_7_1 like Mac OS X) AppleWebKit/605.1.15")]
    [InlineData("Mozilla/5.0 (Linux; Android 11; Mobile) AppleWebKit/537.36")]
    [InlineData("Mozilla/5.0 (iPod touch; CPU iPhone OS 12_0 like Mac OS X)")]
    public void DetectDeviceType_IdentifiesMobileUserAgents(string userAgent)
    {
        var result = DetectorDispositivo.DetectarTipo(userAgent);
        Assert.Equal("Mobile", result);
    }

    [Theory]
    [InlineData("Mozilla/5.0 (iPad; CPU OS 14_7_1 like Mac OS X) AppleWebKit/605.1.15")]
    [InlineData("Mozilla/5.0 (Linux; Android 10; Tablet) AppleWebKit/537.36")]
    public void DetectDeviceType_IdentifiesTabletUserAgents(string userAgent)
    {
        var result = DetectorDispositivo.DetectarTipo(userAgent);
        Assert.Equal("Tablet", result);
    }

    [Theory]
    [InlineData("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/115.0.0.0 Safari/537.36")]
    [InlineData("Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/115.0.0.0 Safari/537.36")]
    [InlineData("Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/115.0.0.0 Safari/537.36")]
    public void DetectDeviceType_IdentifiesDesktopUserAgents(string userAgent)
    {
        var result = DetectorDispositivo.DetectarTipo(userAgent);
        Assert.Equal("Desktop", result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void DetectDeviceType_ReturnsUnknown_WhenUserAgentIsNullOrEmpty(string? userAgent)
    {
        var result = DetectorDispositivo.DetectarTipo(userAgent);
        Assert.Equal("Desconhecido", result);
    }
}
