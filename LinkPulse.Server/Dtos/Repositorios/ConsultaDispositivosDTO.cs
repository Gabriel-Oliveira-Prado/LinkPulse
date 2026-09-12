namespace LinkPulse.Server.Dtos;

public sealed class ConsultaDispositivosDTO
{
    public Guid IdLink { get; set; }
    public DateTimeOffset Inicio { get; set; }
    public DateTimeOffset Fim { get; set; }
    public bool SomenteQr { get; set; }
    public ConsultaDispositivosDTO(
        Guid idLink,
        DateTimeOffset inicio,
        DateTimeOffset fim,
        bool somenteQr)
    {
        IdLink = idLink;
        Inicio = inicio;
        Fim = fim;
        SomenteQr = somenteQr;
    }
}