namespace LinkPulse.Server.Dtos;

public sealed class AlteracaoExpiracaoLinkDTO
{
    public string Codigo { get; set; }
    public DateTimeOffset? ExpiraEm { get; set; }
    public AlteracaoExpiracaoLinkDTO(string codigo, DateTimeOffset? expiraEm)
    {
        Codigo = codigo;
        ExpiraEm = expiraEm;
    }
}