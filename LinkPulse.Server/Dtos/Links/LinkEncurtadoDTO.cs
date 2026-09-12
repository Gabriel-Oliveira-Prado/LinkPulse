namespace LinkPulse.Server.Dtos;

public sealed class LinkEncurtadoDTO
{
    public Guid Id { get; set; }
    public required string Codigo { get; set; }
    public required string UrlOriginal { get; set; }
    public DateTimeOffset CriadoEm { get; set; }
    public DateTimeOffset? ExpiraEm { get; set; }
    public bool Ativo { get; set; }
    public int TotalCliques { get; set; }
    public string? Pasta { get; set; }
    public string[] Etiquetas { get; set; } = [];
    public string? DominioPersonalizado { get; set; }
}
