namespace LinkPulse.Server.Domain;

public sealed class SessaoJaVinculadaException : Exception
{
    public SessaoJaVinculadaException(Exception innerException)
        : base("A sessão já está vinculada a uma conta.", innerException)
    {
    }
}