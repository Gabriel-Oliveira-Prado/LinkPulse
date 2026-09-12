namespace LinkPulse.Server.Dtos;

public sealed class FiltroLinksDTO
{
    public string? Busca { get; set; }
    public string? Pasta { get; set; }
    public string? Etiqueta { get; set; }
    public string? Status { get; set; }
    public DateTimeOffset? CriadoInicio { get; set; }
    public DateTimeOffset? CriadoFim { get; set; }
    public int Pagina { get; set; }
    public int TamanhoPagina { get; set; }
    public DateTimeOffset Agora { get; set; }
    public FiltroLinksDTO(
        string? busca,
        string? pasta,
        string? etiqueta,
        string? status,
        DateTimeOffset? criadoInicio,
        DateTimeOffset? criadoFim,
        int pagina,
        int tamanhoPagina,
        DateTimeOffset agora)
    {
        Busca = busca;
        Pasta = pasta;
        Etiqueta = etiqueta;
        Status = status;
        CriadoInicio = criadoInicio;
        CriadoFim = criadoFim;
        Pagina = pagina;
        TamanhoPagina = tamanhoPagina;
        Agora = agora;
    }
}