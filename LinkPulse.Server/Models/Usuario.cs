namespace LinkPulse.Server.Models;

public sealed class Usuario
{
    public Guid Id { get; set; }
    public required string IdProprietario { get; set; }
    public required string Email { get; set; }
    public required string EmailNormalizado { get; set; }
    public required string HashSenha { get; set; }
    public required string HashCodigoRecuperacao { get; set; }
    public required string SeloSeguranca { get; set; }
    public int TentativasFalhasLogin { get; set; }
    public DateTimeOffset? BloqueadoAte { get; set; }
    public DateTimeOffset CriadoEm { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<LinkEncurtado> LinksEncurtados { get; set; } = new List<LinkEncurtado>();
}
