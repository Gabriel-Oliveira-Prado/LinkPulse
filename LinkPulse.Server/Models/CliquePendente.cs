namespace LinkPulse.Server.Models;
public class CliquePendente
{
    public Guid Id { get; set; }
    public Guid IdLink { get; set; }
    public DateTimeOffset RegistradoEm { get; set; }
    public string? Referenciador { get; set; }
    public string? TipoDispositivo { get; set; }
    public string OrigemAcesso { get; set; } = "direct";
}