namespace LinkPulse.Server.Dtos;

public sealed class ConsultaReferenciadoresDTO
{
    public Guid IdLink { get; set; }
    public DateTimeOffset Inicio { get; set; }
    public DateTimeOffset Fim { get; set; }
    public ConsultaReferenciadoresDTO(
        Guid idLink,
        DateTimeOffset inicio,
        DateTimeOffset fim)
    {
        IdLink = idLink;
        Inicio = inicio;
        Fim = fim;
    }
}