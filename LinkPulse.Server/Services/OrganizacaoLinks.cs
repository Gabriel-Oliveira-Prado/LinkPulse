using LinkPulse.Server.Dtos;
using System.Text;

namespace LinkPulse.Server.Services;

public static class OrganizacaoLinks
{
    public static string? NormalizarPasta(string? pasta) =>
        string.IsNullOrWhiteSpace(pasta) ? null : pasta.Trim();

    public static string NormalizarEtiqueta(string etiqueta) =>
        etiqueta.Trim().Normalize().ToLowerInvariant();

    public static string SerializarEtiquetas(List<string>? etiquetas)
    {
        if (etiquetas is null || etiquetas.Count == 0)
            return string.Empty;

        var normalizadas = etiquetas
            .Where(etiqueta => !string.IsNullOrWhiteSpace(etiqueta))
            .Select(NormalizarEtiqueta)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        return normalizadas.Count == 0
            ? string.Empty
            : $"|{string.Join('|', normalizadas)}|";
    }

    public static List<string> DesserializarEtiquetas(string serializado) =>
        string.IsNullOrEmpty(serializado)
            ? new List<string>()
            : serializado.Split('|', StringSplitOptions.RemoveEmptyEntries).ToList();

    public static bool TentarNormalizarDominioPermitido(
        string? dominioSolicitado,
        IConfiguration configuracao,
        out string? dominioNormalizado)
    {
        dominioNormalizado = null;
        if (string.IsNullOrWhiteSpace(dominioSolicitado))
            return true;

        string candidato = dominioSolicitado.Trim().TrimEnd('.').ToLowerInvariant();
        if (Uri.CheckHostName(candidato) != UriHostNameType.Dns)
            return false;

        string[] dominiosPermitidos = configuracao
            .GetSection("CustomDomains:Allowed")
            .Get<string[]>() ?? Array.Empty<string>();
        if (!dominiosPermitidos.Any(dominio =>
            string.Equals(dominio.Trim().TrimEnd('.'), candidato, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        dominioNormalizado = candidato;
        return true;
    }

    public static string EscaparCsv(string valor)
    {
        string conteudo = valor.TrimStart() is { Length: > 0 } semEspacos &&
            semEspacos[0] is '=' or '+' or '-' or '@'
                ? $"'{valor}"
                : valor;

        if (valor.StartsWith('\t') || valor.StartsWith('\r'))
            conteudo = $"'{valor}";

        return $"\"{conteudo.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }

    public static byte[] GerarCsv(IEnumerable<LinkEncurtadoDTO> links)
    {
        var csv = new StringBuilder(
            "Código,URL original,Pasta,Etiquetas,Domínio personalizado,Criado em,Expira em,Ativo,Cliques\r\n");
        foreach (var link in links)
        {
            csv.AppendJoin(',',
                EscaparCsv(link.Codigo),
                EscaparCsv(link.UrlOriginal),
                EscaparCsv(link.Pasta ?? string.Empty),
                EscaparCsv(string.Join(';', link.Etiquetas)),
                EscaparCsv(link.DominioPersonalizado ?? string.Empty),
                EscaparCsv(link.CriadoEm.ToString("O")),
                EscaparCsv(link.ExpiraEm?.ToString("O") ?? string.Empty),
                link.Ativo ? "true" : "false",
                link.TotalCliques.ToString());
            csv.Append("\r\n");
        }

        return Encoding.UTF8.GetBytes($"\uFEFF{csv}");
    }
}
