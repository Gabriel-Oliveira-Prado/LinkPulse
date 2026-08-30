namespace LinkPulse.Server.Models;

public class Clique
{
    public Guid Id { get; set; }
    public Guid IdLink { get; set; }
    public DateTimeOffset RegistradoEm { get; set; } = DateTimeOffset.UtcNow;
    public string? Referenciador { get; set; }
    public string? TipoDispositivo { get; set; }
    public string OrigemAcesso { get; set; } = "direct";

    public LinkEncurtado LinkEncurtado { get; set; } = null!;
}
