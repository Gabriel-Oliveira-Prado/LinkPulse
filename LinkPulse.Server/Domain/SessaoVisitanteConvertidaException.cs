namespace LinkPulse.Server.Domain;

public sealed class SessaoVisitanteConvertidaException : Exception
{
    public SessaoVisitanteConvertidaException(Exception innerException)
        : base("A sessão visitante já foi convertida em uma conta.", innerException)
    {
    }
}