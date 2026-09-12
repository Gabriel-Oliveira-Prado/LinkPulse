namespace LinkPulse.Server.Dtos;

public sealed class AtualizarMetadadosLinkDTO
{
    public string? Pasta { get; set; }
    public List<string>? Etiquetas { get; set; }
    public string? DominioPersonalizado { get; set; }
}