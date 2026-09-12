namespace LinkPulse.Server.Dtos;

public sealed class SessaoDTO
{
    public bool Autenticado { get; set; }
    public bool Visitante { get; set; }
    public string? Email { get; set; }
    public int? LimiteLinks { get; set; }
    public int? RetencaoAnalyticsDias { get; set; }
    public SessaoDTO(
        bool autenticado,
        bool visitante,
        string? email,
        int? limiteLinks,
        int? retencaoAnalyticsDias)
    {
        Autenticado = autenticado;
        Visitante = visitante;
        Email = email;
        LimiteLinks = limiteLinks;
        RetencaoAnalyticsDias = retencaoAnalyticsDias;
    }
}