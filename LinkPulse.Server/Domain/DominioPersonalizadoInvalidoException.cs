namespace LinkPulse.Server.Domain;

public sealed class DominioPersonalizadoInvalidoException(string? dominio) : Exception
{
    public string? Dominio { get; } = dominio;
}
