namespace LinkPulse.Server.Domain;

public sealed class LimiteLinksVisitanteException : Exception
{
    public LimiteLinksVisitanteException(Exception innerException)
        : base("O limite de links da sessão visitante foi atingido.", innerException)
    {
    }
}