using LinkPulse.Server.Security;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace LinkPulse.Tests;

public sealed class AnalyticsPrivacyTests
{
    [Theory]
    [InlineData("https://example.com/private/path?token=secret#fragment", "https://example.com")]
    [InlineData("http://example.com:8080/path", "http://example.com:8080")]
    [InlineData("https://user:password@example.com/path", "https://example.com")]
    [InlineData("javascript:alert(1)", null)]
    [InlineData("not-a-url", null)]
    public void MinimizeReferrer_KeepsOnlyHttpOrigin(string input, string? expected)
    {
        Assert.Equal(expected, AnalyticsPrivacy.MinimizeReferrer(input));
    }

    [Theory]
    [InlineData("Sec-GPC")]
    [InlineData("DNT")]
    public void ShouldRecordAnalytics_RespectsPrivacySignals(string header)
    {
        var headers = new HeaderDictionary { [header] = "1" };

        Assert.False(AnalyticsPrivacy.ShouldRecordAnalytics(headers));
        Assert.True(AnalyticsPrivacy.ShouldRecordAnalytics(headers, respectPrivacySignals: false));
    }
}
