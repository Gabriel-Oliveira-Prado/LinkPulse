using System.Net;
using System.Text.RegularExpressions;

namespace LinkPulse.Server.Services;

// Validador de segurança de URL para prevenção contra SSRF e IPs privados
public static partial class UrlSecurityValidator
{
    [GeneratedRegex(@"^[a-zA-Z0-9_-]{3,20}$")]
    private static partial Regex CustomSlugRegex();

    public static bool IsValidSlug(string slug)
    {
        return CustomSlugRegex().IsMatch(slug);
    }

    public static string NormalizeUrl(string urlString)
    {
        if (string.IsNullOrWhiteSpace(urlString))
            return urlString;

        string trimmed = urlString.Trim();
        if (!trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
            !trimmed.Contains("://"))
        {
            return "https://" + trimmed;
        }
        return trimmed;
    }

    public static (bool IsValid, string? ErrorMessage) ValidateUrl(string urlString)
    {
        if (string.IsNullOrWhiteSpace(urlString))
            return (false, "A URL não pode estar vazia.");

        string normalized = NormalizeUrl(urlString);

        if (!Uri.TryCreate(normalized, UriKind.Absolute, out var uri))
            return (false, "Formato de URL inválido.");

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            return (false, "Apenas os esquemas HTTP e HTTPS são permitidos.");

        string host = uri.Host.ToLowerInvariant();

        if (host == "localhost" || host.EndsWith(".localhost") || host == "loopback")
            return (false, "URLs apontando para localhost não são permitidas.");

        if (!host.Contains('.') && !IPAddress.TryParse(host, out _))
            return (false, "A URL deve conter um domínio válido com TLD.");

        if (IPAddress.TryParse(host, out var ipAddress))
        {
            if (IsPrivateOrLoopbackIP(ipAddress))
                return (false, "URLs apontando para endereços IP privados ou de loopback são proibidas.");
        }
        else
        {
            try
            {
                var addresses = Dns.GetHostAddresses(host);
                foreach (var addr in addresses)
                {
                    if (IsPrivateOrLoopbackIP(addr))
                    {
                        return (false, "A URL resolve para um endereço IP privado.");
                    }
                }
            }
            catch
            {
                // Ignora falhas de DNS externas para domínios válidos não resolvidos localmente
            }
        }

        return (true, null);
    }

    private static bool IsPrivateOrLoopbackIP(IPAddress ip)
    {
        if (IPAddress.IsLoopback(ip))
            return true;

        byte[] bytes = ip.GetAddressBytes();

        if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
        {
            if (bytes[0] == 10) return true;
            if (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) return true;
            if (bytes[0] == 192 && bytes[1] == 168) return true;
            if (bytes[0] == 169 && bytes[1] == 254) return true;
            if (bytes[0] == 0 && bytes[1] == 0 && bytes[2] == 0 && bytes[3] == 0) return true;
        }
        else if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6)
        {
            if (ip.IsIPv6SiteLocal || ip.IsIPv6LinkLocal) return true;
            if ((bytes[0] & 0xFE) == 0xFC) return true;
        }

        return false;
    }
}