using System.Net;
using System.Text.RegularExpressions;

namespace LinkPulse.Server.Services;

/* Valida destinos contra SSRF, loopback e redes privadas. */
public static partial class ValidadorSegurancaUrl
{
    [GeneratedRegex(@"^[a-zA-Z0-9_-]{3,20}$")]
    private static partial Regex RegexCodigoPersonalizado();

    public static bool CodigoValido(string? codigo) =>
        !string.IsNullOrWhiteSpace(codigo) && RegexCodigoPersonalizado().IsMatch(codigo);

    public static string NormalizarUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return url;

        string normalizada = url.Trim();
        if (!normalizada.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !normalizada.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
            !normalizada.Contains("://"))
        {
            return "https://" + normalizada;
        }
        return normalizada;
    }

    public static (bool Valida, string? MensagemErro) ValidarUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return (false, "A URL não pode estar vazia.");

        string normalizada = NormalizarUrl(url);

        if (!Uri.TryCreate(normalizada, UriKind.Absolute, out var uri))
            return (false, "Formato de URL inválido.");

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            return (false, "Apenas os esquemas HTTP e HTTPS são permitidos.");

        string host = uri.Host.ToLowerInvariant();

        if (host == "localhost" || host.EndsWith(".localhost") || host == "loopback")
            return (false, "URLs apontando para localhost não são permitidas.");

        if (!host.Contains('.') && !IPAddress.TryParse(host, out _))
            return (false, "A URL deve conter um domínio válido com TLD.");

        if (IPAddress.TryParse(host, out var enderecoIp))
        {
            if (IpPrivadoOuLocal(enderecoIp))
                return (false, "URLs apontando para endereços IP privados ou de loopback são proibidas.");
        }
        else
        {
            try
            {
                var enderecos = Dns.GetHostAddresses(host);
                foreach (var endereco in enderecos)
                {
                    if (IpPrivadoOuLocal(endereco))
                    {
                        return (false, "A URL resolve para um endereço IP privado.");
                    }
                }
            }
            catch
            {
                /* Falha de DNS local não invalida um domínio público bem-formado. */
            }
        }

        return (true, null);
    }

    private static bool IpPrivadoOuLocal(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6)
            ip = ip.MapToIPv4();

        if (IPAddress.IsLoopback(ip) || ip.Equals(IPAddress.IPv6Any))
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
