namespace LinkPulse.Server.Configuration;

public sealed class ConfiguracaoEmail
{
    public string? TokenApi { get; set; }
    public string? Remetente { get; set; }
    public string? UrlPublica { get; set; }
    public string? AssuntoRedefinicaoSenha { get; set; }
    public int MinutosValidadeRedefinicaoSenha { get; set; } = 30;
}