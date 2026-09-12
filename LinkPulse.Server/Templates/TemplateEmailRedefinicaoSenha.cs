using System.Globalization;
namespace LinkPulse.Server.Templates;

internal static class TemplateEmailRedefinicaoSenha
{
    private const string NomeRecurso = "LinkPulse.Server.Templates.RedefinicaoSenha.html";
    private static readonly string Conteudo = Carregar();
    public static string Renderizar(
        string urlRedefinicao,
        int minutosRedefinicao) => Conteudo
        .Replace("{{URL_REDEFINICAO}}", urlRedefinicao, StringComparison.Ordinal)
        .Replace("{{MINUTOS_REDEFINICAO}}", minutosRedefinicao.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    private static string Carregar()
    {
        using Stream conteudo = typeof(TemplateEmailRedefinicaoSenha).Assembly
            .GetManifestResourceStream(NomeRecurso)
            ?? throw new InvalidOperationException(
                $"O template de e-mail '{NomeRecurso}' não foi encontrado.");
        using var leitor = new StreamReader(conteudo);
        return leitor.ReadToEnd();
    }
}