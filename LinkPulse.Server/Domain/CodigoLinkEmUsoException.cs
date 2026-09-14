namespace LinkPulse.Server.Domain;

public sealed class CodigoLinkEmUsoException : Exception
{
    public string Codigo { get; }

    public CodigoLinkEmUsoException(string codigo, Exception innerException)
        : base($"O código '{codigo}' já está em uso.", innerException)
    {
        Codigo = codigo;
    }
}
