namespace LinkPulse.Server.Dtos;

public sealed class ConsultaRedirecionamentoDTO
{
    public string Codigo { get; set; }
    public string? Dominio { get; set; }
    public ConsultaRedirecionamentoDTO(string codigo, string? dominio)
    {
        Codigo = codigo;
        Dominio = dominio;
    }
}