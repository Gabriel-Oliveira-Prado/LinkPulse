namespace LinkPulse.Server.Dtos;

public sealed class DadosRedirecionamentoDTO
{
    public Guid Id { get; set; }
    public required string UrlOriginal { get; set; }
    public bool Ativo { get; set; }
    public DateTimeOffset? ExpiraEm { get; set; }
}
