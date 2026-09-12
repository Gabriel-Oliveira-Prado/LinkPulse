namespace LinkPulse.Server.Domain;

public sealed class EmailJaCadastradoException : Exception
{
    public EmailJaCadastradoException(Exception innerException)
        : base("O e-mail já está cadastrado.", innerException)
    {
    }
}