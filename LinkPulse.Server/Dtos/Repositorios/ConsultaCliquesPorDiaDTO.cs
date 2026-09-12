namespace LinkPulse.Server.Dtos;

public sealed class ConsultaCliquesPorDiaDTO
{
    public Guid IdLink { get; set; }
    public DateTimeOffset Inicio { get; set; }
    public DateTimeOffset Fim { get; set; }
    public ConsultaCliquesPorDiaDTO(
        Guid idLink,
        DateTimeOffset inicio,
        DateTimeOffset fim)
    {
        IdLink = idLink;
        Inicio = inicio;
        Fim = fim;
    }
}
