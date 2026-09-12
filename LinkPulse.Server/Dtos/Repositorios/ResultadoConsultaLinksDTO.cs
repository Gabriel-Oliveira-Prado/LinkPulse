namespace LinkPulse.Server.Dtos;

public sealed class ResultadoConsultaLinksDTO
{
    public List<LinkEncurtadoDTO> Itens { get; set; }
    public int TotalItens { get; set; }

    public ResultadoConsultaLinksDTO(
        List<LinkEncurtadoDTO> itens,
        int totalItens)
    {
        Itens = itens;
        TotalItens = totalItens;
    }
}