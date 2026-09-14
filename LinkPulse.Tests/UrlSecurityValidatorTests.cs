using LinkPulse.Server.Services;
using Xunit;

namespace LinkPulse.Tests;

public class UrlSecurityValidatorTests
{
    [Theory]
    [InlineData("example.com", "https://example.com")]
    [InlineData("http://example.com", "http://example.com")]
    [InlineData("https://example.com/path?query=1", "https://example.com/path?query=1")]
    [InlineData("  github.com  ", "https://github.com")]
    public void NormalizeUrl_AppendsHttps_WhenSchemeIsMissing(string input, string expected)
    {
        var result = ValidadorSegurancaUrl.NormalizarUrl(input);
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ValidateUrl_RejectsNullOrEmpty(string? input)
    {
        var (isValid, errorMessage) = ValidadorSegurancaUrl.ValidarUrl(input!);
        Assert.False(isValid);
        Assert.Contains("vazia", errorMessage);
    }

    [Theory]
    [InlineData("ftp://files.example.com")]
    [InlineData("file:///C:/boot.ini")]
    [InlineData("gopher://old.example.com")]
    public void ValidateUrl_RejectsNonHttpSchemes(string input)
    {
        var (isValid, errorMessage) = ValidadorSegurancaUrl.ValidarUrl(input);
        Assert.False(isValid);
        Assert.Contains("HTTP e HTTPS", errorMessage);
    }

    [Theory]
    [InlineData("http://localhost")]
    [InlineData("https://localhost:8080")]
    [InlineData("http://sub.localhost/api")]
    [InlineData("http://loopback")]
    public void ValidateUrl_RejectsLocalhostAndLoopback(string input)
    {
        var (isValid, errorMessage) = ValidadorSegurancaUrl.ValidarUrl(input);
        Assert.False(isValid);
        Assert.Contains("localhost", errorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("http://127.0.0.1")]
    [InlineData("http://10.0.0.1")]
    [InlineData("http://192.168.1.100")]
    [InlineData("http://172.16.0.5")]
    [InlineData("http://169.254.169.254")] /* Endpoint de metadados da AWS. */
    [InlineData("http://0.0.0.0")]
    [InlineData("http://[::]/")]
    [InlineData("http://[::1]/")]
    [InlineData("http://[::ffff:192.168.1.1]/")]
    [InlineData("http://[::ffff:10.0.0.1]/")]
    [InlineData("http://[::ffff:127.0.0.1]/")]
    [InlineData("http://[::ffff:169.254.169.254]/")]
    public void ValidateUrl_RejectsPrivateAndLoopbackIPs(string input)
    {
        var (isValid, errorMessage) = ValidadorSegurancaUrl.ValidarUrl(input);
        Assert.False(isValid);
        Assert.Contains("privado", errorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("https://google.com")]
    [InlineData("https://github.com/dotnet/aspnetcore")]
    [InlineData("http://microsoft.com")]
    [InlineData("https://[2606:4700:4700::1111]/")]
    [InlineData("https://[::ffff:1.1.1.1]/")]
    public void ValidateUrl_AcceptsValidPublicUrls(string input)
    {
        var (isValid, errorMessage) = ValidadorSegurancaUrl.ValidarUrl(input);
        Assert.True(isValid, errorMessage);
        Assert.Null(errorMessage);
    }

    [Theory]
    [InlineData("my-slug_123", true)]
    [InlineData("custom-url", true)]
    [InlineData("abc", true)]
    [InlineData("ab", false)]
    [InlineData("invalid slug!", false)]
    [InlineData("slug_with_too_many_characters_exceeding_twenty", false)]
    public void IsValidSlug_ValidatesCustomSlugFormat(string slug, bool expected)
    {
        var result = ValidadorSegurancaUrl.CodigoValido(slug);
        Assert.Equal(expected, result);
    }
}
