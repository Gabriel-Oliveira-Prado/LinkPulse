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
    public string Etiquetas { get; set; } = string.Empty;
    public DateTimeOffset CriadoEm { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ExpiraEm { get; set; }
    public bool Ativo { get; set; } = true;

    public Usuario? Usuario { get; set; }
    public ICollection<Clique> Cliques { get; set; } = new List<Clique>();
}
