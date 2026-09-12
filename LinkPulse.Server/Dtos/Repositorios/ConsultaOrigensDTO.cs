namespace LinkPulse.Server.Dtos;

public sealed class ConsultaOrigensDTO
{
    public Guid IdLink { get; set; }
    public DateTimeOffset Inicio { get; set; }
    public DateTimeOffset Fim { get; set; }
    public ConsultaOrigensDTO(
        Guid idLink,
        DateTimeOffset inicio,
        DateTimeOffset fim)
    {
        IdLink = idLink;
        Inicio = inicio;
        Fim = fim;
    }
}