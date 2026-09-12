namespace LinkPulse.Server.Domain;

public sealed class CodigoLinkEmUsoException : Exception
{
    public CodigoLinkEmUsoException(string codigo, Exception innerException)
        : base($"O código '{codigo}' já está em uso.", innerException)
    {
    }
}