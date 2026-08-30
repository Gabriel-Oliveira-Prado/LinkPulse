namespace LinkPulse.Server.Models;

/* Evento durável aguardando consolidação na tabela de cliques. */
public class CliquePendente
{
    public Guid Id { get; set; }
    public Guid IdLink { get; set; }
    public DateTimeOffset RegistradoEm { get; set; } = DateTimeOffset.UtcNow;
    public string? Referenciador { get; set; }
    public string? TipoDispositivo { get; set; }
    public string OrigemAcesso { get; set; } = "direct";

    public LinkEncurtado LinkEncurtado { get; set; } = null!;
}
