namespace LinkPulse.Server.Dtos;

public sealed class ResultadoPaginadoDTO<T>
{
    public List<T> Itens { get; set; }
    public int TotalItens { get; set; }
    public int Pagina { get; set; }
    public int TamanhoPagina { get; set; }
    public int TotalPaginas { get; set; }
    public ResultadoPaginadoDTO(
        List<T> itens,
        int totalItens,
        int pagina,
        int tamanhoPagina,
        int totalPaginas)
    {
        Itens = itens;
        TotalItens = totalItens;
        Pagina = pagina;
        TamanhoPagina = tamanhoPagina;
        TotalPaginas = totalPaginas;
    }
}