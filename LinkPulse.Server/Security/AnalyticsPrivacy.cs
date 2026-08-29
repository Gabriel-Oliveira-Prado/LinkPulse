using Microsoft.AspNetCore.Http;

namespace LinkPulse.Server.Security;

public static class AnalyticsPrivacy
{
    public static bool ShouldRecordAnalytics(IHeaderDictionary headers, bool respectPrivacySignals = true)
    {
        if (!respectPrivacySignals)
            return true;

        return !HasEnabledSignal(headers, "Sec-GPC") && !HasEnabledSignal(headers, "DNT");
    }

    /// <summary>
    /// Mantém somente a origem do referenciador. Caminho, query string,
    /// fragmento e credenciais nunca são persistidos.
    /// </summary>
    public static string? MinimizeReferrer(string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
            string.IsNullOrWhiteSpace(uri.IdnHost))
        {
            return null;
        }

        string host = uri.HostNameType == UriHostNameType.IPv6 ? $"[{uri.IdnHost}]" : uri.IdnHost;
        string port = uri.IsDefaultPort ? string.Empty : $":{uri.Port}";
        return $"{uri.Scheme}://{host}{port}";
    }

    private static bool HasEnabledSignal(IHeaderDictionary headers, string headerName)
    {
        if (!headers.TryGetValue(headerName, out var values))
            return false;

        return values.ToString()
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(value => value == "1");
    }
}
