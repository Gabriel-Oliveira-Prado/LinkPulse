namespace LinkPulse.Server.Dtos;

public sealed class CriarLinkDTO
{
    public string? UrlOriginal { get; set; }
    public string? CodigoPersonalizado { get; set; }
    public DateTimeOffset? ExpiraEm { get; set; }
    public string? Pasta { get; set; }
    public List<string>? Etiquetas { get; set; }
    public string? DominioPersonalizado { get; set; }
}