namespace LinkPulse.Server.Models;
public class LinkEncurtado
{
    public Guid Id { get; set; }
    public Guid? IdUsuario { get; set; }
    public required string IdProprietario { get; set; }
    public required string Codigo { get; set; }
    public required string UrlOriginal { get; set; }
    public string? DominioPersonalizado { get; set; }
    public string? Pasta { get; set; }
    public required string Etiquetas { get; set; }
    public DateTimeOffset CriadoEm { get; set; }
    public DateTimeOffset? ExpiraEm { get; set; }
    public bool Ativo { get; set; } = true;
}