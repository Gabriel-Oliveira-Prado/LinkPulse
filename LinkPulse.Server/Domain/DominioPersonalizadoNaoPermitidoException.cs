namespace LinkPulse.Server.Domain;

public sealed class DominioPersonalizadoNaoPermitidoException(string? dominio) : Exception
{
    public string? Dominio { get; } = dominio;
}
